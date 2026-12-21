// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Yes/No confirmation dialog. The message type decides
    /// which destructive action the Yes button performs; the Error type
    /// degrades to a single OK button.</summary>
    public sealed partial class HelperForm : Form {
        readonly MainForm _main;
        readonly MessageType _type;

        internal HelperForm(MainForm main, MessageType m, string text) {
            InitializeComponent();
            OptionsHelper.ApplyTheme(this);
            _main = main;
            _type = m;
            lblMessage.Text = text;
            if (_type == MessageType.Error) {
                btnNo.Visible = false;
                btnYes.Text = OptionsHelper.TranslationList["btnOk"];
                AcceptButton = btnYes;
                CancelButton = btnYes;
            }
            if (OptionsHelper.CurrentOptions.LanguageCode != LanguageCode.EN) Translate();
        }

        private void Confirm() {
            switch (_type) {
                case MessageType.Error:
                    Close();
                    break;
                case MessageType.Startup:
                    _main.RemoveAllStartupItems();
                    break;
                case MessageType.Restart:
                    OptionsHelper.SaveSettings();
                    Utilities.Reboot();
                    break;
                case MessageType.Hosts:
                    _main.RemoveAllHostsEntries();
                    break;
                case MessageType.Integrator:
                    _main.RemoveAllDesktopItems();
                    break;
            }
        }

        private void btnYes_Click(object sender, EventArgs e) {
            Confirm();
            Close();
        }

        private void btnNo_Click(object sender, EventArgs e) {
            Close();
        }

        private void Messager_Load(object sender, EventArgs e) {
            CheckForIllegalCrossThreadCalls = false;
            BringToFront();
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
