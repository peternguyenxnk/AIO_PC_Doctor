// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Update prompt. With a new version available it grows to
    /// show the version jump and changelog and asks Yes/No; otherwise it
    /// is a compact notice with a single button.</summary>
    public sealed partial class UpdateForm : Form {
        public UpdateForm(string message, bool newUpdate, string changelog, string latestVersion) {
            InitializeComponent();
            CheckForIllegalCrossThreadCalls = false;
            OptionsHelper.ApplyTheme(this);
            txtMessage.Text = message;
            if (newUpdate) ShowUpdateOffer(changelog, latestVersion);
            else ShowUpToDateNotice();
        }

        private void ShowUpdateOffer(string changelog, string latestVersion) {
            Size = new Size(600, 545);
            btnOK.Text = OptionsHelper.TranslationList["btnYes"].ToString();
            btnNo.Text = OptionsHelper.TranslationList["btnNo"].ToString();
            btnNo.Visible = true;
            txtChanges.Text = OptionsHelper.TranslationList["btnChangelog"].ToString();
            txtVersions.Text = Program.GetCurrentVersionTostring() + " \u2192 " + latestVersion;
            txtVersions.Visible = true;
            btnOK.DialogResult = DialogResult.Yes;
            btnNo.DialogResult = DialogResult.No;
            txtInfo.Text = changelog;
            txtInfo.Visible = true;
            txtChanges.Visible = true;
        }

        private void ShowUpToDateNotice() {
            Size = new Size(600, 188);
            btnOK.Text = OptionsHelper.TranslationList["btnAbout"].ToString();
            btnNo.Visible = false;
            txtVersions.Visible = false;
            btnOK.DialogResult = DialogResult.OK;
            txtInfo.Visible = false;
            txtChanges.Visible = false;
        }

        private void UpdateForm_Load(object sender, EventArgs e) {
        }
    }
}
