// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed class MoonTree : TreeView, IThemeable {
        public MoonTree() {
            DrawMode = TreeViewDrawMode.OwnerDrawText;
            BorderStyle = BorderStyle.None;
            ShowLines = false;
            FullRowSelect = true;
            HideSelection = false;
        }
        public void ApplyTheme(Palette palette) {
            if (palette == null) return;
            BackColor = palette.InputFill;
            ForeColor = palette.TextPrimary;
            LineColor = palette.Stroke;
            Invalidate();
        }
        protected override void OnDrawNode(DrawTreeNodeEventArgs e) {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.Bounds;
            using (SolidBrush back = new SolidBrush(BackColor)) g.FillRectangle(back, r);
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            if (selected) {
                RectangleF sr = new RectangleF(r.X + Draw.S(2), r.Y + Draw.S(1),
                    r.Width - Draw.S(4), r.Height - Draw.S(2));
                using (GraphicsPath path = Draw.RoundedRect(sr, Draw.S(4)))
                using (SolidBrush b = new SolidBrush(p.Selection)) g.FillPath(b, path);
            }
            Font font = e.Node.NodeFont ?? Font;
            Color color = !Enabled ? p.TextDisabled
                : e.Node.ForeColor != Color.Empty ? e.Node.ForeColor : p.TextPrimary;
            Rectangle textRect = new Rectangle(r.X + Draw.SI(2), r.Y,
                Math.Max(0, r.Width - Draw.SI(4)), r.Height);
            TextRenderer.DrawText(g, e.Node.Text ?? "", font, textRect, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            e.DrawDefault = false;
        }
    }
}
