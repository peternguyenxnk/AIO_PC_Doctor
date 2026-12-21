// Clean-room rewrite: silent automation config (JSON) dispatch. A null
// (absent) option means "leave as-is"; true/false applies/reverts the tweak
// and mirrors the choice into saved options. Signatures preserved.
// Product remains GPL-3.0 until overall provenance is proven clean.
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace AIO_PC_Doctor {
    internal static class SilentOps {
        internal static SilentConfig CurrentSilentConfig;

        internal static SilentConfig GetSilentConfig(string path) {
            try {
                CurrentSilentConfig = JsonConvert.DeserializeObject<SilentConfig>(File.ReadAllText(path));
            } catch (Exception ex) {
                Logger.LogError("SilentOps.GetSilentConfig", ex.Message, ex.StackTrace);
                CurrentSilentConfig = null;
            }
            return CurrentSilentConfig;
        }

        internal static bool ProcessWindowsVersionCompatibility() {
            return CurrentSilentConfig != null
                && CurrentSilentConfig.WindowsVersion == (int)Utilities.CurrentWindowsVersion;
        }

        internal static void ProcessAllActions() {
            if (CurrentSilentConfig == null) return;
            Logger.InitializeSilentReport();
            switch (Utilities.CurrentWindowsVersion) {
                case WindowsVersion.Windows7:
                    ProcessTweaksGeneral();
                    Logger.LogInfoSilent("Tweaks | Windows 7");
                    break;
                case WindowsVersion.Windows8:
                    ProcessTweaksGeneral();
                    ProcessTweaksWindows8();
                    Logger.LogInfoSilent("Tweaks | Windows 8.1");
                    break;
                case WindowsVersion.Windows10:
                    ProcessTweaksGeneral();
                    ProcessTweaksWindows10();
                    Logger.LogInfoSilent("Tweaks | Windows 10");
                    break;
                case WindowsVersion.Windows11:
                    ProcessTweaksGeneral();
                    ProcessTweaksWindows10();
                    ProcessTweaksWindows11();
                    Logger.LogInfoSilent("Tweaks | Windows 11");
                    break;
            }
            ProcessAdvancedTweaks();
            ProcessHosts();
            ProcessPinger();
            ProcessProcessControl();
            ProcessBlockExtensions();
            ProcessRegistryFix();
            ProcessIntegrator();
            ProcessCleaner();
            Logger.GenerateSilentReport();
            ProcessPostAction();
        }

        internal static void ProcessPostAction() {
            PostAction post = CurrentSilentConfig == null ? null : CurrentSilentConfig.PostAction;
            if (post == null || post.Restart != true) return;
            if (string.Equals(post.RestartType, "SafeMode", StringComparison.OrdinalIgnoreCase))
                Program.RestartInSafeMode();
            else
                Program.RestartInNormalMode();
        }

        static bool On(bool? value) { return value.HasValue && value.Value; }
        static void Apply(bool? value, Action whenTrue, Action whenFalse,
                Action<bool> remember, string name) {
            if (!value.HasValue) return;
            if (value.Value) whenTrue(); else whenFalse();
            try { remember(value.Value); } catch { }
            Logger.LogInfoSilent("Tweaks | " + name + " = " + value.Value);
        }

        internal static void ProcessCleaner() {
            Cleaner cleaner = CurrentSilentConfig == null ? null : CurrentSilentConfig.Cleaner;
            if (cleaner == null) return;
            if (On(cleaner.TempFiles)) CleanHelper.PreviewTemp();
            if (On(cleaner.BsodDumps)) CleanHelper.PreviewMinidumps();
            if (On(cleaner.ErrorReports)) CleanHelper.PreviewErrorReports();
            if (On(cleaner.InternetExplorer)) CleanHelper.PreviewInternetExplorerCache();
            BaseBrowser chrome = cleaner.GoogleChrome ?? new BaseBrowser();
            CleanHelper.PreviewChromeClean(On(chrome.Cache), On(chrome.Cookies),
                On(chrome.History), On(chrome.Session), On(chrome.Passwords));
            BaseBrowser firefox = cleaner.MozillaFirefox ?? new BaseBrowser();
            CleanHelper.PreviewFireFoxClean(On(firefox.Cache), On(firefox.Cookies), On(firefox.History));
            BaseBrowser edge = cleaner.MicrosoftEdge ?? new BaseBrowser();
            CleanHelper.PreviewEdgeClean(On(edge.Cache), On(edge.Cookies),
                On(edge.History), On(edge.Session));
            BaseBrowser brave = cleaner.BraveBrowser ?? new BaseBrowser();
            CleanHelper.PreviewBraveClean(On(brave.Cache), On(brave.Cookies),
                On(brave.History), On(brave.Session), On(brave.Passwords));
            CleanHelper.Clean();
            if (On(cleaner.RecycleBin)) CleanHelper.EmptyRecycleBin();
        }

        internal static void ProcessHosts() {
            HostsEditor hosts = CurrentSilentConfig == null ? null : CurrentSilentConfig.HostsEditor;
            if (hosts == null) return;
            bool www = On(hosts.IncludeWwwCname);
            foreach (AddHostsEntry entry in hosts.Add ?? new AddHostsEntry[0]) {
                if (string.IsNullOrEmpty(entry.Domain) || string.IsNullOrEmpty(entry.IpAddress)) continue;
                string line = HostsHelper.SanitizeEntry(entry.IpAddress) + " "
                    + HostsHelper.SanitizeEntry(entry.Domain);
                HostsHelper.AddEntry(line);
                if (www) HostsHelper.AddEntry(HostsHelper.SanitizeEntry(entry.IpAddress)
                    + " www." + HostsHelper.SanitizeEntry(entry.Domain));
            }
            foreach (string domain in hosts.Block ?? new string[0])
                if (!string.IsNullOrEmpty(domain))
                    HostsHelper.AddEntry("0.0.0.0 " + HostsHelper.SanitizeEntry(domain));
            foreach (string domain in hosts.Remove ?? new string[0])
                if (!string.IsNullOrEmpty(domain))
                    HostsHelper.RemoveEntryFromTemplate(domain);
        }

        internal static void ProcessPinger() {
            Pinger pinger = CurrentSilentConfig == null ? null : CurrentSilentConfig.Pinger;
            if (pinger == null) return;
            string choice = (pinger.SetDns ?? string.Empty).Trim();
            bool hasCustom4 = pinger.CustomDNSv4 != null && pinger.CustomDNSv4.Length > 0
                && pinger.CustomDNSv4.Length < 3 && pinger.CustomDNSv4.Any(x => !string.IsNullOrEmpty(x));
            bool hasCustom6 = pinger.CustomDNSv6 != null && pinger.CustomDNSv6.Length > 0
                && pinger.CustomDNSv6.Length < 3 && pinger.CustomDNSv6.Any(x => !string.IsNullOrEmpty(x));
            if (string.Equals(choice, "Custom", StringComparison.OrdinalIgnoreCase)
                    && (hasCustom4 || hasCustom6)) {
                Logger.LogInfoSilent("Pinger | Set DNS to custom:");
                if (hasCustom4) Logger.LogInfoSilent("Pinger | IPv4: " + string.Join(", ", pinger.CustomDNSv4));
                if (hasCustom6) Logger.LogInfoSilent("Pinger | IPv6: " + string.Join(", ", pinger.CustomDNSv6));
                PingerHelper.SetDNSForAllNICs(pinger.CustomDNSv4, pinger.CustomDNSv6);
            } else if (string.Equals(choice, "Default", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.ResetDefaultDNSForAllNICs();
            } else if (string.Equals(choice, "Cloudflare", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.CloudflareDNSv4, PingerHelper.CloudflareDNSv6);
            } else if (string.Equals(choice, "OpenDNS", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.OpenDNSv4, PingerHelper.OpenDNSv6);
            } else if (string.Equals(choice, "Quad9", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.Quad9DNSv4, PingerHelper.Quad9DNSv6);
            } else if (string.Equals(choice, "Google", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.GoogleDNSv4, PingerHelper.GoogleDNSv6);
            } else if (string.Equals(choice, "Alternate", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.AlternateDNSv4, PingerHelper.AlternateDNSv6);
            } else if (string.Equals(choice, "Adguard", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.AdguardDNSv4, PingerHelper.AdguardDNSv6);
            } else if (string.Equals(choice, "CleanBrowsing", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.CleanBrowsingDNSv4, PingerHelper.CleanBrowsingDNSv6);
            } else if (string.Equals(choice, "CleanBrowsingAdult", StringComparison.OrdinalIgnoreCase)) {
                PingerHelper.SetDNSForAllNICs(PingerHelper.CleanBrowsingAdultDNSv4, PingerHelper.CleanBrowsingAdultDNSv6);
            }
            if (On(pinger.FlushDnsCache)) PingerHelper.FlushDNSCache();
        }

        internal static void ProcessProcessControl() {
            ProcessControl control = CurrentSilentConfig == null ? null : CurrentSilentConfig.ProcessControl;
            if (control == null) return;
            foreach (string name in control.Allow ?? new string[0])
                if (!string.IsNullOrEmpty(name)) Utilities.AllowProcessToRun(name);
            foreach (string name in control.Prevent ?? new string[0])
                if (!string.IsNullOrEmpty(name)) Utilities.PreventProcessFromRunning(name);
        }

        internal static void ProcessBlockExtensions() {
            ProcessControl control = CurrentSilentConfig == null ? null : CurrentSilentConfig.ProcessControl;
            if (control == null || control.BlockExtensions == null) return;
            string action = control.BlockExtensionAction.ToString();
            foreach (string ext in control.BlockExtensions)
                if (!string.IsNullOrEmpty(ext)) Utilities.BlockFileExtension(ext, action);
        }

        internal static void ProcessRegistryFix() {
            RegistryFix fix = CurrentSilentConfig == null ? null : CurrentSilentConfig.RegistryFix;
            if (fix == null) return;
            if (On(fix.TaskManager)) Utilities.EnableTaskManager();
            if (On(fix.CommandPrompt)) Utilities.EnableCommandPrompt();
            if (On(fix.ControlPanel)) Utilities.EnableControlPanel();
            if (On(fix.FolderOptions)) Utilities.EnableFolderOptions();
            if (On(fix.RunDialog)) Utilities.EnableRunDialog();
            if (On(fix.RightClickMenu)) Utilities.EnableContextMenu();
            if (On(fix.WindowsFirewall)) Utilities.EnableFirewall();
            if (On(fix.RegistryEditor)) Utilities.EnableRegistryEditor();
        }

        internal static void ProcessIntegrator() {
            Integrator integrator = CurrentSilentConfig == null ? null : CurrentSilentConfig.Integrator;
            if (integrator == null) return;
            if (integrator.OpenWithCmd.HasValue) {
                if (integrator.OpenWithCmd.Value) IntegratorHelper.InstallOpenWithCMD();
                else IntegratorHelper.DeleteOpenWithCMD();
                Logger.LogInfoSilent("Integrator | OpenWithCmd = " + integrator.OpenWithCmd.Value);
            }
            if (integrator.TakeOwnership.HasValue) {
                IntegratorHelper.InstallTakeOwnership(!integrator.TakeOwnership.Value);
                Logger.LogInfoSilent("Integrator | TakeOwnership = " + integrator.TakeOwnership.Value);
            }
        }

        internal static void ProcessAdvancedTweaks() {
            AdvancedTweaks adv = CurrentSilentConfig == null ? null : CurrentSilentConfig.AdvancedTweaks;
            if (adv == null) return;
            if (On(adv.UnlockAllCores)) {
                Utilities.UnlockAllCores();
                Logger.LogInfoSilent("AdvancedTweaks | UnlockAllCores");
            }
            if (adv.SvchostProcessSplitting != null && adv.SvchostProcessSplitting.Disable.HasValue) {
                if (adv.SvchostProcessSplitting.Disable.Value
                        && adv.SvchostProcessSplitting.Ram.HasValue
                        && adv.SvchostProcessSplitting.Ram.Value > 0) {
                    Utilities.DisableSvcHostProcessSplitting(adv.SvchostProcessSplitting.Ram.Value);
                    Logger.LogInfoSilent("AdvancedTweaks | DisableSvcHostProcessSplitting | RAM capacity: "
                        + adv.SvchostProcessSplitting.Ram.Value + " GB");
                } else {
                    Utilities.EnableSvcHostProcessSplitting();
                    Logger.LogInfoSilent("AdvancedTweaks | EnableSvcHostProcessSplitting");
                }
            }
            Apply(adv.DisableHPET, Utilities.DisableHPET, Utilities.EnableHPET,
                v => OptionsHelper.CurrentOptions.DisableHPET = v, "DisableHPET");
            Apply(adv.EnableLoginVerbose, Utilities.EnableLoginVerbose, Utilities.DisableLoginVerbose,
                v => OptionsHelper.CurrentOptions.EnableLoginVerbose = v, "EnableLoginVerbose");
            Apply(adv.EnableRegistryBackups, SystemTuningHelper.EnablePeriodicRegistryBackup,
                SystemTuningHelper.DisablePeriodicRegistryBackup, v => { }, "EnableRegistryBackups");
        }

        internal static void ProcessTweaksGeneral() {
            if (CurrentSilentConfig == null || CurrentSilentConfig.Tweaks == null) return;
            Tweaks t = CurrentSilentConfig.Tweaks;
            Apply(t.EnablePerformanceTweaks, () => SystemTuningHelper.EnablePerformanceTweaks(), () => SystemTuningHelper.DisablePerformanceTweaks(),
                v => OptionsHelper.CurrentOptions.EnablePerformanceTweaks = v, "EnablePerformanceTweaks");
            Apply(t.DisableNetworkThrottling, () => SystemTuningHelper.DisableNetworkThrottling(), () => SystemTuningHelper.EnableNetworkThrottling(),
                v => OptionsHelper.CurrentOptions.DisableNetworkThrottling = v, "DisableNetworkThrottling");
            Apply(t.DisableSystemRestore, () => SystemTuningHelper.DisableSystemRestore(), () => SystemTuningHelper.EnableSystemRestore(),
                v => OptionsHelper.CurrentOptions.DisableSystemRestore = v, "DisableSystemRestore");
            Apply(t.DisablePrintService, () => SystemTuningHelper.DisablePrintService(), () => SystemTuningHelper.EnablePrintService(),
                v => OptionsHelper.CurrentOptions.DisablePrintService = v, "DisablePrintService");
            Apply(t.DisableMediaPlayerSharing, () => SystemTuningHelper.DisableMediaPlayerSharing(), () => SystemTuningHelper.EnableMediaPlayerSharing(),
                v => OptionsHelper.CurrentOptions.DisableMediaPlayerSharing = v, "DisableMediaPlayerSharing");
            Apply(t.DisableErrorReporting, () => SystemTuningHelper.DisableErrorReporting(), () => SystemTuningHelper.EnableErrorReporting(),
                v => OptionsHelper.CurrentOptions.DisableErrorReporting = v, "DisableErrorReporting");
            Apply(t.DisableHomeGroup, () => SystemTuningHelper.DisableHomeGroup(), () => SystemTuningHelper.EnableHomeGroup(),
                v => OptionsHelper.CurrentOptions.DisableHomeGroup = v, "DisableHomeGroup");
            Apply(t.DisableSuperfetch, () => SystemTuningHelper.DisableSuperfetch(), () => SystemTuningHelper.EnableSuperfetch(),
                v => OptionsHelper.CurrentOptions.DisableSuperfetch = v, "DisableSuperfetch");
            Apply(t.DisableDefenderTelemetry, () => SystemTuningHelper.DisableDefenderTelemetry(), () => SystemTuningHelper.EnableDefenderTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableDefenderTelemetry = v, "DisableDefenderTelemetry");
            Apply(t.DisableTelemetryTasks, () => SystemTuningHelper.DisableTelemetryTasks(), () => SystemTuningHelper.EnableTelemetryTasks(),
                v => OptionsHelper.CurrentOptions.DisableTelemetryTasks = v, "DisableTelemetryTasks");
            Apply(t.DisableOffice2016Telemetry, () => SystemTuningHelper.DisableOffice2016Telemetry(), () => SystemTuningHelper.EnableOffice2016Telemetry(),
                v => OptionsHelper.CurrentOptions.DisableOffice2016Telemetry = v, "DisableOffice2016Telemetry");
            Apply(t.DisableCompatibilityAssistant, () => SystemTuningHelper.DisableCompatibilityAssistant(), () => SystemTuningHelper.EnableCompatibilityAssistant(),
                v => OptionsHelper.CurrentOptions.DisableCompatibilityAssistant = v, "DisableCompatibilityAssistant");
            Apply(t.DisableFaxService, () => SystemTuningHelper.DisableFaxService(), () => SystemTuningHelper.EnableFaxService(),
                v => OptionsHelper.CurrentOptions.DisableFaxService = v, "DisableFaxService");
            Apply(t.DisableSmartScreen, () => SystemTuningHelper.DisableSmartScreen(), () => SystemTuningHelper.EnableSmartScreen(),
                v => OptionsHelper.CurrentOptions.DisableSmartScreen = v, "DisableSmartScreen");
            Apply(t.DisableStickyKeys, () => SystemTuningHelper.DisableStickyKeys(), () => SystemTuningHelper.EnableStickyKeys(),
                v => OptionsHelper.CurrentOptions.DisableStickyKeys = v, "DisableStickyKeys");
            Apply(t.DisableHibernation, () => Utilities.DisableHibernation(), () => Utilities.EnableHibernation(),
                v => OptionsHelper.CurrentOptions.DisableHibernation = v, "DisableHibernation");
            Apply(t.DisableSMB1, () => SystemTuningHelper.DisableSMB("1"), () => SystemTuningHelper.EnableSMB("1"),
                v => OptionsHelper.CurrentOptions.DisableSMB1 = v, "DisableSMB1");
            Apply(t.DisableSMB2, () => SystemTuningHelper.DisableSMB("2"), () => SystemTuningHelper.EnableSMB("2"),
                v => OptionsHelper.CurrentOptions.DisableSMB2 = v, "DisableSMB2");
            Apply(t.DisableNTFSTimeStamp, () => SystemTuningHelper.DisableNTFSTimeStamp(), () => SystemTuningHelper.EnableNTFSTimeStamp(),
                v => OptionsHelper.CurrentOptions.DisableNTFSTimeStamp = v, "DisableNTFSTimeStamp");
            Apply(t.DisableSearch, () => SystemTuningHelper.DisableSearch(), () => SystemTuningHelper.EnableSearch(),
                v => OptionsHelper.CurrentOptions.DisableSearch = v, "DisableSearch");
            Apply(t.DisableChromeTelemetry, () => SystemTuningHelper.DisableChromeTelemetry(), () => SystemTuningHelper.EnableChromeTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableChromeTelemetry = v, "DisableChromeTelemetry");
            Apply(t.DisableFirefoxTemeletry, () => SystemTuningHelper.DisableFirefoxTelemetry(), () => SystemTuningHelper.EnableFirefoxTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableFirefoxTemeletry = v, "DisableFirefoxTemeletry");
            Apply(t.DisableVisualStudioTelemetry, () => SystemTuningHelper.DisableVisualStudioTelemetry(), () => SystemTuningHelper.EnableVisualStudioTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableVisualStudioTelemetry = v, "DisableVisualStudioTelemetry");
            Apply(t.DisableNVIDIATelemetry, () => SystemTuningHelper.DisableNvidiaTelemetry(), () => SystemTuningHelper.EnableNvidiaTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableNVIDIATelemetry = v, "DisableNVIDIATelemetry");
            Apply(t.RemoveMenusDelay, () => SystemTuningHelper.RemoveMenusDelay(), () => SystemTuningHelper.RestoreMenusDelay(),
                v => OptionsHelper.CurrentOptions.RemoveMenusDelay = v, "RemoveMenusDelay");
            Apply(t.ShowAllTrayIcons, () => SystemTuningHelper.ShowAllTrayIcons(), () => SystemTuningHelper.HideTrayIcons(),
                v => OptionsHelper.CurrentOptions.ShowAllTrayIcons = v, "ShowAllTrayIcons");
            Apply(t.EnableUtcTime, () => SystemTuningHelper.EnableUTCTime(), () => SystemTuningHelper.DisableUTCTime(),
                v => OptionsHelper.CurrentOptions.EnableUtcTime = v, "EnableUtcTime");
        }
        internal static void ProcessTweaksWindows8() {
            if (CurrentSilentConfig == null || CurrentSilentConfig.Tweaks == null) return;
            Tweaks t = CurrentSilentConfig.Tweaks;
            Apply(t.DisableOneDrive, () => SystemTuningHelper.DisableOneDrive(), () => SystemTuningHelper.EnableOneDrive(),
                v => OptionsHelper.CurrentOptions.DisableOneDrive = v, "DisableOneDrive");
        }
        internal static void ProcessTweaksWindows10() {
            if (CurrentSilentConfig == null || CurrentSilentConfig.Tweaks == null) return;
            Tweaks t = CurrentSilentConfig.Tweaks;
            Apply(t.EnableGamingMode, () => SystemTuningHelper.EnableGamingMode(), () => SystemTuningHelper.DisableGamingMode(),
                v => OptionsHelper.CurrentOptions.EnableGamingMode = v, "EnableGamingMode");
            Apply(t.EnableLegacyVolumeSlider, () => SystemTuningHelper.EnableLegacyVolumeSlider(), () => SystemTuningHelper.DisableLegacyVolumeSlider(),
                v => OptionsHelper.CurrentOptions.EnableLegacyVolumeSlider = v, "EnableLegacyVolumeSlider");
            Apply(t.DisableQuickAccessHistory, () => SystemTuningHelper.DisableQuickAccessHistory(), () => SystemTuningHelper.EnableQuickAccessHistory(),
                v => OptionsHelper.CurrentOptions.DisableQuickAccessHistory = v, "DisableQuickAccessHistory");
            Apply(t.DisableStartMenuAds, () => SystemTuningHelper.DisableStartMenuAds(), () => SystemTuningHelper.EnableStartMenuAds(),
                v => OptionsHelper.CurrentOptions.DisableStartMenuAds = v, "DisableStartMenuAds");
            Apply(t.UninstallOneDrive, () => SystemTuningHelper.UninstallOneDrive(), () => SystemTuningHelper.InstallOneDrive(),
                v => OptionsHelper.CurrentOptions.UninstallOneDrive = v, "UninstallOneDrive");
            Apply(t.DisableMyPeople, () => SystemTuningHelper.DisableMyPeople(), () => SystemTuningHelper.EnableMyPeople(),
                v => OptionsHelper.CurrentOptions.DisableMyPeople = v, "DisableMyPeople");
            Apply(t.EnableLongPaths, () => SystemTuningHelper.EnableLongPaths(), () => SystemTuningHelper.DisableLongPaths(),
                v => OptionsHelper.CurrentOptions.EnableLongPaths = v, "EnableLongPaths");
            Apply(t.DisableAutomaticUpdates, () => SystemTuningHelper.DisableAutomaticUpdates(), () => SystemTuningHelper.EnableAutomaticUpdates(),
                v => OptionsHelper.CurrentOptions.DisableAutomaticUpdates = v, "DisableAutomaticUpdates");
            Apply(t.ExcludeDrivers, () => SystemTuningHelper.ExcludeDrivers(), () => SystemTuningHelper.IncludeDrivers(),
                v => OptionsHelper.CurrentOptions.ExcludeDrivers = v, "ExcludeDrivers");
            Apply(t.DisableTelemetryServices, () => SystemTuningHelper.DisableTelemetryServices(), () => SystemTuningHelper.EnableTelemetryServices(),
                v => OptionsHelper.CurrentOptions.DisableTelemetryServices = v, "DisableTelemetryServices");
            Apply(t.DisablePrivacyOptions, () => SystemTuningHelper.EnhancePrivacy(), () => SystemTuningHelper.CompromisePrivacy(),
                v => OptionsHelper.CurrentOptions.DisablePrivacyOptions = v, "DisablePrivacyOptions");
            Apply(t.DisableCortana, () => SystemTuningHelper.DisableCortana(), () => SystemTuningHelper.EnableCortana(),
                v => OptionsHelper.CurrentOptions.DisableCortana = v, "DisableCortana");
            Apply(t.DisableSensorServices, () => SystemTuningHelper.DisableSensorServices(), () => SystemTuningHelper.EnableSensorServices(),
                v => OptionsHelper.CurrentOptions.DisableSensorServices = v, "DisableSensorServices");
            Apply(t.DisableWindowsInk, () => SystemTuningHelper.DisableWindowsInk(), () => SystemTuningHelper.EnableWindowsInk(),
                v => OptionsHelper.CurrentOptions.DisableWindowsInk = v, "DisableWindowsInk");
            Apply(t.DisableSpellingTyping, () => SystemTuningHelper.DisableSpellingAndTypingFeatures(), () => SystemTuningHelper.EnableSpellingAndTypingFeatures(),
                v => OptionsHelper.CurrentOptions.DisableSpellingTyping = v, "DisableSpellingTyping");
            Apply(t.DisableXboxLive, () => SystemTuningHelper.DisableXboxLive(), () => SystemTuningHelper.EnableXboxLive(),
                v => OptionsHelper.CurrentOptions.DisableXboxLive = v, "DisableXboxLive");
            Apply(t.DisableGameBar, () => SystemTuningHelper.DisableGameBar(), () => SystemTuningHelper.EnableGameBar(),
                v => OptionsHelper.CurrentOptions.DisableGameBar = v, "DisableGameBar");
            Apply(t.DisableInsiderService, () => SystemTuningHelper.DisableInsiderService(), () => SystemTuningHelper.EnableInsiderService(),
                v => OptionsHelper.CurrentOptions.DisableInsiderService = v, "DisableInsiderService");
            Apply(t.DisableStoreUpdates, () => SystemTuningHelper.DisableStoreUpdates(), () => SystemTuningHelper.EnableStoreUpdates(),
                v => OptionsHelper.CurrentOptions.DisableStoreUpdates = v, "DisableStoreUpdates");
            Apply(t.DisableCloudClipboard, () => SystemTuningHelper.DisableCloudClipboard(), () => SystemTuningHelper.EnableCloudClipboard(),
                v => OptionsHelper.CurrentOptions.DisableCloudClipboard = v, "DisableCloudClipboard");
            Apply(t.RemoveCastToDevice, () => SystemTuningHelper.RemoveCastToDevice(), () => SystemTuningHelper.AddCastToDevice(),
                v => OptionsHelper.CurrentOptions.RemoveCastToDevice = v, "RemoveCastToDevice");
            Apply(t.DisableEdgeTelemetry, () => SystemTuningHelper.DisableEdgeTelemetry(), () => SystemTuningHelper.EnableEdgeTelemetry(),
                v => OptionsHelper.CurrentOptions.DisableEdgeTelemetry = v, "DisableEdgeTelemetry");
            Apply(t.DisableEdgeDiscoverBar, () => SystemTuningHelper.DisableEdgeDiscoverBar(), () => SystemTuningHelper.EnableEdgeDiscoverBar(),
                v => OptionsHelper.CurrentOptions.DisableEdgeDiscoverBar = v, "DisableEdgeDiscoverBar");
            Apply(t.RestoreClassicPhotoViewer, () => SystemTuningHelper.RestoreClassicPhotoViewer(), () => SystemTuningHelper.DisableClassicPhotoViewer(),
                v => OptionsHelper.CurrentOptions.RestoreClassicPhotoViewer = v, "RestoreClassicPhotoViewer");
            Apply(t.DisableNewsInterests, () => SystemTuningHelper.DisableNewsInterests(), () => SystemTuningHelper.EnableNewsInterests(),
                v => OptionsHelper.CurrentOptions.DisableNewsInterests = v, "DisableNewsInterests");
            Apply(t.HideTaskbarSearch, () => SystemTuningHelper.HideTaskbarSearch(), () => SystemTuningHelper.ShowTaskbarSearch(),
                v => OptionsHelper.CurrentOptions.HideTaskbarSearch = v, "HideTaskbarSearch");
            Apply(t.HideTaskbarWeather, () => SystemTuningHelper.HideTaskbarWeather(), () => SystemTuningHelper.ShowTaskbarWeather(),
                v => OptionsHelper.CurrentOptions.HideTaskbarWeather = v, "HideTaskbarWeather");
            Apply(t.DisableModernStandby, () => SystemTuningHelper.DisableModernStandby(), () => SystemTuningHelper.EnableModernStandby(),
                v => OptionsHelper.CurrentOptions.DisableModernStandby = v, "DisableModernStandby");
        }
        internal static void ProcessTweaksWindows11() {
            if (CurrentSilentConfig == null || CurrentSilentConfig.Tweaks == null) return;
            Tweaks t = CurrentSilentConfig.Tweaks;
            Apply(t.TaskbarToLeft, () => SystemTuningHelper.AlignTaskbarToLeft(), () => SystemTuningHelper.AlignTaskbarToCenter(),
                v => OptionsHelper.CurrentOptions.TaskbarToLeft = v, "TaskbarToLeft");
            Apply(t.DisableStickers, () => SystemTuningHelper.DisableStickers(), () => SystemTuningHelper.EnableStickers(),
                v => OptionsHelper.CurrentOptions.DisableStickers = v, "DisableStickers");
            Apply(t.CompactMode, () => SystemTuningHelper.EnableFilesCompactMode(), () => SystemTuningHelper.DisableFilesCompactMode(),
                v => OptionsHelper.CurrentOptions.CompactMode = v, "CompactMode");
            Apply(t.DisableSnapAssist, () => SystemTuningHelper.DisableSnapAssist(), () => SystemTuningHelper.EnableSnapAssist(),
                v => OptionsHelper.CurrentOptions.DisableSnapAssist = v, "DisableSnapAssist");
            Apply(t.DisableWidgets, () => SystemTuningHelper.DisableWidgets(), () => SystemTuningHelper.EnableWidgets(),
                v => OptionsHelper.CurrentOptions.DisableWidgets = v, "DisableWidgets");
            Apply(t.DisableChat, () => SystemTuningHelper.DisableChat(), () => SystemTuningHelper.EnableChat(),
                v => OptionsHelper.CurrentOptions.DisableChat = v, "DisableChat");
            Apply(t.DisableVirtualizationBasedTechnology, () => SystemTuningHelper.DisableVirtualizationBasedSecurity(), () => SystemTuningHelper.EnableVirtualizationBasedSecurity(),
                v => OptionsHelper.CurrentOptions.DisableVBS = v, "DisableVirtualizationBasedTechnology");
            Apply(t.ClassicMenu, () => SystemTuningHelper.DisableShowMoreOptions(), () => SystemTuningHelper.EnableShowMoreOptions(),
                v => OptionsHelper.CurrentOptions.ClassicMenu = v, "ClassicMenu");
            Apply(t.DisableTPMCheck, () => SystemTuningHelper.DisableTPMCheck(), () => SystemTuningHelper.EnableTPMCheck(),
                v => OptionsHelper.CurrentOptions.DisableTPMCheck = v, "DisableTPMCheck");
            Apply(t.DisableCoPilotAI, () => SystemTuningHelper.DisableCoPilotAI(), () => SystemTuningHelper.EnableCoPilotAI(),
                v => OptionsHelper.CurrentOptions.DisableCoPilotAI = v, "DisableCoPilotAI");
        }    }
}
