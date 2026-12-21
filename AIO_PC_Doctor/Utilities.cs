// Clean-room rewrite from documented Windows APIs (registry policies,
// ServiceController, shell verbs, IFEO, powercfg/bcdedit/netsh commands).
// Signatures preserved for UI/silent dispatch compatibility.
// Product remains GPL-3.0 until overall provenance is proven clean.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    internal static class Utilities {
        internal static WindowsVersion CurrentWindowsVersion = WindowsVersion.Unsupported;

        // ---------- WinForms helpers ----------
        internal delegate void SetControlPropertyThreadSafeDelegate(Control control, string propertyName, object propertyValue);
        internal static void SetControlPropertyThreadSafe(Control control, string propertyName, object propertyValue) {
            if (control == null) return;
            if (control.InvokeRequired) {
                control.Invoke(new SetControlPropertyThreadSafeDelegate(SetControlPropertyThreadSafe),
                    control, propertyName, propertyValue);
                return;
            }
            PropertyInfo prop = control.GetType().GetProperty(propertyName);
            if (prop != null && prop.CanWrite) prop.SetValue(control, propertyValue, null);
        }
        internal static IEnumerable<Control> GetSelfAndChildrenRecursive(Control parent) {
            yield return parent;
            foreach (Control child in parent.Controls)
                foreach (Control descendant in GetSelfAndChildrenRecursive(child))
                    yield return descendant;
        }
        internal static Color ToGrayScale(this Color originalColor) {
            int gray = (int)(originalColor.R * 0.299 + originalColor.G * 0.587 + originalColor.B * 0.114);
            return Color.FromArgb(originalColor.A, gray, gray, gray);
        }
        internal static void ActivateMainForm() {
            try {
                Form form = Program._MainForm;
                if (form == null) return;
                if (form.InvokeRequired) { form.Invoke(new Action(ActivateMainForm)); return; }
                if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                form.Show();
                form.Activate();
                form.BringToFront();
            } catch (Exception ex) { Logger.LogError("Utilities.ActivateMainForm", ex.Message, ex.StackTrace); }
        }

        // ---------- OS identification ----------
        static string CurrentVersionValue(string name) {
            try {
                return Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                    name, string.Empty) as string ?? string.Empty;
            } catch { return string.Empty; }
        }
        internal static string GetWindows10Build() { return CurrentVersionValue("DisplayVersion"); }
        internal static string GetOS() {
            string product = CurrentVersionValue("ProductName");
            int build;
            int.TryParse(CurrentVersionValue("CurrentBuild"), out build);
            // Windows 11 still reports a Windows 10 product name; build decides.
            if (build >= 22000 && product.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0)
                product = product.Replace("Windows 10", "Windows 11");
            return product;
        }
        internal static string GetWindowsDetails() {
            string os = GetOS();
            string build = GetWindows10Build();
            string bitness = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";
            return string.IsNullOrEmpty(build)
                ? string.Format("{0} - ({1})", os, bitness)
                : string.Format("{0} - {1} ({2})", os, build, bitness);
        }
        internal static string GetBitness() {
            return Environment.Is64BitOperatingSystem
                ? "You are working with 64-bit" : "You are working with 32-bit";
        }
        internal static bool IsAdmin() {
            try {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            } catch { return false; }
        }
        internal static bool IsCompatible() {
            string os = GetOS();
            foreach (string old in new[] { "XP", "Vista", "Server 2003" })
                if (os.IndexOf(old, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            return true;
        }
        internal static string GetNETFramework() {
            // Release DWORD thresholds are Microsoft's documented mapping.
            try {
                using (RegistryKey key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)
                        .OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full")) {
                    object release = key == null ? null : key.GetValue("Release");
                    if (release == null) return string.Empty;
                    int n = (int)release;
                    if (n >= 533320) return "4.8.1";
                    if (n >= 528040) return "4.8";
                    if (n >= 461808) return "4.7.2";
                    if (n >= 461308) return "4.7.1";
                    if (n >= 460798) return "4.7";
                    if (n >= 394802) return "4.6.2";
                    if (n >= 394254) return "4.6.1";
                    if (n >= 393295) return "4.6";
                    if (n >= 379893) return "4.5.2";
                    if (n >= 378675) return "4.5.1";
                    if (n >= 378389) return "4.5";
                    return string.Empty;
                }
            } catch { return string.Empty; }
        }

        // ---------- process / command execution ----------
        internal static void RunCommand(string command) {
            try {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/C " + command) {
                    CreateNoWindow = true, UseShellExecute = false,
                };
                using (Process p = Process.Start(psi)) if (p != null) p.WaitForExit();
            } catch (Exception ex) { Logger.LogError("Utilities.RunCommand", ex.Message, ex.StackTrace); }
        }
        internal static void RunBatchFile(string batchFile) {
            try {
                if (!File.Exists(batchFile)) {
                    Logger.LogError("Utilities.RunBatchFile", "Batch file was not found: " + batchFile, string.Empty);
                    return;
                }
                string comSpec = Environment.GetEnvironmentVariable("ComSpec");
                if (string.IsNullOrEmpty(comSpec)) comSpec = "cmd.exe";
                ProcessStartInfo psi = new ProcessStartInfo(comSpec,
                    "/d /s /c \"\"" + batchFile + "\"\"") {
                    CreateNoWindow = true, UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(batchFile),
                };
                using (Process p = Process.Start(psi)) {
                    if (p == null) return;
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                        Logger.LogError("Utilities.RunBatchFile",
                            "Batch file exited with code " + p.ExitCode + ": " + batchFile, string.Empty);
                }
            } catch (Exception ex) { Logger.LogError("Utilities.RunBatchFile", ex.Message, ex.StackTrace); }
        }
        internal static void ImportRegistryScript(string scriptFile) {
            try {
                if (!File.Exists(scriptFile)) return;
                string regedit = Path.Combine(Environment.SystemDirectory, "regedit.exe");
                ProcessStartInfo psi = new ProcessStartInfo(
                    File.Exists(regedit) ? regedit : "regedit.exe", "/s \"" + scriptFile + "\"") {
                    CreateNoWindow = true, UseShellExecute = false,
                };
                using (Process p = Process.Start(psi)) if (p != null) p.WaitForExit();
            } catch (Exception ex) { Logger.LogError("Utilities.ImportRegistryScript", ex.Message, ex.StackTrace); }
        }
        internal static Task RunAsync(this Process process) {
            TaskCompletionSource<object> tcs = new TaskCompletionSource<object>();
            process.EnableRaisingEvents = true;
            process.Exited += (s, e) => tcs.TrySetResult(null);
            if (!process.Start()) throw new InvalidOperationException("Failed to start process.");
            if (process.HasExited) tcs.TrySetResult(null);
            return tcs.Task;
        }
        internal static void Reboot() {
            try { OptionsHelper.SaveSettings(); } catch { }
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") {
                CreateNoWindow = true, UseShellExecute = false,
            });
        }
        internal static void RestartExplorer() {
            try {
                foreach (Process p in Process.GetProcessesByName("explorer")) {
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
                Thread.Sleep(500);
                string explorer = Path.Combine(
                    Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows", "explorer.exe");
                Process.Start(explorer);
            } catch (Exception ex) { Logger.LogError("Utilities.RestartExplorer", ex.Message, ex.StackTrace); }
        }
        internal static void FindFile(string fileName) {
            try { Process.Start("explorer.exe", "/select, \"" + fileName + "\""); }
            catch (Exception ex) { Logger.LogError("Utilities.FindFile", ex.Message, ex.StackTrace); }
        }
        internal static void FindFolder(string folder) {
            try { Process.Start("explorer.exe", "\"" + folder + "\""); }
            catch (Exception ex) { Logger.LogError("Utilities.FindFolder", ex.Message, ex.StackTrace); }
        }
        internal static string GetShortcutTargetFile(string shortcutFilename) {
            // WScript.Shell COM is the documented way to resolve .lnk targets
            // without extra references; late binding keeps the build simple.
            try {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut",
                    BindingFlags.InvokeMethod, null, shell, new object[] { shortcutFilename });
                return shortcut.GetType().InvokeMember("TargetPath",
                    BindingFlags.GetProperty, null, shortcut, null) as string;
            } catch (Exception ex) {
                Logger.LogError("Utilities.GetShortcutTargetFile", ex.Message, ex.StackTrace);
                return string.Empty;
            }
        }
        internal static void FindKeyInRegistry(string key) {
            try {
                Registry.SetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Applets\Regedit",
                    "LastKey", key, RegistryValueKind.String);
                Process.Start("regedit.exe");
            } catch (Exception ex) { Logger.LogError("Utilities.FindKeyInRegistry", ex.Message, ex.StackTrace); }
        }
        internal static void SearchWith(string term, bool ddg) {
            string url = string.Format(ddg
                ? "https://duckduckgo.com/?q={0}" : "https://www.google.com/search?q={0}",
                Uri.EscapeDataString(term ?? string.Empty));
            try { Process.Start(url); }
            catch (Exception ex) { Logger.LogError("Utilities.SearchWith", ex.Message, ex.StackTrace); }
        }

        // ---------- services ----------
        internal static bool ServiceExists(string serviceName) {
            try {
                return ServiceController.GetServices().Any(s =>
                    string.Equals(s.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase));
            } catch { return false; }
        }
        internal static void StopService(string serviceName) {
            try {
                using (ServiceController svc = new ServiceController(serviceName)) {
                    if (svc.Status != ServiceControllerStatus.Stopped
                        && svc.Status != ServiceControllerStatus.StopPending) {
                        svc.Stop();
                        svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                    }
                }
            } catch { /* absent/protected service: tweak remains best-effort */ }
        }
        internal static void StartService(string serviceName) {
            try {
                using (ServiceController svc = new ServiceController(serviceName)) {
                    if (svc.Status != ServiceControllerStatus.Running
                        && svc.Status != ServiceControllerStatus.StartPending) {
                        svc.Start();
                        svc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                    }
                }
            } catch (Exception ex) { Logger.LogError("Utilities.StartService", ex.Message, ex.StackTrace); }
        }
        // Protected services refuse ServiceController; their Start DWORD
        // (2=automatic, 4=disabled) is the documented service configuration.
        internal static void DisableProtectedService(string serviceName) { SetServiceStart(serviceName, 4); }
        internal static void EnableProtectedService(string serviceName) { SetServiceStart(serviceName, 2); }
        static void SetServiceStart(string serviceName, int start) {
            try {
                string path = @"SYSTEM\CurrentControlSet\Services\" + serviceName;
                UndoJournal.Capture("HKLM", path, "Start");
                TweakEngine.WriteValue("HKLM", path, "Start", start.ToString(), "DWord");
                if (start == 4) StopService(serviceName);
            } catch (Exception ex) { Logger.LogError("Utilities.SetServiceStart", ex.Message, ex.StackTrace); }
        }

        // ---------- registry-fix policies (remove the blocking value) ----------
        static void RemovePolicy(string path, string valueName) {
            UndoJournal.Capture("HKCU", path, valueName);
            TweakEngine.DeleteValue("HKCU", path, valueName);
            UndoJournal.Capture("HKLM", path, valueName);
            TweakEngine.DeleteValue("HKLM", path, valueName);
        }
        internal static void EnableFirewall() { RunCommand("netsh advfirewall set allprofiles state on"); }
        internal static void EnableCommandPrompt() {
            RemovePolicy(@"Software\Policies\Microsoft\Windows\System", "DisableCMD");
        }
        internal static void EnableControlPanel() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoControlPanel");
        }
        internal static void EnableFolderOptions() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoFolderOptions");
        }
        internal static void EnableRunDialog() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoRun");
        }
        internal static void EnableContextMenu() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoViewContextMenu");
        }
        internal static void EnableTaskManager() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableTaskMgr");
        }
        internal static void EnableRegistryEditor() {
            RemovePolicy(@"Software\Microsoft\Windows\CurrentVersion\Policies\System", "DisableRegistryTools");
        }

        // ---------- registry primitives ----------
        internal static void TryDeleteRegistryValue(bool localMachine, string path, string valueName) {
            string hive = localMachine ? "HKLM" : "HKCU";
            string h, p;
            // Tolerate a full HKEY_... path passed as the relative path.
            TweakEngine.SplitTarget(new TweakOp(new[] { "D", hive, path, valueName, "", "-" }),
                out h, out p, out valueName);
            TweakEngine.DeleteValue(h, p, valueName);
        }
        internal static void TryDeleteRegistryValueDefaultUsers(string path, string valueName) {
            TweakEngine.DeleteValue("HKU", ".DEFAULT\\" + path, valueName);
        }
        public static RegistryKey OpenSubKeyWritable(this RegistryKey registryKey, string subkeyName, RegistryRights? rights = null) {
            try {
                RegistryKey key = rights.HasValue
                    ? registryKey.OpenSubKey(subkeyName,
                        RegistryKeyPermissionCheck.ReadWriteSubTree, rights.Value)
                    : registryKey.OpenSubKey(subkeyName, true);
                if (key == null)
                    Logger.LogError("Utilities.OpenSubKeyWritable",
                        "Subkey " + subkeyName + " not found.", string.Empty);
                return key;
            } catch (Exception ex) {
                Logger.LogError("Utilities.OpenSubKeyWritable", ex.Message, ex.StackTrace);
                return null;
            }
        }
        internal static SecurityIdentifier RetrieveCurrentUserIdentifier() {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent()) {
                if (identity.User == null)
                    throw new InvalidOperationException("Unable to retrieve current user SID.");
                return identity.User;
            }
        }
        internal static void GrantFullControlOnSubKey(this RegistryKey registryKey, string subkeyName) {
            try {
                using (RegistryKey key = registryKey.OpenSubKey(subkeyName,
                        RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ChangePermissions)) {
                    if (key == null) return;
                    RegistrySecurity security = key.GetAccessControl();
                    security.AddAccessRule(new RegistryAccessRule(
                        RetrieveCurrentUserIdentifier(), RegistryRights.FullControl,
                        InheritanceFlags.ContainerInherit, PropagationFlags.None, AccessControlType.Allow));
                    key.SetAccessControl(security);
                }
            } catch (Exception ex) { Logger.LogError("Utilities.GrantFullControlOnSubKey", ex.Message, ex.StackTrace); }
        }
        internal static void TakeOwnershipOnSubKey(this RegistryKey registryKey, string subkeyName) {
            try {
                using (RegistryKey key = registryKey.OpenSubKey(subkeyName,
                        RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.TakeOwnership)) {
                    if (key == null) return;
                    RegistrySecurity security = key.GetAccessControl();
                    security.SetOwner(RetrieveCurrentUserIdentifier());
                    key.SetAccessControl(security);
                }
                registryKey.GrantFullControlOnSubKey(subkeyName);
            } catch (Exception ex) { Logger.LogError("Utilities.TakeOwnershipOnSubKey", ex.Message, ex.StackTrace); }
        }

        // ---------- power / boot tweaks ----------
        internal static void DisableHibernation() {
            RunCommand("powercfg -h off");
            TweakEngine.WriteValue("HKLM", @"SYSTEM\CurrentControlSet\Control\Power",
                "HibernateEnabled", "0", "DWord");
        }
        internal static void EnableHibernation() {
            TryDeleteRegistryValue(true, @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled");
            RunCommand("powercfg -h on");
        }
        internal static void EnableLoginVerbose() {
            TweakEngine.WriteValue("HKLM",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System",
                "verbosestatus", "1", "DWord");
        }
        internal static void DisableLoginVerbose() {
            TryDeleteRegistryValue(true,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "verbosestatus");
        }
        internal static void UnlockAllCores() {
            // Processor performance core-parking power settings (documented GUIDs).
            const string path = @"SYSTEM\ControlSet001\Control\Power\PowerSettings\54533251-82be-4824-96c1-47b60b740d00\0cc5b647-c1df-4637-891a-dec35c318583";
            TweakEngine.WriteValue("HKLM", path, "ValueMax", "0", "DWord");
            TweakEngine.WriteValue("HKLM", path, "ValueMin", "0", "DWord");
        }
        internal static void DisableSvcHostProcessSplitting(int ramInGb) {
            // Threshold in KB: one svchost group until RAM exceeds the value.
            long thresholdKb = (long)ramInGb * 1024 * 1024;
            TweakEngine.WriteValue("HKLM", @"SYSTEM\CurrentControlSet\Control",
                "SvcHostSplitThresholdInKB", thresholdKb.ToString(), "DWord");
        }
        internal static void EnableSvcHostProcessSplitting() {
            TweakEngine.WriteValue("HKLM", @"SYSTEM\CurrentControlSet\Control",
                "SvcHostSplitThresholdInKB", (3800000).ToString(), "DWord");
        }
        internal static void DisableHPET() {
            RunCommand("bcdedit /deletevalue useplatformclock");
            RunCommand("bcdedit /set disabledynamictick yes");
        }
        internal static void EnableHPET() {
            RunCommand("bcdedit /set useplatformclock true");
            RunCommand("bcdedit /set disabledynamictick no");
        }
        internal static void EnableGPEDitor() {
            RunBatchFile(Path.Combine(CoreHelper.ScriptsFolder, "GPEditEnablerInHome.bat"));
        }

        // ---------- autostart ----------
        internal static void RegisterAutoStart() {
            try {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                TweakEngine.WriteValue("HKCU",
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
                    "AIO_PC_Doctor", "\"" + exe + "\"", "String");
            } catch (Exception ex) { Logger.LogError("Utilities.RegisterAutoStart", ex.Message, ex.StackTrace); }
        }
        internal static void UnregisterAutoStart() {
            TryDeleteRegistryValue(false,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "AIO_PC_Doctor");
        }

        // ---------- process blocking via Image File Execution Options ----------
        const string IfeoPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options";
        internal static void PreventProcessFromRunning(string pName) {
            try {
                string path = IfeoPath + "\\" + pName;
                UndoJournal.Capture("HKLM", path, "Debugger");
                TweakEngine.WriteValue("HKLM", path, "Debugger",
                    @"%windir%\System32\taskkill.exe", "String");
            } catch (Exception ex) { Logger.LogError("Utilities.PreventProcessFromRunning", ex.Message, ex.StackTrace); }
        }
        internal static void AllowProcessToRun(string pName) {
            try {
                string path = IfeoPath + "\\" + pName;
                object current = TweakEngine.ReadValue("HKLM", path, "Debugger");
                // Only remove our own blocker, never a user's real debugger.
                if (current != null && current.ToString().IndexOf("taskkill.exe",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    TweakEngine.DeleteValue("HKLM", path, "Debugger");
            } catch (Exception ex) { Logger.LogError("Utilities.AllowProcessToRun", ex.Message, ex.StackTrace); }
        }
        internal static void BlockInterpreter(string interpreterName) { PreventProcessFromRunning(interpreterName); }
        internal static void UnblockInterpreter(string interpreterName) { AllowProcessToRun(interpreterName); }

        // ---------- file-extension blocking ----------
        // The extension's ProgId is pointed at an app-owned ProgId whose open
        // verb runs the chosen action; the original ProgId is stored beside it
        // so unblocking restores the exact previous association.
        internal static void BlockFileExtension(string extension, string action = "OpenWithNotepad", bool hkcuOnly = false) {
            try {
                string ext = NormaliseExtension(extension);
                if (ext.Length == 0) return;
                string progId = "AIO_PC_DoctorBlocked_" + ext.TrimStart('.');
                string command;
                switch (action) {
                    case "OpenWithBlocker":
                        command = "\"" + Path.Combine(CoreHelper.CoreFolder, "ExecutionBlocker.exe") + "\" \"%1\"";
                        break;
                    case "DenyExecute":
                        command = @"%windir%\System32\taskkill.exe";
                        break;
                    default: // OpenWithNotepad / RunInSandbox fallback
                        command = "notepad.exe \"%1\"";
                        break;
                }
                foreach (string hive in hkcuOnly ? new[] { "HKCU" } : new[] { "HKCU", "HKLM" }) {
                    string classes = hive == "HKCU" ? @"Software\Classes" : @"SOFTWARE\Classes";
                    string extPath = classes + "\\" + ext;
                    object original = TweakEngine.ReadValue(hive, extPath, "");
                    if (original != null && original.ToString() != progId)
                        TweakEngine.WriteValue(hive, extPath, "AIO_PC_Doctor_OriginalProgId",
                            original.ToString(), "String");
                    TweakEngine.WriteValue(hive, extPath, "", progId, "String");
                    TweakEngine.WriteValue(hive, classes + "\\" + progId, "", "Blocked Script File", "String");
                    TweakEngine.WriteValue(hive, classes + "\\" + progId + @"\shell\open\command",
                        "", command, "ExpandString");
                }
                Logger.LogInfoSilent("Utilities.BlockFileExtension | Blocked: " + ext);
            } catch (Exception ex) { Logger.LogError("Utilities.BlockFileExtension", ex.Message, ex.StackTrace); }
        }
        internal static void UnblockFileExtension(string extension, bool hkcuOnly = false) {
            try {
                string ext = NormaliseExtension(extension);
                if (ext.Length == 0) return;
                string progId = "AIO_PC_DoctorBlocked_" + ext.TrimStart('.');
                foreach (string hive in hkcuOnly ? new[] { "HKCU" } : new[] { "HKCU", "HKLM" }) {
                    string classes = hive == "HKCU" ? @"Software\Classes" : @"SOFTWARE\Classes";
                    string extPath = classes + "\\" + ext;
                    object original = TweakEngine.ReadValue(hive, extPath, "AIO_PC_Doctor_OriginalProgId");
                    if (original != null) {
                        TweakEngine.WriteValue(hive, extPath, "", original.ToString(), "String");
                        TweakEngine.DeleteValue(hive, extPath, "AIO_PC_Doctor_OriginalProgId");
                    } else if ((TweakEngine.ReadValue(hive, extPath, "") ?? "").ToString() == progId) {
                        TweakEngine.DeleteValue(hive, extPath, "");
                    }
                    using (RegistryKey root = TweakEngine.OpenHive(hive, true))
                        if (root != null) root.DeleteSubKeyTree(classes + "\\" + progId, false);
                }
                Logger.LogInfoSilent("Utilities.UnblockFileExtension | Unblocked: " + ext
                    + " (HKCU=" + hkcuOnly + ")");
            } catch (Exception ex) { Logger.LogError("Utilities.UnblockFileExtension", ex.Message, ex.StackTrace); }
        }
        static string NormaliseExtension(string extension) {
            if (string.IsNullOrWhiteSpace(extension)) return string.Empty;
            string ext = extension.Trim().ToLowerInvariant();
            return ext.StartsWith(".") ? ext : "." + ext;
        }

        // ---------- classic Photo Viewer registration ----------
        internal static void RestoreWindowsPhotoViewer() {
            string command = @"%SystemRoot%\System32\rundll32.exe ""%ProgramFiles%\Windows Photo Viewer\PhotoViewer.dll"", ImageView_Fullscreen %1";
            TweakEngine.WriteValue("HKCR", @"Applications\photoviewer.dll\shell\open",
                "MuiVerb", "@photoviewer.dll,-3043", "ExpandString");
            TweakEngine.WriteValue("HKCR", @"Applications\photoviewer.dll\shell\open\command",
                "", command, "ExpandString");
            TweakEngine.WriteValue("HKCR", @"Applications\photoviewer.dll\shell\open\DropTarget",
                "Clsid", "{FFE2A43C-56B9-4bf5-9A79-CC6D4285608A}", "String");
        }

        // ---------- misc ----------
        internal static string SanitizeFileFolderName(string fileName) {
            if (string.IsNullOrEmpty(fileName)) return string.Empty;
            foreach (char c in Path.GetInvalidFileNameChars())
                fileName = fileName.Replace(c, '_');
            return fileName.Trim();
        }
        internal static string GetUserDownloadsFolder() {
            try {
                object value = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders",
                    "{374DE290-123F-4565-9164-39C4925E467B}", null);
                if (value != null) return value.ToString();
            } catch (Exception ex) { Logger.LogError("Utilities.GetUserDownloadsFolder", ex.Message, ex.StackTrace); }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
        // Reset app configuration: remove the data folder, then restart.
        internal static void Repair(bool withoutRestart = false) {
            try {
                if (Directory.Exists(CoreHelper.CoreFolder))
                    Directory.Delete(CoreHelper.CoreFolder, true);
            } catch (Exception ex) { Logger.LogError("Utilities.ResetConfiguration", ex.Message, ex.StackTrace); }
            if (!withoutRestart) {
                try { Program.MUTEX.ReleaseMutex(); } catch { }
                Application.Restart();
            }
        }

        // Re-apply the user's saved tweak choices (e.g. after a Windows
        // feature update resets policies) by replaying them through the same
        // silent-config pipeline the automation file uses.
        internal static void ReinforceCurrentTweaks() {
            Options o = OptionsHelper.CurrentOptions;
            if (o == null) return;
            SilentOps.CurrentSilentConfig = new SilentConfig {
                WindowsVersion = (int)CurrentWindowsVersion,
                Tweaks = new Tweaks {
                    EnablePerformanceTweaks = o.EnablePerformanceTweaks,
                    DisableNetworkThrottling = o.DisableNetworkThrottling,
                    DisableSystemRestore = o.DisableSystemRestore,
                    DisablePrintService = o.DisablePrintService,
                    DisableMediaPlayerSharing = o.DisableMediaPlayerSharing,
                    DisableErrorReporting = o.DisableErrorReporting,
                    DisableHomeGroup = o.DisableHomeGroup,
                    DisableSuperfetch = o.DisableSuperfetch,
                    DisableTelemetryTasks = o.DisableTelemetryTasks,
                    DisableDefenderTelemetry = o.DisableDefenderTelemetry,
                    DisableCompatibilityAssistant = o.DisableCompatibilityAssistant,
                    DisableFaxService = o.DisableFaxService,
                    DisableSmartScreen = o.DisableSmartScreen,
                    DisableCloudClipboard = o.DisableCloudClipboard,
                    DisableStickyKeys = o.DisableStickyKeys,
                    DisableHibernation = o.DisableHibernation,
                    DisableSMB1 = o.DisableSMB1,
                    DisableSMB2 = o.DisableSMB2,
                    DisableNTFSTimeStamp = o.DisableNTFSTimeStamp,
                    DisableSearch = o.DisableSearch,
                    EnableUtcTime = o.EnableUtcTime,
                    ShowAllTrayIcons = o.ShowAllTrayIcons,
                    RemoveMenusDelay = o.RemoveMenusDelay,
                    DisableOffice2016Telemetry = o.DisableOffice2016Telemetry,
                    DisableVisualStudioTelemetry = o.DisableVisualStudioTelemetry,
                    DisableFirefoxTemeletry = o.DisableFirefoxTemeletry,
                    DisableChromeTelemetry = o.DisableChromeTelemetry,
                    DisableNVIDIATelemetry = o.DisableNVIDIATelemetry,
                    DisableEdgeDiscoverBar = o.DisableEdgeDiscoverBar,
                    DisableEdgeTelemetry = o.DisableEdgeTelemetry,
                    EnableLegacyVolumeSlider = o.EnableLegacyVolumeSlider,
                    DisableQuickAccessHistory = o.DisableQuickAccessHistory,
                    DisableStartMenuAds = o.DisableStartMenuAds,
                    UninstallOneDrive = o.UninstallOneDrive,
                    DisableMyPeople = o.DisableMyPeople,
                    DisableAutomaticUpdates = o.DisableAutomaticUpdates,
                    ExcludeDrivers = o.ExcludeDrivers,
                    DisableTelemetryServices = o.DisableTelemetryServices,
                    DisablePrivacyOptions = o.DisablePrivacyOptions,
                    DisableCortana = o.DisableCortana,
                    DisableSensorServices = o.DisableSensorServices,
                    DisableWindowsInk = o.DisableWindowsInk,
                    DisableSpellingTyping = o.DisableSpellingTyping,
                    DisableXboxLive = o.DisableXboxLive,
                    DisableGameBar = o.DisableGameBar,
                    DisableInsiderService = o.DisableInsiderService,
                    DisableStoreUpdates = o.DisableStoreUpdates,
                    EnableLongPaths = o.EnableLongPaths,
                    RemoveCastToDevice = o.RemoveCastToDevice,
                    EnableGamingMode = o.EnableGamingMode,
                    RestoreClassicPhotoViewer = o.RestoreClassicPhotoViewer,
                    DisableModernStandby = o.DisableModernStandby,
                    HideTaskbarWeather = o.HideTaskbarWeather,
                    HideTaskbarSearch = o.HideTaskbarSearch,
                    DisableNewsInterests = o.DisableNewsInterests,
                    DisableOneDrive = o.DisableOneDrive,
                    TaskbarToLeft = o.TaskbarToLeft,
                    DisableSnapAssist = o.DisableSnapAssist,
                    DisableWidgets = o.DisableWidgets,
                    DisableChat = o.DisableChat,
                    ClassicMenu = o.ClassicMenu,
                    DisableTPMCheck = o.DisableTPMCheck,
                    CompactMode = o.CompactMode,
                    DisableStickers = o.DisableStickers,
                    DisableVirtualizationBasedTechnology = o.DisableVBS,
                    DisableCoPilotAI = o.DisableCoPilotAI,
                },
                ProcessControl = BuildProcessControl(o),
            };
            SilentOps.ProcessTweaksGeneral();
            SilentOps.ProcessTweaksWindows8();
            SilentOps.ProcessTweaksWindows10();
            SilentOps.ProcessTweaksWindows11();
            SilentOps.ProcessBlockExtensions();
            if (o.BlockedInterpreters != null)
                foreach (string exe in o.BlockedInterpreters)
                    if (!string.IsNullOrEmpty(exe)) BlockInterpreter(exe);
            if (o.BlockedLOLBins != null)
                foreach (string exe in o.BlockedLOLBins)
                    if (!string.IsNullOrEmpty(exe)) BlockInterpreter(exe);
        }
        static ProcessControl BuildProcessControl(Options o) {
            BlockExtensionAction parsed;
            if (!Enum.TryParse(o.BlockExtensionAction, true, out parsed))
                parsed = BlockExtensionAction.OpenWithNotepad;
            List<string> interpreters = new List<string>();
            if (o.BlockedInterpreters != null) interpreters.AddRange(o.BlockedInterpreters);
            if (o.BlockedLOLBins != null) interpreters.AddRange(o.BlockedLOLBins);
            return new ProcessControl {
                BlockExtensions = o.BlockedExtensions == null
                    ? new string[0] : o.BlockedExtensions.ToArray(),
                BlockExtensionAction = parsed,
            };
        }
    }
}
