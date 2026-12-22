using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Locked design (owner Done 2026-12-22): segmented pill toggle as in
    // ui-demo/about-overview.html — rounded track, active segment filled
    // with accent, inactive muted. Used always-visible in the header for
    // Theme (Warm Paper / Forest Dark) and Language (EN / VI / zh-Hans).
    public sealed class SegmentedToggle : Control
    {
        public string[] Items { get; set; }
        int _selectedIndex;
        bool _suppress;
        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (_selectedIndex == value) { Invalidate(); return; }
                _selectedIndex = value;
                Invalidate();
                if (!_suppress && SelectedIndexChanged != null)
                    SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        public void SetSelectedSilently(int index)
        {
            _suppress = true;
            SelectedIndex = index;
            _suppress = false;
            Invalidate();
        }
        public event EventHandler SelectedIndexChanged;

        Color _track = Color.FromArgb(233, 226, 210);
        Color _accent = Color.FromArgb(63, 98, 126);
        Color _muted = Color.FromArgb(92, 100, 96);
        Color _border = Color.FromArgb(221, 214, 199);

        public SegmentedToggle()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public void ApplyTheme(Palette palette)
        {
            bool dark = OptionsHelper.CurrentOptions != null &&
                OptionsHelper.CurrentOptions.ThemeMode == ThemeMode.Dark;
            _track = dark ? Color.FromArgb(36, 48, 43) : Color.FromArgb(233, 226, 210);
            _accent = dark ? Color.FromArgb(107, 154, 196) : Color.FromArgb(63, 98, 126);
            _muted = dark ? Color.FromArgb(154, 167, 161) : Color.FromArgb(92, 100, 96);
            _border = dark ? Color.FromArgb(44, 58, 53) : Color.FromArgb(221, 214, 199);
            BackColor = palette.WindowBg;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (Items == null || Items.Length == 0) return;
            int index = Math.Min(Items.Length - 1,
                Math.Max(0, e.X * Items.Length / Math.Max(1, Width)));
            SelectedIndex = index;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath track = Rounded(bounds, Height / 2))
            using (var brush = new SolidBrush(_track))
            using (var pen = new Pen(_border))
            {
                g.FillPath(brush, track);
                g.DrawPath(pen, track);
            }
            if (Items == null || Items.Length == 0) return;
            int pad = Draw.SI(4);
            int segW = (Width - pad * 2) / Items.Length;
            for (int i = 0; i < Items.Length; i++)
            {
                var seg = new Rectangle(pad + i * segW, pad,
                    segW - Draw.SI(2), Height - pad * 2);
                bool active = i == SelectedIndex;
                if (active)
                {
                    using (GraphicsPath path = Rounded(seg, seg.Height / 2))
                    using (var brush = new SolidBrush(_accent))
                        g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, Items[i], Font, seg,
                    active ? Color.White : _muted,
                    TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);
            }
        }

        static GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
