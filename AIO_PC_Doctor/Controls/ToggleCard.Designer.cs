namespace AIO_PC_Doctor
{
    // Designer-owned half of ToggleCard. The constructor in
    // ToggleCard.cs undocks everything and lays the row out by
    // hand; the values here are the design-time starting point.
    partial class ToggleCard
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Panel Panel;
        internal System.Windows.Forms.Label Label;
        internal MoonToggle Toggle;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            Label = new System.Windows.Forms.Label();
            Panel = new System.Windows.Forms.Panel();
            Toggle = new MoonToggle();

            Panel.SuspendLayout();
            SuspendLayout();

            // Tweak name; clicking it opens the explanation bubble.
            Label.Name = "Label";
            Label.Text = "label1";
            Label.Location = new System.Drawing.Point(0, 0);
            Label.Size = new System.Drawing.Size(266, 32);
            Label.TabIndex = 1;
            Label.Dock = System.Windows.Forms.DockStyle.Fill;
            Label.AutoEllipsis = true;
            Label.Cursor = System.Windows.Forms.Cursors.Hand;
            Label.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            Label.Click += Label_Click;
            Label.MouseEnter += Label_MouseEnter;
            Label.MouseLeave += Label_MouseLeave;
            Label.MouseHover += Label_MouseHover;

            // On/off switch.
            Toggle.Name = "Toggle";
            Toggle.Location = new System.Drawing.Point(266, 0);
            Toggle.Size = new System.Drawing.Size(46, 32);
            Toggle.MinimumSize = new System.Drawing.Size(46, 22);
            Toggle.TabIndex = 2;
            Toggle.Dock = System.Windows.Forms.DockStyle.Right;
            Toggle.UseVisualStyleBackColor = true;
            Toggle.CheckedChanged += Toggle_CheckedChanged;

            // Host panel carrying label and switch.
            Panel.Name = "Panel";
            Panel.Location = new System.Drawing.Point(14, 4);
            Panel.Size = new System.Drawing.Size(312, 32);
            Panel.TabIndex = 0;
            Panel.Dock = System.Windows.Forms.DockStyle.Fill;
            Panel.Controls.Add(Label);
            Panel.Controls.Add(Toggle);

            // The card itself.
            Name = "ToggleCard";
            Size = new System.Drawing.Size(334, 40);
            Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            Padding = new System.Windows.Forms.Padding(14, 4, 8, 4);
            Font = new System.Drawing.Font("Segoe UI", 10F,
                System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, (byte)0);
            DoubleBuffered = true;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Controls.Add(Panel);

            Panel.ResumeLayout(false);
            Panel.PerformLayout();
            ResumeLayout(false);
        }
    }
}
