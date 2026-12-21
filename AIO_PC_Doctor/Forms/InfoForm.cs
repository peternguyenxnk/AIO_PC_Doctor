// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Read-only text viewer with a copy-to-clipboard button,
    /// used for logs and long messages.</summary>
    public sealed partial class InfoForm : Form {
        public InfoForm(string info) {
            InitializeComponent();
            CheckForIllegalCrossThreadCalls = false;
            OptionsHelper.ApplyTheme(this);
            txtInfo.Text = info;
            if (OptionsHelper.CurrentOptions.LanguageCode != LanguageCode.EN) Translate();
        }

        private void btnOK_Click(object sender, EventArgs e) {
            Close();
        }

        private void copyIPB_Click(object sender, EventArgs e) {
            try { Clipboard.SetText(txtInfo.Text); }
            catch { /* clipboard busy: leave the text on screen */ }
        }

        private void Info_Load(object sender, EventArgs e) {
        }

        // Control names double as translation keys.
        private void Translate() {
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
