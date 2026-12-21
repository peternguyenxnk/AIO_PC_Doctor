namespace AIO_PC_Doctor
{
    // Designer-owned half of AppCard: child controls, their
    // design-time geometry and disposal. Runtime layout, theming
    // and behaviour live in AppCard.cs.
    partial class AppCard
    {
        private System.ComponentModel.IContainer components = null;

        internal MoonCheck appTitle;
        internal System.Windows.Forms.PictureBox appImage;
        internal System.Windows.Forms.Label appSubtitle;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                GlyphTint.Release(appImage, OwnsImage);
                if (components != null) components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            appTitle = new MoonCheck();
            appImage = new System.Windows.Forms.PictureBox();
            appSubtitle = new System.Windows.Forms.Label();

            ((System.ComponentModel.ISupportInitialize)appImage).BeginInit();
            SuspendLayout();

            // Title check box (design-time spot; OnLayout moves it).
            appTitle.Name = "appTitle";
            appTitle.Text = "App Title";
            appTitle.AutoSize = true;
            appTitle.Location = new System.Drawing.Point(38, 5);
            appTitle.Size = new System.Drawing.Size(89, 24);
            appTitle.TabIndex = 165;
            appTitle.Font = new System.Drawing.Font("Segoe UI", 10F,
                System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point, (byte)0);
            appTitle.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            appTitle.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            appTitle.UseVisualStyleBackColor = true;

            // Logo picture.
            appImage.Name = "appImage";
            appImage.Location = new System.Drawing.Point(8, 5);
            appImage.Size = new System.Drawing.Size(24, 24);
            appImage.TabIndex = 166;
            appImage.TabStop = false;
            appImage.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            appImage.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;

            // Package-name / description label, hidden until used.
            appSubtitle.Name = "appSubtitle";
            appSubtitle.Text = "Package name";
            appSubtitle.AutoSize = true;
            appSubtitle.Location = new System.Drawing.Point(64, 29);
            appSubtitle.Size = new System.Drawing.Size(70, 13);
            appSubtitle.TabIndex = 167;
            appSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            appSubtitle.ForeColor = System.Drawing.Color.Gray;
            appSubtitle.UseMnemonic = false;
            appSubtitle.Visible = false;

            // The card itself. Add order sets the z-order.
            Name = "AppCard";
            Size = new System.Drawing.Size(172, 34);
            Padding = new System.Windows.Forms.Padding(0, 0, 8, 5);
            Font = new System.Drawing.Font("Segoe UI", 9F);
            DoubleBuffered = true;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Controls.Add(appTitle);
            Controls.Add(appImage);
            Controls.Add(appSubtitle);

            ((System.ComponentModel.ISupportInitialize)appImage).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
