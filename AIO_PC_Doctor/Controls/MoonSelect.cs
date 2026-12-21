// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>ComboBox with themed border/chevron painted over the native frame.</summary>
    public sealed class MoonSelect : ComboBox, IThemeable {
        bool _hover;
        public Color BorderColor { get; set; }
        string _emptyText = string.Empty;
        [DefaultValue("")] public string EmptyText { get { return _emptyText; } set { _emptyText = value ?? string.Empty; Invalidate(); } }
        public MoonSelect() {
            FlatStyle = FlatStyle.Flat;
            BorderColor = ThemeManager.Current.Stroke;
        }
        public void ApplyTheme(Palette palette) {
            if (palette == null) return;
            BackColor = palette.InputFill;
            ForeColor = palette.TextPrimary;
            BorderColor = palette.Stroke;
            WindowChrome.ApplyComboTheme(this, palette);
            Invalidate();
        }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            WindowChrome.ApplyComboTheme(this, ThemeManager.Current);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void WndProc(ref Message m) {
            base.WndProc(ref m);
            const int WM_PAINT = 0x000F;
            if (m.Msg != WM_PAINT || DropDownStyle == ComboBoxStyle.Simple || !IsHandleCreated) return;
            Palette p = ThemeManager.Current;
            using (Graphics g = Graphics.FromHwnd(Handle)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int buttonW = SystemInformation.VerticalScrollBarWidth;
                Rectangle button = new Rectangle(Width - buttonW, 0, buttonW, Height);
                using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, button);
                using (Pen pen = new Pen(BackColor, 3)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                using (Pen pen = new Pen(BackColor, 2)) g.DrawRectangle(pen, 2, 2, Width - 5, Height - 5);
                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(4)))
                using (Pen pen = new Pen(_hover || Focused
                        ? ColorMath.Blend(BorderColor, p.TextSecondary, 0.35) : BorderColor))
                    g.DrawPath(pen, path);
                if (Focused)
                    using (Pen pen = new Pen(p.Accent, Draw.S(2)))
                        g.DrawLine(pen, Draw.S(4), Height - 1, Width - Draw.S(4), Height - 1);
                if (string.IsNullOrEmpty(Text) && !string.IsNullOrEmpty(_emptyText))
                    TextRenderer.DrawText(g, _emptyText, Font,
                        new Rectangle(Draw.SI(8), 0, Math.Max(0, button.X - Draw.SI(12)), Height),
                        p.TextSecondary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                float cx = button.X + button.Width / 2f, cy = Height / 2f, s = Draw.S(4);
                using (Pen pen = new Pen(Enabled ? p.TextSecondary : p.TextDisabled, Draw.S(1.3f))) {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[] {
                        new PointF(cx - s, cy - s / 2f), new PointF(cx, cy + s / 2f), new PointF(cx + s, cy - s / 2f) });
                }
            }
        }
    }
}
