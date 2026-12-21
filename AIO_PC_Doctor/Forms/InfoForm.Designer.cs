// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class InfoForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            btnOK = new FluentButton();
            txtInfo = new TextBox();
            copyIPB = new FluentButton();
            SuspendLayout();

            btnOK.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnOK.DialogResult = DialogResult.Yes;
            btnOK.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            btnOK.Location = new Point(522, 492);
            btnOK.Margin = new Padding(2);
            btnOK.Name = "btnOK";
            btnOK.Kind = ButtonKind.Primary;
            btnOK.Size = new Size(159, 31);
            btnOK.TabIndex = 32;
            btnOK.Tag = "themeable";
            btnOK.Text = "OK";
            btnOK.Click += new EventHandler(btnOK_Click);

            txtInfo.Anchor = ((AnchorStyles.Top | AnchorStyles.Bottom) | AnchorStyles.Left) | AnchorStyles.Right;
            txtInfo.BackColor = Color.FromArgb(20, 20, 20);
            txtInfo.BorderStyle = BorderStyle.None;
            txtInfo.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            txtInfo.ForeColor = Color.White;
            txtInfo.Location = new Point(10, 10);
            txtInfo.Margin = new Padding(2);
            txtInfo.Multiline = true;
            txtInfo.Name = "txtInfo";
            txtInfo.ReadOnly = true;
            txtInfo.ScrollBars = ScrollBars.Vertical;
            txtInfo.Size = new Size(671, 471);
            txtInfo.TabIndex = 33;
            txtInfo.Text = "Integrator InfoBox";

            copyIPB.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            copyIPB.DialogResult = DialogResult.Yes;
            copyIPB.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            copyIPB.Location = new Point(359, 492);
            copyIPB.Margin = new Padding(2);
            copyIPB.Name = "copyIPB";
            copyIPB.Size = new Size(159, 31);
            copyIPB.TabIndex = 34;
            copyIPB.Tag = "themeable";
            copyIPB.Text = "Copy";
            copyIPB.Click += new EventHandler(copyIPB_Click);

            AcceptButton = btnOK;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            CancelButton = btnOK;
            ClientSize = new Size(692, 534);

            Controls.Add(copyIPB);
            Controls.Add(txtInfo);
            Controls.Add(btnOK);

            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            Margin = new Padding(2, 3, 2, 3);
            MinimizeBox = false;
            Name = "InfoForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            SizeGripStyle = SizeGripStyle.Hide;
            StartPosition = FormStartPosition.CenterScreen;
            Load += new EventHandler(Info_Load);
            ResumeLayout(false);
            PerformLayout();
        }

        private FluentButton btnOK;
        private TextBox txtInfo;
        private FluentButton copyIPB;
    }
}
