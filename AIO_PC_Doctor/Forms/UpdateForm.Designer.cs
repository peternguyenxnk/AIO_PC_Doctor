// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class UpdateForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            txtMessage = new Label();
            btnOK = new FluentButton();
            btnNo = new FluentButton();
            txtVersions = new Label();
            txtChanges = new Label();
            txtInfo = new TextBox();
            SuspendLayout();

            txtMessage.Anchor = (AnchorStyles.Top | AnchorStyles.Left) | AnchorStyles.Right;
            txtMessage.Font = new Font("Segoe UI Semibold", 11.5F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            txtMessage.ForeColor = Color.DodgerBlue;
            txtMessage.Location = new Point(11, 9);
            txtMessage.Margin = new Padding(2, 0, 2, 0);
            txtMessage.Name = "txtMessage";
            txtMessage.Size = new Size(562, 60);
            txtMessage.TabIndex = 62;
            txtMessage.Tag = "themeable";
            txtMessage.Text = "Message";

            btnOK.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnOK.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            btnOK.Location = new Point(442, 464);
            btnOK.Margin = new Padding(2);
            btnOK.Name = "btnOK";
            btnOK.Kind = ButtonKind.Primary;
            btnOK.Size = new Size(131, 31);
            btnOK.TabIndex = 63;
            btnOK.Text = "Yes";

            btnNo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnNo.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            btnNo.Location = new Point(307, 464);
            btnNo.Margin = new Padding(2);
            btnNo.Name = "btnNo";
            btnNo.Size = new Size(131, 31);
            btnNo.TabIndex = 64;
            btnNo.Text = "No";

            txtVersions.Anchor = (AnchorStyles.Top | AnchorStyles.Left) | AnchorStyles.Right;
            txtVersions.Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            txtVersions.ForeColor = Color.White;
            txtVersions.Location = new Point(11, 80);
            txtVersions.Margin = new Padding(2, 0, 2, 0);
            txtVersions.Name = "txtVersions";
            txtVersions.Size = new Size(562, 39);
            txtVersions.TabIndex = 66;
            txtVersions.Tag = "";
            txtVersions.Text = "-";
            txtVersions.TextAlign = ContentAlignment.MiddleCenter;

            txtChanges.AutoSize = true;
            txtChanges.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            txtChanges.ForeColor = Color.DodgerBlue;
            txtChanges.Location = new Point(11, 135);
            txtChanges.Margin = new Padding(2, 0, 2, 0);
            txtChanges.Name = "txtChanges";
            txtChanges.Size = new Size(102, 20);
            txtChanges.TabIndex = 67;
            txtChanges.Tag = "themeable";
            txtChanges.Text = "View changes";

            txtInfo.Anchor = ((AnchorStyles.Top | AnchorStyles.Bottom) | AnchorStyles.Left) | AnchorStyles.Right;
            txtInfo.BackColor = Color.FromArgb(20, 20, 20);
            txtInfo.BorderStyle = BorderStyle.None;
            txtInfo.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            txtInfo.ForeColor = Color.White;
            txtInfo.Location = new Point(15, 168);
            txtInfo.Margin = new Padding(2);
            txtInfo.Multiline = true;
            txtInfo.Name = "txtInfo";
            txtInfo.ReadOnly = true;
            txtInfo.ScrollBars = ScrollBars.Vertical;
            txtInfo.Size = new Size(558, 280);
            txtInfo.TabIndex = 68;
            txtInfo.Text = "Integrator InfoBox";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            ClientSize = new Size(584, 506);

            Controls.Add(txtInfo);
            Controls.Add(txtChanges);
            Controls.Add(txtVersions);
            Controls.Add(btnNo);
            Controls.Add(btnOK);
            Controls.Add(txtMessage);

            DoubleBuffered = true;
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            MinimizeBox = false;
            Name = "UpdateForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            SizeGripStyle = SizeGripStyle.Hide;
            StartPosition = FormStartPosition.CenterScreen;
            Load += new EventHandler(UpdateForm_Load);
            ResumeLayout(false);
            PerformLayout();
        }

        private Label txtMessage;
        private FluentButton btnOK;
        private FluentButton btnNo;
        private Label txtVersions;
        private Label txtChanges;
        private TextBox txtInfo;
    }
}
