using System;
using System.Collections.Generic;
using System.Drawing;

namespace AIO_PC_Doctor
{
    public enum ThemeMode { Dark = 0, Light = 1 }

    // Everything persisted to AIO_PC_Doctor.json. Property names are
    // the on-disk JSON keys: renaming one silently resets that setting
    // for existing users, so names and defaults must stay stable.
    // Tweak flags only record the last applied state; flipping a flag
    // here does not itself enable or disable the tweak.
    [Serializable]
    public sealed class Options
    {
        // Appearance
        public Color Theme { get; set; }
        public ThemeMode ThemeMode { get; set; } = ThemeMode.Light;
        public int ThemeDefaultVersion { get; set; }

        // General behaviour
        public string AppsFolder { get; set; }
        public bool EnableTray { get; set; }
        public bool AutoStart { get; set; }
        public string InternalDNS { get; set; }
        public bool UpdateOnLaunch { get; set; }

        // Tool kill-switches (troubleshooting)
        public bool DisableIndicium { get; set; }
        public bool DisableAppsTool { get; set; }
        public bool DisableHostsEditor { get; set; }
        public bool DisableUWPApps { get; set; }
        public bool DisableStartupTool { get; set; }
        public bool DisableCleaner { get; set; }
        public bool DisableIntegrator { get; set; }
        public bool DisablePinger { get; set; }

        // Language
        public LanguageCode LanguageCode { get; set; }

        // Tweak and feature state
        public bool EnablePerformanceTweaks { get; set; }
        public bool DisableNetworkThrottling { get; set; }
        public bool DisableSystemRestore { get; set; }
        public bool DisablePrintService { get; set; }
        public bool DisableMediaPlayerSharing { get; set; }
        public bool DisableErrorReporting { get; set; }
        public bool DisableHomeGroup { get; set; }
        public bool DisableSuperfetch { get; set; }
        public bool DisableTelemetryTasks { get; set; }
        public bool DisableDefenderTelemetry { get; set; }
        public bool DisableCompatibilityAssistant { get; set; }
        public bool DisableFaxService { get; set; }
        public bool DisableSmartScreen { get; set; }
        public bool DisableCloudClipboard { get; set; }
        public bool DisableStickyKeys { get; set; }
        public bool DisableHibernation { get; set; }
        public bool DisableSMB1 { get; set; }
        public bool DisableSMB2 { get; set; }
        public bool DisableNTFSTimeStamp { get; set; }
        public bool DisableSearch { get; set; }
        public bool EnableUtcTime { get; set; }
        public bool ShowAllTrayIcons { get; set; }
        public bool RemoveMenusDelay { get; set; }
        public bool DisableOffice2016Telemetry { get; set; }
        public bool DisableVisualStudioTelemetry { get; set; }
        public bool DisableFirefoxTemeletry { get; set; }
        public bool DisableChromeTelemetry { get; set; }
        public bool DisableNVIDIATelemetry { get; set; }
        public bool DisableEdgeDiscoverBar { get; set; }
        public bool DisableEdgeTelemetry { get; set; }
        public bool DisableOneDrive { get; set; }
        public bool EnableLegacyVolumeSlider { get; set; }
        public bool DisableQuickAccessHistory { get; set; }
        public bool DisableStartMenuAds { get; set; }
        public bool UninstallOneDrive { get; set; }
        public bool DisableMyPeople { get; set; }
        public bool DisableAutomaticUpdates { get; set; }
        public bool ExcludeDrivers { get; set; }
        public bool DisableTelemetryServices { get; set; }
        public bool DisablePrivacyOptions { get; set; }
        public bool DisableCortana { get; set; }
        public bool DisableSensorServices { get; set; }
        public bool DisableWindowsInk { get; set; }
        public bool DisableSpellingTyping { get; set; }
        public bool DisableXboxLive { get; set; }
        public bool DisableGameBar { get; set; }
        public bool DisableInsiderService { get; set; }
        public bool DisableStoreUpdates { get; set; }
        public bool EnableLongPaths { get; set; }
        public bool RemoveCastToDevice { get; set; }
        public bool EnableGamingMode { get; set; }
        public bool RestoreClassicPhotoViewer { get; set; }
        public bool DisableModernStandby { get; set; }
        public bool HideTaskbarWeather { get; set; }
        public bool HideTaskbarSearch { get; set; }
        public bool DisableNewsInterests { get; set; }
        public bool TaskbarToLeft { get; set; }
        public bool DisableSnapAssist { get; set; }
        public bool DisableWidgets { get; set; }
        public bool DisableChat { get; set; }
        public bool ClassicMenu { get; set; }
        public bool DisableTPMCheck { get; set; }
        public bool CompactMode { get; set; }
        public bool DisableStickers { get; set; }
        public bool DisableVBS { get; set; }
        public bool DisableCoPilotAI { get; set; }
        public bool DisableHPET { get; set; }
        public bool EnableLoginVerbose { get; set; }
        public bool EnableRegistryBackups { get; set; }
        public List<string> BlockedExtensions { get; set; } = new List<string>();
        public List<string> BlockedInterpreters { get; set; } = new List<string>();
        public List<string> BlockedLOLBins { get; set; } = new List<string>();
        public string BlockExtensionAction { get; set; } = "OpenWithNotepad";
        public string CisScoringProfile { get; set; } = "Windows11";
        public string ObserverPath { get; set; }
        public bool? ObserverCreated { get; set; }
        public bool? ObserverModified { get; set; }
        public bool? ObserverDeleted { get; set; }
        public bool? ObserverRenamed { get; set; }
        public bool? ObserverExclusionsEnabled { get; set; }
        public List<string> ObserverExclusions { get; set; }
    }
}
