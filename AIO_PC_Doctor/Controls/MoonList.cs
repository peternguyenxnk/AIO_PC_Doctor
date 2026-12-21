// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Owner-drawn list: selection pill + accent bar, optional per-item
    /// colour, right-aligned badge pill, and a two-column separator layout.</summary>
    public sealed class MoonList : ListBox, IThemeable {
        [Browsable(false)] public Func<object, Color?> ItemColor { get; set; }
        [Browsable(false)] public Func<object, string> ItemBadge { get; set; }
        [Browsable(false)] public Func<object, Color> ItemBadgeColor { get; set; }
        [DefaultValue(null)] public string ColumnSeparator { get; set; }
        [DefaultValue(160)] public int FirstColumnWidth { get; set; }
        string _emptyText = string.Empty;
        [DefaultValue("")] public string EmptyText { get { return _emptyText; } set { _emptyText = value ?? string.Empty; Invalidate(); } }

        public MoonList() {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            FirstColumnWidth = 160;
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
            g.SmoothingMode = SmoothingMode.AntiAlias;
            object item = Items[e.Index];
            string text = GetItemText(item) ?? "";
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush back = new SolidBrush(BackColor)) g.FillRectangle(back, e.Bounds);
            if (selected) {
                RectangleF r = new RectangleF(e.Bounds.X + Draw.S(4), e.Bounds.Y + Draw.S(2),
                    e.Bounds.Width - Draw.S(8), e.Bounds.Height - Draw.S(4));
                using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(4)))
                using (SolidBrush b = new SolidBrush(p.Selection)) g.FillPath(b, path);
                float barH = Math.Max(Draw.S(10), r.Height - Draw.S(10));
                RectangleF bar = new RectangleF(r.X, r.Y + (r.Height - barH) / 2f, Draw.S(3), barH);
                using (GraphicsPath path = Draw.RoundedRect(bar, Draw.S(1.5f)))
                using (SolidBrush b = new SolidBrush(p.Accent)) g.FillPath(b, path);
            }
            int right = e.Bounds.Right - Draw.SI(8);
            string badge = ItemBadge != null ? ItemBadge(item) : null;
            if (!string.IsNullOrEmpty(badge)) {
                Size bs = TextRenderer.MeasureText(badge, Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                float bh = Math.Min(e.Bounds.Height - Draw.S(6), bs.Height + Draw.S(4));
                float bw = bs.Width + Draw.S(14);
                RectangleF br = new RectangleF(right - bw, e.Bounds.Y + (e.Bounds.Height - bh) / 2f, bw, bh);
                Color tint = ItemBadgeColor != null ? ItemBadgeColor(item) : p.AccentText;
                using (GraphicsPath pill = Draw.RoundedRect(br, bh / 2f))
                using (SolidBrush b = new SolidBrush(ColorMath.Blend(BackColor, tint, 0.22)))
                    g.FillPath(b, pill);
                TextRenderer.DrawText(g, badge, Font, Rectangle.Round(br), tint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                right = (int)br.X - Draw.SI(8);
            }
            Color color = Enabled ? ForeColor : p.TextDisabled;
            if (ItemColor != null) {
                Color? c = ItemColor(item);
                if (c.HasValue) color = c.Value;
            }
            int x = e.Bounds.X + Draw.SI(12);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            int sep = string.IsNullOrEmpty(ColumnSeparator) ? -1 : text.IndexOf(ColumnSeparator, StringComparison.Ordinal);
            if (sep >= 0) {
                string first = text.Substring(0, sep);
                string rest = text.Substring(sep + ColumnSeparator.Length);
                int firstW = Draw.SI(FirstColumnWidth);
                TextRenderer.DrawText(g, first, Font,
                    new Rectangle(x, e.Bounds.Y, firstW, e.Bounds.Height), color, flags);
                TextRenderer.DrawText(g, rest, Font,
                    new Rectangle(x + firstW, e.Bounds.Y, Math.Max(0, right - x - firstW), e.Bounds.Height),
                    Enabled ? p.TextSecondary : p.TextDisabled, flags);
            } else {
                TextRenderer.DrawText(g, text, Font,
                    new Rectangle(x, e.Bounds.Y, Math.Max(0, right - x), e.Bounds.Height), color, flags);
            }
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
