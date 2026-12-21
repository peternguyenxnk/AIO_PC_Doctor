using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    internal enum ActivityKind { Created, Modified, Deleted, Renamed }

    internal sealed class ActivityEntry
    {
        internal string Path;
        internal string OldPath;
        internal ActivityKind Kind;
        internal int Count;
        internal DateTime LastSeen;
    }

    // Watches a folder tree and folds file-system events into
    // Entries. Watcher callbacks only enqueue; a UI-thread timer
    // drains the queue in bounded batches, so a burst of changes
    // cannot freeze the window. Overflow is reported, never silent.
    internal sealed class DiskActivityMonitor : IDisposable
    {
        internal const int MaxEntries = 50000;
        internal const int MaxPendingEvents = 20000;

        struct RawEvent
        {
            internal ActivityKind Kind;
            internal string Path;
            internal string OldPath;
            internal DateTime Time;
            internal Exception Error;
        }

        readonly ConcurrentQueue<RawEvent> _queue = new ConcurrentQueue<RawEvent>();
        readonly Dictionary<string, ActivityEntry> _byKey =
            new Dictionary<string, ActivityEntry>(StringComparer.OrdinalIgnoreCase);
        readonly List<ActivityEntry> _entries = new List<ActivityEntry>();
        readonly System.Windows.Forms.Timer _pump = new System.Windows.Forms.Timer { Interval = 250 };

        FileSystemWatcher _watcher;
        int _pending;
        long _pendingDropped;
        volatile string[] _exclusions = new string[0];
        volatile bool _created = true;
        volatile bool _modified = true;
        volatile bool _deleted = true;
        volatile bool _renamed = true;
        bool _disposed;

        // Raised on the UI thread after a batch changed Entries.
        internal event EventHandler Updated;
        // Raised when events were lost (buffer overflow / queue full).
        internal event EventHandler Overflowed;
        // Raised when watching stopped on its own (folder vanished).
        internal event EventHandler Faulted;

        internal DiskActivityMonitor()
        {
            _pump.Tick += delegate { Drain(); };
        }

        internal IList<ActivityEntry> Entries { get { return _entries; } }
        internal bool Running { get { return _watcher != null; } }
        internal string WatchedPath { get; private set; }
        internal DateTime StartedAt { get; private set; }
        internal long TotalEvents { get; private set; }
        internal long Dropped { get; private set; }

        internal bool CaptureCreated
        { get { return _created; } set { _created = value; } }
        internal bool CaptureModified
        { get { return _modified; } set { _modified = value; } }
        internal bool CaptureDeleted
        { get { return _deleted; } set { _deleted = value; } }
        internal bool CaptureRenamed
        { get { return _renamed; } set { _renamed = value; } }

        // Folder fragments to ignore (case-insensitive).
        internal void SetExclusions(IEnumerable<string> filters)
        {
            List<string> kept = new List<string>();
            if (filters != null)
                foreach (string filter in filters)
                    if (!string.IsNullOrWhiteSpace(filter)) kept.Add(filter.Trim());
            _exclusions = kept.ToArray();
        }

        internal void Start(string path)
        {
            Stop();
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                throw new DirectoryNotFoundException(path);

            FileSystemWatcher watcher = new FileSystemWatcher(path)
            {
                IncludeSubdirectories = true,
                InternalBufferSize = 64 * 1024,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName |
                               NotifyFilters.LastWrite | NotifyFilters.Size
            };
            watcher.Created += delegate(object s, FileSystemEventArgs e)
            { if (_created) Enqueue(ActivityKind.Created, e.FullPath, null); };
            watcher.Changed += delegate(object s, FileSystemEventArgs e)
            { if (_modified) Enqueue(ActivityKind.Modified, e.FullPath, null); };
            watcher.Deleted += delegate(object s, FileSystemEventArgs e)
            { if (_deleted) Enqueue(ActivityKind.Deleted, e.FullPath, null); };
            watcher.Renamed += delegate(object s, RenamedEventArgs e)
            { if (_renamed) Enqueue(ActivityKind.Renamed, e.FullPath, e.OldFullPath); };
            watcher.Error += delegate(object s, ErrorEventArgs e)
            { Enqueue(new RawEvent { Error = e.GetException() ?? new IOException() }); };

            WatchedPath = path;
            StartedAt = DateTime.Now;
            _watcher = watcher;
            watcher.EnableRaisingEvents = true;
            _pump.Start();
        }

        internal void Stop()
        {
            FileSystemWatcher watcher = _watcher;
            _watcher = null;
            if (watcher != null)
            {
                watcher.EnableRaisingEvents = false;
                watcher.Dispose();
            }
            _pump.Stop();
            Drain();
        }

        internal void Clear()
        {
            RawEvent ignored;
            while (_queue.TryDequeue(out ignored))
                Interlocked.Decrement(ref _pending);
            Interlocked.Exchange(ref _pendingDropped, 0);
            _byKey.Clear();
            _entries.Clear();
            TotalEvents = 0;
            Dropped = 0;
            if (Running) StartedAt = DateTime.Now;
            Raise(Updated);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            _pump.Dispose();
        }

        void Enqueue(ActivityKind kind, string path, string oldPath)
        {
            if (IsExcluded(path)) return;
            Enqueue(new RawEvent
            {
                Kind = kind,
                Path = path,
                OldPath = oldPath,
                Time = DateTime.Now
            });
        }

        void Enqueue(RawEvent rawEvent)
        {
            while (true)
            {
                int pending = Volatile.Read(ref _pending);
                if (pending >= MaxPendingEvents)
                {
                    Interlocked.Increment(ref _pendingDropped);
                    return;
                }
                if (Interlocked.CompareExchange(ref _pending, pending + 1, pending) == pending)
                {
                    _queue.Enqueue(rawEvent);
                    return;
                }
            }
        }

        bool IsExcluded(string path)
        {
            string[] filters = _exclusions;
            if (filters.Length == 0 || string.IsNullOrEmpty(path)) return false;
            string directory;
            try { directory = Path.GetDirectoryName(path) ?? path; }
            catch (ArgumentException) { directory = path; }
            catch (PathTooLongException) { directory = path; }
            foreach (string filter in filters)
                if (directory.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        void Drain()
        {
            bool changed = false;
            bool overflow = Interlocked.Exchange(ref _pendingDropped, 0) > 0;
            bool fault = false;

            RawEvent rawEvent;
            for (int n = 0; n < MaxPendingEvents; n++)
            {
                if (!_queue.TryDequeue(out rawEvent)) break;
                Interlocked.Decrement(ref _pending);

                if (rawEvent.Error != null)
                {
                    if (rawEvent.Error is InternalBufferOverflowException) overflow = true;
                    else fault = true;
                    continue;
                }

                TotalEvents++;
                changed = true;
                string key = (int)rawEvent.Kind + "|" + rawEvent.Path;
                ActivityEntry entry;
                if (!_byKey.TryGetValue(key, out entry))
                {
                    if (_entries.Count >= MaxEntries) { Dropped++; continue; }
                    entry = new ActivityEntry { Path = rawEvent.Path, Kind = rawEvent.Kind };
                    _byKey.Add(key, entry);
                    _entries.Add(entry);
                }
                entry.Count++;
                entry.LastSeen = rawEvent.Time;
                if (rawEvent.OldPath != null) entry.OldPath = rawEvent.OldPath;
            }

            if (fault && Running && !Directory.Exists(WatchedPath))
            {
                Stop();
                Raise(Faulted);
            }
            else if (fault || overflow)
            {
                Raise(Overflowed);
            }
            if (changed) Raise(Updated);
        }

        void Raise(EventHandler handler)
        {
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }
}
