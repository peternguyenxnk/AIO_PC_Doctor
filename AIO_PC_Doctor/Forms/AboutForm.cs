// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>About dialog: logo plus a two-line typewriter credit.
    /// The second line is a link to the project page.</summary>
    public sealed partial class AboutForm : Form {
        const string AppLine = "AIO_PC_Doctor";
        const string AuthorLine = "Nguyen The Phuong \u00A9";
        int _appStep;
        int _authorStep;

        public AboutForm() {
            InitializeComponent();
            OptionsHelper.ApplyTheme(this);
            LogoArt.Apply(pictureBox1);
        }

        private void About_Load(object sender, EventArgs e) {
            t1.Interval = 50;
            t2.Interval = 50;
            t1.Start();
        }

        // Each tick reveals one more character; when the app name is
        // complete the author line takes over, then both timers stop.
        private void t1_Tick(object sender, EventArgs e) {
            if (_appStep < AppLine.Length) {
                _appStep++;
                l1.Text = AppLine.Substring(0, _appStep);
            } else {
                t1.Stop();
                t2.Start();
            }
        }

        private void t2_Tick(object sender, EventArgs e) {
            if (_authorStep < AuthorLine.Length) {
                // The trailing " \u00A9" appears in one step, as before.
                _authorStep = _authorStep == AuthorLine.Length - 2
                    ? AuthorLine.Length : _authorStep + 1;
                l2.Text = AuthorLine.Substring(0, _authorStep);
            } else {
                t2.Stop();
            }
        }

        private void l2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            Process.Start(Constants.GITHUB_REPO);
        }
    }
}
