using System;
using System.IO;
using System.Text;

namespace AIO_PC_Doctor {
    internal static class CoreHelper {
        // Portable data stays beside the executable. WebView2 uses a local user profile.
        internal readonly static bool PortableMode = DetectPortableMode();
        internal readonly static string CoreFolder = PortableMode
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data") + "\\"
            : CleanHelper.ProgramData + "\\AIO_PC_Doctor\\";
        internal readonly static string ReadyMadeMenusFolder = CoreFolder + "ReadyMadeMenus\\";
        internal readonly static string ScriptsFolder = CoreFolder + "Required\\";
        internal readonly static string ExtractedIconsFolder = CoreFolder + "ExtractedIcons\\";
        internal readonly static string FavIconsFolder = CoreFolder + "FavIcons\\";
        internal readonly static string StartupItemsBackupFolder = CoreFolder + "StartupBackup\\";

        static bool DetectPortableMode()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (string.IsNullOrWhiteSpace(baseDir)) return false;
                return File.Exists(Path.Combine(baseDir, "portable.txt"));
            }
            catch
            {
                // Never let portable detection break startup; fall back
                // to the standard ProgramData location.
                return false;
            }
        }

        readonly static string[] readyMadeMenusItems =
        {
            ReadyMadeMenusFolder + "DesktopShortcuts.reg",
            ReadyMadeMenusFolder + "SystemShortcuts.reg",
            ReadyMadeMenusFolder + "PowerMenu.reg",
            ReadyMadeMenusFolder + "SystemTools.reg",
            ReadyMadeMenusFolder + "WindowsApps.reg",
            ReadyMadeMenusFolder + "InstallTakeOwnership.reg",
            ReadyMadeMenusFolder + "RemoveTakeOwnership.reg"
        };

        readonly static string[] readyMadeMenusFiles =
        {
            Properties.Resources.DesktopShortcuts,
            Properties.Resources.SystemShortcuts,
            Properties.Resources.PowerMenu,
            Properties.Resources.SystemTools,
            Properties.Resources.WindowsApps,
            Properties.Resources.InstallTakeOwnership,
            Properties.Resources.RemoveTakeOwnership,
        };

        readonly static string[] scriptItems =
        {
            ScriptsFolder + "DisableOfficeTelemetryTasks.bat",
            ScriptsFolder + "DisableOfficeTelemetryTasks.reg",
            ScriptsFolder + "EnableOfficeTelemetryTasks.bat",
            ScriptsFolder + "EnableOfficeTelemetryTasks.reg",
            ScriptsFolder + "DisableTelemetryTasks.bat",
            ScriptsFolder + "EnableTelemetryTasks.bat",
            ScriptsFolder + "DisableXboxTasks.bat",
            ScriptsFolder + "EnableXboxTasks.bat",
            ScriptsFolder + "OneDrive_Uninstaller.cmd",
            ScriptsFolder + "GPEditEnablerInHome.bat",
            ScriptsFolder + "AddOpenWithCMD.reg",
            ScriptsFolder + "RestoreClassicPhotoViewer.reg",
            ScriptsFolder + "DisableClassicPhotoViewer.reg"
        };

        readonly static string[] scriptFiles =
        {
            Properties.Resources.DisableOfficeTelemetryTasks,
            Properties.Resources.DisableOfficeTelemetry,
            Properties.Resources.EnableOfficeTelemetryTasks,
            Properties.Resources.EnableOfficeTelemetry,
            Properties.Resources.DisableTelemetryTasks,
            Properties.Resources.EnableTelemetryTasks,
            Properties.Resources.DisableXboxTasks,
            Properties.Resources.EnableXboxTasks,
            Encoding.UTF8.GetString(Properties.Resources.OneDrive_Uninstaller),
            Properties.Resources.GPEditEnablerInHome,
            Properties.Resources.AddOpenWithCMD,
            Properties.Resources.RestoreClassicPhotoViewer,
            Properties.Resources.DisableClassicPhotoViewer
        };

        internal static void Deploy()
        {
            if (!Directory.Exists(CoreFolder))
            {
                Directory.CreateDirectory(CoreFolder);
            }
            if (!Directory.Exists(ReadyMadeMenusFolder))
            {
                Directory.CreateDirectory(ReadyMadeMenusFolder);
            }
            if (!Directory.Exists(ScriptsFolder))
            {
                Directory.CreateDirectory(ScriptsFolder);
            }
            if (!Directory.Exists(ExtractedIconsFolder))
            {
                Directory.CreateDirectory(ExtractedIconsFolder);
            }
            if (!Directory.Exists(FavIconsFolder))
            {
                Directory.CreateDirectory(FavIconsFolder);
            }
            if (!Directory.Exists(StartupItemsBackupFolder))
            {
                Directory.CreateDirectory(StartupItemsBackupFolder);
            }

            for (int i = 0; i < readyMadeMenusItems.Length; i++)
            {
                if (!File.Exists(readyMadeMenusItems[i])) File.WriteAllText(readyMadeMenusItems[i], readyMadeMenusFiles[i]);
            }

            for (int i = 0; i < scriptItems.Length; i++)
            {
                if (!File.Exists(scriptItems[i]))
                {
                    if (scriptItems[i].Contains("OneDrive"))
                    {
                        File.WriteAllBytes(scriptItems[i], Encoding.UTF8.GetBytes(scriptFiles[i]));
                    }
                    else
                    {
                        File.WriteAllText(scriptItems[i], scriptFiles[i]);
                    }
                }
            }
        }
    }
}
