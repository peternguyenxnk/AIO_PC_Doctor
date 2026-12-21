// Clean-room rewrite: portable-vs-installed data folder layout is an
// interoperability fact (existing user data must keep working); code is new.
using System;
using System.IO;
using System.Resources;
using System.Text;

namespace AIO_PC_Doctor {
    internal static class CoreHelper {
        // A portable.txt marker beside the executable keeps all data beside it;
        // otherwise data lives under ProgramData. WebView2 profile included.
        internal static readonly bool PortableMode = DetectPortableMode();
        internal static readonly string CoreFolder = PortableMode
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data") + "\\"
            : CleanHelper.ProgramData + "\\AIO_PC_Doctor\\";
        internal static readonly string ReadyMadeMenusFolder = CoreFolder + "ReadyMadeMenus\\";
        internal static readonly string ScriptsFolder = CoreFolder + "Required\\";
        internal static readonly string ExtractedIconsFolder = CoreFolder + "ExtractedIcons\\";
        internal static readonly string FavIconsFolder = CoreFolder + "FavIcons\\";
        internal static readonly string StartupItemsBackupFolder = CoreFolder + "StartupBackup\\";

        static bool DetectPortableMode() {
            try {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                return !string.IsNullOrWhiteSpace(baseDir)
                    && File.Exists(Path.Combine(baseDir, "portable.txt"));
            } catch { return false; }
        }

        // Helper scripts/menus shipped as embedded resources, materialised on
        // first run so the user can inspect exactly what will be executed.
        // Always refresh deployed payloads so upgrades replace stale scripts.
        // Resource names match file base names; a missing resource is logged
        // and skipped rather than crashing startup.
        static readonly string[] MenuFiles = {
            "DesktopShortcuts.reg", "SystemShortcuts.reg", "PowerMenu.reg",
            "SystemTools.reg", "WindowsApps.reg",
            "InstallTakeOwnership.reg", "RemoveTakeOwnership.reg",
        };
        static readonly string[] ScriptFiles = {
            "DisableOfficeTelemetryTasks.bat", "DisableOfficeTelemetryTasks.reg",
            "EnableOfficeTelemetryTasks.bat", "EnableOfficeTelemetryTasks.reg",
            "DisableTelemetryTasks.bat", "EnableTelemetryTasks.bat",
            "DisableXboxTasks.bat", "EnableXboxTasks.bat",
            "OneDrive_Uninstaller.cmd", "GPEditEnablerInHome.bat",
            "AddOpenWithCMD.reg", "RestoreClassicPhotoViewer.reg",
            "DisableClassicPhotoViewer.reg",
        };

        internal static void Deploy() {
            foreach (string folder in new[] { CoreFolder, ReadyMadeMenusFolder, ScriptsFolder,
                    ExtractedIconsFolder, FavIconsFolder, StartupItemsBackupFolder }) {
                try { Directory.CreateDirectory(folder); }
                catch (Exception ex) { Logger.LogError("CoreHelper.Deploy", ex.Message, ex.StackTrace); }
            }
            foreach (string file in MenuFiles) Materialise(ReadyMadeMenusFolder, file);
            foreach (string file in ScriptFiles) Materialise(ScriptsFolder, file);
        }

        static void Materialise(string folder, string fileName) {
            try {
                string target = Path.Combine(folder, fileName);
                string resourceName = Path.GetFileNameWithoutExtension(fileName);
                object content = null;
                try {
                    ResourceManager rm = new ResourceManager(
                        "AIO_PC_Doctor.Properties.Resources",
                        typeof(CoreHelper).Assembly);
                    content = rm.GetObject(resourceName);
                } catch { /* resource not present in this build */ }
                if (content is string) File.WriteAllText(target, (string)content, Encoding.UTF8);
                else if (content is byte[]) File.WriteAllBytes(target, (byte[])content);
                else Logger.LogError("CoreHelper.Deploy",
                    "Missing embedded resource: " + resourceName, string.Empty);
            } catch (Exception ex) { Logger.LogError("CoreHelper.Deploy", ex.Message, ex.StackTrace); }
        }
    }
}
