// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public enum ButtonKind { Standard, Primary, Subtle }

    public sealed class FluentButton : Button, IThemeable {
        bool _hover, _pressed;
        ButtonKind _kind;
        [DefaultValue(ButtonKind.Standard)]
        public ButtonKind Kind {
            get { return _kind; }
            set { if (_kind != value) { _kind = value; Invalidate(); } }
        }
        public FluentButton() {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
        }
        public void ApplyTheme(Palette palette) { Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnParentBackColorChanged(EventArgs e) { Invalidate(); base.OnParentBackColorChanged(e); }

        protected override void OnPaint(PaintEventArgs e) {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(Parent != null ? Parent.BackColor : p.WindowBg))
                g.FillRectangle(bg, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill, border, text;
            if (!Enabled) {
                fill = p.ControlPressed; border = p.Stroke; text = p.TextDisabled;
            } else if (_kind == ButtonKind.Primary) {
                fill = _pressed ? p.AccentPressed : _hover ? p.AccentHover : p.Accent;
                border = fill; text = p.OnAccent;
            } else if (_kind == ButtonKind.Subtle) {
                fill = _pressed ? p.ControlPressed : _hover ? p.ControlHover : Color.Transparent;
                border = Color.Transparent; text = p.AccentText;
            } else {
                fill = _pressed ? p.ControlPressed : _hover ? p.ControlHover : p.ControlFill;
                border = p.StrokeStrong; text = p.TextPrimary;
            }
            float radius = Draw.S(Palette.ControlRadius);
            using (GraphicsPath path = Draw.RoundedRect(r, radius)) {
                if (fill.A > 0) using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (border.A > 0) using (Pen pen = new Pen(border)) g.DrawPath(pen, path);
            }
            int x = Padding.Left;
            if (Image != null) {
                int s = Math.Min(Draw.SI(16), Height - Draw.SI(8));
                if (s > 0) {
                    g.DrawImage(Image, new Rectangle(x, (Height - s) / 2, s, s));
                    x += s + Draw.SI(6);
                }
            }
            Rectangle textRect = new Rectangle(x, 0, Math.Max(0, Width - x - Padding.Right), Height);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPadding;
            flags |= Image != null ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(g, Text ?? "", Font, textRect, text, flags);
            if (Focused && ShowFocusCues) {
                RectangleF fr = r; fr.Inflate(-Draw.S(2), -Draw.S(2));
                using (GraphicsPath path = Draw.RoundedRect(fr, Math.Max(1f, radius - Draw.S(2))))
                using (Pen pen = new Pen(p.TextPrimary, Draw.S(1.5f))) g.DrawPath(pen, path);
            }
        }
    }
}
