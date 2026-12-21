// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class HostsEditorForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            bpanel = new Panel();
            closebtn = new FluentButton();
            savebtn = new FluentButton();
            panel1 = new Panel();
            textBox1 = new RichTextBox();

            bpanel.SuspendLayout();

            panel1.SuspendLayout();

            SuspendLayout();

            bpanel.Controls.Add(closebtn);
            bpanel.Controls.Add(savebtn);
            bpanel.Dock = DockStyle.Bottom;
            bpanel.Location = new Point(0, 491);
            bpanel.Margin = new Padding(2);
            bpanel.Name = "bpanel";
            bpanel.Size = new Size(615, 49);
            bpanel.TabIndex = 0;

            closebtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            closebtn.DialogResult = DialogResult.Cancel;
            closebtn.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            closebtn.Location = new Point(277, 8);
            closebtn.Margin = new Padding(2);
            closebtn.Name = "closebtn";
            closebtn.Size = new Size(162, 31);
            closebtn.TabIndex = 35;
            closebtn.Tag = "themeable";
            closebtn.Text = "Close";
            closebtn.Click += new EventHandler(button1_Click);

            savebtn.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            savebtn.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            savebtn.Location = new Point(443, 8);
            savebtn.Margin = new Padding(2);
            savebtn.Name = "savebtn";
            savebtn.Kind = ButtonKind.Primary;
            savebtn.Size = new Size(162, 31);
            savebtn.TabIndex = 34;
            savebtn.Tag = "themeable";
            savebtn.Text = "Save";
            savebtn.Click += new EventHandler(button7_Click);

            panel1.Controls.Add(textBox1);
            panel1.Dock = DockStyle.Fill;
            panel1.Location = new Point(0, 0);
            panel1.Margin = new Padding(2);
            panel1.Name = "panel1";
            panel1.Size = new Size(615, 491);
            panel1.TabIndex = 1;

            textBox1.BackColor = Color.FromArgb(20, 20, 20);
            textBox1.BorderStyle = BorderStyle.None;
            textBox1.Dock = DockStyle.Fill;
            textBox1.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            textBox1.ForeColor = Color.White;
            textBox1.Location = new Point(0, 0);
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(615, 491);
            textBox1.TabIndex = 0;
            textBox1.Text = "";

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            CancelButton = closebtn;
            ClientSize = new Size(615, 540);

            Controls.Add(panel1);
            Controls.Add(bpanel);

            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            Margin = new Padding(2, 3, 2, 3);
            MinimizeBox = false;
            Name = "HostsEditorForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Hosts Editor";
            Load += new EventHandler(HostsEditor_Load);

            bpanel.ResumeLayout(false);

            panel1.ResumeLayout(false);

            ResumeLayout(false);
        }

        private Panel bpanel;
        private FluentButton closebtn;
        private FluentButton savebtn;
        private Panel panel1;
        private RichTextBox textBox1;
    }
}
