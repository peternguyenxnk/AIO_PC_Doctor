// AIO PC Doctor - independently written dialog code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    partial class StartupRestoreForm {
        private IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        // Layout, control names, texts and event wiring are the
        // approved dialog layout; only the code shape is new.
        private void InitializeComponent() {
            backupL = new Label();
            listRestoreItems = new MoonList();
            panel1 = new Panel();
            txtNoBackups = new Label();
            previewBackupB = new FluentButton();
            restoreBackupB = new FluentButton();
            deleteBackupB = new FluentButton();

            panel1.SuspendLayout();

            SuspendLayout();

            backupL.AutoSize = true;
            backupL.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            backupL.ForeColor = Color.DodgerBlue;
            backupL.Location = new Point(7, 9);
            backupL.Margin = new Padding(2, 0, 2, 0);
            backupL.Name = "backupL";
            backupL.Size = new Size(254, 28);
            backupL.TabIndex = 4;
            backupL.Tag = "themeable";
            backupL.Text = "Get your startup entries back";

            listRestoreItems.BackColor = Color.FromArgb(20, 20, 20);
            listRestoreItems.BorderStyle = BorderStyle.None;
            listRestoreItems.Dock = DockStyle.Fill;
            listRestoreItems.DrawMode = DrawMode.OwnerDrawVariable;
            listRestoreItems.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            listRestoreItems.ForeColor = Color.White;
            listRestoreItems.FormattingEnabled = true;
            listRestoreItems.ItemHeight = 21;
            listRestoreItems.Location = new Point(0, 0);
            listRestoreItems.Name = "listRestoreItems";
            listRestoreItems.Size = new Size(364, 383);
            listRestoreItems.TabIndex = 5;
            listRestoreItems.MouseDoubleClick += new MouseEventHandler(listRestoreItems_MouseDoubleClick);

            panel1.Anchor = (AnchorStyles.Top | AnchorStyles.Bottom) | AnchorStyles.Left;
            panel1.BorderStyle = BorderStyle.FixedSingle;
            panel1.Controls.Add(txtNoBackups);
            panel1.Controls.Add(listRestoreItems);
            panel1.Location = new Point(12, 50);
            panel1.Name = "panel1";
            panel1.Size = new Size(366, 385);
            panel1.TabIndex = 6;

            txtNoBackups.BackColor = Color.Transparent;
            txtNoBackups.Dock = DockStyle.Fill;
            txtNoBackups.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold | FontStyle.Italic, GraphicsUnit.Point, (byte)0);
            txtNoBackups.ForeColor = Color.Gold;
            txtNoBackups.Location = new Point(0, 0);
            txtNoBackups.Name = "txtNoBackups";
            txtNoBackups.Size = new Size(364, 383);
            txtNoBackups.TabIndex = 168;
            txtNoBackups.Text = "No backup copies";
            txtNoBackups.TextAlign = ContentAlignment.MiddleCenter;
            txtNoBackups.Visible = false;

            previewBackupB.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            previewBackupB.Location = new Point(383, 50);
            previewBackupB.Margin = new Padding(2);
            previewBackupB.Name = "previewBackupB";
            previewBackupB.Size = new Size(209, 31);
            previewBackupB.TabIndex = 31;
            previewBackupB.Text = "Preview";
            previewBackupB.Click += new EventHandler(button39_Click);

            restoreBackupB.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            restoreBackupB.Location = new Point(383, 85);
            restoreBackupB.Margin = new Padding(2);
            restoreBackupB.Name = "restoreBackupB";
            restoreBackupB.Kind = ButtonKind.Primary;
            restoreBackupB.Size = new Size(209, 31);
            restoreBackupB.TabIndex = 32;
            restoreBackupB.Text = "Restore";
            restoreBackupB.Click += new EventHandler(button1_Click);

            deleteBackupB.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            deleteBackupB.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            deleteBackupB.Location = new Point(383, 404);
            deleteBackupB.Margin = new Padding(2);
            deleteBackupB.Name = "deleteBackupB";
            deleteBackupB.Size = new Size(209, 31);
            deleteBackupB.TabIndex = 33;
            deleteBackupB.Text = "Delete";
            deleteBackupB.Click += new EventHandler(button2_Click);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(20, 20, 20);
            ClientSize = new Size(603, 447);

            Controls.Add(deleteBackupB);
            Controls.Add(restoreBackupB);
            Controls.Add(previewBackupB);
            Controls.Add(panel1);
            Controls.Add(backupL);

            DoubleBuffered = true;
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point, (byte)0);
            ForeColor = Color.White;
            MaximizeBox = false;
            MinimizeBox = false;
            MinimumSize = new Size(552, 486);
            Name = "StartupRestoreForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            SizeGripStyle = SizeGripStyle.Hide;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Restore Startup Items";
            Load += new EventHandler(StartupRestoreForm_Load);

            panel1.ResumeLayout(false);

            ResumeLayout(false);
            PerformLayout();
        }

        private Label backupL;
        private MoonList listRestoreItems;
        private Panel panel1;
        private FluentButton previewBackupB;
        private FluentButton restoreBackupB;
        private FluentButton deleteBackupB;
        private Label txtNoBackups;
    }
}
