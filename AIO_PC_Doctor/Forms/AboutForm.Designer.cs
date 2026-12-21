// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class AboutForm {
        private IContainer components;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            components = new Container();
            pictureBox1 = new PictureBox();
            l1 = new Label();
            l2 = new LinkLabel();
            t1 = new Timer(components);
            t2 = new Timer(components);
            ((ISupportInitialize)pictureBox1).BeginInit();
            SuspendLayout();

            pictureBox1.Image = global::AIO_PC_Doctor.Properties.Resources.logo;
            pictureBox1.Location = new Point(10, 10);
            pictureBox1.Margin = new Padding(2);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(86, 86);
            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox1.TabIndex = 2;
            pictureBox1.TabStop = false;

            l1.AutoSize = true;
            l1.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            l1.ForeColor = Color.White;
            l1.Location = new Point(102, 10);
            l1.Margin = new Padding(2, 0, 2, 0);
            l1.Name = "l1";
            l1.Size = new Size(0, 28);
            l1.TabIndex = 3;

            l2.AutoSize = true;
            l2.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            l2.ForeColor = Color.DodgerBlue;
            l2.Location = new Point(102, 68);
            l2.Margin = new Padding(2, 0, 2, 0);
            l2.Name = "l2";
            l2.Size = new Size(0, 28);
            l2.TabIndex = 35;
            l2.Tag = "themeable";
            l2.LinkClicked += new LinkLabelLinkClickedEventHandler(l2_LinkClicked);

            t1.Interval = 350;
            t1.Tick += new EventHandler(t1_Tick);

            t2.Interval = 350;
            t2.Tick += new EventHandler(t2_Tick);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            ClientSize = new Size(387, 108);

            Controls.Add(l2);
            Controls.Add(l1);
            Controls.Add(pictureBox1);

            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Margin = new Padding(2, 3, 2, 3);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AboutForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "AIO_PC_Doctor";
            Load += new EventHandler(About_Load);
            ((ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        private PictureBox pictureBox1;
        private Label l1;
        private LinkLabel l2;
        private Timer t1;
        private Timer t2;
    }
}
