using Microsoft.Win32;
using System;
using System.IO;

namespace AIO_PC_Doctor
{
    // One program that starts with Windows, from a Run key or a
    // Startup folder. Remove/Locate are overridden per source.
    internal class StartupItem
    {
        internal string Name { get; set; }
        internal string FileLocation { get; set; }
        internal StartupItemLocation RegistryLocation { get; set; }
        internal StartupItemType StartupType { get; set; }

        // True when Windows tracks an enabled/disabled state for this
        // item (Windows 8+, non-RunOnce). See StartupApproval.
        internal bool CanToggle { get; set; }
        internal bool Enabled { get; set; } = true;

        internal virtual void Remove() { }
        internal virtual void LocateFile() { }
        internal virtual void LocateKey() { }

        public override string ToString()
        {
            return RegistryLocation == StartupItemLocation.LMStartupFolder
                ? RegistryLocation.ToString()
                : RegistryLocation + ":" + StartupType;
        }
    }

    internal sealed class FolderStartupItem : StartupItem
    {
        internal string Shortcut { get; set; }

        internal override void Remove()
        {
            try
            {
                if (File.Exists(Shortcut)) File.Delete(Shortcut);
            }
            catch (Exception ex)
            {
                Logger.LogError("FolderStartupItem.Remove", ex.Message, ex.StackTrace);
            }
        }

        internal override void LocateFile()
        {
            try { Utilities.FindFile(FileLocation); }
            catch (Exception ex)
            {
                Logger.LogError("FolderStartupItem.LocateFile", ex.Message, ex.StackTrace);
            }
        }
    }

    internal sealed class RegistryStartupItem : StartupItem
    {
        internal RegistryHive Hive { get; set; }
        internal string RegistrySubKey { get; set; }

        RegistryKey RootKey()
        {
            if (Hive == RegistryHive.LocalMachine) return Registry.LocalMachine;
            if (Hive == RegistryHive.CurrentUser) return Registry.CurrentUser;
            return null;
        }

        internal override void LocateKey()
        {
            try
            {
                RegistryKey root = RootKey();
                if (root == null || string.IsNullOrEmpty(RegistrySubKey)) return;
                Utilities.FindKeyInRegistry(root.Name + "\\" + RegistrySubKey);
            }
            catch (Exception ex)
            {
                Logger.LogError("RegistryStartupItem.LocateKey", ex.Message, ex.StackTrace);
            }
        }

        internal override void Remove()
        {
            try
            {
                RegistryKey root = RootKey();
                if (root == null || string.IsNullOrEmpty(RegistrySubKey)) return;
                using (RegistryKey key = root.OpenSubKey(RegistrySubKey, true))
                {
                    if (key != null) key.DeleteValue(Name, false);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("RegistryStartupItem.Remove", ex.Message, ex.StackTrace);
            }
        }

        internal override void LocateFile()
        {
            try { Utilities.FindFile(SanitizePath(FileLocation)); }
            catch (Exception ex)
            {
                Logger.LogError("RegistryStartupItem.LocateFile", ex.Message, ex.StackTrace);
            }
        }

        // Run values look like:  "C:\path\app.exe" /switch
        // Keep only the executable part for Explorer highlighting.
        internal string SanitizePath(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            string path = s.Replace("\"", string.Empty).Trim();

            int exeEnd = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeEnd >= 0) return path.Substring(0, exeEnd + 4).Trim();

            // No .exe: drop trailing switches after the first slash
            // that is not part of a drive/UNC prefix.
            int slash = path.LastIndexOf('/');
            if (slash > 2) path = path.Substring(0, slash);
            return path.Trim();
        }
    }
}
