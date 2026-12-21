// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Lists the entries inside one startup backup, marking
    /// whether each target executable still exists on disk.</summary>
    public sealed partial class StartupPreviewForm : Form {
        public StartupPreviewForm(List<BackupStartupItem> items) {
            InitializeComponent();
            CheckForIllegalCrossThreadCalls = false;
            OptionsHelper.ApplyTheme(this);
            if (OptionsHelper.CurrentOptions.LanguageCode != LanguageCode.EN) Translate();
            foreach (BackupStartupItem item in items) {
                string mark = File.Exists(ExecutablePath(item.FileLocation))
                    ? "[\u2713] " : "[\u26A0] ";
                listPreview.Items.Add(mark + item.Name + " - " + item.FileLocation);
            }
        }

        private void StartupPreviewForm_Load(object sender, EventArgs e) {
            Focus();
        }

        // Backup commands may carry quotes and arguments; keep only the
        // part up to and including ".exe" for the existence check.
        private static string ExecutablePath(string command) {
            string path = command.Replace("\"", string.Empty);
            int slash;
            while ((slash = path.LastIndexOf("/")) >= 0)
                path = path.Substring(0, slash);
            int exe = path.IndexOf(".exe");
            return path.Substring(0, exe + 4).Trim();
        }

        // Control names double as translation keys; the form title has
        // its own key.
        private void Translate() {
            Text = OptionsHelper.TranslationList["StartupPreviewForm"];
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
