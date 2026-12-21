// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Pick a startup-items backup to preview, restore into the
    /// registry Run/RunOnce keys, or delete. Restore verifies every value
    /// by reading it back and reports restored/failed/skipped counts.</summary>
    public sealed partial class StartupRestoreForm : Form {
        string[] _backups;

        public StartupRestoreForm() {
            InitializeComponent();
            CheckForIllegalCrossThreadCalls = false;
            OptionsHelper.ApplyTheme(this);
            if (OptionsHelper.CurrentOptions.LanguageCode != LanguageCode.EN) Translate();
            RefreshBackups();
        }

        private void RefreshBackups() {
            _backups = Directory.GetFiles(CoreHelper.StartupItemsBackupFolder, "*.json");
            Array.Reverse(_backups);
            listRestoreItems.Items.Clear();
            txtNoBackups.Visible = _backups.Length == 0;
            foreach (string file in _backups)
                listRestoreItems.Items.Add(Path.GetFileNameWithoutExtension(file));
            if (_backups.Any()) listRestoreItems.SelectedIndex = 0;
        }

        private string SelectedBackup {
            get {
                int index = listRestoreItems.SelectedIndex;
                return index > -1 ? _backups[index] : null;
            }
        }

        private List<BackupStartupItem> LoadSelected() {
            return JsonConvert.DeserializeObject<List<BackupStartupItem>>(
                File.ReadAllText(SelectedBackup));
        }

        private void ShowPreview() {
            if (SelectedBackup == null) return;
            using (StartupPreviewForm preview = new StartupPreviewForm(LoadSelected()))
                preview.ShowDialog(this);
        }

        private void button39_Click(object sender, EventArgs e) {
            ShowPreview();
        }

        private void listRestoreItems_MouseDoubleClick(object sender, MouseEventArgs e) {
            ShowPreview();
        }

        // Delete the selected backup file after confirmation.
        private void button2_Click(object sender, EventArgs e) {
            string target = SelectedBackup;
            if (target == null) return;
            DialogResult answer = FluentMessageBox.Show(
                I18n.T("Do you really want to delete this backup?"),
                "Delete Backup?", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
            try { File.Delete(target); }
            catch (Exception ex) {
                Logger.LogError("StartupRestoreForm.DeleteStartupBackup", ex.Message, ex.StackTrace);
            }
            RefreshBackups();
        }

        // Restore every entry of the selected backup. The hive and key are
        // resolved per item, so an unknown location/type is skipped rather
        // than written to a previous item's key.
        private void button1_Click(object sender, EventArgs e) {
            if (SelectedBackup == null) return;
            List<BackupStartupItem> backup = LoadSelected() ?? new List<BackupStartupItem>();
            int restored = 0, failed = 0, skipped = 0;
            List<string> problems = new List<string>();
            foreach (BackupStartupItem item in backup) {
                if (item == null || string.IsNullOrWhiteSpace(item.Name) ||
                    string.IsNullOrWhiteSpace(item.FileLocation)) {
                    skipped++;
                    problems.Add("(unnamed entry): missing name or command");
                    continue;
                }
                RegistryKey hive;
                string keyPath;
                if (!TryResolveKey(item, out hive, out keyPath)) {
                    skipped++;
                    problems.Add(item.Name + ": unknown location/type (" +
                        item.RegistryLocation + "/" + item.StartupType + ")");
                    continue;
                }
                try {
                    WriteAndVerify(hive, keyPath, item);
                    restored++;
                } catch (Exception ex) {
                    failed++;
                    problems.Add(item.Name + ": " + ex.Message);
                    Logger.LogError("StartupRestoreForm.RestoreStartupBackup", ex.Message, ex.StackTrace);
                }
            }
            ReportResult(restored, failed, skipped, problems);
        }

        private static bool TryResolveKey(BackupStartupItem item,
            out RegistryKey hive, out string keyPath) {
            hive = null;
            keyPath = string.Empty;
            bool run = item.StartupType == StartupItemType.Run.ToString();
            bool runOnce = item.StartupType == StartupItemType.RunOnce.ToString();
            if (!run && !runOnce) return false;
            if (item.RegistryLocation == StartupItemLocation.HKLM.ToString()) {
                hive = Registry.LocalMachine;
                keyPath = run ? StartupHelper.LocalMachineRun
                              : StartupHelper.LocalMachineRunOnce;
            } else if (item.RegistryLocation == StartupItemLocation.HKLMWoW.ToString()) {
                hive = Registry.LocalMachine;
                keyPath = run ? StartupHelper.LocalMachineRunWoW
                              : StartupHelper.LocalMachineRunOnceWow;
            } else if (item.RegistryLocation == StartupItemLocation.HKCU.ToString()) {
                hive = Registry.CurrentUser;
                keyPath = run ? StartupHelper.CurrentUserRun
                              : StartupHelper.CurrentUserRunOnce;
            } else {
                return false;
            }
            return keyPath.Length > 0;
        }

        private static void WriteAndVerify(RegistryKey hive, string keyPath,
            BackupStartupItem item) {
            using (RegistryKey key = hive.CreateSubKey(keyPath, true)) {
                if (key == null)
                    throw new InvalidOperationException("Could not open " + keyPath);
                key.SetValue(item.Name, item.FileLocation, RegistryValueKind.String);
                object readBack = key.GetValue(item.Name);
                if (!string.Equals(readBack as string, item.FileLocation, StringComparison.Ordinal))
                    throw new InvalidOperationException("Read-back did not match for " + item.Name);
            }
        }

        private void ReportResult(int restored, int failed, int skipped,
            List<string> problems) {
            bool vn = OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN;
            string report = string.Format(vn
                ? "Đã khôi phục {0} mục khởi động. Thất bại: {1}. Bỏ qua: {2}.\nLưu ý: trạng thái bật/tắt trong Task Manager (StartupApproved) không nằm trong bản sao lưu này; mục đã khôi phục sẽ chạy khi đăng nhập trừ khi bạn tắt trong Task Manager."
                : "Restored {0} startup item(s). Failed: {1}. Skipped: {2}.\nNote: the Task Manager enabled/disabled state (StartupApproved) is not part of this backup; restored items will run at sign-in unless disabled in Task Manager.",
                restored, failed, skipped);
            if (problems.Count > 0)
                report += "\n\n" + string.Join("\n", problems.Take(15).ToArray());
            FluentMessageBox.Show(report, Text, MessageBoxButtons.OK,
                failed + skipped == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (failed + skipped == 0) Close();
        }

        private void StartupRestoreForm_Load(object sender, EventArgs e) {
        }

        // Control names double as translation keys; the form title has
        // its own key.
        private void Translate() {
            Text = OptionsHelper.TranslationList["StartupRestoreForm"];
            Dictionary<string, string> texts =
                OptionsHelper.TranslationList.ToObject<Dictionary<string, string>>();
            foreach (KeyValuePair<string, string> entry in texts) {
                if (string.IsNullOrEmpty(entry.Key)) continue;
                Control match = Controls.Find(entry.Key, true).FirstOrDefault();
                if (match != null) match.Text = entry.Value;
            }
        }
    }
}
