using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace AIO_PC_Doctor {
    /// <summary>Disk Health donut (owner Done 2026-12-22): free %
    /// pie right, detail text left in host panel. N/A honest.</summary>
    public sealed class DiskPiePanel : UserControl {
        public double FreePercent = 57;
        public string Caption = "57% free";
        public DiskPiePanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = Math.Min(Width, Height) - 24;
            var r = new Rectangle((Width-d)/2, 12, d, d);
            float sweep = (float)(360 * Math.Max(0, Math.Min(100, FreePercent)) / 100);
            using (var b1 = new SolidBrush(Color.FromArgb(107,154,196)))
                g.FillPie(b1, r, -90, sweep);
            using (var b2 = new SolidBrush(Color.FromArgb(224,201,138)))
                g.FillPie(b2, r, -90 + sweep, 360 - sweep);
            int inner = d * 2 / 3;
            using (var b3 = new SolidBrush(BackColor))
                g.FillEllipse(b3, (Width-inner)/2, 12 + (d-inner)/2, inner, inner);
            using (var f = new Font("Segoe UI", 20, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Caption, f, Brushes.White, new RectangleF(0, 12, Width, d), sf);
        }
    }
}
