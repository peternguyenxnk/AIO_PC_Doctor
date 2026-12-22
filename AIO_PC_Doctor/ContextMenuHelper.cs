using System;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    /// <summary>Explorer right-click extensions (owner 2026-12-22).
    /// Per-user registry verbs only (HKCU\Software\Classes), no shell
    /// DLL, no admin, fully reversible. Each verb launches this exe
    /// with an argument; dangerous actions keep their existing
    /// confirmation gates inside the app. Labels follow EN/VI/zh-Hans
    /// and are re-registered on language switch.</summary>
    internal static class ContextMenuHelper {
        internal sealed class Verb {
            internal readonly string Id, Arg, En, Vi, Zh, Scope;
            internal Verb(string id, string arg, string en, string vi, string zh, string scope)
            { Id = id; Arg = arg; En = en; Vi = vi; Zh = zh; Scope = scope; }
        }

        // Scope: "*" files, "Directory" folders, "Directory\\Background"
        internal static readonly Verb[] Verbs = {
            new Verb("AioScan", "--scan", "Scan with AIO (YARA)", "Quét bằng AIO (YARA)", "用 AIO 扫描 (YARA)", "*"),
            new Verb("AioHash", "--hash", "File hash (SHA-256)", "Mã băm file (SHA-256)", "文件哈希 (SHA-256)", "*"),
            new Verb("AioUnlock", "--unlock", "Who is locking this file?", "Ai đang khóa file này?", "谁锁定了此文件？", "*"),
            new Verb("AioErase", "--erase", "Secure Erase with AIO...", "Xóa an toàn bằng AIO...", "用 AIO 安全擦除...", "*"),
            new Verb("AioCopyPath", "--copypath", "Copy full path", "Sao chép đường dẫn đầy đủ", "复制完整路径", "*"),
            new Verb("AioOpen", "--open", "Open AIO_PC_Doctor", "Mở AIO_PC_Doctor", "打开 AIO_PC_Doctor", "Directory\\Background"),
            new Verb("AioRestorePoint", "--restorepoint", "New restore point (AIO)", "Điểm khôi phục mới (AIO)", "新建还原点 (AIO)", "Directory\\Background"),
        };

        internal static string Label(Verb v)
        {
            LanguageCode lang = OptionsHelper.CurrentOptions != null
                ? OptionsHelper.CurrentOptions.LanguageCode : LanguageCode.EN;
            if (lang == LanguageCode.VN) return v.Vi;
            if (lang == LanguageCode.CN) return v.Zh;
            return v.En;
        }

        static string KeyPath(Verb v)
        {
            return "Software\\Classes\\" + v.Scope + "\\shell\\" + v.Id;
        }

        internal static bool IsRegistered(Verb v)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath(v)))
                return k != null;
        }

        internal static void Register(Verb v)
        {
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KeyPath(v)))
            {
                k.SetValue("", Label(v));
                k.SetValue("Icon", exe + ",0");
                using (RegistryKey cmd = k.CreateSubKey("command"))
                    cmd.SetValue("", "\"" + exe + "\" " + v.Arg + " \"%1\"");
            }
        }

        internal static void Unregister(Verb v)
        {
            Registry.CurrentUser.DeleteSubKeyTree(KeyPath(v), false);
        }

        internal static void RemoveAll()
        {
            foreach (Verb v in Verbs) Unregister(v);
        }

        /// <summary>Re-register enabled verbs so labels follow a
        /// language switch. Call after Translate().</summary>
        internal static void RefreshLabels()
        {
            foreach (Verb v in Verbs)
                if (IsRegistered(v)) Register(v);
        }
    }
}
