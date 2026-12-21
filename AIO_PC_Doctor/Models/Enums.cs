namespace AIO_PC_Doctor
{
    internal enum LogType { Information, Error }

    internal enum EventType { Modified, Renamed, Created, Deleted }

    internal enum WindowsVersion
    {
        Unsupported = 0,
        Windows7 = 7,
        Windows8 = 8,
        Windows10 = 10,
        Windows11 = 11
    }

    public enum StartupItemLocation
    {
        LMStartupFolder,
        CUStartupFolder,
        HKLM,
        HKLMWoW,
        HKCU
    }

    public enum StartupItemType { None, Run, RunOnce }

    internal enum MessageType { Error, Startup, Restart, Hosts, Integrator }

    internal enum DesktopItemType { Program, Folder, Link, File, Command }

    internal enum DesktopTypePosition { Top, Middle, Bottom }

    // SHEmptyRecycleBin flags (shell32). Values are the Win32 constants;
    // note NOCONFIRMATION and NOPROGRESSUI share bit 0x1 in the header.
    internal enum RecycleFlag : int
    {
        SHERB_NOCONFIRMATION = 0x00000001,
        SHERB_NOPROGRESSUI = 0x00000001,
        SHERB_NOSOUND = 0x00000004
    }

    public enum ToggleSwitchAlignment { Near, Center, Far }

    public enum ToggleSwitchButtonAlignment { Left, Center, Right }

    public enum RestartType { Normal, SafeMode }

    // Order is persisted in the settings file: never reorder or remove.
    public enum LanguageCode
    {
        EN, RU, EL, TR, DE, ES, PT, FR, IT, CN, CZ, TW, KO, PL, AR,
        KU, HU, RO, NL, UA, JA, FA, NE, BG, VN, UR, ID, HR
    }
}
