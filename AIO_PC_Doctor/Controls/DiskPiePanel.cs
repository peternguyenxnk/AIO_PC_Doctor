using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace AIO_PC_Doctor {
    /// <summary>Disk Health donut (owner Done 2026-12-22): free %
    /// pie right, detail text left in host panel. N/A honest:
    /// HasData=false draws a muted ring + "N/A", never a fake %.
    /// Host wiring: DiskHealthPanel cards (2026-12-23).</summary>
    public sealed class DiskPiePanel : UserControl, IThemeable {
        public double FreePercent = 57;
        public string Caption = "57% free";
        public bool HasData = true;

        public DiskPiePanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetData(double? freePercent, string caption)
        {
            HasData = freePercent.HasValue;
            FreePercent = freePercent.HasValue
                ? Math.Max(0, Math.Min(100, freePercent.Value)) : 0;
            Caption = caption ?? (HasData
                ? Math.Round(FreePercent) + "% free" : "N/A");
            AccessibleName = Caption;
            Invalidate();
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = palette.Layer1;
            ForeColor = palette.TextPrimary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            Palette p = ThemeManager.Current;
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor == Color.Empty ? p.Layer1 : BackColor);
            int d = Math.Min(Width, Height) - Draw.SI(16);
            if (d < Draw.SI(24)) return; // too small: no clipped donut
            var r = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);
            if (!HasData)
            {
                using (var ring = new Pen(p.Stroke, Math.Max(2f, d / 9f)))
                    g.DrawEllipse(ring, Rectangle.Inflate(r, -Draw.SI(6), -Draw.SI(6)));
            }
            else
            {
                float sweep = (float)(360 * FreePercent / 100);
                // Free = accent, used = warning tint; both palette
                // tokens so Warm Paper / Forest Dark stay readable.
                using (var used = new SolidBrush(p.Warning))
                    g.FillPie(used, r, -90, 360);
                if (sweep > 0)
                    using (var free = new SolidBrush(p.Accent))
                        g.FillPie(free, r, -90, sweep);
                int inner = d * 2 / 3;
                using (var hole = new SolidBrush(BackColor == Color.Empty ? p.Layer1 : BackColor))
                    g.FillEllipse(hole, (Width - inner) / 2, (Height - inner) / 2, inner, inner);
            }
            // Caption in text color on the card surface (was white on
            // light Warm Paper = invisible), sized to the donut.
            float pt = Math.Max(8f, Math.Min(16f, d / 7f));
            using (var f = new Font("Segoe UI", pt, FontStyle.Bold))
            using (var brush = new SolidBrush(p.TextPrimary))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Caption, f, brush, new RectangleF(0, 0, Width, Height), sf);
        }
    }
}
