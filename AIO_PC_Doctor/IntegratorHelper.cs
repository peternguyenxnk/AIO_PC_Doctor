// Clean-room rewrite from documented Windows shell registration:
//  - Desktop background verbs: HKCR\DesktopBackground\Shell\<name>\command
//  - Run-dialog keywords: HKLM\...\App Paths\<keyword>.exe
//  - Take Ownership / Open CMD here: standard shell\runas and Directory verbs
// Writing the verbs directly (instead of importing .reg files) keeps every
// change previewable and removable. Signatures preserved for the UI.
// Product remains GPL-3.0 until overall provenance is proven clean.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    public static class IntegratorHelper {
        internal static string FolderDefaultIcon = @"%systemroot%\system32\imageres.dll,-112";
        const string DesktopShell = @"DesktopBackground\Shell";
        const string AppPaths = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths";
        static readonly string[] BuiltInDesktopItems = { "Gadgets", "Display", "Personalize" };

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SendNotifyMessage(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam);
        static readonly IntPtr HwndBroadcast = new IntPtr(0xffff);
        const uint WmSettingChange = 0x001A;

        static string Quote(string path) {
            if (string.IsNullOrEmpty(path)) return path;
            path = path.Trim().Trim('"');
            return "\"" + path + "\"";
        }
        static void SetVerb(string keyPath, string label, string command, string icon,
                string position, bool extended) {
            UndoJournal.Capture("HKCR", keyPath, "");
            TweakEngine.WriteValue("HKCR", keyPath, "", label, "String");
            if (!string.IsNullOrEmpty(icon))
                TweakEngine.WriteValue("HKCR", keyPath, "Icon", icon, "ExpandString");
            if (!string.IsNullOrEmpty(position))
                TweakEngine.WriteValue("HKCR", keyPath, "Position", position, "String");
            if (extended)
                TweakEngine.WriteValue("HKCR", keyPath, "Extended", "", "String");
            TweakEngine.WriteValue("HKCR", keyPath + @"\command", "", command, "ExpandString");
        }
        static void DeleteVerb(string keyPath) {
            try {
                using (RegistryKey root = TweakEngine.OpenHive("HKCR", true))
                    if (root != null) root.DeleteSubKeyTree(keyPath, false);
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.DeleteVerb", ex.Message, ex.StackTrace); }
        }
        static bool VerbExists(string keyPath) {
            try {
                using (RegistryKey root = TweakEngine.OpenHive("HKCR", false))
                using (RegistryKey key = root.OpenSubKey(keyPath, false))
                    return key != null;
            } catch { return false; }
        }

        // ---------- Run-dialog custom commands (App Paths) ----------
        internal static void CreateCustomCommand(string file, string keyword) {
            try {
                string name = keyword.Trim();
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name += ".exe";
                string path = AppPaths + "\\" + name;
                UndoJournal.Capture("HKLM", path, "");
                TweakEngine.WriteValue("HKLM", path, "", file, "String");
                string folder = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(folder))
                    TweakEngine.WriteValue("HKLM", path, "Path", folder + "\\", "String");
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.CreateCustomCommand", ex.Message, ex.StackTrace); }
        }
        internal static List<string> GetCustomCommands() {
            List<string> commands = new List<string>();
            try {
                using (RegistryKey root = TweakEngine.OpenHive("HKLM", false))
                using (RegistryKey key = root.OpenSubKey(AppPaths, false)) {
                    if (key == null) return commands;
                    foreach (string name in key.GetSubKeyNames()) {
                        // Only entries pointing at an existing file are ours to list;
                        // Windows ships many App Paths entries of its own.
                        object target = TweakEngine.ReadValue("HKLM", AppPaths + "\\" + name, "");
                        if (target != null && File.Exists(target.ToString().Trim('"')))
                            commands.Add(name);
                    }
                }
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.GetCustomCommands", ex.Message, ex.StackTrace); }
            return commands;
        }
        internal static void DeleteCustomCommand(string command) {
            try {
                string name = command.Trim();
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name += ".exe";
                using (RegistryKey root = TweakEngine.OpenHive("HKLM", true))
                    if (root != null) root.DeleteSubKeyTree(AppPaths + "\\" + name, false);
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.DeleteCustomCommand", ex.Message, ex.StackTrace); }
        }

        // ---------- Desktop context-menu items ----------
        static void CreateDefaultCommand(string itemName) {
            // A placeholder verb the UI fills in via AddItem.
            TweakEngine.WriteValue("HKCR", DesktopShell + "\\" + itemName, "", itemName, "String");
            TweakEngine.WriteValue("HKCR", DesktopShell + "\\" + itemName + @"\command", "", "", "String");
        }
        internal static List<string> GetDesktopItems() {
            List<string> items = new List<string>();
            try {
                using (RegistryKey root = TweakEngine.OpenHive("HKCR", false))
                using (RegistryKey key = root.OpenSubKey(DesktopShell, false)) {
                    if (key == null) return items;
                    foreach (string name in key.GetSubKeyNames()) {
                        bool builtIn = false;
                        foreach (string b in BuiltInDesktopItems)
                            if (string.Equals(b, name, StringComparison.OrdinalIgnoreCase)) builtIn = true;
                        if (!builtIn) items.Add(name);
                    }
                }
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.GetDesktopItems", ex.Message, ex.StackTrace); }
            return items;
        }
        internal static bool DesktopItemExists(string name) { return VerbExists(DesktopShell + "\\" + name); }
        internal static void RemoveItem(string name) {
            try { DeleteVerb(DesktopShell + "\\" + name); }
            catch (Exception ex) { Logger.LogError("Integrator.RemoveItem", ex.Message, ex.StackTrace); }
        }
        internal static void RemoveAllItems(List<string> items) {
            try { foreach (string item in items) RemoveItem(item); }
            catch (Exception ex) { Logger.LogError("Integrator.RemoveAllItems", ex.Message, ex.StackTrace); }
        }
        internal static void AddItem(string name, string item, string icon,
                DesktopTypePosition position, bool shift, DesktopItemType type) {
            try {
                if (!DesktopItemExists(name)) CreateDefaultCommand(name);
                string command;
                switch (type) {
                    case DesktopItemType.Folder:
                        command = "explorer.exe " + Quote(item);
                        if (string.IsNullOrEmpty(icon)) icon = FolderDefaultIcon;
                        break;
                    case DesktopItemType.Link:
                        command = "explorer.exe " + Quote(item);
                        break;
                    case DesktopItemType.Command:
                        command = item;
                        break;
                    default: // Program / File
                        command = Quote(item);
                        break;
                }
                SetVerb(DesktopShell + "\\" + name, name, command, icon,
                    position.ToString(), shift);
            } catch (Exception ex) { Logger.LogError("IntegratorHelper.AddItem", ex.Message, ex.StackTrace); }
        }

        // ---------- icons ----------
        internal static string ExtractIconFromExecutable(string itemName, string fileName) {
            try {
                Directory.CreateDirectory(CoreHelper.ExtractedIconsFolder);
                string target = Path.Combine(CoreHelper.ExtractedIconsFolder,
                    Utilities.SanitizeFileFolderName(itemName) + ".ico");
                using (Icon icon = Icon.ExtractAssociatedIcon(fileName))
                using (FileStream stream = new FileStream(target, FileMode.Create))
                    icon.Save(stream);
                return target;
            } catch (Exception ex) {
                Logger.LogError("IntegratorHelper.ExtractIconFromExecutable", ex.Message, ex.StackTrace);
                return string.Empty;
            }
        }
        internal static string DownloadFavicon(string link, string name) {
            try {
                string url = link.Trim();
                if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    url = "http://" + url;
                Uri uri = new Uri(url);
                string favicon = uri.Scheme + "://" + uri.Host + "/favicon.ico";
                Directory.CreateDirectory(CoreHelper.FavIconsFolder);
                string target = Path.Combine(CoreHelper.FavIconsFolder,
                    Utilities.SanitizeFileFolderName(name) + ".ico");
                using (WebClient client = new WebClient())
                    client.DownloadFile(favicon, target);
                return target;
            } catch (Exception ex) {
                Logger.LogError("Integrator.DownloadFavicon", ex.Message, ex.StackTrace);
                return string.Empty;
            }
        }

        // ---------- Open CMD here / Take Ownership ----------
        static readonly string[] CmdHereKeys = {
            @"Directory\shell\OpenWithCMD",
            @"Directory\Background\shell\OpenWithCMD",
            @"Drive\shell\OpenWithCMD",
        };
        internal static bool OpenWithCMDExists() { return VerbExists(CmdHereKeys[0]); }
        internal static void InstallOpenWithCMD() {
            foreach (string key in CmdHereKeys)
                SetVerb(key, "Open Command Prompt here",
                    @"cmd.exe /s /k pushd ""%V""", @"%SystemRoot%\System32\cmd.exe", null, false);
        }
        internal static void DeleteOpenWithCMD() {
            foreach (string key in CmdHereKeys) DeleteVerb(key);
        }

        // takeown + icacls are the documented ownership tools; the verb is
        // registered for files (*), folders and drives, elevated via runas.
        static readonly string[] OwnershipKeys = {
            @"*\shell\runas", @"Directory\shell\runas", @"Drive\shell\runas",
        };
        internal static bool TakeOwnershipExists() {
            try {
                object label = TweakEngine.ReadValue("HKCR", OwnershipKeys[0], "");
                return label != null && label.ToString().IndexOf("Take Ownership",
                    StringComparison.OrdinalIgnoreCase) >= 0;
            } catch (Exception ex) {
                Logger.LogError("Integrator.TakeOwnershipExists", ex.Message, ex.StackTrace);
                return false;
            }
        }
        internal static void InstallTakeOwnership(bool remove) {
            try {
                if (remove) {
                    foreach (string key in OwnershipKeys) DeleteVerb(key);
                } else {
                    foreach (string key in OwnershipKeys) {
                        string target = key.StartsWith("*") ? "\"%1\"" : "\"%1\"";
                        string command = "cmd.exe /c takeown /f " + target
                            + " && icacls " + target + " /grant administrators:F";
                        SetVerb(key, "Take Ownership", command,
                            @"%SystemRoot%\System32\imageres.dll,-5325", null, false);
                        TweakEngine.WriteValue("HKCR", key, "HasLUAShield", "", "String");
                        TweakEngine.WriteValue("HKCR", key, "NoWorkingDirectory", "", "String");
                    }
                }
                SendNotifyMessage(HwndBroadcast, WmSettingChange, UIntPtr.Zero, "ShellState");
            } catch (Exception ex) { Logger.LogError("Integrator.TakeOwnership", ex.Message, ex.StackTrace); }
        }

        // ---------- system PATH ----------
        const string EnvironmentKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";
        internal static string[] GetPathSystemVariables() {
            try {
                object value = TweakEngine.ReadValue("HKLM", EnvironmentKey, "Path");
                if (value == null) return new string[0];
                return value.ToString().Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            } catch (Exception ex) {
                Logger.LogError("Integrator.GetPathSystemVariables", ex.Message, ex.StackTrace);
                return new string[0];
            }
        }
        internal static void UpdatePathSystemVariables(string[] newValues) {
            try {
                UndoJournal.Capture("HKLM", EnvironmentKey, "Path");
                TweakEngine.WriteValue("HKLM", EnvironmentKey, "Path",
                    string.Join(";", newValues), "ExpandString");
                ApplyPathSystemVariables();
            } catch (Exception ex) { Logger.LogError("Integrator.UpdatePathSystemVariables", ex.Message, ex.StackTrace); }
        }
        internal static void ApplyPathSystemVariables() {
            // Tell Explorer/other processes the environment changed.
            SendNotifyMessage(HwndBroadcast, WmSettingChange, UIntPtr.Zero, "Environment");
        }
    }
}
