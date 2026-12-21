using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;

namespace AIO_PC_Doctor
{
    // Collects everything that starts with Windows: Run/RunOnce keys
    // (HKLM, HKLM Wow6432Node, HKCU) and both Startup folders.
    internal static class StartupHelper
    {
        internal static readonly string LocalMachineRun =
            @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static readonly string LocalMachineRunOnce =
            @"Software\Microsoft\Windows\CurrentVersion\RunOnce";
        internal static readonly string LocalMachineRunWoW =
            @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Run";
        internal static readonly string LocalMachineRunOnceWow =
            @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\RunOnce";
        internal static readonly string CurrentUserRun =
            @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static readonly string CurrentUserRunOnce =
            @"Software\Microsoft\Windows\CurrentVersion\RunOnce";

        internal static readonly string LocalMachineStartupFolder =
            CleanHelper.ProgramData + @"\Microsoft\Windows\Start Menu\Programs\Startup";
        internal static readonly string CurrentUserStartupFolder =
            CleanHelper.ProfileAppDataRoaming + @"\Microsoft\Windows\Start Menu\Programs\Startup";

        internal static List<StartupItem> GetStartupItems()
        {
            List<StartupItem> items = new List<StartupItem>();

            AddRegistryItems(items, StartupItemLocation.HKLM, StartupItemType.Run);
            AddRegistryItems(items, StartupItemLocation.HKLM, StartupItemType.RunOnce);
            AddRegistryItems(items, StartupItemLocation.HKCU, StartupItemType.Run);
            AddRegistryItems(items, StartupItemLocation.HKCU, StartupItemType.RunOnce);
            if (Environment.Is64BitOperatingSystem)
            {
                AddRegistryItems(items, StartupItemLocation.HKLMWoW, StartupItemType.Run);
                AddRegistryItems(items, StartupItemLocation.HKLMWoW, StartupItemType.RunOnce);
            }

            AddFolderItems(items, CurrentUserStartupFolder, StartupItemLocation.CUStartupFolder);
            AddFolderItems(items, LocalMachineStartupFolder, StartupItemLocation.LMStartupFolder);

            foreach (StartupItem item in items) StartupApproval.Refresh(item);
            return items;
        }

        static string KeyPathFor(StartupItemLocation location, StartupItemType type)
        {
            bool once = type == StartupItemType.RunOnce;
            switch (location)
            {
                case StartupItemLocation.HKLM:
                    return once ? LocalMachineRunOnce : LocalMachineRun;
                case StartupItemLocation.HKLMWoW:
                    return once ? LocalMachineRunOnceWow : LocalMachineRunWoW;
                case StartupItemLocation.HKCU:
                    return once ? CurrentUserRunOnce : CurrentUserRun;
                default:
                    return null;
            }
        }

        static void AddRegistryItems(List<StartupItem> items,
            StartupItemLocation location, StartupItemType type)
        {
            string keyPath = KeyPathFor(location, type);
            if (keyPath == null) return;
            RegistryKey hive = location == StartupItemLocation.HKCU
                ? Registry.CurrentUser : Registry.LocalMachine;

            try
            {
                using (RegistryKey key = hive.OpenSubKey(keyPath, false))
                {
                    if (key == null) return;
                    foreach (string name in key.GetValueNames())
                    {
                        try
                        {
                            items.Add(new RegistryStartupItem
                            {
                                Name = name,
                                FileLocation = Convert.ToString(key.GetValue(name)),
                                Hive = location == StartupItemLocation.HKCU
                                    ? RegistryHive.CurrentUser
                                    : RegistryHive.LocalMachine,
                                RegistrySubKey = keyPath,
                                RegistryLocation = location,
                                StartupType = type
                            });
                        }
                        catch (Exception ex)
                        {
                            Logger.LogError("Utilities.GetRegistryStartupItemsHelper",
                                ex.Message, ex.StackTrace);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Utilities.GetRegistryStartupItemsHelper",
                    ex.Message, ex.StackTrace);
            }
        }

        static void AddFolderItems(List<StartupItem> items, string folder,
            StartupItemLocation origin)
        {
            if (!Directory.Exists(folder)) return;

            List<string> programs = new List<string>();
            List<string> shortcuts = new List<string>();
            try
            {
                foreach (string file in Directory.EnumerateFiles(
                    folder, "*", SearchOption.AllDirectories))
                {
                    string extension = Path.GetExtension(file);
                    if (extension == ".exe" || extension == ".bat" || extension == ".cmd")
                        programs.Add(file);
                    else if (string.Equals(extension, ".lnk", StringComparison.OrdinalIgnoreCase))
                        shortcuts.Add(file);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("StartupHelper.GetFolderStartupItems",
                    ex.Message, ex.StackTrace);
            }

            foreach (string file in programs)
                AddFolderItem(items, file, file, origin);
            foreach (string shortcut in shortcuts)
            {
                string target = null;
                try { target = Utilities.GetShortcutTargetFile(shortcut); }
                catch (Exception ex)
                {
                    Logger.LogError("Utilities.GetFolderStartupItemsHelper",
                        ex.Message, ex.StackTrace);
                }
                AddFolderItem(items, shortcut, target, origin);
            }
        }

        static void AddFolderItem(List<StartupItem> items, string shortcut,
            string target, StartupItemLocation origin)
        {
            try
            {
                items.Add(new FolderStartupItem
                {
                    Name = Path.GetFileNameWithoutExtension(shortcut),
                    FileLocation = target,
                    Shortcut = shortcut,
                    RegistryLocation = origin
                });
            }
            catch (Exception ex)
            {
                Logger.LogError("Utilities.GetFolderStartupItemsHelper",
                    ex.Message, ex.StackTrace);
            }
        }

        // ---- estimated impact -------------------------------------
        // Windows gives this app no measured per-program boot time, so
        // the level is a rough guess from program type and executable
        // size, labelled as an estimate in the UI. Security, driver
        // and hardware-helper programs are always "keep".
        internal enum StartupImpactLevel { Unknown, Low, Medium, High }
        internal enum StartupAdvice { Keep, KeepSecurityOrDriver, ConsiderDisable, NoData }

        internal sealed class StartupImpact
        {
            internal StartupImpactLevel Level;
            internal StartupAdvice Advice;
            internal long FileBytes; // 0 = unknown
        }

        static readonly string[] KeepKeywords =
        {
            "defender", "antivirus", "anti-virus", "firewall", "security", "vpn",
            "password", "bitwarden", "1password", "keepass", "authenticator",
            "realtek", "intel", "nvidia", "amd", "radeon", "logitech", "synaptics",
            "touchpad", "printer", "scanner", "bluetooth", "wireless", "driver",
            "onedrive", "backup", "sync"
        };

        static readonly string[] HeavyKeywords =
        {
            "steam", "epicgames", "discord", "spotify", "teams", "zoom", "slack",
            "adobe", "creative cloud", "origin", "battle.net", "riot", "chrome",
            "edge", "firefox", "opera", "brave", "skype", "telegram", "whatsapp"
        };

        static readonly string[] UpdaterKeywords =
            { "update", "updater", "launcher", "helper", "tray", "agent" };

        static bool ContainsAny(string haystack, string[] needles)
        {
            foreach (string needle in needles)
                if (haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            return false;
        }

        internal static StartupImpact EstimateImpact(StartupItem item)
        {
            StartupImpact impact = new StartupImpact
            {
                Level = StartupImpactLevel.Unknown,
                Advice = StartupAdvice.NoData,
                FileBytes = 0
            };
            if (item == null) return impact;

            string haystack = (item.Name ?? string.Empty) + " " +
                              (item.FileLocation ?? string.Empty);
            try
            {
                string path = StartupIcons.ResolvePath(item);
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    impact.FileBytes = new FileInfo(path).Length;
            }
            catch { impact.FileBytes = 0; }

            bool keep = ContainsAny(haystack, KeepKeywords);
            bool heavy = ContainsAny(haystack, HeavyKeywords);
            if (impact.FileBytes == 0 && !keep && !heavy) return impact;

            if (heavy || impact.FileBytes >= 80L * 1024 * 1024)
                impact.Level = StartupImpactLevel.High;
            else if (ContainsAny(haystack, UpdaterKeywords) ||
                     impact.FileBytes >= 15L * 1024 * 1024)
                impact.Level = StartupImpactLevel.Medium;
            else
                impact.Level = StartupImpactLevel.Low;

            if (keep)
                impact.Advice = StartupAdvice.KeepSecurityOrDriver;
            else if (impact.Level == StartupImpactLevel.High ||
                     (impact.Level == StartupImpactLevel.Medium && heavy))
                impact.Advice = StartupAdvice.ConsiderDisable;
            else
                impact.Advice = StartupAdvice.Keep;
            return impact;
        }

        // One beginner-friendly line, EN/VI/zh-Hans. Always says
        // "estimate": no measured boot data is claimed.
        internal static string ImpactText(StartupImpact impact)
        {
            if (impact == null || impact.Advice == StartupAdvice.NoData)
                return AboutContent.Pick(
                    "Estimated impact: no data (file not found) - keep it unless you recognise it and do not need it at sign-in.",
                    "Mức ảnh hưởng ước tính: chưa có dữ liệu (không tìm thấy file) - hãy giữ, trừ khi bạn nhận ra và không cần nó khi đăng nhập.",
                    "预计影响：无数据（未找到文件）- 除非你认识它且登录时不需要，否则请保留。");

            string level = impact.Level == StartupImpactLevel.High
                ? AboutContent.Pick("High", "Cao", "高")
                : impact.Level == StartupImpactLevel.Medium
                    ? AboutContent.Pick("Medium", "Trung bình", "中")
                    : AboutContent.Pick("Low", "Thấp", "低");

            string advice;
            switch (impact.Advice)
            {
                case StartupAdvice.KeepSecurityOrDriver:
                    advice = AboutContent.Pick(
                        "Keep - looks like security, driver or hardware software; disabling can break protection or devices.",
                        "Nên giữ - có vẻ là phần mềm bảo mật, driver hoặc phần cứng; tắt có thể làm mất bảo vệ hoặc thiết bị không hoạt động.",
                        "建议保留 - 似乎是安全、驱动或硬件软件；禁用可能影响防护或设备。");
                    break;
                case StartupAdvice.ConsiderDisable:
                    advice = AboutContent.Pick(
                        "You can turn this off if you do not need it right at sign-in; the app still opens normally later. This can make sign-in feel faster.",
                        "Bạn có thể tắt nếu không cần ngay khi đăng nhập; ứng dụng vẫn mở bình thường sau đó. Việc này có thể giúp đăng nhập nhanh hơn.",
                        "如果登录时不需要，可以关闭它；之后仍可正常打开应用。这样登录可能更快。");
                    break;
                default:
                    advice = AboutContent.Pick(
                        "Keep - small effect on sign-in.",
                        "Nên giữ - ảnh hưởng nhỏ khi đăng nhập.",
                        "建议保留 - 对登录影响较小。");
                    break;
            }

            return AboutContent.Pick("Estimated impact: ", "Mức ảnh hưởng ước tính: ", "预计影响：") +
                   level + " · " + advice + " " +
                   AboutContent.Pick(
                       "(rough estimate from program type/size, not a measured boot time)",
                       "(ước tính thô theo loại/kích thước chương trình, không phải thời gian khởi động đo được)",
                       "（根据程序类型/大小粗略估计，并非实测启动时间）");
        }
    }
}
