// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    internal sealed class MoonMenuRenderer : ToolStripProfessionalRenderer {
        internal MoonMenuRenderer() : base(new MoonColors()) { RoundedEdges = false; }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(p.Layer2)) g.FillRectangle(bg, new Rectangle(Point.Empty, e.Item.Size));
            if (e.Item.Selected && e.Item.Enabled) {
                RectangleF r = new RectangleF(Draw.S(4), Draw.S(2),
                    e.Item.Width - Draw.S(8), e.Item.Height - Draw.S(4));
                using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(4)))
                using (SolidBrush b = new SolidBrush(p.Selection)) g.FillPath(b, path);
                RectangleF bar = new RectangleF(r.X, r.Y + Draw.S(5), Draw.S(3), r.Height - Draw.S(10));
                using (GraphicsPath path = Draw.RoundedRect(bar, Draw.S(1.5f)))
                using (SolidBrush b = new SolidBrush(p.AccentText)) g.FillPath(b, path);
            }
        }
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) {
            if (e.Image == null) return;
            e.Graphics.DrawImage(e.Image, e.ImageRectangle);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            Palette p = ThemeManager.Current;
            e.TextColor = e.Item.Enabled ? p.TextPrimary : p.TextDisabled;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
            Palette p = ThemeManager.Current;
            e.ArrowColor = e.Item.Enabled ? p.TextSecondary : p.TextDisabled;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) {
            Palette p = ThemeManager.Current;
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(p.Stroke))
                e.Graphics.DrawLine(pen, Draw.S(8), y, e.Item.Width - Draw.S(8), y);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            Palette p = ThemeManager.Current;
            using (Pen pen = new Pen(p.Stroke))
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
    }

    internal sealed class MoonColors : ProfessionalColorTable {
        static Palette P { get { return ThemeManager.Current; } }
        public MoonColors() { UseSystemColors = false; }
        public override Color SeparatorLight { get { return P.Stroke; } }
        public override Color SeparatorDark { get { return P.Stroke; } }
        public override Color ToolStripDropDownBackground { get { return P.Layer2; } }
        public override Color ImageMarginGradientBegin { get { return P.Layer2; } }
        public override Color ImageMarginGradientMiddle { get { return P.Layer2; } }
        public override Color ImageMarginGradientEnd { get { return P.Layer2; } }
        public override Color ToolStripBorder { get { return P.Stroke; } }
        public override Color MenuBorder { get { return P.Stroke; } }
        public override Color MenuItemSelected { get { return P.Selection; } }
        public override Color MenuItemSelectedGradientBegin { get { return P.Selection; } }
        public override Color MenuItemSelectedGradientEnd { get { return P.Selection; } }
        public override Color MenuItemBorder { get { return P.Selection; } }
        public override Color MenuItemPressedGradientBegin { get { return P.ControlPressed; } }
        public override Color MenuItemPressedGradientEnd { get { return P.ControlPressed; } }
        public override Color CheckBackground { get { return P.Selection; } }
        public override Color CheckSelectedBackground { get { return P.Selection; } }
        public override Color CheckPressedBackground { get { return P.Selection; } }
    }
}
