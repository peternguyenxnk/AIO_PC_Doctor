// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class HelperForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            lblMessage = new Label();
            btnYes = new FluentButton();
            btnNo = new FluentButton();
            SuspendLayout();

            lblMessage.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point, (byte)161);
            lblMessage.Location = new Point(10, 7);
            lblMessage.Margin = new Padding(2, 0, 2, 0);
            lblMessage.Name = "lblMessage";
            lblMessage.Size = new Size(432, 69);
            lblMessage.TabIndex = 0;
            lblMessage.Text = "Restart to apply changes?";

            btnYes.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnYes.DialogResult = DialogResult.Yes;
            btnYes.Location = new Point(309, 136);
            btnYes.Margin = new Padding(2);
            btnYes.Name = "btnYes";
            btnYes.Kind = ButtonKind.Primary;
            btnYes.Size = new Size(145, 31);
            btnYes.TabIndex = 31;
            btnYes.Tag = "themeable";
            btnYes.Text = "Yes";
            btnYes.Click += new EventHandler(btnYes_Click);

            btnNo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnNo.DialogResult = DialogResult.No;
            btnNo.Location = new Point(160, 136);
            btnNo.Margin = new Padding(2);
            btnNo.Name = "btnNo";
            btnNo.Size = new Size(145, 31);
            btnNo.TabIndex = 32;
            btnNo.Tag = "themeable";
            btnNo.Text = "No";
            btnNo.Click += new EventHandler(btnNo_Click);

            AcceptButton = btnYes;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            CancelButton = btnNo;
            ClientSize = new Size(463, 177);

            Controls.Add(btnNo);
            Controls.Add(btnYes);
            Controls.Add(lblMessage);

            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)161);
            ForeColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Margin = new Padding(2, 3, 2, 3);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "HelperForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Load += new EventHandler(Messager_Load);
            ResumeLayout(false);
        }

        private Label lblMessage;
        private FluentButton btnYes;
        private FluentButton btnNo;
    }
}
