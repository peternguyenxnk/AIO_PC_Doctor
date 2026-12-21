// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Plain-text editor for the Windows hosts file. Saving is
    /// disabled while the file is read-only.</summary>
    public sealed partial class HostsEditorForm : Form {
        public HostsEditorForm() {
            InitializeComponent();
            OptionsHelper.ApplyTheme(this);
            if (HostsHelper.GetReadOnly()) savebtn.Enabled = false;
            if (OptionsHelper.CurrentOptions.LanguageCode != LanguageCode.EN) Translate();
        }

        private void HostsEditor_Load(object sender, EventArgs e) {
            textBox1.Text = HostsHelper.ReadHostsFast();
            textBox1.Focus();
        }

        private void button1_Click(object sender, EventArgs e) {
            Close();
        }

        private void button7_Click(object sender, EventArgs e) {
            HostsHelper.SaveHosts(textBox1.Lines);
            Close();
        }

        // Control names double as translation keys; the form title has
        // its own key.
        private void Translate() {
            Text = OptionsHelper.TranslationList["HostsEditorForm"];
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
