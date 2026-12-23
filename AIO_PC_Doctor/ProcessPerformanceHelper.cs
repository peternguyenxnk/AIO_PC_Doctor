using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Backend for Hardware &gt; Processes &amp; Performance (the
    /// Task-Manager-style view, 2026-12-23). No UI code.
    ///
    /// What already existed and is reused, not duplicated:
    /// - SystemDashboardHelper.LiveMonitor for total CPU / RAM /
    ///   physical-disk / network sampling (also drives Overview).
    /// - NetworkMonitorPanel for per-process sockets / Top Talkers
    ///   (per-process network bandwidth is not exposed by Windows
    ///   without ETW, so it is never invented here).
    /// - HardwarePanel Battery &amp; Power for battery health detail.
    /// - DiskActivityMonitor for folder file-change watching
    ///   (unrelated to per-process I/O rates).
    ///
    /// Honest limits: per-process GPU and power usage need ETW /
    /// vendor APIs and stay N/A; the I/O rate is total process I/O
    /// (file + device + network) from GetProcessIoCounters, labelled
    /// as I/O, never as pure disk. Grouping (Apps / Background /
    /// Windows) is a heuristic from window handle + session + known
    /// Windows process names, labelled as such in the UI.
    /// </summary>
    internal static class ProcessPerformanceHelper {
        internal enum ProcessGroup { Apps, Background, Windows }

        internal sealed class Entry {
            public string Name;
            public int Pid;
            public ProcessGroup Group;
            public double? CpuPercent;
            public long WorkingSetBytes;
            public long PrivateBytes;
            public double? IoBytesPerSecond;
            public int Threads;
            public int Handles;
            public bool? Responding;
            public DateTime? StartTime;
            public string Path;
            public int SessionId;
        }

        internal sealed class Snapshot {
            public List<Entry> Entries = new List<Entry>();
            public SystemDashboardHelper.LiveSnapshot Live;
            public double? GpuPercent;
            public List<string> Warnings = new List<string>();
            public DateTime TimestampLocal;
        }

        // Ending these can blue-screen or log the user out; the panel
        // refuses before any confirmation dialog is shown.
        static readonly HashSet<string> CriticalNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "System", "Idle", "Registry", "smss", "csrss", "wininit",
                "winlogon", "services", "lsass", "svchost", "dwm",
                "fontdrvhost", "sihost", "Memory Compression",
                "Secure System", "spoolsv"
            };

        static readonly HashSet<string> WindowsNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "explorer", "SearchHost", "SearchIndexer", "StartMenuExperienceHost",
                "ShellExperienceHost", "TextInputHost", "ctfmon", "conhost",
                "RuntimeBroker", "dllhost", "backgroundTaskHost", "WmiPrvSE",
                "MsMpEng", "NisSrv", "SecurityHealthService", "audiodg",
                "dasHost", "smartscreen", "taskhostw", "lsaiso"
            };

        internal static bool IsCritical(string name, int pid)
        {
            if (pid <= 4) return true;
            using (Process self = Process.GetCurrentProcess())
                if (pid == self.Id) return true;
            return !string.IsNullOrEmpty(name) && CriticalNames.Contains(name);
        }

        internal static ProcessGroup Classify(string name, int sessionId, bool hasWindow)
        {
            if (hasWindow) return ProcessGroup.Apps;
            if (sessionId == 0) return ProcessGroup.Windows;
            if (!string.IsNullOrEmpty(name) &&
                (CriticalNames.Contains(name) || WindowsNames.Contains(name)))
                return ProcessGroup.Windows;
            return ProcessGroup.Background;
        }

        // CPU % of total machine capacity (Task Manager convention):
        // processor-time delta / elapsed / logical processors.
        internal static double? CpuPercent(TimeSpan cpuDelta, TimeSpan elapsed, int logicalProcessors)
        {
            if (elapsed.TotalMilliseconds <= 0 || logicalProcessors <= 0) return null;
            if (cpuDelta < TimeSpan.Zero) return null;
            double pct = 100.0 * cpuDelta.TotalMilliseconds /
                (elapsed.TotalMilliseconds * logicalProcessors);
            if (double.IsNaN(pct) || double.IsInfinity(pct)) return null;
            return Math.Max(0, Math.Min(100, pct));
        }

        // Filled by GetProcessIoCounters (P/Invoke out), never
        // assigned in managed code: CS0649 does not apply.
#pragma warning disable CS0649
        [StructLayout(LayoutKind.Sequential)]
        struct IoCounters {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }
#pragma warning restore CS0649

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetProcessIoCounters(IntPtr processHandle, out IoCounters counters);

        sealed class Baseline {
            public TimeSpan Cpu;
            public ulong IoBytes;
            public bool HasIo;
            public DateTime AtUtc;
        }

        /// <summary>Stateful sampler: keep one per panel so CPU/I/O
        /// deltas have a baseline. Sample() is background-thread safe
        /// (lock-serialised) and never throws.</summary>
        internal sealed class Sampler : IDisposable {
            readonly object _gate = new object();
            readonly Dictionary<int, Baseline> _prev = new Dictionary<int, Baseline>();
            readonly SystemDashboardHelper.LiveMonitor _live =
                new SystemDashboardHelper.LiveMonitor(deferInitialization: true);
            List<PerformanceCounter> _gpuCounters;
            DateTime _gpuInstancesAtUtc = DateTime.MinValue;
            bool _gpuUnavailable;
            bool _disposed;

            public Snapshot Sample()
            {
                lock (_gate)
                {
                    var snap = new Snapshot { TimestampLocal = DateTime.Now };
                    if (_disposed) return snap;
                    try { snap.Live = _live.Sample(); }
                    catch (Exception ex) { snap.Warnings.Add("Live totals: " + ex.Message); }
                    try { snap.GpuPercent = SampleGpu(snap); }
                    catch (Exception ex) { snap.Warnings.Add("GPU: " + ex.Message); }
                    SampleProcesses(snap);
                    return snap;
                }
            }

            void SampleProcesses(Snapshot snap)
            {
                DateTime nowUtc = DateTime.UtcNow;
                int logical = Math.Max(1, Environment.ProcessorCount);
                var seen = new HashSet<int>();
                Process[] processes;
                try { processes = Process.GetProcesses(); }
                catch (Exception ex)
                {
                    snap.Warnings.Add("Process list: " + ex.Message);
                    return;
                }
                foreach (Process p in processes)
                {
                    try
                    {
                        int pid = p.Id;
                        seen.Add(pid);
                        var entry = new Entry {
                            Name = Safe(() => p.ProcessName, "?"),
                            Pid = pid,
                            SessionId = Safe(() => p.SessionId, -1),
                            WorkingSetBytes = Safe(() => p.WorkingSet64, 0L),
                            PrivateBytes = Safe(() => p.PrivateMemorySize64, 0L),
                            Handles = Safe(() => p.HandleCount, 0),
                            Threads = Safe(() => p.Threads.Count, 0),
                            StartTime = Safe<DateTime?>(() => p.StartTime, null),
                            Path = Safe(() => p.MainModule.FileName, null)
                        };
                        bool hasWindow = Safe(() => p.MainWindowHandle != IntPtr.Zero, false);
                        entry.Group = Classify(entry.Name, entry.SessionId, hasWindow);
                        entry.Responding = hasWindow
                            ? Safe<bool?>(() => p.Responding, null) : null;

                        TimeSpan cpu = Safe(() => p.TotalProcessorTime, TimeSpan.Zero);
                        ulong ioBytes = 0;
                        bool hasIo = false;
                        try
                        {
                            IoCounters io;
                            if (GetProcessIoCounters(p.Handle, out io))
                            {
                                ioBytes = io.ReadTransferCount + io.WriteTransferCount +
                                    io.OtherTransferCount;
                                hasIo = true;
                            }
                        }
                        catch (Exception) { hasIo = false; }

                        Baseline prev;
                        if (_prev.TryGetValue(pid, out prev))
                        {
                            TimeSpan elapsed = nowUtc - prev.AtUtc;
                            entry.CpuPercent = CpuPercent(cpu - prev.Cpu, elapsed, logical);
                            if (hasIo && prev.HasIo && ioBytes >= prev.IoBytes &&
                                elapsed.TotalSeconds > 0)
                                entry.IoBytesPerSecond =
                                    (ioBytes - prev.IoBytes) / elapsed.TotalSeconds;
                        }
                        _prev[pid] = new Baseline {
                            Cpu = cpu, IoBytes = ioBytes, HasIo = hasIo, AtUtc = nowUtc
                        };
                        snap.Entries.Add(entry);
                    }
                    catch (Exception)
                    {
                        // Process exited / access denied mid-read: skip
                        // that row, never fail the whole snapshot.
                    }
                    finally { p.Dispose(); }
                }
                var stale = new List<int>();
                foreach (int pid in _prev.Keys)
                    if (!seen.Contains(pid)) stale.Add(pid);
                foreach (int pid in stale) _prev.Remove(pid);
            }

            // Total GPU utilisation from the "GPU Engine" counters
            // (English names; localized Windows may not expose them,
            // then GPU stays honest N/A). Instances are refreshed at
            // most every 30 s; counters are cached, never recreated
            // per sample.
            double? SampleGpu(Snapshot snap)
            {
                if (_gpuUnavailable) return null;
                if (_gpuCounters == null ||
                    (DateTime.UtcNow - _gpuInstancesAtUtc).TotalSeconds > 30)
                {
                    DisposeGpuCounters();
                    _gpuCounters = new List<PerformanceCounter>();
                    _gpuInstancesAtUtc = DateTime.UtcNow;
                    try
                    {
                        var category = new PerformanceCounterCategory("GPU Engine");
                        foreach (string instance in category.GetInstanceNames())
                        {
                            if (instance.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            try
                            {
                                var counter = new PerformanceCounter(
                                    "GPU Engine", "Utilization Percentage", instance, true);
                                counter.NextValue();
                                _gpuCounters.Add(counter);
                            }
                            catch (Exception) { /* instance vanished */ }
                        }
                    }
                    catch (Exception ex)
                    {
                        _gpuUnavailable = true;
                        snap.Warnings.Add("GPU counters unavailable (" +
                            ex.GetType().Name + "); GPU stays N/A.");
                        return null;
                    }
                    if (_gpuCounters.Count == 0) return null;
                    return null; // first read only primes the counters
                }
                double total = 0;
                bool any = false;
                foreach (PerformanceCounter counter in _gpuCounters)
                {
                    try { total += Math.Max(0, counter.NextValue()); any = true; }
                    catch (Exception) { /* instance vanished */ }
                }
                if (!any) return null;
                return Math.Max(0, Math.Min(100, total));
            }

            void DisposeGpuCounters()
            {
                if (_gpuCounters == null) return;
                foreach (PerformanceCounter counter in _gpuCounters)
                    try { counter.Dispose(); } catch (Exception) { }
                _gpuCounters = null;
            }

            public void Dispose()
            {
                lock (_gate)
                {
                    if (_disposed) return;
                    _disposed = true;
                    DisposeGpuCounters();
                    try { _live.Dispose(); } catch (Exception) { }
                }
            }
        }

        static T Safe<T>(Func<T> read, T fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        /// <summary>End one process after the caller has shown an
        /// explicit confirmation. Identity is re-verified (PID reuse
        /// guard: name + start time must still match the row the user
        /// confirmed) and critical/own processes are refused.
        /// Returns null on success, else a plain error message.</summary>
        internal static string TryEndProcess(int pid, string expectedName, DateTime? expectedStart)
        {
            if (IsCritical(expectedName, pid))
                return "Refused: critical Windows process.";
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    if (!string.Equals(p.ProcessName, expectedName,
                            StringComparison.OrdinalIgnoreCase))
                        return "Refused: PID now belongs to " + p.ProcessName + ".";
                    if (expectedStart.HasValue)
                    {
                        DateTime start;
                        try { start = p.StartTime; }
                        catch (Exception) { start = expectedStart.Value; }
                        if (Math.Abs((start - expectedStart.Value).TotalSeconds) > 2)
                            return "Refused: process restarted since it was listed.";
                    }
                    if (IsCritical(p.ProcessName, pid))
                        return "Refused: critical Windows process.";
                    p.Kill();
                    return null;
                }
            }
            catch (ArgumentException) { return "Process already exited."; }
            catch (Exception ex) { return ex.GetType().Name + ": " + ex.Message; }
        }
    }
}
