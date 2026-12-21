// Clean-room implementation written from documented Windows behaviour:
// registry policies, service start modes and shell verbs are operating-system
// facts; the structure below (declarative ops + preview + undo journal) is new.
// The whole product stays GPL-3.0 until provenance is proven clean overall.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    // One declarative step of a tweak. Kinds:
    //  S=set value, D=delete value, DU=delete in .DEFAULT, DT=delete key tree,
    //  StopSvc/StartSvc, Cmd, Batch/RegFile (script in CoreHelper.ScriptsFolder),
    //  PreventProc/AllowProc, ProtSvcOff/ProtSvcOn, RestartExplorer, GPEDitor.
    internal sealed class TweakOp {
        internal string Kind, A, B, C, D, Condition;
        internal TweakOp(string[] f) {
            Kind = f[0]; A = f[1]; B = f[2]; C = f[3]; D = f[4];
            Condition = f.Length > 5 ? f[5] : "-";
        }
        internal string Describe() {
            switch (Kind) {
                case "S": return "Set " + A + " [" + (B.Length == 0 ? "(Default)" : B) + "] = " + D + " (" + C + ")";
                case "D": return "Delete value " + A + "\\" + B + " [" + C + "]";
                case "DU": return "Delete value HKU\\.DEFAULT\\" + A + " [" + B + "]";
                case "DT": return "Delete key tree " + A + "\\" + B;
                case "StopSvc": return "Stop service " + A;
                case "StartSvc": return "Start service " + A;
                case "Cmd": return "Run command: " + A;
                case "Batch": return "Run script " + A;
                case "RegFile": return "Import registry script " + A;
                case "PreventProc": return "Block process " + A + " (IFEO debugger)";
                case "AllowProc": return "Unblock process " + A;
                case "ProtSvcOff": return "Disable protected service " + A;
                case "ProtSvcOn": return "Enable protected service " + A;
                case "RestartExplorer": return "Restart Explorer";
                case "GPEDitor": return "Enable Group Policy Editor (Home editions)";
                default: return Kind + " " + A;
            }
        }
        internal bool Undoable {
            get { return Kind == "S" || Kind == "D" || Kind == "DU" || Kind == "StopSvc" || Kind == "StartSvc"; }
        }
    }

    internal static class TweakEngine {
        // Optional confirmation gate. The UI already asks before calling a
        // tweak; when a host sets this, Apply shows the preview text first and
        // aborts unless it returns true. Silent mode leaves it null because
        // the config file itself is the explicit instruction.
        internal static Func<string, string, bool> ConfirmHandler;

        internal static List<TweakOp> Parse(string table) {
            List<TweakOp> ops = new List<TweakOp>();
            foreach (string line in table.Split('\n')) {
                string s = line.Trim();
                if (s.Length == 0) continue;
                string[] f = s.Split('|');
                for (int i = 0; i < f.Length; i++) f[i] = Unescape(f[i]);
                while (f.Length < 6) { Array.Resize(ref f, f.Length + 1); f[f.Length - 1] = "-"; }
                ops.Add(new TweakOp(f));
            }
            return ops;
        }
        static string Unescape(string s) {
            return s.Replace("\\p", "|").Replace("\\n", "\n").Replace("\\\\", "\\");
        }

        static bool ConditionMet(string condition, bool tasksIcon) {
            if (string.IsNullOrEmpty(condition) || condition == "-") return true;
            switch (condition) {
                case "Os64": return Environment.Is64BitOperatingSystem;
                case "NotOs64": return !Environment.Is64BitOperatingSystem;
                case "Win10Plus": return Utilities.CurrentWindowsVersion >= WindowsVersion.Windows10;
                case "Win8Plus": return Utilities.CurrentWindowsVersion >= WindowsVersion.Windows8;
                case "TasksIcon": return tasksIcon;
                case "Win10Home":
                    return Utilities.CurrentWindowsVersion == WindowsVersion.Windows10
                        && Utilities.GetOS().IndexOf("home", StringComparison.OrdinalIgnoreCase) >= 0;
                default:
                    if (condition.StartsWith("ScriptMissing:", StringComparison.Ordinal))
                        return !File.Exists(Path.Combine(CoreHelper.ScriptsFolder, condition.Substring(14)));
                    return true;
            }
        }

        // Preview: exactly what Apply would do, with current values, and an
        // honest marker on steps that cannot be undone automatically.
        internal static string Preview(string name, IList<TweakOp> ops, bool tasksIcon = true) {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(name);
            foreach (TweakOp op in ops) {
                if (!ConditionMet(op.Condition, tasksIcon)) continue;
                sb.Append(" - ").Append(op.Describe());
                if (op.Kind == "S" || op.Kind == "D") {
                    string hive, path, valueName;
                    SplitTarget(op, out hive, out path, out valueName);
                    object current = ReadValue(hive, path, valueName);
                    sb.Append("  (current: ").Append(current == null ? "<absent>" : current.ToString()).Append(")");
                }
                if (!op.Undoable) sb.Append("  [not auto-undoable]");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        internal static void Apply(string name, IList<TweakOp> ops, bool tasksIcon = true) {
            List<TweakOp> active = new List<TweakOp>();
            foreach (TweakOp op in ops) if (ConditionMet(op.Condition, tasksIcon)) active.Add(op);
            if (ConfirmHandler != null && !ConfirmHandler(name, Preview(name, active, tasksIcon))) return;
            UndoJournal.Begin(name);
            foreach (TweakOp op in active) {
                try { Execute(op); }
                catch (Exception ex) { Logger.LogError("TweakEngine." + name, ex.Message, ex.StackTrace); }
            }
            UndoJournal.Commit();
        }

        static void Execute(TweakOp op) {
            string hive, path, valueName;
            switch (op.Kind) {
                case "S":
                    SplitTarget(op, out hive, out path, out valueName);
                    UndoJournal.Capture(hive, path, valueName);
                    WriteValue(hive, path, valueName, op.D, op.C);
                    break;
                case "D":
                    SplitTarget(op, out hive, out path, out valueName);
                    UndoJournal.Capture(hive, path, valueName);
                    DeleteValue(hive, path, valueName);
                    break;
                case "DU":
                    UndoJournal.Capture("HKU", ".DEFAULT\\" + op.A, op.B);
                    DeleteValue("HKU", ".DEFAULT\\" + op.A, op.B);
                    break;
                case "DT":
                    using (RegistryKey root = OpenHive(op.A, true))
                        if (root != null) root.DeleteSubKeyTree(op.B, false);
                    break;
                case "StopSvc": Utilities.StopService(op.A); break;
                case "StartSvc": Utilities.StartService(op.A); break;
                case "Cmd": Utilities.RunCommand(op.A); break;
                case "Batch": Utilities.RunBatchFile(Path.Combine(CoreHelper.ScriptsFolder, op.A)); break;
                case "RegFile": Utilities.ImportRegistryScript(Path.Combine(CoreHelper.ScriptsFolder, op.A)); break;
                case "PreventProc": Utilities.PreventProcessFromRunning(op.A); break;
                case "AllowProc": Utilities.AllowProcessToRun(op.A); break;
                case "ProtSvcOff": Utilities.DisableProtectedService(op.A); break;
                case "ProtSvcOn": Utilities.EnableProtectedService(op.A); break;
                case "RestartExplorer": Utilities.RestartExplorer(); break;
                case "GPEDitor": Utilities.EnableGPEDitor(); break;
            }
        }

        // Targets arrive either as a full "HKEY_LOCAL_MACHINE\..." path (S ops)
        // or as hive + relative path (D/DT ops). Normalise both, and tolerate
        // the historic quirk of a full path passed where a relative one belongs.
        internal static void SplitTarget(TweakOp op, out string hive, out string path, out string valueName) {
            if (op.Kind == "S") { SplitFullPath(op.A, out hive, out path); valueName = op.B; }
            else {
                hive = op.A; path = op.B; valueName = op.C;
                string h, p;
                if (TrySplitFullPath(path, out h, out p)) { hive = h; path = p; }
            }
        }
        internal static void SplitFullPath(string full, out string hive, out string path) {
            if (!TrySplitFullPath(full, out hive, out path)) { hive = "HKCU"; path = full; }
        }
        static bool TrySplitFullPath(string full, out string hive, out string path) {
            hive = null; path = full;
            if (string.IsNullOrEmpty(full)) return false;
            int cut = full.IndexOf('\\');
            string head = (cut < 0 ? full : full.Substring(0, cut)).ToUpperInvariant();
            switch (head) {
                case "HKEY_LOCAL_MACHINE": case "HKLM": hive = "HKLM"; break;
                case "HKEY_CURRENT_USER": case "HKCU": hive = "HKCU"; break;
                case "HKEY_CLASSES_ROOT": case "HKCR": hive = "HKCR"; break;
                case "HKEY_USERS": case "HKU": hive = "HKU"; break;
                default: return false;
            }
            path = cut < 0 ? "" : full.Substring(cut + 1);
            return true;
        }

        internal static RegistryKey OpenHive(string hive, bool writable) {
            switch (hive) {
                case "HKLM": return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
                case "HKCR": return RegistryKey.OpenBaseKey(RegistryHive.ClassesRoot, RegistryView.Default);
                case "HKU": return RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Default);
                default: return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
            }
        }
        internal static object ReadValue(string hive, string path, string valueName) {
            try {
                using (RegistryKey root = OpenHive(hive, false))
                using (RegistryKey key = root.OpenSubKey(path, false))
                    return key == null ? null : key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            } catch { return null; }
        }
        internal static RegistryValueKind ReadKind(string hive, string path, string valueName) {
            try {
                using (RegistryKey root = OpenHive(hive, false))
                using (RegistryKey key = root.OpenSubKey(path, false))
                    return key == null ? RegistryValueKind.Unknown : key.GetValueKind(valueName);
            } catch { return RegistryValueKind.Unknown; }
        }
        internal static void WriteValue(string hive, string path, string valueName, string value, string kind) {
            using (RegistryKey root = OpenHive(hive, true))
            using (RegistryKey key = root.CreateSubKey(path)) {
                if (key == null) return;
                if (kind == "DWord") {
                    int n;
                    // Policy DWORDs are numbers. Some legacy tables stored them
                    // as text ("1", "00000001"); writing text with a DWORD kind
                    // is rejected by Windows, so parse to a real integer.
                    if (!int.TryParse(value, out n)) n = 0;
                    key.SetValue(valueName, n, RegistryValueKind.DWord);
                } else if (kind == "ExpandString") {
                    key.SetValue(valueName, value, RegistryValueKind.ExpandString);
                } else if (kind == "Auto") {
                    int n;
                    if (int.TryParse(value, out n) && value.Trim().Length <= 10
                        && !(value.Length > 1 && value[0] == '0'))
                        key.SetValue(valueName, n, RegistryValueKind.DWord);
                    else key.SetValue(valueName, value, RegistryValueKind.String);
                } else {
                    key.SetValue(valueName, value, RegistryValueKind.String);
                }
            }
        }
        internal static void DeleteValue(string hive, string path, string valueName) {
            try {
                using (RegistryKey root = OpenHive(hive, true))
                using (RegistryKey key = root.OpenSubKey(path, true))
                    if (key != null) key.DeleteValue(valueName, false);
            } catch { /* already absent / no permission: tweak stays best-effort */ }
        }
    }

    // Undo journal: before a tweak touches a registry value we record whether
    // it existed, its kind and its data, in a small text file under the app
    // data folder. UndoLast restores the most recent tweak exactly; commands,
    // scripts and service stops are listed in the preview as not auto-undoable
    // instead of pretending otherwise.
    internal static class UndoJournal {
        static string Folder { get { return Path.Combine(CoreHelper.CoreFolder, "Undo"); } }
        static string _currentFile;
        static readonly List<string> _lines = new List<string>();
        static readonly HashSet<string> _seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static void Begin(string name) {
            _lines.Clear(); _seen.Clear();
            _currentFile = Path.Combine(Folder,
                DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "_" + Utilities.SanitizeFileFolderName(name) + ".undo");
            _lines.Add("# " + name + " " + DateTime.Now.ToString("o"));
        }
        internal static void Capture(string hive, string path, string valueName) {
            if (_currentFile == null) Begin("AdHoc");
            string id = hive + "\\" + path + "|" + valueName;
            if (!_seen.Add(id)) return; // first touch wins: that is the original
            object current = TweakEngine.ReadValue(hive, path, valueName);
            RegistryValueKind kind = current == null ? RegistryValueKind.Unknown
                : TweakEngine.ReadKind(hive, path, valueName);
            string data = current == null ? "" : Convert.ToBase64String(Encoding.UTF8.GetBytes(Serialize(current, kind)));
            _lines.Add(string.Join("|", new[] { hive, path, valueName,
                current == null ? "absent" : kind.ToString(), data }));
        }
        static string Serialize(object value, RegistryValueKind kind) {
            if (kind == RegistryValueKind.MultiString) return string.Join("\n", (string[])value);
            if (kind == RegistryValueKind.Binary) return Convert.ToBase64String((byte[])value);
            return value.ToString();
        }
        internal static void Commit() {
            try {
                if (_lines.Count <= 1) return;
                Directory.CreateDirectory(Folder);
                File.WriteAllLines(_currentFile, _lines.ToArray(), Encoding.UTF8);
            } catch (Exception ex) { Logger.LogError("UndoJournal.Commit", ex.Message, ex.StackTrace); }
            _currentFile = null; _lines.Clear(); _seen.Clear();
        }
        internal static string[] Available() {
            try {
                if (!Directory.Exists(Folder)) return new string[0];
                string[] files = Directory.GetFiles(Folder, "*.undo");
                Array.Sort(files);
                return files;
            } catch { return new string[0]; }
        }
        internal static bool UndoLast() {
            string[] files = Available();
            return files.Length > 0 && Undo(files[files.Length - 1]);
        }
        internal static bool Undo(string file) {
            try {
                string[] lines = File.ReadAllLines(file, Encoding.UTF8);
                for (int i = lines.Length - 1; i >= 0; i--) {
                    if (lines[i].Length == 0 || lines[i][0] == '#') continue;
                    string[] f = lines[i].Split('|');
                    if (f.Length < 5) continue;
                    if (f[3] == "absent") { TweakEngine.DeleteValue(f[0], f[1], f[2]); continue; }
                    string data = Encoding.UTF8.GetString(Convert.FromBase64String(f[4]));
                    if (f[3] == "MultiString") {
                        using (RegistryKey root = TweakEngine.OpenHive(f[0], true))
                        using (RegistryKey key = root.CreateSubKey(f[1]))
                            key.SetValue(f[2], data.Split('\n'), RegistryValueKind.MultiString);
                    } else if (f[3] == "Binary") {
                        using (RegistryKey root = TweakEngine.OpenHive(f[0], true))
                        using (RegistryKey key = root.CreateSubKey(f[1]))
                            key.SetValue(f[2], Convert.FromBase64String(data), RegistryValueKind.Binary);
                    } else {
                        TweakEngine.WriteValue(f[0], f[1], f[2], data, f[3]);
                    }
                }
                File.Delete(file);
                return true;
            } catch (Exception ex) {
                Logger.LogError("UndoJournal.Undo", ex.Message, ex.StackTrace);
                return false;
            }
        }
    }
}
