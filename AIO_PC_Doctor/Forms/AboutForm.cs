using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class AboutForm : Form {
        public AboutForm()
        {
            InitializeComponent();
            OptionsHelper.ApplyTheme(this);

            LogoArt.Apply(pictureBox1);
        }

        private void About_Load(object sender, EventArgs e)
        {
            t1.Interval = 50;
            t2.Interval = 50;

            t1.Start();
        }

        private void t1_Tick(object sender, EventArgs e)
        {
            string[] frames = {
                "", "A", "AI", "AIO", "AIO_", "AIO_P", "AIO_PC", "AIO_PC_", "AIO_PC_D", "AIO_PC_Do", "AIO_PC_Doc", "AIO_PC_Doct", "AIO_PC_Docto", "AIO_PC_Doctor"
            };

            int index = Array.IndexOf(frames, l1.Text);
            if (index >= 0 && index < frames.Length - 1)
            {
                l1.Text = frames[index + 1];
            }
            else if (index == frames.Length - 1)
            {
                t1.Stop();
                t2.Start();
            }
        }

        private void t2_Tick(object sender, EventArgs e)
        {
            string[] frames = {
                "", "N", "Ng", "Ngu", "Nguy", "Nguye", "Nguyen", "Nguyen ", "Nguyen T", "Nguyen Th", "Nguyen The", "Nguyen The ", "Nguyen The P", "Nguyen The Ph", "Nguyen The Phu", "Nguyen The Phuo", "Nguyen The Phuong", "Nguyen The Phuong ©"
            };

            int index = Array.IndexOf(frames, l2.Text);
            if (index >= 0 && index < frames.Length - 1)
            {
                l2.Text = frames[index + 1];
            }
            else if (index == frames.Length - 1)
            {
                t2.Stop();
            }
        }

        private void l2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(Constants.GITHUB_REPO);
        }
    }
}