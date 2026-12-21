// Strongly-typed access to the embedded resources declared in
// Resources.resx.  Property names are the public contract used
// across the app; each one is a plain lookup by resource key.
// Text, bitmap and byte-array entries are grouped below;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace AIO_PC_Doctor.Properties {
    [GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "17.0.0.0")]
    [DebuggerNonUserCode]
    [CompilerGenerated]
    internal class Resources {
        private static ResourceManager resourceMan;
        private static CultureInfo resourceCulture;

        [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
        internal Resources()
        {
        }

        // Cached manager for the AIO_PC_Doctor.Properties.Resources
        // resource set embedded in this assembly.
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        internal static ResourceManager ResourceManager
        {
            get
            {
                if (resourceMan == null)
                {
                    resourceMan = new ResourceManager(
                        "AIO_PC_Doctor.Properties.Resources",
                        typeof(Resources).Assembly);
                }
                return resourceMan;
            }
        }

        // Culture override for lookups; null means the current UI
        // culture of the calling thread.
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        internal static CultureInfo Culture
        {
            get { return resourceCulture; }
            set { resourceCulture = value; }
        }

        private static string LookupText(string key)
        {
            return ResourceManager.GetString(key, resourceCulture);
        }

        private static Bitmap LookupBitmap(string key)
        {
            return (Bitmap)ResourceManager.GetObject(key, resourceCulture);
        }

        private static byte[] LookupBytes(string key)
        {
            return (byte[])ResourceManager.GetObject(key, resourceCulture);
        }

        // ---- Text resources (scripts, registry snippets, i18n) ----
        internal static string AddOpenWithCMD { get { return LookupText("AddOpenWithCMD"); } }
        internal static string AR { get { return LookupText("AR"); } }
        internal static string BG { get { return LookupText("BG"); } }
        internal static string CN { get { return LookupText("CN"); } }
        internal static string CZ { get { return LookupText("CZ"); } }
        internal static string DE { get { return LookupText("DE"); } }
        internal static string DesktopShortcuts { get { return LookupText("DesktopShortcuts"); } }
        internal static string DisableClassicPhotoViewer { get { return LookupText("DisableClassicPhotoViewer"); } }
        internal static string DisableOfficeTelemetry { get { return LookupText("DisableOfficeTelemetry"); } }
        internal static string DisableOfficeTelemetryTasks { get { return LookupText("DisableOfficeTelemetryTasks"); } }
        internal static string DisableTelemetryTasks { get { return LookupText("DisableTelemetryTasks"); } }
        internal static string DisableXboxTasks { get { return LookupText("DisableXboxTasks"); } }
        internal static string EL { get { return LookupText("EL"); } }
        internal static string EN { get { return LookupText("EN"); } }
        internal static string EnableOfficeTelemetry { get { return LookupText("EnableOfficeTelemetry"); } }
        internal static string EnableOfficeTelemetryTasks { get { return LookupText("EnableOfficeTelemetryTasks"); } }
        internal static string EnableTelemetryTasks { get { return LookupText("EnableTelemetryTasks"); } }
        internal static string EnableXboxTasks { get { return LookupText("EnableXboxTasks"); } }
        internal static string ES { get { return LookupText("ES"); } }
        internal static string FA { get { return LookupText("FA"); } }
        internal static string FR { get { return LookupText("FR"); } }
        internal static string GPEditEnablerInHome { get { return LookupText("GPEditEnablerInHome"); } }
        internal static string HR { get { return LookupText("HR"); } }
        internal static string HU { get { return LookupText("HU"); } }
        internal static string ID { get { return LookupText("ID"); } }
        internal static string InstallTakeOwnership { get { return LookupText("InstallTakeOwnership"); } }
        internal static string IT { get { return LookupText("IT"); } }
        internal static string JA { get { return LookupText("JA"); } }
        internal static string KO { get { return LookupText("KO"); } }
        internal static string KU { get { return LookupText("KU"); } }
        internal static string NE { get { return LookupText("NE"); } }
        internal static string NL { get { return LookupText("NL"); } }
        internal static string PL { get { return LookupText("PL"); } }
        internal static string PowerMenu { get { return LookupText("PowerMenu"); } }
        internal static string PT { get { return LookupText("PT"); } }
        internal static string RemoveTakeOwnership { get { return LookupText("RemoveTakeOwnership"); } }
        internal static string RestoreClassicPhotoViewer { get { return LookupText("RestoreClassicPhotoViewer"); } }
        internal static string RO { get { return LookupText("RO"); } }
        internal static string RU { get { return LookupText("RU"); } }
        internal static string SystemShortcuts { get { return LookupText("SystemShortcuts"); } }
        internal static string SystemTools { get { return LookupText("SystemTools"); } }
        internal static string TR { get { return LookupText("TR"); } }
        internal static string TW { get { return LookupText("TW"); } }
        internal static string UA { get { return LookupText("UA"); } }
        internal static string UR { get { return LookupText("UR"); } }
        internal static string VN { get { return LookupText("VN"); } }
        internal static string WindowsApps { get { return LookupText("WindowsApps"); } }

        // ---- Bitmap resources (flags and logo) ----
        internal static Bitmap brazil { get { return LookupBitmap("brazil"); } }
        internal static Bitmap bulgaria { get { return LookupBitmap("bulgaria"); } }
        internal static Bitmap china { get { return LookupBitmap("china"); } }
        internal static Bitmap croatia { get { return LookupBitmap("croatia"); } }
        internal static Bitmap czech { get { return LookupBitmap("czech"); } }
        internal static Bitmap dutch { get { return LookupBitmap("dutch"); } }
        internal static Bitmap egypt { get { return LookupBitmap("egypt"); } }
        internal static Bitmap france { get { return LookupBitmap("france"); } }
        internal static Bitmap germany { get { return LookupBitmap("germany"); } }
        internal static Bitmap greece { get { return LookupBitmap("greece"); } }
        internal static Bitmap hungary { get { return LookupBitmap("hungary"); } }
        internal static Bitmap indonesia { get { return LookupBitmap("indonesia"); } }
        internal static Bitmap iran { get { return LookupBitmap("iran"); } }
        internal static Bitmap italy { get { return LookupBitmap("italy"); } }
        internal static Bitmap japan { get { return LookupBitmap("japan"); } }
        internal static Bitmap korea { get { return LookupBitmap("korea"); } }
        internal static Bitmap kurdish { get { return LookupBitmap("kurdish"); } }
        internal static Bitmap logo { get { return LookupBitmap("logo"); } }
        internal static Bitmap nepal { get { return LookupBitmap("nepal"); } }
        internal static Bitmap pakistan { get { return LookupBitmap("pakistan"); } }
        internal static Bitmap poland { get { return LookupBitmap("poland"); } }
        internal static Bitmap romania { get { return LookupBitmap("romania"); } }
        internal static Bitmap russia { get { return LookupBitmap("russia"); } }
        internal static Bitmap spain { get { return LookupBitmap("spain"); } }
        internal static Bitmap taiwan { get { return LookupBitmap("taiwan"); } }
        internal static Bitmap turkey { get { return LookupBitmap("turkey"); } }
        internal static Bitmap ukraine { get { return LookupBitmap("ukraine"); } }
        internal static Bitmap united_kingdom { get { return LookupBitmap("united_kingdom"); } }
        internal static Bitmap vietnam { get { return LookupBitmap("vietnam"); } }

        // ---- Byte-array resources ----
        internal static byte[] hosts { get { return LookupBytes("hosts"); } }
        internal static byte[] OneDrive_Uninstaller { get { return LookupBytes("OneDrive_Uninstaller"); } }
    }
}
