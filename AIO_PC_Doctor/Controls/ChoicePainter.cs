// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public interface IChoice {
        bool KeyboardCues { get; }
        bool FocusCues { get; }
    }

    /// <summary>Owner-drawn checkbox/radio glyph + label, shared by MoonCheck/MoonRadio.</summary>
    public static class ChoicePainter {
        internal static int GlyphSize(Control c) { return Draw.SI(18); }

        internal static Size PreferredSize(ButtonBase c, Image image) {
            int glyph = GlyphSize(c), gap = Draw.SI(8);
            Size text = TextRenderer.MeasureText(c.Text ?? "", c.Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int imageW = image != null ? Draw.SI(16) + gap : 0;
            int width = glyph + gap + imageW + text.Width + c.Padding.Horizontal + Draw.SI(4);
            int height = Math.Max(Math.Max(glyph, text.Height), Draw.SI(24)) + c.Padding.Vertical;
            return new Size(width, height);
        }

        internal static void Paint(ButtonBase c, Graphics g, bool radio, CheckState state,
                                   bool hover, bool pressed, Image image) {
            Palette p = ThemeManager.Current;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = c.ClientRectangle;
            using (SolidBrush bg = new SolidBrush(c.BackColor)) g.FillRectangle(bg, bounds);
            int glyph = GlyphSize(c), gap = Draw.SI(8);
            RectangleF box = new RectangleF(bounds.Left + c.Padding.Left,
                bounds.Top + (bounds.Height - glyph) / 2f, glyph, glyph);
            bool on = state != CheckState.Unchecked;
            Color fill = !c.Enabled ? p.ControlPressed
                : on ? (pressed ? p.AccentPressed : hover ? p.AccentHover : p.Accent)
                : pressed ? p.ControlPressed : hover ? p.ControlHover : p.InputFill;
            Color border = !c.Enabled ? p.Stroke : on ? fill : p.StrokeStrong;
            using (GraphicsPath path = Shape(box, radio)) {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
            }
            if (on && radio) {
                float d = glyph * 0.44f;
                using (SolidBrush b = new SolidBrush(c.Enabled ? p.OnAccent : p.TextDisabled))
                    g.FillEllipse(b, box.X + (glyph - d) / 2f, box.Y + (glyph - d) / 2f, d, d);
            } else if (state == CheckState.Checked) {
                using (Pen pen = new Pen(c.Enabled ? p.OnAccent : p.TextDisabled, Math.Max(1.4f, Draw.S(1.6f)))) {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[] {
                        new PointF(box.X + glyph * 0.24f, box.Y + glyph * 0.52f),
                        new PointF(box.X + glyph * 0.43f, box.Y + glyph * 0.71f),
                        new PointF(box.X + glyph * 0.77f, box.Y + glyph * 0.31f) });
                }
            } else if (state == CheckState.Indeterminate) {
                using (SolidBrush b = new SolidBrush(c.Enabled ? p.OnAccent : p.TextDisabled))
                    g.FillRectangle(b, box.X + glyph * 0.24f, box.Y + glyph * 0.44f, glyph * 0.52f, Math.Max(2f, glyph * 0.12f));
            }
            int x = (int)(box.Right + gap);
            if (image != null) {
                int s = Draw.SI(16);
                g.DrawImage(image, new Rectangle(x, bounds.Top + (bounds.Height - s) / 2, s, s));
                x += s + gap;
            }
            Rectangle textRect = new Rectangle(x, bounds.Top,
                Math.Max(0, bounds.Right - x - c.Padding.Right), bounds.Height);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            IChoice choice = c as IChoice;
            if (choice == null || !choice.KeyboardCues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(g, c.Text ?? "", c.Font, textRect,
                c.Enabled ? c.ForeColor : p.TextDisabled, flags);
            if (c.Focused && choice != null && choice.FocusCues) {
                RectangleF fr = box; fr.Inflate(Draw.S(2), Draw.S(2));
                using (GraphicsPath path = Shape(fr, radio))
                using (Pen pen = new Pen(p.TextPrimary)) { pen.DashStyle = DashStyle.Dot; g.DrawPath(pen, path); }
            }
        }
        static GraphicsPath Shape(RectangleF r, bool radio) {
            if (!radio) return Draw.RoundedRect(r, Draw.S(4));
            GraphicsPath path = new GraphicsPath(); path.AddEllipse(r); return path;
        }
    }
}
