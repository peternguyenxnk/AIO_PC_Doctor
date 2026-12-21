// Entry point and start-up dispatch for AIO_PC_Doctor.
//
// Order of operations is load-bearing and preserved from the original
// start-up sequence:
//   1. global exception hooks + embedded assembly + DPI preference
//   2. headless scheduled modes (report / YARA / copy queue), before
//      the single-instance mutex so they can run beside the GUI
//   3. elevation, then the single-instance mutex
//   4. compatibility, core deployment, then at most one switch
//   5. the main window
// Exit codes are part of the contract with Task Scheduler and scripts;
// do not renumber them.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    static class Program {
        // Legacy version floats.  The displayed version comes from the
        // assembly version (see GetCurrentVersionTostring); these two
        // values must never be shown to the user again.
        internal readonly static float Major = 1;
        internal readonly static float Minor = 2;
        internal readonly static bool EXPERIMENTAL_BUILD = false;

        internal static bool SILENT_MODE = false;
        internal static int DPI_PREFERENCE;

        // Unlocks the Windows Server / advanced-tweaks surfaces.
        internal static bool UNSAFE_MODE = false;

        const string _jsonAssembly = @"AIO_PC_Doctor.Newtonsoft.Json.dll";

        internal static MainForm _MainForm;

        // User-facing start-up messages.  LoadSettings replaces them
        // with the translated strings once settings are available.
        static string _adminMissingMessage = Constants.APP_NAME + " needs to be run as administrator!\nApp will now close...";
        static string _unsupportedMessage = Constants.APP_NAME + " works with Windows 7 and higher!\nApp will now close...";
        static string _confInvalidVersionMsg = "Windows version does not match!";
        static string _confInvalidFormatMsg = "Config file is in invalid format!";
        static string _confNotFoundMsg = "Config file does not exist!";
        static string _argInvalidMsg = "Invalid argument! Example: AIO_PC_Doctor.exe /config=win10.json";
        static string _alreadyRunningMsg = Constants.APP_NAME + " is already running in the background!";

        // Legacy mutex name, kept so an older build and this build
        // still recognise each other as the same single-instance app.
        const string MUTEX_GUID = @"{PCDOCTOR-APP-0EFC7B8A-D1FC-467F-B4B1-0117C643FE19}";
        internal static Mutex MUTEX;
        static bool _notRunning;

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        // ---- Version -------------------------------------------------

        internal static string GetCurrentVersionTostring()
        {
            try
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                if (v != null)
                    return string.Format(CultureInfo.InvariantCulture,
                        "{0}.{1}.{2}", v.Major, v.Minor, Math.Max(0, v.Build));
            }
            catch { }
            return "1.0.2";
        }

        // Exe write time (UTC), shown beside the version so two
        // downloads of the same version can be told apart.
        internal static string GetBuildStampString()
        {
            try
            {
                string path = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    return File.GetLastWriteTimeUtc(path).ToString(
                        "yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
            }
            catch { }
            return string.Empty;
        }

        internal static float GetCurrentVersionToFloat()
        {
            // Legacy float form (major.minor) only; the full x.y.z
            // string does not parse as a float.
            try
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                if (v != null) return v.Major + v.Minor / 10f;
            }
            catch { }
            return Major + Minor / 10f;
        }

        // ---- Start-up logging and fatal errors -----------------------
        // AppLog writes beside the exe (falling back to
        // %APPDATA%\AIO_PC_Doctor\logs) and never throws, so a silent
        // start-up failure still leaves evidence behind.

        internal static string TraceLogPath
        {
            get { return AppLog.StartupTracePath; }
        }

        internal static void Trace(string step)
        {
            AppLog.Trace(step);
        }

        static void Fatal(string where, Exception ex, int exitCode)
        {
            Trace("FATAL " + where + ": " + ex.GetType().FullName + ": " + ex.Message);
            try { Logger.LogError(where, ex.Message, ex.StackTrace); } catch { }
            AppLog.Crash(where, ex);
            if (!SILENT_MODE)
            {
                try
                {
                    MessageBox.Show(Constants.APP_NAME + " could not start.\n\n" + ex.GetType().Name + ": " + ex.Message
                        + "\n\nDetails were written to the logs folder:\n" + AppLog.LogDirectory,
                        Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
            Environment.Exit(exitCode);
        }

        // ---- Entry point ---------------------------------------------

        [STAThread]
        static void Main(string[] switches)
        {
            Trace("Main entered, args=" + switches.Length);
            try { MainInner(switches); }
            catch (Exception ex) { Fatal("Program.Main", ex, 13); }
        }

        static void MainInner(string[] switches)
        {
            HookGlobalHandlers();
            ReadDpiPreference(switches);
            if (TryRunHeadlessMode(switches)) return;
            if (!EnsureElevated(switches)) return;
            if (!AcquireSingleInstance()) return;
            if (!CheckCompatible()) return;

            CoreHelper.Deploy();

            if (switches.Length > 1)
            {
                // Refuse honestly instead of silently ignoring the
                // extra switches and opening the GUI.
                Trace("multiple arguments refused: " + switches.Length);
                MessageBox.Show(_argInvalidMsg + "\n\nOnly one switch at a time is supported.",
                    Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Environment.Exit(2);
                return;
            }

            if (switches.Length == 1)
                DispatchSingleSwitch(switches[0]);
            else
                StartMainForm();
        }

        private static void HookGlobalHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            Application.ThreadException += (s, e) =>
            {
                AppLog.Error("Program.ThreadException", e.Exception);
                try { Logger.LogError("Program.ThreadException", e.Exception.Message, e.Exception.StackTrace); } catch { }
            };
            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
            EmbeddedAssembly.Load(_jsonAssembly, _jsonAssembly.Replace("AIO_PC_Doctor.", string.Empty));
        }

        private static void ReadDpiPreference(string[] switches)
        {
            int dpiValue;
            object dpiRaw = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ThemeManager", "LastLoadedDPI", "96");
            DPI_PREFERENCE = int.TryParse(Convert.ToString(dpiRaw, CultureInfo.InvariantCulture), out dpiValue) ? dpiValue : 96;
            Trace("embedded assembly + DPI ok, dpi=" + DPI_PREFERENCE);
            bool elevated = false;
            try { elevated = Utilities.IsAdmin(); } catch { }
            AppLog.LogSessionStart(elevated, switches.Length == 1 ? "switch" : "gui");
            if (DPI_PREFERENCE <= 0)
            {
                DPI_PREFERENCE = 96;
            }

            if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
        }

        // Headless scheduled modes.  They run before the mutex and
        // before any UI, so the weekly Task Scheduler job works while
        // the GUI is open and never shows a window.  Returns true when
        // a headless mode handled (and exited) the process.
        private static bool TryRunHeadlessMode(string[] switches)
        {
            if (switches.Length != 1) return false;
            string arg = switches[0].Trim();

            // Silent scheduled report.  Exit codes: 0 sent, 3 some
            // channels failed (queued), 2 no enabled+valid channel,
            // 1 generation failed.
            if (string.Equals(arg, ScheduledReportHelper.SilentSwitch,
                              StringComparison.OrdinalIgnoreCase))
            {
                SILENT_MODE = true;
                if (!Utilities.IsCompatible())
                {
                    Environment.Exit(1);
                    return true;
                }
                CoreHelper.Deploy();
                LoadSettings();
                AppLog.Info("dispatch", "silent scheduled report started");
                int exitCode = ScheduledReportHelper.RunSilentReportAsync()
                    .GetAwaiter().GetResult();
                AppLog.Info("dispatch", "silent scheduled report finished, exit=" + exitCode);
                Environment.Exit(exitCode);
                return true;
            }

            // Silent weekly YARA scan.  Exit codes: 0 no matches,
            // 4 matches found, 3 dispatch failed (queued),
            // 1 scan could not run.
            if (string.Equals(arg, ScheduledYaraScanHelper.SilentSwitch,
                              StringComparison.OrdinalIgnoreCase))
            {
                SILENT_MODE = true;
                if (!Utilities.IsCompatible())
                {
                    Environment.Exit(1);
                    return true;
                }
                CoreHelper.Deploy();
                LoadSettings();
                AppLog.Info("yara", "silent scheduled scan started");
                int yaraExitCode = ScheduledYaraScanHelper.RunSilentScanAsync()
                    .GetAwaiter().GetResult();
                AppLog.Info("yara", "silent scheduled scan finished, exit=" + yaraExitCode);
                Environment.Exit(yaraExitCode);
                return true;
            }

            // Copy Queue headless run: /copyqueue="<preset>" (or the
            // self-test switch).  Exit codes: 0 ok, 3 finished with
            // errors, 2 invalid preset/job or unconfirmed dangerous
            // mode, 1 failure.
            if (arg.StartsWith(CopyQueueHelper.HeadlessSwitch,
                     StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(arg, CopyQueueHelper.SelfTestSwitch,
                     StringComparison.OrdinalIgnoreCase))
            {
                SILENT_MODE = true;
                if (!Utilities.IsCompatible())
                {
                    Environment.Exit(1);
                    return true;
                }
                CoreHelper.Deploy();
                LoadSettings();
                if (string.Equals(arg,
                        CopyQueueHelper.SelfTestSwitch,
                        StringComparison.OrdinalIgnoreCase))
                {
                    Environment.Exit(CopyQueueHelper.RunSelfTests());
                    return true;
                }
                string presetPath = arg
                    .Substring(CopyQueueHelper.HeadlessSwitch.Length)
                    .Trim().Trim('"');
                AppLog.Info("copyqueue", "headless run started");
                int copyExitCode = CopyQueueHelper.RunHeadless(presetPath);
                AppLog.Info("copyqueue",
                    "headless run finished, exit=" + copyExitCode);
                Environment.Exit(copyExitCode);
                return true;
            }

            return false;
        }

        // Elevation first, mutex second: a non-elevated parent holding
        // the mutex while spawning the elevated child made the child
        // see "already running" and exit silently.  The
        // requireAdministrator manifest normally makes this fallback
        // unreachable.  Returns false when this process should stop.
        private static bool EnsureElevated(string[] switches)
        {
            if (Utilities.IsAdmin())
            {
                Trace("admin ok");
                return true;
            }
            Trace("not admin, relaunching elevated");
            try
            {
                string file = Process.GetCurrentProcess().MainModule.FileName;
                var p = new ProcessStartInfo(file);
                p.Verb = "runas";
                p.UseShellExecute = true;
                p.WorkingDirectory = Path.GetDirectoryName(file);
                p.Arguments = string.Join(" ", switches.Select(s => s.Contains(" ") ? "\"" + s + "\"" : s));
                Process.Start(p);
            }
            catch (Exception ex)
            {
                Trace("elevation failed: " + ex.GetType().Name + ": " + ex.Message);
                MessageBox.Show(_adminMissingMessage, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Environment.Exit(11);
            }
            Environment.Exit(0);
            return false;
        }

        private static bool AcquireSingleInstance()
        {
            try
            {
                MUTEX = new Mutex(false, MUTEX_GUID);
                try { _notRunning = MUTEX.WaitOne(3000); }
                catch (AbandonedMutexException) { _notRunning = true; }
            }
            catch (UnauthorizedAccessException ex)
            {
                Trace("mutex access denied (another integrity level instance?): " + ex.Message);
                _notRunning = false;
            }
            Trace("mutex acquired=" + _notRunning);

            if (_notRunning) return true;
            MessageBox.Show(_alreadyRunningMsg + "\n\nCheck the system tray (overflow arrow). If no window appears, end AIO_PC_Doctor in Task Manager > Details, then launch again.",
                Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Environment.Exit(10);
            return false;
        }

        private static bool CheckCompatible()
        {
            if (Utilities.IsCompatible()) return true;
            var f = new HelperForm(null, MessageType.Error, _unsupportedMessage);
            f.ShowDialog();
            Environment.Exit(0);
            return false;
        }

        // ---- Single-switch dispatch ----------------------------------

        private static void DispatchSingleSwitch(string rawSwitch)
        {
            string rawArg = rawSwitch.Trim();
            string arg = rawArg.ToLowerInvariant();

            if (arg == "/unsafe")
            {
                UNSAFE_MODE = true;
                StartMainForm();
                return;
            }

            if (arg == "/repair")
            {
                Utilities.Repair(true);
                return;
            }

            if (arg == "/disablehpet")
            {
                Utilities.DisableHPET();
                Environment.Exit(0);
                return;
            }
            if (arg == "/enablehpet")
            {
                Utilities.EnableHPET();
                Environment.Exit(0);
                return;
            }

            if (arg == "/unlockcores")
            {
                Utilities.UnlockAllCores();
                Environment.Exit(0);
                return;
            }

            if (arg.StartsWith("/svchostsplit="))
            {
                string x = arg.Substring("/svchostsplit=".Length);
                int result;
                if (x.Length == 0 || x.Any(c => !char.IsDigit(c)) ||
                    !int.TryParse(x, out result))
                {
                    MessageBox.Show(_argInvalidMsg + "\n\n/svchostsplit= needs a number (RAM in KB).",
                        Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Environment.Exit(2);
                    return;
                }
                Utilities.DisableSvcHostProcessSplitting(result);
                Environment.Exit(0);
                return;
            }

            if (arg == "/resetsvchostsplit")
            {
                Utilities.EnableSvcHostProcessSplitting();
                Environment.Exit(0);
                return;
            }

            if (arg == "/version")
            {
                if (!EXPERIMENTAL_BUILD) FluentMessageBox.Show($"{Constants.APP_NAME}: {GetCurrentVersionTostring()}\n\nBy: {Constants.AUTHOR}\n\n{Constants.GITHUB_REPO}", Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
                else FluentMessageBox.Show($"{Constants.APP_NAME}: EXPERIMENTAL BUILD. PLEASE DELETE AFTER TESTING.\n\nBy: {Constants.AUTHOR}\n\n{Constants.GITHUB_REPO}", Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);

                Environment.Exit(0);
                return;
            }

            // Restart requests fall through to the checks below,
            // exactly as before (both end in Environment.Exit inside
            // the restart helpers).
            if (arg == "/restart=safemode")
            {
                RestartInSafeMode();
            }

            if (arg == "/restart=normal")
            {
                RestartInNormalMode();
            }

            if (arg.StartsWith("/disable="))
            {
                StartWithDisabledTools(arg.Substring("/disable=".Length));
                return;
            }

            if (arg.StartsWith("/config="))
            {
                RunSilentConfig(rawArg);
                return;
            }

            // Unknown switch: refuse with a usage exit code instead of
            // opening the GUI as if the switch had worked.
            Trace("unknown argument refused");
            MessageBox.Show(_argInvalidMsg, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Environment.Exit(2);
        }

        private static void StartWithDisabledTools(string list)
        {
            string[] opts = list.Split(',');
            string[] knownTools = { Constants.INDICIUM_TOOL, Constants.UNINSTALL_TOOL, Constants.UWP_TOOL,
                Constants.APPS_TOOL, Constants.HOSTS_EDITOR, Constants.STARTUP_TOOL,
                Constants.CLEANER_TOOL, Constants.INTEGRATOR_TOOL, Constants.PINGER_TOOL };
            string unknownTool = opts.FirstOrDefault(o => !knownTools.Contains(o.Trim()));
            if (unknownTool != null)
            {
                MessageBox.Show(_argInvalidMsg + "\n\nUnknown tool in /disable=: " + unknownTool +
                    "\nKnown: " + string.Join(", ", knownTools),
                    Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Environment.Exit(2);
                return;
            }

            bool? o1, o2, o3, o4, o5, o6, o7, o8;
            if (opts.Contains(Constants.INDICIUM_TOOL)) o1 = true; else o1 = null;
            if (opts.Contains(Constants.UNINSTALL_TOOL) || opts.Contains(Constants.UWP_TOOL)) o2 = true; else o2 = null;
            if (opts.Contains(Constants.APPS_TOOL)) o3 = true; else o3 = null;
            if (opts.Contains(Constants.HOSTS_EDITOR)) o4 = true; else o4 = null;
            if (opts.Contains(Constants.STARTUP_TOOL)) o5 = true; else o5 = null;
            if (opts.Contains(Constants.CLEANER_TOOL)) o6 = true; else o6 = null;
            if (opts.Contains(Constants.INTEGRATOR_TOOL)) o7 = true; else o7 = null;
            if (opts.Contains(Constants.PINGER_TOOL)) o8 = true; else o8 = null;

            StartMainForm(new bool?[] { o1, o2, o3, o4, o5, o6, o7, o8 });
        }

        private static void RunSilentConfig(string rawArg)
        {
            UNSAFE_MODE = true;
            // Preserve the file name's case: lowercasing the whole
            // argument broke case-sensitive paths/names.
            string fileName = rawArg.Substring("/config=".Length).Trim().Trim('"');

            if (!File.Exists(fileName))
            {
                FluentMessageBox.Show(_confNotFoundMsg, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Environment.Exit(2);
                return;
            }

            SilentOps.GetSilentConfig(fileName);

            if (SilentOps.CurrentSilentConfig == null)
            {
                FluentMessageBox.Show(_confInvalidFormatMsg, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Environment.Exit(2);
                return;
            }
            if (!SilentOps.ProcessWindowsVersionCompatibility())
            {
                FluentMessageBox.Show(_confInvalidVersionMsg, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Environment.Exit(2);
                return;
            }
            SILENT_MODE = true;
            LoadSettings();
            SilentOps.ProcessAllActions();
            OptionsHelper.SaveSettings();
        }

        // ---- Settings, restart, main window --------------------------

        private static void LoadSettings()
        {
            OptionsHelper.LegacyCheck();

            try
            {
                bool firstRun = !File.Exists(OptionsHelper.SettingsFile);
                OptionsHelper.LoadSettings();
                if (firstRun && !SILENT_MODE)
                {
                    var frf = new FirstRunForm();
                    frf.ShowDialog();
                }

                // Replace the built-in messages with translated ones.
                _adminMissingMessage = OptionsHelper.TranslationList["adminMissingMsg"];
                _unsupportedMessage = OptionsHelper.TranslationList["unsupportedMsg"];
                _confInvalidFormatMsg = OptionsHelper.TranslationList["confInvalidFormatMsg"];
                _confInvalidVersionMsg = OptionsHelper.TranslationList["confInvalidVersionMsg"];
                _confNotFoundMsg = OptionsHelper.TranslationList["confNotFoundMsg"];
                _argInvalidMsg = OptionsHelper.TranslationList["argInvalidMsg"];
                _alreadyRunningMsg = OptionsHelper.TranslationList["alreadyRunningMsg"];
            }
            catch (Exception ex)
            {
                Fatal("Program.Main-LoadSettings", ex, 12);
            }
        }

        internal static void RestartInSafeMode()
        {
            Utilities.RunCommand("bcdedit /set {current} safeboot Minimal");
            Thread.Sleep(500);
            Utilities.Reboot();

            Environment.Exit(0);
        }

        internal static void RestartInNormalMode()
        {
            Utilities.RunCommand("bcdedit /deletevalue {current} safeboot");
            Thread.Sleep(500);
            Utilities.Reboot();

            Environment.Exit(0);
        }

        private static void StartMainForm()
        {
            Trace("LoadSettings start");
            LoadSettings();
            Trace("LoadSettings ok, MainForm ctor start");
            _MainForm = new MainForm();
            Trace("MainForm ctor ok, Application.Run");
            _MainForm.Load += MainForm_Load;
            Application.Run(_MainForm);
            AppLog.Info("session", "main window closed, exiting");
            Trace("Application.Run returned");
        }

        private static void StartMainForm(bool?[] codes)
        {
            LoadSettings();
            _MainForm = new MainForm(codes[0], codes[3], codes[2], codes[1], codes[4], codes[5], codes[6], codes[7]);
            _MainForm.Load += MainForm_Load;
            Application.Run(_MainForm);
        }

        private static void MainForm_Load(object sender, EventArgs e)
        {
            // "Before" health snapshot at app open (background,
            // in-memory only; see ComputerHealthReport).
            ComputerHealthReport.CaptureBeforeInBackground();
            _MainForm.TopMost = true;
            _MainForm.Activate();
            _MainForm.TopMost = false;
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception error = e.ExceptionObject as Exception;
            if (error == null) { Trace("UnhandledException non-Exception object"); return; }
            AppLog.Crash("Program.Main-UnhandledException", error);
            try { Logger.LogError("Program.Main-UnhandledException", error.Message, error.StackTrace); } catch { }
            if (!SILENT_MODE)
            {
                try
                {
                    MessageBox.Show(Constants.APP_NAME + " hit an unexpected error and will close.\n\n"
                        + error.GetType().Name + ": " + error.Message
                        + "\n\nDetails were written to the logs folder:\n" + AppLog.LogDirectory,
                        Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
        }

        private static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            return EmbeddedAssembly.Get(args.Name);
        }
    }
}
