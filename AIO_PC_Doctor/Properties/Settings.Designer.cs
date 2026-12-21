namespace AIO_PC_Doctor.Properties
{
    // Application-settings holder. No settings are defined; user
    // options live in AIO_PC_Doctor.json (see OptionsHelper).
    internal sealed partial class Settings :
        global::System.Configuration.ApplicationSettingsBase
    {
        static readonly Settings DefaultInstance =
            (Settings)Synchronized(new Settings());

        public static Settings Default
        {
            get { return DefaultInstance; }
        }
    }
}
