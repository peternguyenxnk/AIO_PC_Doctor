// Clean-room rewrite. Every tweak is a declarative table of Windows
// operating-system facts (policy registry values, service names, documented
// commands) executed by TweakEngine, which provides preview text, an
// optional confirmation gate and an undo journal. Method names/signatures
// are kept so the existing UI and silent-config dispatch keep working.
// Product remains GPL-3.0 until overall provenance is proven clean.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    public static class SystemTuningHelper {
        static void Run(string name, string table) { TweakEngine.Apply(name, TweakEngine.Parse(table)); }
        internal static string PreviewTweak(string name) {
            string table;
            return Tables.TryGetValue(name, out table)
                ? TweakEngine.Preview(name, TweakEngine.Parse(table))
                : name + ": no declarative table (custom action, see preview in UI).";
        }
        static readonly Dictionary<string, string> Tables = new Dictionary<string, string>();
        static SystemTuningHelper() { foreach (KeyValuePair<string,string> kv in RawTables()) Tables[kv.Key] = kv.Value; }

        internal static void DisableTelemetryRunner() { Run("DisableTelemetryRunner", Tables["DisableTelemetryRunner"]); }
        internal static void EnablePeriodicRegistryBackup() { Run("EnablePeriodicRegistryBackup", Tables["EnablePeriodicRegistryBackup"]); }
        internal static void DisablePeriodicRegistryBackup() { Run("DisablePeriodicRegistryBackup", Tables["DisablePeriodicRegistryBackup"]); }
        internal static void EnablePerformanceTweaks() { Run("EnablePerformanceTweaks", Tables["EnablePerformanceTweaks"]); }
        internal static void DisablePerformanceTweaks() { Run("DisablePerformanceTweaks", Tables["DisablePerformanceTweaks"]); }
        internal static void DisableTelemetryServices() { Run("DisableTelemetryServices", Tables["DisableTelemetryServices"]); }
        internal static void EnableTelemetryServices() { Run("EnableTelemetryServices", Tables["EnableTelemetryServices"]); }
        internal static void DisableMediaPlayerSharing() { Run("DisableMediaPlayerSharing", Tables["DisableMediaPlayerSharing"]); }
        internal static void EnableMediaPlayerSharing() { Run("EnableMediaPlayerSharing", Tables["EnableMediaPlayerSharing"]); }
        internal static void DisableNetworkThrottling() { Run("DisableNetworkThrottling", Tables["DisableNetworkThrottling"]); }
        internal static void EnableNetworkThrottling() { Run("EnableNetworkThrottling", Tables["EnableNetworkThrottling"]); }
        internal static void DisableHomeGroup() { Run("DisableHomeGroup", Tables["DisableHomeGroup"]); }
        internal static void EnableHomeGroup() { Run("EnableHomeGroup", Tables["EnableHomeGroup"]); }
        internal static void DisablePrintService() { Run("DisablePrintService", Tables["DisablePrintService"]); }
        internal static void EnablePrintService() { Run("EnablePrintService", Tables["EnablePrintService"]); }
        internal static void DisableSuperfetch() { Run("DisableSuperfetch", Tables["DisableSuperfetch"]); }
        internal static void EnableSuperfetch() { Run("EnableSuperfetch", Tables["EnableSuperfetch"]); }
        internal static void EnableCompatibilityAssistant() { Run("EnableCompatibilityAssistant", Tables["EnableCompatibilityAssistant"]); }
        internal static void DisableCompatibilityAssistant() { Run("DisableCompatibilityAssistant", Tables["DisableCompatibilityAssistant"]); }
        internal static void DisableSystemRestore() { Run("DisableSystemRestore", Tables["DisableSystemRestore"]); }
        internal static void EnableSystemRestore() { Run("EnableSystemRestore", Tables["EnableSystemRestore"]); }
        internal static void DisableDefenderTelemetry() { Run("DisableDefenderTelemetry", Tables["DisableDefenderTelemetry"]); }
        internal static void EnableDefenderTelemetry() { Run("EnableDefenderTelemetry", Tables["EnableDefenderTelemetry"]); }
        internal static void DisableSearch() { Run("DisableSearch", Tables["DisableSearch"]); }
        internal static void EnableSearch() { Run("EnableSearch", Tables["EnableSearch"]); }
        internal static void DisableNTFSTimeStamp() { Run("DisableNTFSTimeStamp", Tables["DisableNTFSTimeStamp"]); }
        internal static void EnableNTFSTimeStamp() { Run("EnableNTFSTimeStamp", Tables["EnableNTFSTimeStamp"]); }
        internal static void DisableErrorReporting() { Run("DisableErrorReporting", Tables["DisableErrorReporting"]); }
        internal static void EnableErrorReporting() { Run("EnableErrorReporting", Tables["EnableErrorReporting"]); }
        internal static void EnableLegacyVolumeSlider() { Run("EnableLegacyVolumeSlider", Tables["EnableLegacyVolumeSlider"]); }
        internal static void DisableLegacyVolumeSlider() { Run("DisableLegacyVolumeSlider", Tables["DisableLegacyVolumeSlider"]); }
        internal static void EnableTaskbarColor() { Run("EnableTaskbarColor", Tables["EnableTaskbarColor"]); }
        internal static void DisableTaskbarColor() { Run("DisableTaskbarColor", Tables["DisableTaskbarColor"]); }
        internal static void DisableCortana() { Run("DisableCortana", Tables["DisableCortana"]); }
        internal static void EnableCortana() { Run("EnableCortana", Tables["EnableCortana"]); }
        internal static void EnableGamingMode() { Run("EnableGamingMode", Tables["EnableGamingMode"]); }
        internal static void DisableGamingMode() { Run("DisableGamingMode", Tables["DisableGamingMode"]); }
        internal static void DisableXboxLive() { Run("DisableXboxLive", Tables["DisableXboxLive"]); }
        internal static void EnableXboxLive() { EnsureScript("EnableXboxTasks.bat"); Run("EnableXboxLive", Tables["EnableXboxLive"]); }
        internal static void DisableAutomaticUpdates() { Run("DisableAutomaticUpdates", Tables["DisableAutomaticUpdates"]); }
        internal static void EnableAutomaticUpdates() { Run("EnableAutomaticUpdates", Tables["EnableAutomaticUpdates"]); }
        internal static void DisableStoreUpdates() { Run("DisableStoreUpdates", Tables["DisableStoreUpdates"]); }
        internal static void EnableStoreUpdates() { Run("EnableStoreUpdates", Tables["EnableStoreUpdates"]); }
        internal static void DisableOneDrive() { Run("DisableOneDrive", Tables["DisableOneDrive"]); }
        internal static void EnableOneDrive() { Run("EnableOneDrive", Tables["EnableOneDrive"]); }
        internal static void EnableSensorServices() { Run("EnableSensorServices", Tables["EnableSensorServices"]); }
        internal static void DisableSensorServices() { Run("DisableSensorServices", Tables["DisableSensorServices"]); }
        internal static void DisableTelemetryTasks() { Run("DisableTelemetryTasks", Tables["DisableTelemetryTasks"]); }
        internal static void EnableTelemetryTasks() { EnsureScript("EnableTelemetryTasks.bat"); Run("EnableTelemetryTasks", Tables["EnableTelemetryTasks"]); }
        internal static void DisableOffice2016Telemetry() { EnsureScript("DisableOfficeTelemetryTasks.reg"); EnsureScript("DisableOfficeTelemetryTasks.bat"); Run("DisableOffice2016Telemetry", Tables["DisableOffice2016Telemetry"]); }
        internal static void EnableOffice2016Telemetry() { EnsureScript("EnableOfficeTelemetryTasks.reg"); EnsureScript("EnableOfficeTelemetryTasks.bat"); Run("EnableOffice2016Telemetry", Tables["EnableOffice2016Telemetry"]); }
        internal static void HideTaskbarSearch() { Run("HideTaskbarSearch", Tables["HideTaskbarSearch"]); }
        internal static void ShowTaskbarSearch() { Run("ShowTaskbarSearch", Tables["ShowTaskbarSearch"]); }
        internal static void HideTaskbarWeather() { Run("HideTaskbarWeather", Tables["HideTaskbarWeather"]); }
        internal static void ShowTaskbarWeather() { Run("ShowTaskbarWeather", Tables["ShowTaskbarWeather"]); }
        internal static void DisableNewsInterests() { Run("DisableNewsInterests", Tables["DisableNewsInterests"]); }
        internal static void EnableNewsInterests() { Run("EnableNewsInterests", Tables["EnableNewsInterests"]); }
        internal static void EnhancePrivacy() { Run("EnhancePrivacy", Tables["EnhancePrivacy"]); }
        internal static void CompromisePrivacy() { Run("CompromisePrivacy", Tables["CompromisePrivacy"]); }
        internal static void DisableGameBar() { Run("DisableGameBar", Tables["DisableGameBar"]); }
        internal static void EnableGameBar() { Run("EnableGameBar", Tables["EnableGameBar"]); }
        internal static void DisableQuickAccessHistory(bool disableTasksIcon = true) { TweakEngine.Apply("DisableQuickAccessHistory", TweakEngine.Parse(Tables["DisableQuickAccessHistory"]), disableTasksIcon); }
        internal static void EnableQuickAccessHistory() { Run("EnableQuickAccessHistory", Tables["EnableQuickAccessHistory"]); }
        internal static void DisableStartMenuAds() { Run("DisableStartMenuAds", Tables["DisableStartMenuAds"]); }
        internal static void EnableStartMenuAds() { Run("EnableStartMenuAds", Tables["EnableStartMenuAds"]); }
        internal static void DisableMyPeople() { Run("DisableMyPeople", Tables["DisableMyPeople"]); }
        internal static void EnableMyPeople() { Run("EnableMyPeople", Tables["EnableMyPeople"]); }
        internal static void ExcludeDrivers() { Run("ExcludeDrivers", Tables["ExcludeDrivers"]); }
        internal static void IncludeDrivers() { Run("IncludeDrivers", Tables["IncludeDrivers"]); }
        internal static void DisableWindowsInk() { Run("DisableWindowsInk", Tables["DisableWindowsInk"]); }
        internal static void EnableWindowsInk() { Run("EnableWindowsInk", Tables["EnableWindowsInk"]); }
        internal static void DisableSpellingAndTypingFeatures() { Run("DisableSpellingAndTypingFeatures", Tables["DisableSpellingAndTypingFeatures"]); }
        internal static void EnableSpellingAndTypingFeatures() { Run("EnableSpellingAndTypingFeatures", Tables["EnableSpellingAndTypingFeatures"]); }
        internal static void EnableFaxService() { Run("EnableFaxService", Tables["EnableFaxService"]); }
        internal static void DisableFaxService() { Run("DisableFaxService", Tables["DisableFaxService"]); }
        internal static void EnableInsiderService() { Run("EnableInsiderService", Tables["EnableInsiderService"]); }
        internal static void DisableInsiderService() { Run("DisableInsiderService", Tables["DisableInsiderService"]); }
        internal static void DisableSmartScreen() { Run("DisableSmartScreen", Tables["DisableSmartScreen"]); }
        internal static void EnableSmartScreen() { Run("EnableSmartScreen", Tables["EnableSmartScreen"]); }
        internal static void DisableCloudClipboard() { Run("DisableCloudClipboard", Tables["DisableCloudClipboard"]); }
        internal static void EnableCloudClipboard() { Run("EnableCloudClipboard", Tables["EnableCloudClipboard"]); }
        internal static void EnableLongPaths() { Run("EnableLongPaths", Tables["EnableLongPaths"]); }
        internal static void DisableLongPaths() { Run("DisableLongPaths", Tables["DisableLongPaths"]); }
        internal static void DisableStickyKeys() { Run("DisableStickyKeys", Tables["DisableStickyKeys"]); }
        internal static void EnableStickyKeys() { Run("EnableStickyKeys", Tables["EnableStickyKeys"]); }
        internal static void RemoveCastToDevice() { Run("RemoveCastToDevice", Tables["RemoveCastToDevice"]); }
        internal static void AddCastToDevice() { Run("AddCastToDevice", Tables["AddCastToDevice"]); }
        internal static void DisableVirtualizationBasedSecurity() { Run("DisableVirtualizationBasedSecurity", Tables["DisableVirtualizationBasedSecurity"]); }
        internal static void EnableVirtualizationBasedSecurity() { Run("EnableVirtualizationBasedSecurity", Tables["EnableVirtualizationBasedSecurity"]); }
        internal static void AlignTaskbarToLeft() { Run("AlignTaskbarToLeft", Tables["AlignTaskbarToLeft"]); }
        internal static void AlignTaskbarToCenter() { Run("AlignTaskbarToCenter", Tables["AlignTaskbarToCenter"]); }
        internal static void DisableSnapAssist() { Run("DisableSnapAssist", Tables["DisableSnapAssist"]); }
        internal static void EnableSnapAssist() { Run("EnableSnapAssist", Tables["EnableSnapAssist"]); }
        internal static void DisableWidgets() { Run("DisableWidgets", Tables["DisableWidgets"]); }
        internal static void EnableWidgets() { Run("EnableWidgets", Tables["EnableWidgets"]); }
        internal static void DisableChat() { Run("DisableChat", Tables["DisableChat"]); }
        internal static void EnableChat() { Run("EnableChat", Tables["EnableChat"]); }
        internal static void DisableShowMoreOptions() { Run("DisableShowMoreOptions", Tables["DisableShowMoreOptions"]); }
        internal static void EnableShowMoreOptions() { Run("EnableShowMoreOptions", Tables["EnableShowMoreOptions"]); }
        internal static void DisableTPMCheck() { Run("DisableTPMCheck", Tables["DisableTPMCheck"]); }
        internal static void EnableTPMCheck() { Run("EnableTPMCheck", Tables["EnableTPMCheck"]); }
        internal static void EnableFilesCompactMode() { Run("EnableFilesCompactMode", Tables["EnableFilesCompactMode"]); }
        internal static void DisableFilesCompactMode() { Run("DisableFilesCompactMode", Tables["DisableFilesCompactMode"]); }
        internal static void DisableStickers() { Run("DisableStickers", Tables["DisableStickers"]); }
        internal static void EnableStickers() { Run("EnableStickers", Tables["EnableStickers"]); }
        internal static void DisableEdgeDiscoverBar() { Run("DisableEdgeDiscoverBar", Tables["DisableEdgeDiscoverBar"]); }
        internal static void EnableEdgeDiscoverBar() { Run("EnableEdgeDiscoverBar", Tables["EnableEdgeDiscoverBar"]); }
        internal static void DisableEdgeTelemetry() { Run("DisableEdgeTelemetry", Tables["DisableEdgeTelemetry"]); }
        internal static void EnableEdgeTelemetry() { Run("EnableEdgeTelemetry", Tables["EnableEdgeTelemetry"]); }
        internal static void DisableCoPilotAI() { Run("DisableCoPilotAI", Tables["DisableCoPilotAI"]); }
        internal static void EnableCoPilotAI() { Run("EnableCoPilotAI", Tables["EnableCoPilotAI"]); }
        internal static void DisableVisualStudioTelemetry() { Run("DisableVisualStudioTelemetry", Tables["DisableVisualStudioTelemetry"]); }
        internal static void EnableVisualStudioTelemetry() { Run("EnableVisualStudioTelemetry", Tables["EnableVisualStudioTelemetry"]); }
        internal static void DisableNvidiaTelemetry() { Run("DisableNvidiaTelemetry", Tables["DisableNvidiaTelemetry"]); }
        internal static void EnableNvidiaTelemetry() { Run("EnableNvidiaTelemetry", Tables["EnableNvidiaTelemetry"]); }
        internal static void DisableChromeTelemetry() { Run("DisableChromeTelemetry", Tables["DisableChromeTelemetry"]); }
        internal static void EnableChromeTelemetry() { Run("EnableChromeTelemetry", Tables["EnableChromeTelemetry"]); }
        internal static void DisableFirefoxTelemetry() { Run("DisableFirefoxTelemetry", Tables["DisableFirefoxTelemetry"]); }
        internal static void EnableFirefoxTelemetry() { Run("EnableFirefoxTelemetry", Tables["EnableFirefoxTelemetry"]); }
        internal static void EnableUTCTime() { Run("EnableUTCTime", Tables["EnableUTCTime"]); }
        internal static void DisableUTCTime() { Run("DisableUTCTime", Tables["DisableUTCTime"]); }
        internal static void DisableModernStandby() { Run("DisableModernStandby", Tables["DisableModernStandby"]); }
        internal static void EnableModernStandby() { Run("EnableModernStandby", Tables["EnableModernStandby"]); }
        internal static void ShowAllTrayIcons() { Run("ShowAllTrayIcons", Tables["ShowAllTrayIcons"]); }
        internal static void HideTrayIcons() { Run("HideTrayIcons", Tables["HideTrayIcons"]); }
        internal static void RemoveMenusDelay() { Run("RemoveMenusDelay", Tables["RemoveMenusDelay"]); }
        internal static void RestoreMenusDelay() { Run("RestoreMenusDelay", Tables["RestoreMenusDelay"]); }

        // Materialise a helper script from embedded resources when absent, so
        // the user can read it before it runs. Missing resource = logged skip.
        static void EnsureScript(string fileName) {
            try {
                string target = Path.Combine(CoreHelper.ScriptsFolder, fileName);
                if (File.Exists(target)) return;
                System.Resources.ResourceManager rm = new System.Resources.ResourceManager(
                    "AIO_PC_Doctor.Properties.Resources", typeof(SystemTuningHelper).Assembly);
                object content = rm.GetObject(Path.GetFileNameWithoutExtension(fileName));
                if (content is string) File.WriteAllText(target, (string)content);
                else if (content is byte[]) File.WriteAllBytes(target, (byte[])content);
            } catch (Exception ex) { Logger.LogError("SystemTuningHelper.EnsureScript", ex.Message, ex.StackTrace); }
        }

        // ---- SMB protocol toggles (documented Windows behaviour) ----
        // Server: LanmanServer\Parameters SMB1/SMB2 DWORDs plus the optional
        // SMB1 server feature. Client: mrxsmb10/mrxsmb20 driver start mode and
        // LanmanWorkstation DependOnService membership.
        internal static void DisableSMB(string v) { SetSmb(v, false); }
        internal static void EnableSMB(string v) { SetSmb(v, true); }
        static void SetSmb(string version, bool enabled) {
            if (version != "1" && version != "2")
                throw new InvalidOperationException("SMB version must be \"1\" or \"2\".");
            string name = (enabled ? "EnableSMB" : "DisableSMB") + version;
            if (TweakEngine.ConfirmHandler != null && !TweakEngine.ConfirmHandler(name,
                name + ": registry + service dependency changes; restart required."))
                return;
            UndoJournal.Begin(name);
            try {
                UndoJournal.Capture("HKLM", @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB" + version);
                TweakEngine.WriteValue("HKLM", @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters",
                    "SMB" + version, enabled ? "1" : "0", "DWord");
                if (version == "1") {
                    RunPowerShell(enabled
                        ? "Enable-WindowsOptionalFeature -Online -FeatureName SMB1Protocol-Server -NoRestart"
                        : "Disable-WindowsOptionalFeature -Online -FeatureName SMB1Protocol-Server -NoRestart");
                }
                string driver = version == "1" ? "mrxsmb10" : "mrxsmb20";
                UndoJournal.Capture("HKLM", @"SYSTEM\CurrentControlSet\Services\" + driver, "Start");
                TweakEngine.WriteValue("HKLM", @"SYSTEM\CurrentControlSet\Services\" + driver,
                    "Start", enabled ? "2" : "4", "DWord");
                UpdateWorkstationDependencies(driver, enabled);
            } catch (Exception ex) { Logger.LogError("SystemTuningHelper.SetSmb", ex.Message, ex.StackTrace); }
            UndoJournal.Commit();
        }
        static void UpdateWorkstationDependencies(string driver, bool include) {
            const string path = @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation";
            UndoJournal.Capture("HKLM", path, "DependOnService");
            using (RegistryKey root = TweakEngine.OpenHive("HKLM", true))
            using (RegistryKey key = root.OpenSubKey(path, true)) {
                if (key == null) return;
                List<string> deps = new List<string>(
                    key.GetValue("DependOnService") as string[] ?? new string[0]);
                string entry = driver == "mrxsmb10" ? "MRxSmb10" : "MRxSmb20";
                bool present = deps.Exists(d => string.Equals(d, entry, StringComparison.OrdinalIgnoreCase));
                if (include && !present) {
                    int at = deps.FindIndex(d => string.Equals(d, "NSI", StringComparison.OrdinalIgnoreCase));
                    if (at < 0) deps.Add(entry); else deps.Insert(at, entry);
                } else if (!include && present) {
                    deps.RemoveAll(d => string.Equals(d, entry, StringComparison.OrdinalIgnoreCase));
                } else return;
                key.SetValue("DependOnService", deps.ToArray(), RegistryValueKind.MultiString);
            }
        }
        static void RunPowerShell(string script) {
            string exe = Path.Combine(Environment.SystemDirectory,
                @"WindowsPowerShell\v1.0\powershell.exe");
            ProcessStartInfo psi = new ProcessStartInfo {
                FileName = File.Exists(exe) ? exe : "powershell.exe",
                Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"",
                CreateNoWindow = true, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            using (Process p = Process.Start(psi)) {
                if (p == null) return;
                string error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0 && error.Trim().Length > 0)
                    Logger.LogError("SystemTuningHelper.RunPowerShell", error.Trim(), string.Empty);
            }
        }

        // ---- OneDrive remove / reinstall ----
        // Never delete the user's OneDrive folders; remove only the client.
        internal static void UninstallOneDrive() {
            EnsureScript("OneDrive_Uninstaller.cmd");
            Run("UninstallOneDrive", Tables["UninstallOneDrive"]);
        }
        internal static void InstallOneDrive() {
            Run("InstallOneDrive", Tables["InstallOneDrive"]);
            try {
                string root = Path.GetPathRoot(Environment.SystemDirectory);
                string setup = Path.Combine(root, Environment.Is64BitOperatingSystem
                    ? @"Windows\SysWOW64\OneDriveSetup.exe"
                    : @"Windows\System32\OneDriveSetup.exe");
                if (File.Exists(setup)) Process.Start(setup);
            } catch (Exception ex) { Logger.LogError("SystemTuningHelper.InstallOneDrive", ex.Message, ex.StackTrace); }
        }

        // ---- Script/extension blocking driven by user options ----
        internal static void EnableScriptBlocking(bool hkcuOnly = false) {
            Options o = OptionsHelper.CurrentOptions;
            if (o == null) return;
            string action = string.IsNullOrEmpty(o.BlockExtensionAction) ? "OpenWithNotepad" : o.BlockExtensionAction;
            if (o.BlockedExtensions != null) foreach (string ext in o.BlockedExtensions)
                if (!string.IsNullOrEmpty(ext)) Utilities.BlockFileExtension(ext, action, hkcuOnly);
            foreach (string exe in AllBlockedInterpreters(o))
                if (!string.IsNullOrEmpty(exe)) Utilities.BlockInterpreter(exe);
        }
        internal static void DisableScriptBlocking(bool hkcuOnly = false) {
            Options o = OptionsHelper.CurrentOptions;
            if (o == null) return;
            if (o.BlockedExtensions != null) foreach (string ext in o.BlockedExtensions)
                if (!string.IsNullOrEmpty(ext)) Utilities.UnblockFileExtension(ext, hkcuOnly);
            foreach (string exe in AllBlockedInterpreters(o))
                if (!string.IsNullOrEmpty(exe)) Utilities.UnblockInterpreter(exe);
        }
        static IEnumerable<string> AllBlockedInterpreters(Options o) {
            if (o.BlockedInterpreters != null) foreach (string s in o.BlockedInterpreters) yield return s;
            if (o.BlockedLOLBins != null) foreach (string s in o.BlockedLOLBins) yield return s;
        }

        // ---- Classic Photo Viewer ----
        // Prefer the inspectable .reg script when present; otherwise register
        // the documented PhotoViewer.dll shell verb directly.
        internal static void RestoreClassicPhotoViewer() {
            string script = Path.Combine(CoreHelper.ScriptsFolder, "RestoreClassicPhotoViewer.reg");
            if (File.Exists(script)) { Utilities.ImportRegistryScript(script); return; }
            Utilities.RestoreWindowsPhotoViewer();
        }
        internal static void DisableClassicPhotoViewer() {
            string script = Path.Combine(CoreHelper.ScriptsFolder, "DisableClassicPhotoViewer.reg");
            if (File.Exists(script)) Utilities.ImportRegistryScript(script);
        }

        static IEnumerable<KeyValuePair<string, string>> RawTables() {
            yield return new KeyValuePair<string, string>("DisableTelemetryRunner",
                "PreventProc|CompatTelRunner.exe||||-\n" +
                "PreventProc|DeviceCensus.exe||||-");
            yield return new KeyValuePair<string, string>("EnablePeriodicRegistryBackup",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Configuration Manager|EnablePeriodicBackup|Auto|1|-");
            yield return new KeyValuePair<string, string>("DisablePeriodicRegistryBackup",
                "D|HKLM|SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Configuration Manager|EnablePeriodicBackup||-");
            yield return new KeyValuePair<string, string>("EnablePerformanceTweaks",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoComplete|Append Completion|String|yes|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoComplete|AutoSuggest|String|yes|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\CrashControl|CrashDumpEnabled|DWord|3|-\n" +
                "S|HKEY_LOCAL_MACHINE\\System\\CurrentControlSet\\Control\\Remote Assistance|fAllowToGetHelp|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|DisallowShaking|DWord|1|-\n" +
                "S|HKEY_CLASSES_ROOT\\AllFilesystemObjects\\shellex\\ContextMenuHandlers\\Copy To||Auto|{C2FBB630-2971-11D1-A18C-00C04FD75D13}|-\n" +
                "S|HKEY_CLASSES_ROOT\\AllFilesystemObjects\\shellex\\ContextMenuHandlers\\Move To||Auto|{C2FBB631-2971-11D1-A18C-00C04FD75D13}|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|AutoEndTasks|Auto|1|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|HungAppTimeout|Auto|1000|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|WaitToKillAppTimeout|Auto|2000|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|LowLevelHooksTimeout|Auto|1000|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoLowDiskSpaceChecks|DWord|00000001|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|LinkResolveIgnoreLinkInfo|DWord|00000001|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoResolveSearch|DWord|00000001|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoResolveTrack|DWord|00000001|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoInternetOpenWith|DWord|00000001|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control|WaitToKillServiceTimeout|Auto|2000|-\n" +
                "StopSvc|DiagTrack||||-\n" +
                "StopSvc|diagsvc||||-\n" +
                "StopSvc|diagnosticshub.standardcollector.service||||-\n" +
                "StopSvc|dmwappushservice||||-\n" +
                "Cmd|sc config \"RemoteRegistry\" start= disabled||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DiagTrack|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\diagsvc|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\diagnosticshub.standardcollector.service|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\dmwappushservice|Start|DWord|4|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|HideFileExt|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|Hidden|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|SystemResponsiveness|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|NoLazyMode|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|AlwaysOn|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|GPU Priority|DWord|8|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|Priority|DWord|6|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|Scheduling Category|String|High|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|SFIO Priority|String|High|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\Microsoft\\Windows Media Foundation|EnableFrameServerMode|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|GPU Priority|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|Priority|DWord|8|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|Scheduling Category|String|Medium|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|SFIO Priority|String|High|-");
            yield return new KeyValuePair<string, string>("DisablePerformanceTweaks",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoComplete|Append Completion||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoComplete|AutoSuggest||-\n" +
                "D|HKLM|SOFTWARE\\WOW6432Node\\Microsoft\\Windows Media Foundation|EnableFrameServerMode||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\CrashControl|CrashDumpEnabled|DWord|7|-\n" +
                "S|HKEY_LOCAL_MACHINE\\System\\CurrentControlSet\\Control\\Remote Assistance|fAllowToGetHelp|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|DisallowShaking|DWord|0|-\n" +
                "DT|HKCR|AllFilesystemObjects\\\\shellex\\\\ContextMenuHandlers\\\\Copy To|||-\n" +
                "DT|HKCR|AllFilesystemObjects\\\\shellex\\\\ContextMenuHandlers\\\\Move To|||-\n" +
                "D|HKCU|Control Panel\\Desktop|AutoEndTasks||-\n" +
                "D|HKCU|Control Panel\\Desktop|HungAppTimeout||-\n" +
                "D|HKCU|Control Panel\\Desktop|WaitToKillAppTimeout||-\n" +
                "D|HKCU|Control Panel\\Desktop|LowLevelHooksTimeout||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoLowDiskSpaceChecks||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|LinkResolveIgnoreLinkInfo||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoResolveSearch||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoResolveTrack||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|NoInternetOpenWith||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control|WaitToKillServiceTimeout|Auto|5000|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DiagTrack|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\diagnosticshub.standardcollector.service|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\dmwappushservice|Start|DWord|2|-\n" +
                "StartSvc|DiagTrack||||-\n" +
                "StartSvc|diagnosticshub.standardcollector.service||||-\n" +
                "StartSvc|dmwappushservice||||-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|HideFileExt|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|Hidden|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|SystemResponsiveness|DWord|14|-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|NoLazyMode||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|AlwaysOn||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|GPU Priority||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|Priority||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|Scheduling Category||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Games|SFIO Priority||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|GPU Priority||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|Priority||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|Scheduling Category||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\\Tasks\\Low Latency|SFIO Priority||-");
            yield return new KeyValuePair<string, string>("DisableTelemetryServices",
                "StopSvc|DiagTrack||||-\n" +
                "StopSvc|diagnosticshub.standardcollector.service||||-\n" +
                "StopSvc|dmwappushservice||||-\n" +
                "StopSvc|DcpSvc||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DiagTrack|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\diagnosticshub.standardcollector.service|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\dmwappushservice|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DcpSvc|Start|DWord|4|-\n" +
                "Cmd|reg add \"HKLM\\Software\\Microsoft\\PolicyManager\\default\\WiFi\\AllowAutoConnectToWiFiSenseHotspots\" /v value /t REG_DWORD /d 0 /f||||-\n" +
                "Cmd|reg add \"HKLM\\Software\\Microsoft\\PolicyManager\\default\\WiFi\\AllowWiFiHotSpotReporting\" /v value /t REG_DWORD /d 0 /f||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|DisableEngine|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|SbEnable|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Policies\\Microsoft\\Windows\\AppCompat|DisableEngine|DWord|1|Os64\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Policies\\Microsoft\\Windows\\AppCompat|SbEnable|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Policies\\Microsoft\\Windows\\AppCompat|DisablePCA|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|PublishUserActivities|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\SQMClient\\Windows|CEIPEnable|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|AITEnable|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|DisableInventory|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|DisablePCA|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppCompat|DisableUAR|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Device Metadata|PreventDeviceMetadataFromNetwork|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\WMI\\AutoLogger\\SQMLogger|Start|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\System|AllowExperimentation|Auto|0|-\n" +
                "ProtSvcOff|WdiServiceHost||||-");
            yield return new KeyValuePair<string, string>("EnableTelemetryServices",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DiagTrack|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\diagnosticshub.standardcollector.service|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\dmwappushservice|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\DcpSvc|Start|DWord|2|-\n" +
                "ProtSvcOn|WdiSystemHost||||-\n" +
                "ProtSvcOn|WdiServiceHost||||-\n" +
                "StartSvc|DiagTrack||||-\n" +
                "StartSvc|diagnosticshub.standardcollector.service||||-\n" +
                "StartSvc|dmwappushservice||||-\n" +
                "StartSvc|DcpSvc||||-");
            yield return new KeyValuePair<string, string>("DisableMediaPlayerSharing",
                "StopSvc|WMPNetworkSvc||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WMPNetworkSvc|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("EnableMediaPlayerSharing",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WMPNetworkSvc|Start|DWord|2|-\n" +
                "StartSvc|WMPNetworkSvc||||-");
            yield return new KeyValuePair<string, string>("DisableNetworkThrottling",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile|NetworkThrottlingIndex|DWord|tempInt|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Psched|NonBestEffortLimit|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableNetworkThrottling",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Psched|NonBestEffortLimit|DWord|80|-\n" +
                "D|HKLM|SOFTWARE\\\\Microsoft\\\\Windows NT\\\\CurrentVersion\\\\Multimedia\\\\SystemProfile|NetworkThrottlingIndex||-\n" +
                "D|HKLM|SYSTEM\\CurrentControlSet\\Services\\Dnscache\\Parameters|MaxCacheTtl||-\n" +
                "D|HKLM|SYSTEM\\CurrentControlSet\\Services\\Dnscache\\Parameters|MaxNegativeCacheTtl||-");
            yield return new KeyValuePair<string, string>("DisableHomeGroup",
                "StopSvc|HomeGroupListener||||-\n" +
                "StopSvc|HomeGroupProvider||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\HomeGroup|DisableHomeGroup|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\HomeGroupListener|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\HomeGroupProvider|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("EnableHomeGroup",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\HomeGroupListener|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\HomeGroupProvider|Start|DWord|2|-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\HomeGroup|DisableHomeGroup||-\n" +
                "StartSvc|HomeGroupListener||||-\n" +
                "StartSvc|HomeGroupProvider||||-");
            yield return new KeyValuePair<string, string>("DisablePrintService",
                "StopSvc|Spooler||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\Spooler|Start|DWord|3|-");
            yield return new KeyValuePair<string, string>("EnablePrintService",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\Spooler|Start|DWord|2|-\n" +
                "StartSvc|Spooler||||-");
            yield return new KeyValuePair<string, string>("DisableSuperfetch",
                "StopSvc|SysMain||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SysMain|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|EnableSuperfetch|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|EnablePrefetcher|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|SfTracingState|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableSuperfetch",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SysMain|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|EnableSuperfetch|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|EnablePrefetcher|DWord|1|-\n" +
                "D|HKLM|SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\\PrefetchParameters|SfTracingState||-\n" +
                "StartSvc|SysMain||||-");
            yield return new KeyValuePair<string, string>("EnableCompatibilityAssistant",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\PcaSvc|Start|DWord|2|-\n" +
                "StartSvc|PcaSvc||||-");
            yield return new KeyValuePair<string, string>("DisableCompatibilityAssistant",
                "StopSvc|PcaSvc||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\PcaSvc|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("DisableSystemRestore",
                "Cmd|vssadmin delete shadows /for=c: /all /quiet||||-\n" +
                "StopSvc|VSS||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows NT\\SystemRestore|DisableSR|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows NT\\SystemRestore|DisableConfig|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableSystemRestore",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows NT\\SystemRestore|DisableSR||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows NT\\SystemRestore|DisableConfig||-\n" +
                "StartSvc|VSS||||-");
            yield return new KeyValuePair<string, string>("DisableDefenderTelemetry",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|SpynetReporting|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|SubmitSamplesConsent|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|DisableBlockAtFirstSeen|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|SpyNetReporting|DWord|1|Win10Plus\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\MRT|DontReportInfectionInformation|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows Defender\\MpEngine|MpEnablePus|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableDefenderTelemetry",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|SpynetReporting||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|SubmitSamplesConsent||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\MRT|DontReportInfectionInformation||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows Defender\\Spynet|DisableBlockAtFirstSeen||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows Defender\\MpEngine|MpEnablePus||-");
            yield return new KeyValuePair<string, string>("DisableSearch",
                "StopSvc|WSearch||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WSearch|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("EnableSearch",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WSearch|Start|DWord|2|-\n" +
                "StartSvc|WSearch||||-");
            yield return new KeyValuePair<string, string>("DisableNTFSTimeStamp",
                "Cmd|fsutil behavior set disablelastaccess 1||||-");
            yield return new KeyValuePair<string, string>("EnableNTFSTimeStamp",
                "Cmd|fsutil behavior set disablelastaccess 2||||-");
            yield return new KeyValuePair<string, string>("DisableErrorReporting",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Error Reporting|Disabled|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\PCHealth\\ErrorReporting|DoReport|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\Windows Error Reporting|Disabled|Auto|1|-\n" +
                "StopSvc|WerSvc||||-\n" +
                "StopSvc|wercplsupport||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WerSvc|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\wercplsupport|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("EnableErrorReporting",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Error Reporting|Disabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\PCHealth\\ErrorReporting|DoReport||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\Windows Error Reporting|Disabled||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\wercplsupport|Start|DWord|3|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\WerSvc|Start|DWord|2|-\n" +
                "StartSvc|WerSvc||||-\n" +
                "StartSvc|wercplsupport||||-");
            yield return new KeyValuePair<string, string>("EnableLegacyVolumeSlider",
                "S|HKEY_LOCAL_MACHINE\\Software\\Microsoft\\Windows NT\\CurrentVersion\\MTCUVC|EnableMtcUvc|DWord|0|-");
            yield return new KeyValuePair<string, string>("DisableLegacyVolumeSlider",
                "S|HKEY_LOCAL_MACHINE\\Software\\Microsoft\\Windows NT\\CurrentVersion\\MTCUVC|EnableMtcUvc|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableTaskbarColor",
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize|EnableTransparency|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\DWM|ColorPrevalence|DWord|00000001|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize|ColorPrevalence|DWord|00000000|-");
            yield return new KeyValuePair<string, string>("DisableTaskbarColor",
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize|EnableTransparency|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\DWM|ColorPrevalence|DWord|00000000|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize|ColorPrevalence|DWord|00000001|-");
            yield return new KeyValuePair<string, string>("DisableCortana",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings|IsDeviceSearchHistoryEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|AllowCortana|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|DisableWebSearch|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|ConnectedSearchUseWeb|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|ConnectedSearchUseWebOverMeteredConnections|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|HistoryViewEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|DeviceHistoryEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Search|AllowSearchToUseLocation|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Search|BingSearchEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Search|CortanaConsent|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|AllowCloudSearch|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableCortana",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\SearchSettings|IsDeviceSearchHistoryEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|AllowCortana||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|DisableWebSearch||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|ConnectedSearchUseWeb||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|ConnectedSearchUseWebOverMeteredConnections||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|HistoryViewEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|DeviceHistoryEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|AllowSearchToUseLocation||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|BingSearchEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Search|CortanaConsent||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Search|AllowCloudSearch||-");
            yield return new KeyValuePair<string, string>("EnableGamingMode",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers|HwSchMode|DWord|2|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|AllowAutoGameMode|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|AutoGameModeEnabled|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\System\\GameConfigStore|GameDVR_FSEBehaviorMode|DWord|2|-");
            yield return new KeyValuePair<string, string>("DisableGamingMode",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers|HwSchMode|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|AllowAutoGameMode|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|AutoGameModeEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\System\\GameConfigStore|GameDVR_FSEBehaviorMode|DWord|0|-");
            yield return new KeyValuePair<string, string>("DisableXboxLive",
                "StopSvc|XboxNetApiSvc||||-\n" +
                "StopSvc|XblAuthManager||||-\n" +
                "StopSvc|XblGameSave||||-\n" +
                "StopSvc|XboxGipSvc||||-\n" +
                "StopSvc|xbgm||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XboxNetApiSvc|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XblAuthManager|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XblGameSave|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XboxGipSvc|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\xbgm|Start|DWord|4|-\n" +
                "Batch|DisableXboxTasks.bat||||-");
            yield return new KeyValuePair<string, string>("EnableXboxLive",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XboxNetApiSvc|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XblAuthManager|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XblGameSave|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\XboxGipSvc|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\xbgm|Start|DWord|2|-\n" +
                "Batch|EnableXboxTasks.bat||||-");
            yield return new KeyValuePair<string, string>("DisableAutomaticUpdates",
                "S|HKEY_USERS\\S-1-5-20\\Software\\Microsoft\\Windows\\CurrentVersion\\DeliveryOptimization\\Settings|DownloadMode|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings|UxOption|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|NoAutoUpdate|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|AUOptions|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|NoAutoRebootWithLoggedOnUsers|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\DeliveryOptimization\\Config|DODownloadMode|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Speech|AllowSpeechModelUpdate|Auto|0|-");
            yield return new KeyValuePair<string, string>("EnableAutomaticUpdates",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\DeliveryOptimization|SystemSettingsDownloadMode||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings|UxOption||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|AUOptions||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|NoAutoUpdate||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate\\AU|NoAutoRebootWithLoggedOnUsers||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\DeliveryOptimization\\Config|DODownloadMode||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Speech|AllowSpeechModelUpdate||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Schedule\\Maintenance|MaintenanceDisabled||-");
            yield return new KeyValuePair<string, string>("DisableStoreUpdates",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SilentInstalledAppsEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableSoftLanding|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|PreInstalledAppsEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableWindowsConsumerFeatures|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|OemPreInstalledAppsEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\WindowsStore|AutoDownload|DWord|2|-");
            yield return new KeyValuePair<string, string>("EnableStoreUpdates",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SilentInstalledAppsEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableSoftLanding||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|PreInstalledAppsEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableWindowsConsumerFeatures||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|OemPreInstalledAppsEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\WindowsStore|AutoDownload||-");
            yield return new KeyValuePair<string, string>("DisableOneDrive",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\OneDrive|DisableFileSyncNGSC|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableOneDrive",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\OneDrive|DisableFileSyncNGSC|DWord|0|-");
            yield return new KeyValuePair<string, string>("UninstallOneDrive",
                "Batch|OneDrive_Uninstaller.cmd||||-");
            yield return new KeyValuePair<string, string>("InstallOneDrive",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\OneDrive|DisableFileSyncNGSC|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableSensorServices",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SensrSvc|Start|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SensorService|Start|DWord|2|-\n" +
                "StartSvc|SensrSvc||||-\n" +
                "StartSvc|SensorService||||-");
            yield return new KeyValuePair<string, string>("DisableSensorServices",
                "StopSvc|SensrSvc||||-\n" +
                "StopSvc|SensorService||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SensrSvc|Start|DWord|4|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\SensorService|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("DisableTelemetryTasks",
                "Cmd|icacls {0} /deny SYSTEM:`(OI`)`(CI`)F||||-\n" +
                "Batch|DisableTelemetryTasks.bat||||-\n" +
                "PreventProc|CompatTelRunner.exe||||-");
            yield return new KeyValuePair<string, string>("EnableTelemetryTasks",
                "Batch|EnableTelemetryTasks.bat||||-");
            yield return new KeyValuePair<string, string>("DisableOffice2016Telemetry",
                "Batch|DisableOfficeTelemetryTasks.bat||||-\n" +
                "RegFile|DisableOfficeTelemetryTasks.reg||||-");
            yield return new KeyValuePair<string, string>("EnableOffice2016Telemetry",
                "Batch|EnableOfficeTelemetryTasks.bat||||-\n" +
                "RegFile|EnableOfficeTelemetryTasks.reg||||-");
            yield return new KeyValuePair<string, string>("HideTaskbarSearch",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Search|SearchboxTaskbarMode|DWord|0|-");
            yield return new KeyValuePair<string, string>("ShowTaskbarSearch",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Search|SearchboxTaskbarMode||-");
            yield return new KeyValuePair<string, string>("HideTaskbarWeather",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|ShellFeedsTaskbarViewMode|DWord|2|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|IsFeedsAvailable|DWord|0|-");
            yield return new KeyValuePair<string, string>("ShowTaskbarWeather",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|ShellFeedsTaskbarViewMode||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|IsFeedsAvailable||-");
            yield return new KeyValuePair<string, string>("DisableNewsInterests",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Dsh|AllowNewsAndInterests|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Feeds|EnableFeeds|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\default\\NewsAndInterests\\AllowNewsAndInterests|value|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableNewsInterests",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Dsh|AllowNewsAndInterests||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Windows Feeds|EnableFeeds||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\PolicyManager\\default\\NewsAndInterests\\AllowNewsAndInterests|value||-");
            yield return new KeyValuePair<string, string>("EnhancePrivacy",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|RotatingLockScreenOverlayEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|RotatingLockScreenEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|DisableWindowsSpotlightFeatures|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|DisableTailoredExperiencesWithDiagnosticData|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableCloudOptimizedContent|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection|DoNotShowFeedbackNotifications|Auto|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo|Enabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Bluetooth|AllowAdvertising|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System|DisableAutomaticRestartSignOn|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AdvertisingInfo|DisabledByGroupPolicy|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\TabletPC|PreventHandwritingDataSharing|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\TextInput|AllowLinguisticDataCollection|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\InputPersonalization|AllowInputPersonalization|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SearchSettings|SafeSearchMode|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|UploadUserActivities|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowCrossDeviceClipboard|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\Messaging|AllowMessageSync|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableCredentialsSettingSync|Auto|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableCredentialsSettingSyncUserOverride|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableApplicationSettingSync|Auto|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableApplicationSettingSyncUserOverride|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy|LetAppsActivateWithVoice|Auto|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\FindMyDevice|AllowFindMyDevice|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Settings\\FindMyDevice|LocationSyncEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableActivityFeed|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableCdp|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Privacy|TailoredExperiencesWithDiagnosticDataEnabled|DWord|0|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Software\\Microsoft\\Windows\\CurrentVersion\\Privacy|TailoredExperiencesWithDiagnosticDataEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Diagnostics\\DiagTrack|ShowedToastAtLevel|DWord|1|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Diagnostics\\DiagTrack|ShowedToastAtLevel|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Speech_OneCore\\Settings\\OnlineSpeechPrivacy|HasAccepted|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\location|Value|String|Deny|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Settings\\FindMyDevice|LocationSyncEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableLocation|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableLocationScripting|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableWindowsLocationProvider|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Sensor\\Overrides\\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}|SensorPermissionState|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\System\\CurrentControlSet\\Services\\lfsvc\\Service\\Configuration|Status|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Biometrics|Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|ShellFeedsTaskbarOpenOnHover|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\CDP|CdpSessionUserAuthzPolicy|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\CDP|NearShareChannelUserAuthzPolicy|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\CDP|RomeSdkChannelUserAuthzPolicy|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows NT\\CurrentVersion\\Software Protection Platform|NoGenTicket|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo|Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AppHost|EnableWebContentEvaluation|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AppHost\\EnableWebContentEvaluation|Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\International\\User Profile|HttpAcceptLanguageOptOut|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SmartGlass|UserAuthPolicy|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Personalization\\Settings|AcceptedPrivacyPolicy|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SettingSync\\Groups\\Language|Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\InputPersonalization|RestrictImplicitTextCollection|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\InputPersonalization|RestrictImplicitInkCollection|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\InputPersonalization\\TrainedDataStore|HarvestContacts|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Input\\TIPC|Enabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy|LetAppsSyncWithDevices|DWord|2|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\DeviceAccess\\Global\\LooselyCoupled|Value|String|Deny|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection|MaxTelemetryAllowed|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|UploadUserActivities|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Siuf\\Rules|PeriodInNanoSeconds|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Siuf\\Rules|NumberOfSIUFInPeriod|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection|AllowTelemetry|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection|AllowTelemetry|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\ControlSet001\\Control\\WMI\\AutoLogger\\AutoLogger-Diagtrack-Listener|Start|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\WMI\\AutoLogger\\AutoLogger-Diagtrack-Listener|Start|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WcmSvc\\wifinetworkmanager\\config|AutoConnectAllowedOEM|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WcmSvc\\Tethering|Hotspot2SignUp|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WlanSvc\\AnqpCache|OsuRegistrationStatus|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WcmSvc\\Tethering|RemoteStartupDisabled|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Connect|AllowProjectionToPC|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\System|EnableMmx|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\System|RSoPLogging|DWord|0|-\n" +
                "GPEDitor|||||Win10Home");
            yield return new KeyValuePair<string, string>("CompromisePrivacy",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|RotatingLockScreenOverlayEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|RotatingLockScreenEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|DisableWindowsSpotlightFeatures||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|DisableTailoredExperiencesWithDiagnosticData||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\CloudContent|DisableCloudOptimizedContent||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection|DoNotShowFeedbackNotifications||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo|Enabled||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Bluetooth|AllowAdvertising||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System|DisableAutomaticRestartSignOn||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\AdvertisingInfo|DisabledByGroupPolicy||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\TabletPC|PreventHandwritingDataSharing||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\TextInput|AllowLinguisticDataCollection||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\InputPersonalization|AllowInputPersonalization||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|UploadUserActivities||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowCrossDeviceClipboard||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\Messaging|AllowMessageSync||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableCredentialsSettingSync||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableCredentialsSettingSyncUserOverride||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableApplicationSettingSync||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\SettingSync|DisableApplicationSettingSyncUserOverride||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy|LetAppsActivateWithVoice||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SearchSettings|SafeSearchMode||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\FindMyDevice|AllowFindMyDevice||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Settings\\FindMyDevice|LocationSyncEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableActivityFeed||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableCdp||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Privacy|TailoredExperiencesWithDiagnosticDataEnabled||-\n" +
                "DU|.DEFAULT\\Software\\Microsoft\\Windows\\CurrentVersion\\Privacy|TailoredExperiencesWithDiagnosticDataEnabled|||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Diagnostics\\DiagTrack|ShowedToastAtLevel||-\n" +
                "DU|.DEFAULT\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Diagnostics\\DiagTrack|ShowedToastAtLevel|||-\n" +
                "D|HKCU|Software\\Microsoft\\Speech_OneCore\\Settings\\OnlineSpeechPrivacy|HasAccepted||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\CapabilityAccessManager\\ConsentStore\\location|Value||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Settings\\FindMyDevice|LocationSyncEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableLocation||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableLocationScripting||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\LocationAndSensors|DisableWindowsLocationProvider||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Sensor\\Overrides\\{BFA794E4-F964-4FDB-90F6-51056BFE4B44}|SensorPermissionState||-\n" +
                "D|HKLM|System\\CurrentControlSet\\Services\\lfsvc\\Service\\Configuration|Status||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Biometrics|Enabled||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows NT\\CurrentVersion\\Software Protection Platform|NoGenTicket||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Feeds|ShellFeedsTaskbarOpenOnHover||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\CDP|CdpSessionUserAuthzPolicy||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\CDP|NearShareChannelUserAuthzPolicy||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\CDP|RomeSdkChannelUserAuthzPolicy||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo|Enabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AppHost|EnableWebContentEvaluation||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AppHost\\EnableWebContentEvaluation|Enabled||-\n" +
                "D|HKCU|Control Panel\\International\\User Profile|HttpAcceptLanguageOptOut||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SmartGlass|UserAuthPolicy||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Personalization\\Settings|AcceptedPrivacyPolicy||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\SettingSync\\Groups\\Language|Enabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\InputPersonalization|RestrictImplicitTextCollection||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\InputPersonalization|RestrictImplicitInkCollection||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\InputPersonalization\\TrainedDataStore|HarvestContacts||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Input\\TIPC|Enabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\AppPrivacy|LetAppsSyncWithDevices||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\DeviceAccess\\Global\\LooselyCoupled|Value||-\n" +
                "D|HKCU|Software\\Microsoft\\Siuf\\Rules|PeriodInNanoSeconds||-\n" +
                "D|HKCU|Software\\Microsoft\\Siuf\\Rules|NumberOfSIUFInPeriod||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection|MaxTelemetryAllowed||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|UploadUserActivities||-\n" +
                "D|HKCU|Software\\Microsoft\\Siuf\\Rules|PeriodInNanoSeconds||-\n" +
                "D|HKCU|Software\\Microsoft\\Siuf\\Rules|NumberOfSIUFInPeriod||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection|AllowTelemetry||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection|AllowTelemetry||-\n" +
                "D|HKLM|SYSTEM\\ControlSet001\\Control\\WMI\\AutoLogger\\AutoLogger-Diagtrack-Listener|Start||-\n" +
                "D|HKLM|SYSTEM\\CurrentControlSet\\Control\\WMI\\AutoLogger\\AutoLogger-Diagtrack-Listener|Start||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\WcmSvc\\wifinetworkmanager\\config|AutoConnectAllowedOEM||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\WcmSvc\\Tethering|Hotspot2SignUp||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\WlanSvc\\AnqpCache|OsuRegistrationStatus||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\WcmSvc\\Tethering|RemoteStartupDisabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Connect|AllowProjectionToPC||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows|EnableMmx||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\System|EnableMmx||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\System|RSoPLogging||-");
            yield return new KeyValuePair<string, string>("DisableGameBar",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|AppCaptureEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|AudioCaptureEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|CursorCaptureEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|UseNexusForGameBarEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|ShowStartupPanel|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\System\\GameConfigStore|GameDVR_Enabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\GameDVR|AllowGameDVR|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableGameBar",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|AppCaptureEnabled|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|AudioCaptureEnabled|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR|CursorCaptureEnabled|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|UseNexusForGameBarEnabled|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\GameBar|ShowStartupPanel|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\System\\GameConfigStore|GameDVR_Enabled|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows\\GameDVR|AllowGameDVR|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableQuickAccessHistory",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowTaskViewButton|DWord|0|TasksIcon\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\OperationStatusManager|EnthusiastMode|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowSyncProviderNotifications|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|ShowFrequent|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|ShowRecent|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|LaunchTo|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableQuickAccessHistory",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\OperationStatusManager|EnthusiastMode|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowSyncProviderNotifications|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|ShowFrequent|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|ShowRecent|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|LaunchTo|DWord|2|-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowTaskViewButton||-");
            yield return new KeyValuePair<string, string>("DisableStartMenuAds",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Mobility|OptedIn|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings\\Windows.SystemToast.Suggested|Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-88000326Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\UserProfileEngagement|ScoobeSystemSettingEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|ContentDeliveryAllowed|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|PreInstalledAppsEverEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SilentInstalledAppsEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-314559Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338387Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338389Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SystemPaneSuggestionsEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338393Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-353694Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-353696Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-310093Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338388Enabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContentEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SoftLandingEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|FeatureManagementEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Policies\\Microsoft\\Windows\\Explorer|DisableSearchBoxSuggestions|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|AllowOnlineTips|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\Explorer|DisableSearchBoxSuggestions|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableStartMenuAds",
                "D|HKCU|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings\\Windows.SystemToast.Suggested|Enabled||-\n" +
                "D|HKCU|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Mobility|OptedIn||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-88000326Enabled||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\UserProfileEngagement|ScoobeSystemSettingEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|ContentDeliveryAllowed||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|PreInstalledAppsEverEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SilentInstalledAppsEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-314559Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338387Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338389Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SystemPaneSuggestionsEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338393Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-353694Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-353696Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-310093Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContentEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SubscribedContent-338388Enabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|SoftLandingEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager|FeatureManagementEnabled||-\n" +
                "D|HKCU|Software\\Policies\\Microsoft\\Windows\\Explorer|DisableSearchBoxSuggestions||-\n" +
                "D|HKLM|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|AllowOnlineTips||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\Explorer|DisableSearchBoxSuggestions||-");
            yield return new KeyValuePair<string, string>("DisableMyPeople",
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\People|PeopleBand|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableMyPeople",
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\People|PeopleBand|DWord|1|-");
            yield return new KeyValuePair<string, string>("ExcludeDrivers",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate|ExcludeWUDriversInQualityUpdate|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings|ExcludeWUDriversInQualityUpdate|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\default\\Update\\ExcludeWUDriversInQualityUpdate|value|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\default\\Update|ExcludeWUDriversInQualityUpdate|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Update|ExcludeWUDriversInQualityUpdate|DWord|1|-");
            yield return new KeyValuePair<string, string>("IncludeDrivers",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsUpdate|ExcludeWUDriversInQualityUpdate|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\WindowsUpdate\\UX\\Settings|ExcludeWUDriversInQualityUpdate|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\default\\Update\\ExcludeWUDriversInQualityUpdate|value|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\default\\Update|ExcludeWUDriversInQualityUpdate|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Update|ExcludeWUDriversInQualityUpdate|DWord|0|-");
            yield return new KeyValuePair<string, string>("DisableWindowsInk",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\WindowsInkWorkspace|AllowWindowsInkWorkspace|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\WindowsInkWorkspace|AllowSuggestedAppsInWindowsInkWorkspace|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableInkingWithTouch|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableWindowsInk",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\WindowsInkWorkspace|AllowWindowsInkWorkspace|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\WindowsInkWorkspace|AllowSuggestedAppsInWindowsInkWorkspace|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableInkingWithTouch|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableSpellingAndTypingFeatures",
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableAutocorrection|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableSpellchecking|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Input\\Settings|InsightsEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableDoubleTapSpace|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnablePredictionSpaceInsertion|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableTextPrediction|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableSpellingAndTypingFeatures",
                "D|HKCU|SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableAutocorrection||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableSpellchecking||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableDoubleTapSpace||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\TabletTip\\1.7|EnablePredictionSpaceInsertion||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\TabletTip\\1.7|EnableTextPrediction||-\n" +
                "D|HKCU|Software\\Microsoft\\Input\\Settings|InsightsEnabled||-");
            yield return new KeyValuePair<string, string>("EnableFaxService",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\Fax|Start|DWord|3|-");
            yield return new KeyValuePair<string, string>("DisableFaxService",
                "StopSvc|Fax||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\Fax|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("EnableInsiderService",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\wisvc|Start|DWord|3|-\n" +
                "StartSvc|wisvc||||-");
            yield return new KeyValuePair<string, string>("DisableInsiderService",
                "StopSvc|wisvc||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\wisvc|Start|DWord|4|-");
            yield return new KeyValuePair<string, string>("DisableSmartScreen",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Attachments|SaveZoneInformation|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Attachments|ScanWithAntiVirus|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|ShellSmartScreenLevel|String|Warn|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableSmartScreen|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer|SmartScreenEnabled|String|Off|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Internet Explorer\\PhishingFilter|EnabledV9|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\AppHost|PreventOverride|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings\\Windows.SystemToast.SecurityAndMaintenance|Enabled|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableSmartScreen",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Attachments|SaveZoneInformation||-\n" +
                "D|HKLM|Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Attachments|ScanWithAntiVirus||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|ShellSmartScreenLevel||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|EnableSmartScreen||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer|SmartScreenEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Internet Explorer\\PhishingFilter|EnabledV9||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\AppHost|PreventOverride||-\n" +
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Notifications\\Settings\\Windows.SystemToast.SecurityAndMaintenance|Enabled||-");
            yield return new KeyValuePair<string, string>("DisableCloudClipboard",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowClipboardHistory|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowCrossDeviceClipboard|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Clipboard|EnableClipboardHistory|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Microsoft\\Clipboard|EnableClipboardHistory|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableCloudClipboard",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowClipboardHistory||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\System|AllowCrossDeviceClipboard||-\n" +
                "D|HKLM|Software\\Microsoft\\Clipboard|EnableClipboardHistory||-\n" +
                "D|HKCU|Software\\Microsoft\\Clipboard|EnableClipboardHistory||-");
            yield return new KeyValuePair<string, string>("EnableLongPaths",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\FileSystem|LongPathsEnabled|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableLongPaths",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\FileSystem|LongPathsEnabled|DWord|0|-");
            yield return new KeyValuePair<string, string>("DisableStickyKeys",
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\StickyKeys|Flags|String|506|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\Keyboard Response|Flags|String|122|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\ToggleKeys|Flags|String|58|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\StickyKeys|Flags|String|506|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\Keyboard Response|Flags|String|122|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\ToggleKeys|Flags|String|58|-");
            yield return new KeyValuePair<string, string>("EnableStickyKeys",
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\StickyKeys|Flags|String|510|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\Keyboard Response|Flags|String|126|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Accessibility\\ToggleKeys|Flags|String|62|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\StickyKeys|Flags|String|510|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\Keyboard Response|Flags|String|126|-\n" +
                "S|HKEY_USERS\\.DEFAULT\\Control Panel\\Accessibility\\ToggleKeys|Flags|String|62|-");
            yield return new KeyValuePair<string, string>("RemoveCastToDevice",
                "Cmd|REG ADD \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Shell Extensions\\Blocked\" /V {7AD84985-87B4-4a16-BE58-8B72A5B390F7} /T REG_SZ /D \"Play to Menu\" /F||||-");
            yield return new KeyValuePair<string, string>("AddCastToDevice",
                "Cmd|REG Delete \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Shell Extensions\\Blocked\" /V {7AD84985-87B4-4a16-BE58-8B72A5B390F7} /F||||-");
            yield return new KeyValuePair<string, string>("DisableVirtualizationBasedSecurity",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\DeviceGuard|EnableVirtualizationBasedSecurity|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableVirtualizationBasedSecurity",
                "D|HKLM|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\DeviceGuard|EnableVirtualizationBasedSecurity||-");
            yield return new KeyValuePair<string, string>("AlignTaskbarToLeft",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarAl|DWord|0|-");
            yield return new KeyValuePair<string, string>("AlignTaskbarToCenter",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarAl|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableSnapAssist",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|EnableSnapAssistFlyout|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|DockMoving|String|0|-");
            yield return new KeyValuePair<string, string>("EnableSnapAssist",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|EnableSnapAssistFlyout|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|DockMoving|String|1|-");
            yield return new KeyValuePair<string, string>("DisableWidgets",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarDa|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableWidgets",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarDa||-");
            yield return new KeyValuePair<string, string>("DisableChat",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|HideSCAMeetNow|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|HideSCAMeetNow|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarMn|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableChat",
                "D|HKLM|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|HideSCAMeetNow||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\Explorer|HideSCAMeetNow||-\n" +
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|TaskbarMn||-");
            yield return new KeyValuePair<string, string>("DisableShowMoreOptions",
                "S|HKEY_CURRENT_USER\\Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\\InprocServer32||Auto||-");
            yield return new KeyValuePair<string, string>("EnableShowMoreOptions",
                "DT|HKCU|Software\\Classes\\CLSID\\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}|||-");
            yield return new KeyValuePair<string, string>("DisableTPMCheck",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\MoSetup|AllowUpgradesWithUnsupportedTPMOrCPU|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\LabConfig|BypassCPUCheck|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\LabConfig|BypassStorageCheck|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\LabConfig|BypassTPMCheck|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\LabConfig|BypassRAMCheck|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\LabConfig|BypassSecureBootCheck|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\UnsupportedHardwareNotificationCache|SV2|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableTPMCheck",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\Setup\\MoSetup|AllowUpgradesWithUnsupportedTPMOrCPU|DWord|0|-\n" +
                "D|HKLM|SYSTEM\\Setup\\LabConfig|BypassTPMCheck||-\n" +
                "D|HKLM|SYSTEM\\Setup\\LabConfig|BypassRAMCheck||-\n" +
                "D|HKLM|SYSTEM\\Setup\\LabConfig|BypassSecureBootCheck||-\n" +
                "D|HKLM|SYSTEM\\Setup\\LabConfig|BypassStorageCheck||-\n" +
                "D|HKLM|SYSTEM\\Setup\\LabConfig|BypassCPUCheck||-");
            yield return new KeyValuePair<string, string>("EnableFilesCompactMode",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|UseCompactMode|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableFilesCompactMode",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|UseCompactMode|DWord|0|-");
            yield return new KeyValuePair<string, string>("DisableStickers",
                "D|HKLM|SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Stickers|EnableStickers||-");
            yield return new KeyValuePair<string, string>("EnableStickers",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\PolicyManager\\current\\device\\Stickers|EnableStickers|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableEdgeDiscoverBar",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|HubsSidebarEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Edge|HubsSidebarEnabled|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|WebWidgetAllowed|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|DefaultBrowserSettingsCampaignEnabled|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableEdgeDiscoverBar",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|HubsSidebarEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Policies\\Microsoft\\Edge|HubsSidebarEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|WebWidgetAllowed||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|DefaultBrowserSettingsCampaignEnabled||-");
            yield return new KeyValuePair<string, string>("DisableEdgeTelemetry",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|PersonalizationReportingEnabled|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Edge|PersonalizationReportingEnabled|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Edge|UserFeedbackAllowed|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|UserFeedbackAllowed|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|MetricsReportingEnabled|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Edge|MetricsReportingEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\MicrosoftEdge\\BooksLibrary|EnableExtendedBooksTelemetry|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\MicrosoftEdge\\BooksLibrary|EnableExtendedBooksTelemetry|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Edge\\SmartScreenEnabled||Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Edge\\SmartScreenPuaEnabled||Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|ExtensionManifestV2Availability|Auto|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|Edge3PSerpTelemetryEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|SpotlightExperiencesAndRecommendationsEnabled|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Edge|SpotlightExperiencesAndRecommendationsEnabled|Auto|0|-");
            yield return new KeyValuePair<string, string>("EnableEdgeTelemetry",
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|ExtensionManifestV2Availability||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|Edge3PSerpTelemetryEnabled||-\n" +
                "D|HKCU|Software\\Microsoft\\Edge\\SmartScreenEnabled|||-\n" +
                "D|HKCU|Software\\Microsoft\\Edge\\SmartScreenPuaEnabled|||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|MetricsReportingEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Policies\\Microsoft\\Edge|MetricsReportingEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\MicrosoftEdge\\BooksLibrary|EnableExtendedBooksTelemetry||-\n" +
                "D|HKCU|SOFTWARE\\Policies\\Microsoft\\MicrosoftEdge\\BooksLibrary|EnableExtendedBooksTelemetry||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|PersonalizationReportingEnabled||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Edge|UserFeedbackAllowed||-\n" +
                "D|HKCU|SOFTWARE\\Policies\\Microsoft\\Edge|PersonalizationReportingEnabled||-\n" +
                "D|HKCU|Software\\Policies\\Microsoft\\Edge|UserFeedbackAllowed||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|SpotlightExperiencesAndRecommendationsEnabled||-\n" +
                "D|HKCU|SOFTWARE\\Policies\\Microsoft\\Edge|SpotlightExperiencesAndRecommendationsEnabled||-");
            yield return new KeyValuePair<string, string>("DisableCoPilotAI",
                "S|HKEY_CURRENT_USER\\Software\\Policies\\Microsoft\\Windows\\WindowsAI|DisableAIDataAnalysis|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsAI|DisableAIDataAnalysis|DWord|1|-\n" +
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowCopilotButton|DWord|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Edge|ComposeInlineEnabled|DWord|0|-\n" +
                "S|HKEY_CURRENT_USER\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsCopilot|TurnOffWindowsCopilot|DWord|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsCopilot|TurnOffWindowsCopilot|DWord|1|-");
            yield return new KeyValuePair<string, string>("EnableCoPilotAI",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced|ShowCopilotButton||-\n" +
                "D|HKCU|Software\\Policies\\Microsoft\\Windows\\WindowsAI|DisableAIDataAnalysis||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Windows\\WindowsAI|DisableAIDataAnalysis||-\n" +
                "D|HKCU|Software\\Policies\\Microsoft\\Windows\\WindowsCopilot|TurnOffWindowsCopilot||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\Windows\\WindowsCopilot|TurnOffWindowsCopilot||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\Edge|ComposeInlineEnabled||-");
            yield return new KeyValuePair<string, string>("DisableVisualStudioTelemetry",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\VisualStudio\\Telemetry|TurnOffSwitch|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableFeedbackDialog|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableEmailInput|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableScreenshotCapture|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\VisualStudio\\SQM|OptIn|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Setup|ConcurrentDownloads|DWord|2|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\VSCommon\\14.0\\SQM|OptIn|Auto|0|Os64\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\VSCommon\\15.0\\SQM|OptIn|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\VSCommon\\16.0\\SQM|OptIn|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\14.0\\SQM|OptIn|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\15.0\\SQM|OptIn|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\16.0\\SQM|OptIn|Auto|0|-\n" +
                "ProtSvcOff|VSStandardCollectorService150||||-");
            yield return new KeyValuePair<string, string>("EnableVisualStudioTelemetry",
                "D|HKCU|Software\\Microsoft\\VisualStudio\\Telemetry|TurnOffSwitch||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableFeedbackDialog||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableEmailInput||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Feedback|DisableScreenshotCapture||-\n" +
                "D|HKLM|Software\\Policies\\Microsoft\\VisualStudio\\SQM|OptIn||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Microsoft\\VisualStudio\\Setup|ConcurrentDownloads||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\VSCommon\\14.0\\SQM|OptIn||Os64\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\VSCommon\\15.0\\SQM|OptIn||-\n" +
                "D|HKCU|SOFTWARE\\Microsoft\\VSCommon\\16.0\\SQM|OptIn||-\n" +
                "D|HKCU|SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\14.0\\SQM|OptIn||-\n" +
                "D|HKCU|SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\15.0\\SQM|OptIn||-\n" +
                "D|HKCU|SOFTWARE\\Wow6432Node\\Microsoft\\VSCommon\\16.0\\SQM|OptIn||-\n" +
                "ProtSvcOn|VSStandardCollectorService150||||-");
            yield return new KeyValuePair<string, string>("DisableNvidiaTelemetry",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\NvTelemetryContainer|Start|Auto|4|-\n" +
                "Cmd|schtasks.exe /change /tn NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable||||-\n" +
                "Cmd|schtasks.exe /change /tn NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable||||-\n" +
                "Cmd|schtasks.exe /change /tn NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable||||-\n" +
                "Cmd|net.exe stop NvTelemetryContainer||||-\n" +
                "Cmd|sc.exe config NvTelemetryContainer start= disabled||||-\n" +
                "Cmd|sc.exe stop NvTelemetryContainer||||-");
            yield return new KeyValuePair<string, string>("EnableNvidiaTelemetry",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Services\\NvTelemetryContainer|Start|Auto|2|-\n" +
                "Cmd|schtasks.exe /change /tn NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable||||-\n" +
                "Cmd|schtasks.exe /change /tn NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable||||-\n" +
                "Cmd|schtasks.exe /change /tn NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable||||-\n" +
                "Cmd|net.exe start NvTelemetryContainer||||-\n" +
                "Cmd|sc.exe config NvTelemetryContainer start= enabled||||-\n" +
                "Cmd|sc.exe start NvTelemetryContainer||||-");
            yield return new KeyValuePair<string, string>("DisableChromeTelemetry",
                "PreventProc|software_reporter_tool.exe||||-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|MetricsReportingEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|ChromeCleanupReportingEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|ChromeCleanupEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|UserFeedbackAllowed|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|DeviceMetricsReportingEnabled|Auto|0|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Google\\Chrome|ExtensionManifestV2Availability|Auto|2|-");
            yield return new KeyValuePair<string, string>("EnableChromeTelemetry",
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|MetricsReportingEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|ChromeCleanupReportingEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|ChromeCleanupEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|UserFeedbackAllowed||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|DeviceMetricsReportingEnabled||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Google\\Chrome|ExtensionManifestV2Availability||-");
            yield return new KeyValuePair<string, string>("DisableFirefoxTelemetry",
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Mozilla\\Firefox|DisableTelemetry|Auto|1|-\n" +
                "S|HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Mozilla\\Firefox|DisableDefaultBrowserAgent|Auto|1|-\n" +
                "Cmd|schtasks.exe /change /disable /tn \"\\Mozilla\\Firefox Default Browser Agent 308046B0AF4A39CB\"||||-\n" +
                "Cmd|schtasks.exe /change /disable /tn \"\\Mozilla\\Firefox Default Browser Agent D2CEEC440E2074BD\"||||-");
            yield return new KeyValuePair<string, string>("EnableFirefoxTelemetry",
                "D|HKLM|SOFTWARE\\Policies\\Mozilla\\Firefox|DisableTelemetry||-\n" +
                "D|HKLM|SOFTWARE\\Policies\\Mozilla\\Firefox|DisableDefaultBrowserAgent||-\n" +
                "Cmd|schtasks.exe /change /enable /tn \"\\Mozilla\\Firefox Default Browser Agent 308046B0AF4A39CB\"||||-\n" +
                "Cmd|schtasks.exe /change /enable /tn \"\\Mozilla\\Firefox Default Browser Agent D2CEEC440E2074BD\"||||-");
            yield return new KeyValuePair<string, string>("EnableUTCTime",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\TimeZoneInformation|RealTimeIsUniversal|DWord|1|-");
            yield return new KeyValuePair<string, string>("DisableUTCTime",
                "D|HKLM|SYSTEM\\CurrentControlSet\\Control\\TimeZoneInformation|RealTimeIsUniversal||-");
            yield return new KeyValuePair<string, string>("DisableModernStandby",
                "S|HKEY_LOCAL_MACHINE\\SYSTEM\\CurrentControlSet\\Control\\Power|PlatformAoAcOverride|DWord|0|-");
            yield return new KeyValuePair<string, string>("EnableModernStandby",
                "D|HKLM|SYSTEM\\CurrentControlSet\\Control\\Power|PlatformAoAcOverride||-");
            yield return new KeyValuePair<string, string>("ShowAllTrayIcons",
                "S|HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|EnableAutoTray|DWord|0|-");
            yield return new KeyValuePair<string, string>("HideTrayIcons",
                "D|HKCU|Software\\Microsoft\\Windows\\CurrentVersion\\Explorer|EnableAutoTray||-");
            yield return new KeyValuePair<string, string>("RemoveMenusDelay",
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|MenuShowDelay|Auto|0|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Mouse|MouseHoverTime|Auto|0|-");
            yield return new KeyValuePair<string, string>("RestoreMenusDelay",
                "S|HKEY_CURRENT_USER\\Control Panel\\Desktop|MenuShowDelay|Auto|400|-\n" +
                "S|HKEY_CURRENT_USER\\Control Panel\\Mouse|MouseHoverTime|Auto|400|-");
        }
    }
}
