// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class StartupPreviewForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            panel1 = new Panel();
            listPreview = new MoonList();

            panel1.SuspendLayout();

            SuspendLayout();

            panel1.Controls.Add(listPreview);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(0, 0);
            panel1.Name = "panel1";
            panel1.Size = new Size(757, 432);
            panel1.TabIndex = 0;

            listPreview.BackColor = Color.FromArgb(20, 20, 20);
            listPreview.BorderStyle = BorderStyle.None;
            listPreview.Dock = DockStyle.Fill;
            listPreview.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            listPreview.ForeColor = Color.White;
            listPreview.FormattingEnabled = true;
            listPreview.HorizontalScrollbar = true;
            listPreview.ItemHeight = 17;
            listPreview.Location = new Point(0, 0);
            listPreview.Name = "listPreview";
            listPreview.SelectionMode = SelectionMode.None;
            listPreview.Size = new Size(757, 432);
            listPreview.TabIndex = 0;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            ClientSize = new Size(757, 432);

            Controls.Add(panel1);

            DoubleBuffered = true;
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "StartupPreviewForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            SizeGripStyle = SizeGripStyle.Hide;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Startup Items Preview";
            Load += new EventHandler(StartupPreviewForm_Load);

            panel1.ResumeLayout(false);

            ResumeLayout(false);
        }

        private Panel panel1;
        private MoonList listPreview;
    }
}
