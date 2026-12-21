using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Layout;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Shared painting for the rounded "layer 1" surfaces in this file:
    /// clear to whatever is behind the control, then fill and outline a
    /// rounded rectangle inset by half a pixel so the stroke stays crisp.
    /// </summary>
    static class LayerSurface {
        internal static void Paint(Control owner, Graphics g)
        {
            Palette palette = ThemeManager.Current;
            g.Clear(owner.Parent != null ? owner.Parent.BackColor : palette.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF bounds = new RectangleF(0.5f, 0.5f, owner.Width - 1.5f, owner.Height - 1.5f);
            using (GraphicsPath shape = Draw.RoundedRect(bounds, Draw.S(10)))
            {
                using (SolidBrush fill = new SolidBrush(palette.Layer1))
                    g.FillPath(fill, shape);
                using (Pen edge = new Pen(palette.Stroke, Math.Max(1f, Draw.S(1f))))
                    g.DrawPath(edge, shape);
            }
        }
    }

    /// <summary>Rounded surface used to group related content.</summary>
    public sealed class CardPanel : Panel, IThemeable, IThemeContainer {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            // Standard card padding in logical pixels (left 20, right 16
            // for the controls' right inset). AutoScale scales designer
            // cards once; runtime hosts set device pixels explicitly.
            Padding = new Padding(20, 16, 16, 16);
        }

        [DefaultValue(typeof(Padding), "20, 16, 16, 16")]
        public new Padding Padding
        {
            get { return base.Padding; }
            set { base.Padding = value; }
        }

        public Color ChildSurface { get { return ThemeManager.Current.Layer1; } }

        public void ApplyTheme(Palette palette)
        {
            BackColor = palette.Layer1;
            ForeColor = palette.TextPrimary;
            if (AutoScroll) ThemeManager.ThemeScrollbars(this);
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            Invalidate();
            base.OnParentBackColorChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            LayerSurface.Paint(this, e.Graphics);
        }
    }

    internal static class LayoutUtil {
        // Control.Visible is false whenever any ancestor is hidden, which
        // makes it useless for layout inside a not-yet-shown page. The
        // control's own state flag (bit 0x2) is the value layout needs.
        static readonly MethodInfo OwnVisibleState = typeof(Control).GetMethod(
            "GetState", BindingFlags.Instance | BindingFlags.NonPublic,
            null, new[] { typeof(int) }, null);

        /// <summary>The control's own Visible flag, ignoring hidden ancestors.</summary>
        internal static bool IsShown(Control control)
        {
            if (control.Visible) return true;
            if (OwnVisibleState == null) return false;
            return (bool)OwnVisibleState.Invoke(control, new object[] { 0x2 });
        }

        static readonly MethodInfo ArrangedSetBounds = FindArrangedSetBounds();

        static MethodInfo FindArrangedSetBounds()
        {
            Type arranged = typeof(Control).Assembly
                .GetType("System.Windows.Forms.Layout.IArrangedElement");
            return arranged == null
                ? null
                : arranged.GetMethod("SetBounds", new[] { typeof(Rectangle), typeof(BoundsSpecified) });
        }

        /// <summary>
        /// Moves a control the way the built-in layout engines do. The
        /// public setters mark bounds as user-specified, which makes
        /// AutoScale scale them again on every nested scaling pass.
        /// </summary>
        internal static void Arrange(Control control, Rectangle bounds)
        {
            if (control.Bounds == bounds) return;
            if (ArrangedSetBounds != null)
                ArrangedSetBounds.Invoke(control, new object[] { bounds, BoundsSpecified.None });
            else
                control.Bounds = bounds;
        }
    }

    /// <summary>
    /// Vertical stack. Children anchored Left|Right stretch to the full
    /// width, and the panel can size its own height to its content so it
    /// can live inside a <see cref="ColumnsPanel"/>.
    /// </summary>
    public sealed class StackPanel : Panel {
        static readonly StackLayoutEngine SharedEngine = new StackLayoutEngine();
        bool _autoHeight = true;

        public StackPanel()
        {
            Margin = new Padding(0);
        }

        public override LayoutEngine LayoutEngine
        {
            get { return SharedEngine; }
        }

        [DefaultValue(true)]
        [Category("Layout")]
        [Description("Resizes the panel height to fit its visible children.")]
        public bool AutoHeight
        {
            get { return _autoHeight; }
            set { _autoHeight = value; PerformLayout(); }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.VisibleChanged += ChildVisibilityChanged;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            e.Control.VisibleChanged -= ChildVisibilityChanged;
            base.OnControlRemoved(e);
            PerformLayout();
        }

        void ChildVisibilityChanged(object sender, EventArgs e)
        {
            PerformLayout();
        }

        sealed class StackLayoutEngine : LayoutEngine {
            public override bool Layout(object container, LayoutEventArgs layoutEventArgs)
            {
                StackPanel panel = (StackPanel)container;
                Rectangle area = panel.DisplayRectangle;
                Padding pad = panel.Padding;
                int innerWidth = Math.Max(0, area.Width - pad.Horizontal);
                int cursorY = area.Top + pad.Top;
                bool placedAny = false;

                // Controls are in z-order; the designer adds them so
                // index order is top-to-bottom.
                foreach (Control child in panel.Controls)
                {
                    // Honour the child's own flag: Visible is false for
                    // every child while the parent page is hidden.
                    if (!LayoutUtil.IsShown(child)) continue;
                    placedAny = true;

                    Padding margin = child.Margin;
                    bool stretch = (child.Anchor & (AnchorStyles.Left | AnchorStyles.Right))
                        == (AnchorStyles.Left | AnchorStyles.Right);

                    int width = stretch ? Math.Max(0, innerWidth - margin.Horizontal) : child.Width;
                    if (child.AutoSize && !stretch)
                        width = child.GetPreferredSize(new Size(innerWidth - margin.Horizontal, 0)).Width;
                    int height = child.AutoSize && !stretch
                        ? child.GetPreferredSize(new Size(width, 0)).Height
                        : child.Height;

                    cursorY += margin.Top;
                    LayoutUtil.Arrange(child, new Rectangle(
                        area.Left + pad.Left + margin.Left, cursorY, width, height));
                    cursorY += child.Height + margin.Bottom;
                }

                if (panel._autoHeight && !panel.AutoScroll)
                {
                    int fitted = (placedAny ? cursorY - area.Top : pad.Top) + pad.Bottom;
                    if (panel.Height != fitted)
                    {
                        LayoutUtil.Arrange(panel,
                            new Rectangle(panel.Left, panel.Top, panel.Width, fitted));
                        // Height changed: the parent must lay out again.
                        return true;
                    }
                }

                return false;
            }
        }
    }

    /// <summary>
    /// Responsive masonry layout: children (usually <see cref="StackPanel"/>
    /// sections) go into the currently shortest of one or two columns,
    /// depending on the available width. Scrolls vertically when needed.
    /// </summary>
    public sealed class ColumnsPanel : Panel {
        int _maxColumns = 2;
        int _minColumnWidth = 380; // logical px
        int _gap = 18;             // logical px: column and section gap
        bool _layingOut;
        string _lastGeometry;

        public ColumnsPanel()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            Padding = new Padding(20); // logical page padding
        }

        [DefaultValue(true)]
        public override bool AutoScroll
        {
            get { return base.AutoScroll; }
            set { base.AutoScroll = value; }
        }

        [DefaultValue(2)]
        [Category("Layout")]
        public int MaxColumns
        {
            get { return _maxColumns; }
            set { _maxColumns = Math.Max(1, value); PerformLayout(); }
        }

        [DefaultValue(400)]
        [Category("Layout")]
        [Description("Minimum column width (in 96 DPI pixels) before the panel falls back to fewer columns.")]
        public int MinColumnWidth
        {
            get { return _minColumnWidth; }
            set { _minColumnWidth = Math.Max(50, value); PerformLayout(); }
        }

        [DefaultValue(20)]
        [Category("Layout")]
        public int Gap
        {
            get { return _gap; }
            set { _gap = Math.Max(0, value); PerformLayout(); }
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.SizeChanged += ChildChanged;
            e.Control.VisibleChanged += ChildChanged;
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            e.Control.SizeChanged -= ChildChanged;
            e.Control.VisibleChanged -= ChildChanged;
            base.OnControlRemoved(e);
        }

        void ChildChanged(object sender, EventArgs e)
        {
            if (!_layingOut) PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            if (_layingOut) return;
            _layingOut = true;
            try
            {
                PlaceChildren();
            }
            finally
            {
                _layingOut = false;
            }
            base.OnLayout(levent);
        }

        void PlaceChildren()
        {
            int gap = Draw.SI(_gap);
            // Always reserve the vertical scrollbar's width plus a safe
            // margin: ClientSize includes the scrollbar area, so without
            // this the right column slides under the scrollbar and clips
            // at the viewport edge, worst at 150/200% DPI.
            int scrollReserve = AutoScroll
                ? SystemInformation.VerticalScrollBarWidth + Draw.SI(12)
                : Draw.SI(4);
            int available = Math.Max(0, ClientSize.Width - Padding.Horizontal - scrollReserve);

            int columns = _maxColumns;
            while (columns > 1
                && (available - gap * (columns - 1)) / columns < Draw.SI(_minColumnWidth))
                columns--;

            int columnWidth = Math.Max(0, (available - gap * (columns - 1)) / columns);
            LogGeometry(columns, columnWidth, gap, scrollReserve);

            int[] columnHeights = new int[columns];
            Point scroll = AutoScrollPosition;

            for (int i = 0; i < Controls.Count; i++)
            {
                Control child = Controls[i];
                if (!LayoutUtil.IsShown(child)) continue;

                int column = ShortestColumn(columnHeights);

                // Width first, so an auto-height child can settle its
                // height before its final position is chosen.
                if (child.Width != columnWidth)
                    LayoutUtil.Arrange(child,
                        new Rectangle(child.Left, child.Top, columnWidth, child.Height));
                if (child is StackPanel) child.PerformLayout();

                int x = Padding.Left + column * (columnWidth + gap);
                int y = Padding.Top + columnHeights[column];
                LayoutUtil.Arrange(child,
                    new Rectangle(x + scroll.X, y + scroll.Y, child.Width, child.Height));

                columnHeights[column] += child.Height + gap;
            }
        }

        static int ShortestColumn(int[] heights)
        {
            int shortest = 0;
            for (int i = 1; i < heights.Length; i++)
                if (heights[i] < heights[shortest]) shortest = i;
            return shortest;
        }

        void LogGeometry(int columns, int columnWidth, int gap, int scrollReserve)
        {
            string key = columns + "/" + columnWidth + "/" + gap + "/"
                + Padding.Horizontal + "/" + scrollReserve;
            if (key == _lastGeometry) return;
            _lastGeometry = key;
            AppLog.Info("ui", "ColumnsPanel " + Name + " columns=" + columns
                + " colWidth=" + columnWidth + " gap=" + gap
                + " padding=" + Padding + " scrollReserve=" + scrollReserve
                + " client=" + ClientSize
                + " fontPt=" + (Font != null ? Font.SizeInPoints.ToString("0.0") : "?")
                + " dpiScale=" + Draw.DpiScale.ToString("0.00"));
        }
    }

    /// <summary>Group box with a Fluent card look (rounded border, caption on top).</summary>
    public sealed class FluentGroup : GroupBox, IThemeable, IThemeContainer {
        public FluentGroup()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            // Section caption standard: 13pt semibold, exact pt.
            Font = Typography.Get(Typography.SectionPt, Typography.Weight.Semibold);
        }

        // Bounds may AutoScale; the caption font must not multiply.
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            Typography.Pin(this, Typography.SectionPt, Typography.Weight.Semibold);
        }

        public Color ChildSurface { get { return ThemeManager.Current.Layer1; } }

        public void ApplyTheme(Palette palette)
        {
            Typography.Pin(this, Typography.SectionPt, Typography.Weight.Semibold);
            BackColor = palette.Layer1;
            ForeColor = palette.TextSecondary;
            Invalidate();
        }

        public override Rectangle DisplayRectangle
        {
            get
            {
                int top = Font.Height + Draw.SI(14);
                int side = Draw.SI(12);
                return new Rectangle(side, top,
                    Math.Max(0, Width - side * 2),
                    Math.Max(0, Height - top - side));
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            LayerSurface.Paint(this, e.Graphics);

            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            Rectangle caption = new Rectangle(Draw.SI(12), Draw.SI(8),
                Width - Draw.SI(24), Font.Height + 2);
            TextRenderer.DrawText(g, Text, Font, caption,
                Enabled ? palette.TextPrimary : palette.TextDisabled,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis);
        }
    }
}
