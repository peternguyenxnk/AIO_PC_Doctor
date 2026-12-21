// Clean-room rewrite: property names are the silent-config JSON schema
// (existing config files must keep parsing); structure/code are new.
namespace AIO_PC_Doctor {
    public sealed class SilentConfig {
        public int WindowsVersion { get; set; };
        public PostAction PostAction { get; set; };
        public Cleaner Cleaner { get; set; };
        public Pinger Pinger { get; set; };
        public ProcessControl ProcessControl { get; set; };
        public HostsEditor HostsEditor { get; set; };
        public RegistryFix RegistryFix { get; set; };
        public Integrator Integrator { get; set; };
        public Tweaks Tweaks { get; set; };
        public AdvancedTweaks AdvancedTweaks { get; set; };
    }
    public sealed class AdvancedTweaks {
        public bool? DisableHPET { get; set; };
        public bool? EnableLoginVerbose { get; set; };
        public bool? UnlockAllCores { get; set; };
        public bool? EnableRegistryBackups { get; set; };
        public SvchostProcessSplitting SvchostProcessSplitting { get; set; };
    }
    public sealed class Cleaner {
        public bool? TempFiles { get; set; };
        public bool? BsodDumps { get; set; };
        public bool? ErrorReports { get; set; };
        public bool? RecycleBin { get; set; };
        public BaseBrowser GoogleChrome { get; set; };
        public BaseBrowser MozillaFirefox { get; set; };
        public BaseBrowser MicrosoftEdge { get; set; };
        public BaseBrowser BraveBrowser { get; set; };
        public bool? InternetExplorer { get; set; };
    }
    public sealed class BaseBrowser {
        public bool? Cache { get; set; };
        public bool? Cookies { get; set; };
        public bool? History { get; set; };
        public bool? Session { get; set; };
        public bool? Passwords { get; set; };
    }
    public sealed class HostsEditor {
        public string[] Block { get; set; };
        public string[] Remove { get; set; };
        public AddHostsEntry[] Add { get; set; };
        public bool? IncludeWwwCname { get; set; };
    }
    public sealed class AddHostsEntry {
        public string Domain { get; set; };
        public string IpAddress { get; set; };
    }
    public sealed class Integrator {
        public bool? TakeOwnership { get; set; };
        public bool? OpenWithCmd { get; set; };
    }
    public sealed class Pinger {
        public string SetDns { get; set; };
        public bool? FlushDnsCache { get; set; };
        public string[] CustomDNSv4 { get; set; };
        public string[] CustomDNSv6 { get; set; };
    }
    public sealed class PostAction {
        public bool? Restart { get; set; };
        public string RestartType { get; set; };
    }
    public sealed class ProcessControl {
        public string[] Prevent { get; set; };
        public string[] Allow { get; set; };
        public string[] BlockExtensions { get; set; };
        public BlockExtensionAction BlockExtensionAction { get; set; } = BlockExtensionAction.OpenWithNotepad;
    }
    public sealed class RegistryFix {
        public bool? TaskManager { get; set; };
        public bool? CommandPrompt { get; set; };
        public bool? ControlPanel { get; set; };
        public bool? FolderOptions { get; set; };
        public bool? RunDialog { get; set; };
        public bool? RightClickMenu { get; set; };
        public bool? WindowsFirewall { get; set; };
        public bool? RegistryEditor { get; set; };
    }
    public sealed class SvchostProcessSplitting {
        public bool? Disable { get; set; };
        public int? Ram { get; set; };
    }
    public sealed class Tweaks {
        public bool? EnablePerformanceTweaks { get; set; };
        public bool? DisableNetworkThrottling { get; set; };
        public bool? DisableSystemRestore { get; set; };
        public bool? DisablePrintService { get; set; };
        public bool? DisableMediaPlayerSharing { get; set; };
        public bool? DisableErrorReporting { get; set; };
        public bool? DisableHomeGroup { get; set; };
        public bool? DisableSuperfetch { get; set; };
        public bool? DisableTelemetryTasks { get; set; };
        public bool? DisableDefenderTelemetry { get; set; };
        public bool? DisableCompatibilityAssistant { get; set; };
        public bool? DisableFaxService { get; set; };
        public bool? DisableSmartScreen { get; set; };
        public bool? DisableCloudClipboard { get; set; };
        public bool? DisableStickyKeys { get; set; };
        public bool? DisableHibernation { get; set; };
        public bool? DisableSMB1 { get; set; };
        public bool? DisableSMB2 { get; set; };
        public bool? DisableNTFSTimeStamp { get; set; };
        public bool? DisableSearch { get; set; };
        public bool? EnableUtcTime { get; set; };
        public bool? ShowAllTrayIcons { get; set; };
        public bool? RemoveMenusDelay { get; set; };
        public bool? DisableOffice2016Telemetry { get; set; };
        public bool? DisableVisualStudioTelemetry { get; set; };
        public bool? DisableFirefoxTemeletry { get; set; };
        public bool? DisableChromeTelemetry { get; set; };
        public bool? DisableNVIDIATelemetry { get; set; };
        public bool? DisableEdgeDiscoverBar { get; set; };
        public bool? DisableEdgeTelemetry { get; set; };
        public bool? EnableLegacyVolumeSlider { get; set; };
        public bool? DisableQuickAccessHistory { get; set; };
        public bool? DisableStartMenuAds { get; set; };
        public bool? UninstallOneDrive { get; set; };
        public bool? DisableMyPeople { get; set; };
        public bool? DisableAutomaticUpdates { get; set; };
        public bool? ExcludeDrivers { get; set; };
        public bool? DisableTelemetryServices { get; set; };
        public bool? DisablePrivacyOptions { get; set; };
        public bool? DisableCortana { get; set; };
        public bool? DisableSensorServices { get; set; };
        public bool? DisableWindowsInk { get; set; };
        public bool? DisableSpellingTyping { get; set; };
        public bool? DisableXboxLive { get; set; };
        public bool? DisableGameBar { get; set; };
        public bool? DisableInsiderService { get; set; };
        public bool? DisableStoreUpdates { get; set; };
        public bool? EnableLongPaths { get; set; };
        public bool? RemoveCastToDevice { get; set; };
        public bool? EnableGamingMode { get; set; };
        public bool? RestoreClassicPhotoViewer { get; set; };
        public bool? DisableModernStandby { get; set; };
        public bool? HideTaskbarWeather { get; set; };
        public bool? HideTaskbarSearch { get; set; };
        public bool? DisableNewsInterests { get; set; };
        public bool? DisableOneDrive { get; set; };
        public bool? TaskbarToLeft { get; set; };
        public bool? DisableSnapAssist { get; set; };
        public bool? DisableWidgets { get; set; };
        public bool? DisableChat { get; set; };
        public bool? ClassicMenu { get; set; };
        public bool? DisableTPMCheck { get; set; };
        public bool? CompactMode { get; set; };
        public bool? DisableStickers { get; set; };
        public bool? DisableVirtualizationBasedTechnology { get; set; };
        public bool? DisableCoPilotAI { get; set; };
    }
    public enum BlockExtensionAction { OpenWithNotepad, OpenWithBlocker, DenyExecute, RunInSandbox }
}
