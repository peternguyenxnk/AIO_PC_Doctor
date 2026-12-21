// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed class MoonCheckList : CheckedListBox, IThemeable {
        string _emptyText = string.Empty;
        [DefaultValue("")] public string EmptyText { get { return _emptyText; } set { _emptyText = value ?? string.Empty; Invalidate(); } }
        public MoonCheckList() {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            CheckOnClick = true;
            IntegralHeight = false;
        }
        public void ApplyTheme(Palette palette) {
            if (palette == null) return;
            BackColor = palette.InputFill;
            ForeColor = palette.TextPrimary;
            Invalidate();
        }
        protected override void OnDrawItem(DrawItemEventArgs e) {
            if (e.Index < 0) return;
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush back = new SolidBrush(selected ? p.Selection : BackColor))
                g.FillRectangle(back, e.Bounds);
            CheckState state = GetItemCheckState(e.Index);
            int glyph = Draw.SI(16), gap = Draw.SI(8);
            RectangleF box = new RectangleF(e.Bounds.X + Draw.S(4),
                e.Bounds.Y + (e.Bounds.Height - glyph) / 2f, glyph, glyph);
            bool on = state != CheckState.Unchecked;
            using (System.Drawing.Drawing2D.GraphicsPath path = Draw.RoundedRect(box, Draw.S(4))) {
                using (SolidBrush b = new SolidBrush(on ? p.Accent : p.InputFill)) g.FillPath(b, path);
                using (Pen pen = new Pen(on ? p.Accent : p.StrokeStrong)) g.DrawPath(pen, path);
            }
            if (state == CheckState.Checked) {
                using (Pen pen = new Pen(p.OnAccent, 1.6f)) {
                    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    g.DrawLines(pen, new[] {
                        new PointF(box.X + glyph * 0.24f, box.Y + glyph * 0.52f),
                        new PointF(box.X + glyph * 0.43f, box.Y + glyph * 0.71f),
                        new PointF(box.X + glyph * 0.77f, box.Y + glyph * 0.31f) });
                }
            } else if (state == CheckState.Indeterminate) {
                using (SolidBrush b = new SolidBrush(p.OnAccent))
                    g.FillRectangle(b, box.X + glyph * 0.24f, box.Y + glyph * 0.44f, glyph * 0.52f, 2f);
            }
            int x = (int)(box.Right + gap);
            TextRenderer.DrawText(g, GetItemText(Items[e.Index]) ?? "", Font,
                new Rectangle(x, e.Bounds.Y, Math.Max(0, e.Bounds.Right - x - Draw.SI(4)), e.Bounds.Height),
                Enabled ? ForeColor : p.TextDisabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if ((e.State & DrawItemState.Focus) != 0)
                ControlPaint.DrawFocusRectangle(g, e.Bounds);
        }
        protected override void WndProc(ref Message m) {
            base.WndProc(ref m);
            const int WM_PAINT = 0x000F;
            if (m.Msg == WM_PAINT && IsHandleCreated) {
                Palette p = ThemeManager.Current;
                using (Graphics g = CreateGraphics()) {
                    using (Pen pen = new Pen(Focused ? p.Accent : p.Stroke))
                        g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                    if (Items.Count == 0 && !string.IsNullOrEmpty(_emptyText))
                        TextRenderer.DrawText(g, _emptyText, Font,
                            new Rectangle(Draw.SI(12), 0, Math.Max(0, Width - Draw.SI(24)), Height),
                            p.TextSecondary,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                }
            }
        }
    }
}
