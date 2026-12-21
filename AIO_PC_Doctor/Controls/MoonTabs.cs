using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security.Permissions;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Owner-drawn tab strip. Headers always show a complete (possibly
    // shortened) caption: the strip uses a fixed header width taken
    // from the widest caption and wraps onto extra rows instead of
    // letting the native control squeeze captions into ellipses.
    // When HideHeaders is set the strip acts as a plain page host and
    // some other control (the sidebar) drives navigation.
    [
        ComVisible(true), ClassInterface(ClassInterfaceType.AutoDispatch),
        DefaultProperty("TabPages"), DefaultEvent("SelectedIndexChanged")
    ]
    public sealed class MoonTabs : TabControl, IThemeable, IThemeContainer
    {
        // ---- designer-facing switches --------------------------------
        // BorderEdges / IndicatorSize / BorderSize / DividerSize are
        // kept for designer compatibility; the current rendering does
        // not draw borders, dividers or a separate indicator, so the
        // size setters deliberately pin their values at zero.

        [Category("Custom"), Description("Indicates whether or not you the components Tabpages Headers have border edges."), DefaultValue(false)]
        public bool BorderEdges { get; set; }

        int _borderSize;
        [Category("Custom"), Description("The size of the components border."), DefaultValue(0)]
        public int BorderSize
        {
            get { return _borderSize; }
            set { _borderSize = 0; }
        }

        [Category("Custom"), Description("The size of the components Indicator."), DefaultValue(0)]
        public int IndicatorSize { get; set; }

        int _dividerSize;
        [Category("Custom"), Description("The size of the components Divider."), DefaultValue(0)]
        public int DividerSize
        {
            get { return _dividerSize; }
            set { _dividerSize = value.LimitToRange(0, 0); }
        }

        [Category("Custom"), Description("Indicates whether or not you can rearrange the components Tabpages.  CLICK on the Tabpages HEADER with the LEFT mousebutton and HOLD DOWN the <SHIFT> KEY, to drag it LEFT or RIGHT."), DefaultValue(false)]
        public bool CanDrag { get; set; }

        bool _headersHidden;
        [Category("Custom"), Description("Hides the tab headers at runtime (navigation is provided by another control)."), DefaultValue(false)]
        public bool HideHeaders
        {
            get { return _headersHidden; }
            set
            {
                _headersHidden = value;
                Multiline = !value;
            }
        }

        // Invariants no caller or designer may undo: fixed-width
        // headers (never one-row ellipsis) and wrapping whenever the
        // headers are visible at all.
        public new TabSizeMode SizeMode
        {
            get { return base.SizeMode; }
            set { base.SizeMode = TabSizeMode.Fixed; }
        }

        public new bool Multiline
        {
            get { return base.Multiline; }
            set { base.Multiline = !_headersHidden; }
        }

        // ---- runtime state -------------------------------------------
        int _hovered = -1;
        bool _sizing;

        // Shift+drag reordering: the three input flags, the captured
        // header image and where it is currently drawn / may go.
        bool _dragging, _buttonHeld, _shiftHeld;
        Bitmap _dragImage;
        Point _dragDrawAt, _dragLimit, _dragHome;
        int _dropTarget = -1;

        public MoonTabs()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.CacheText, true);

            Alignment = TabAlignment.Top;
            Margin = new Padding(0);
            Padding = new Point(Draw.SI(13), Draw.SI(7));
            base.ItemSize = new Size(Draw.SI(160), Draw.SI(36));
            base.Multiline = true;
            ShowToolTips = true;
            base.SizeMode = TabSizeMode.Fixed;
        }

        protected override CreateParams CreateParams
        {
            [SecurityPermission(SecurityAction.Demand, Flags = SecurityPermissionFlag.UnmanagedCode)]
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: flicker-free painting
                return cp;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ReleaseDragImage();
            base.Dispose(disposing);
        }

        void ReleaseDragImage()
        {
            if (_dragImage == null) return;
            _dragImage.Dispose();
            _dragImage = null;
        }

        // ---- caption shortening --------------------------------------
        // Short captions on the strip, full caption in the tooltip.
        // A leading numbering prefix ("3 · ") is dropped and a handful
        // of known long captions (EN/VI) map to a short form.
        static readonly Dictionary<string, string> ShortForms = new Dictionary<string, string>
        {
            { "Browser & Extensions", "Browser" },
            { "Trình duyệt & Tiện ích", "Tiện ích" },
            { "Screenshot / Capture", "Screenshot" },
            { "Screenshot / Chụp màn hình", "Screenshot" },
            { "Hash & Duplicates", "Hash" },
            { "Hash & Trùng lặp", "Hash" },
            { "Device Health & Drivers", "Drivers" },
            { "Sức khỏe thiết bị & Driver", "Drivers" },
            { "Driver Backup & Restore", "Driver Backup" },
            { "Sao lưu & Khôi phục Driver", "Driver Backup" },
            { "Troubleshoot Commands", "Commands" },
            { "Lệnh xử lý sự cố", "Lệnh sự cố" },
            { "Error Messages & Fixes", "Errors" },
            { "Thông báo lỗi & Khắc phục", "Thông báo lỗi" },
        };

        internal static string ShortTabText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string caption = text.Trim();
            int separator = caption.IndexOf("·");
            if (separator > 0 && separator <= 4)
                caption = caption.Substring(separator + 1).Trim();
            string shortened;
            return ShortForms.TryGetValue(caption, out shortened) ? shortened : caption;
        }

        // ---- header sizing -------------------------------------------
        internal void UpdateTabItemSize()
        {
            // Setting ItemSize can raise Resize/layout synchronously;
            // the guard keeps OnResize -> sizing -> ItemSize from
            // feeding back on itself before the window ever shows.
            if (_sizing || HideHeaders || TabCount == 0) return;
            _sizing = true;
            try
            {
                int widest = 0;
                foreach (TabPage page in TabPages)
                    widest = Math.Max(widest,
                        TextRenderer.MeasureText(ShortTabText(page.Text), Font).Width);

                int width = widest + Draw.SI(34);
                if (Width > 0)
                    width = Math.Min(width, Math.Max(Draw.SI(90), Width - Draw.SI(8)));

                if (!base.Multiline) base.Multiline = true;
                if (base.SizeMode != TabSizeMode.Fixed) base.SizeMode = TabSizeMode.Fixed;

                Size size = new Size(width, Math.Max(Draw.SI(36), Font.Height + Draw.SI(16)));
                if (base.ItemSize != size) base.ItemSize = size;
            }
            finally { _sizing = false; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateTabItemSize();
            foreach (TabPage page in TabPages) page.ToolTipText = page.Text;
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateTabItemSize();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateTabItemSize();
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            TabPage page = e.Control as TabPage;
            if (page != null)
            {
                page.ToolTipText = page.Text;
                page.TextChanged += OnPageCaptionChanged;
            }
            if (IsHandleCreated) UpdateTabItemSize();
        }

        protected override void OnControlRemoved(ControlEventArgs e)
        {
            TabPage page = e.Control as TabPage;
            if (page != null) page.TextChanged -= OnPageCaptionChanged;
            base.OnControlRemoved(e);
        }

        void OnPageCaptionChanged(object sender, EventArgs e)
        {
            TabPage page = sender as TabPage;
            if (page != null) page.ToolTipText = page.Text;
            UpdateTabItemSize();
            Invalidate();
        }

        // ---- Shift+drag reordering -----------------------------------
        int HeaderAt(Point point)
        {
            for (int i = 0; i < TabCount; i++)
                if (GetTabRect(i).Contains(point)) return i;
            return -1;
        }

        // Reconciles the drag state with the current input flags;
        // starting a drag snapshots the selected header, ending one
        // drops the snapshot.
        void SyncDragState()
        {
            bool wanted = CanDrag && _buttonHeld && _shiftHeld && !HideHeaders && SelectedIndex >= 0;
            if (_dragging == wanted) return;

            if (wanted)
            {
                if (!SnapshotSelectedHeader()) return;
                _dragging = true;
            }
            else
            {
                _dragging = false;
                _dropTarget = -1;
                ReleaseDragImage();
            }
            Invalidate();
        }

        bool SnapshotSelectedHeader()
        {
            if (TabCount == 0 || Width <= 0 || Height <= 0 || SelectedIndex < 0) return false;

            Rectangle header = GetTabRect(SelectedIndex);
            if (header.Width <= 0 || header.Height <= 0) return false;

            _dragDrawAt = header.Location;
            _dragHome = header.Location;

            // Furthest origin the floating header may be drawn at:
            // the strip's outer extent minus the image size.
            int stripRight = 0, stripBottom = 0;
            for (int i = 0; i < TabCount; i++)
            {
                Rectangle bounds = GetTabRect(i);
                stripRight = Math.Max(stripRight, bounds.Right);
                stripBottom = Math.Max(stripBottom, bounds.Bottom);
            }

            Rectangle capture = header;
            capture.Width = Math.Min(capture.Width + 1, Width - capture.X);
            capture.Height = Math.Min(capture.Height + 1, Height - capture.Y);
            if (capture.Width <= 0 || capture.Height <= 0) return false;

            _dragLimit = new Point(
                Math.Max(0, stripRight - capture.Width),
                Math.Max(0, stripBottom - capture.Height));

            // Only a real Shift+drag pays for a snapshot; plain clicks
            // never allocate one.
            using (Bitmap whole = new Bitmap(Width, Height))
            {
                DrawToBitmap(whole, ClientRectangle);
                Bitmap clipped = whole.Clone(capture, whole.PixelFormat);
                ReleaseDragImage();
                _dragImage = clipped;
            }
            return true;
        }

        void SwapSelectedWith(int dropIndex)
        {
            if (dropIndex < 0 || dropIndex >= TabCount || dropIndex == SelectedIndex) return;
            int sourceIndex = TabPages.IndexOf(SelectedTab);
            if (sourceIndex < 0) return;

            TabPage displaced = TabPages[dropIndex];
            TabPages[dropIndex] = SelectedTab;
            TabPages[sourceIndex] = displaced;

            if (SelectedIndex == sourceIndex) SelectedIndex = dropIndex;
            else if (SelectedIndex == dropIndex) SelectedIndex = sourceIndex;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _buttonHeld = false;
                _shiftHeld = (ModifierKeys & Keys.Shift) == Keys.Shift;
                if (CanDrag && !HideHeaders)
                    _buttonHeld = HeaderAt(e.Location) >= 0;
            }
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) SyncDragState();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hovered = HideHeaders ? -1 : HeaderAt(e.Location);
            bool repaint = hovered != _hovered;
            _hovered = hovered;

            if (_dragging)
            {
                Point drawnBefore = _dragDrawAt;
                int targetBefore = _dropTarget;

                // The floating header slides along its own row/column.
                if (Alignment == TabAlignment.Top || Alignment == TabAlignment.Bottom)
                    _dragDrawAt = new Point(Math.Max(0, Math.Min(e.X, _dragLimit.X)), _dragHome.Y);
                else
                    _dragDrawAt = new Point(_dragHome.X, Math.Max(0, Math.Min(e.Y, _dragLimit.Y)));

                _dropTarget = HeaderAt(e.Location);
                repaint |= _dragDrawAt != drawnBefore || _dropTarget != targetBefore;
            }

            if (repaint) Invalidate();
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                bool wasDragging = _dragging;
                int dropIndex = _dropTarget;
                _buttonHeld = false;
                SyncDragState();
                if (wasDragging) SwapSelectedWith(dropIndex);
                _dropTarget = -1;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            _shiftHeld = e.Shift;
            SyncDragState();
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            _shiftHeld = e.Shift;
            SyncDragState();
            base.OnKeyUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            bool repaint = _hovered != -1 || (_dragging && _dropTarget != -1);
            _hovered = -1;
            if (_dragging) _dropTarget = -1;
            if (repaint) Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && _buttonHeld)
            {
                _buttonHeld = false;
                _shiftHeld = false;
                SyncDragState();
            }
        }

        protected override void WndProc(ref Message m)
        {
            // TCM_ADJUSTRECT: with headers hidden the page fills the
            // whole control (sidebar navigation layout).
            if (m.Msg == 0x1328 && HideHeaders && !DesignMode)
            {
                m.Result = (IntPtr)1;
                return;
            }
            base.WndProc(ref m);
        }

        // ---- theming / painting --------------------------------------
        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        Color IThemeContainer.ChildSurface
        {
            get { return Parent != null ? Parent.BackColor : ThemeManager.Current.WindowBg; }
        }

        bool Vertical
        {
            get { return Alignment == TabAlignment.Left || Alignment == TabAlignment.Right; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (DesignMode) return;

            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : palette.WindowBg);
            if (HideHeaders || TabCount == 0) return;

            PaintSeparator(g, palette);
            for (int i = 0; i < TabCount; i++) PaintHeader(g, palette, i);

            if (_dragging && _dragImage != null)
                g.DrawImage(_dragImage, _dragDrawAt);
        }

        void PaintSeparator(Graphics g, Palette palette)
        {
            // Hairline between the header strip and the page content.
            using (Pen line = new Pen(palette.Stroke))
            {
                Rectangle display = DisplayRectangle;
                if (Alignment == TabAlignment.Top)
                    g.DrawLine(line, 0, display.Top - 1, Width, display.Top - 1);
                else if (Alignment == TabAlignment.Bottom)
                    g.DrawLine(line, 0, display.Bottom, Width, display.Bottom);
            }
        }

        void PaintHeader(Graphics g, Palette palette, int index)
        {
            Rectangle head = GetTabRect(index);
            bool selected = index == SelectedIndex;
            bool hovered = index == _hovered;
            string caption = ShortTabText(TabPages[index].Text);

            if (selected || hovered)
            {
                Color fill = selected
                    ? ColorMath.Blend(palette.WindowBg, palette.Accent, palette.IsDark ? 0.22 : 0.14)
                    : palette.ControlHover;
                FillRounded(g, RectangleF.Inflate(head, -2, -3), Draw.S(5), fill);
            }

            // While dragging, the selected caption travels with the
            // floating image instead of being drawn in place.
            if (!(_dragging && selected))
            {
                Color text = selected || hovered ? palette.TextPrimary : palette.TextSecondary;
                if (Vertical) PaintRotatedCaption(g, head, caption, text);
                else
                    TextRenderer.DrawText(g, caption, Font, head, text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (selected) PaintSelectionBar(g, palette, head, caption);
        }

        void PaintRotatedCaption(Graphics g, Rectangle head, string caption, Color text)
        {
            float angle = Alignment == TabAlignment.Right ? 90 : 270;
            Size textSize = g.MeasureString(caption, Font).ToSize();
            g.TranslateTransform(head.X + head.Width / 2f, head.Y + head.Height / 2f);
            g.RotateTransform(angle);
            using (SolidBrush brush = new SolidBrush(text))
                g.DrawString(caption, Font, brush,
                    new PointF(-textSize.Width / 2f, -textSize.Height / 2f));
            g.ResetTransform();
        }

        void PaintSelectionBar(Graphics g, Palette palette, Rectangle head, string caption)
        {
            float thickness = Draw.S(3);
            RectangleF bar;
            if (Vertical)
            {
                float length = Math.Min(head.Height * 0.5f, Draw.S(24));
                float x = Alignment == TabAlignment.Left ? head.Right - thickness - 1 : head.X + 1;
                bar = new RectangleF(x, head.Y + (head.Height - length) / 2f, thickness, length);
            }
            else
            {
                int textWidth = TextRenderer.MeasureText(g, caption, Font).Width;
                float length = Math.Max(Draw.S(16), Math.Min(head.Width - Draw.S(8), textWidth * 0.6f));
                float y = Alignment == TabAlignment.Top ? head.Bottom - thickness - 1 : head.Y + 1;
                bar = new RectangleF(head.X + (head.Width - length) / 2f, y, length, thickness);
            }
            FillRounded(g, bar, thickness / 2f, _dragging ? palette.AccentPressed : palette.Accent);
        }

        static void FillRounded(Graphics g, RectangleF bounds, float radius, Color fill)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Draw.RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(fill))
                g.FillPath(brush, path);
            g.SmoothingMode = SmoothingMode.None;
        }
    }

    public static class MoonTabHelper
    {
        public static int LimitToRange(this int value, int inclusiveMinimum, int inclusiveMaximum)
        {
            return value < inclusiveMinimum ? inclusiveMinimum
                 : value > inclusiveMaximum ? inclusiveMaximum
                 : value;
        }

        public static void Swap<T>(ref T a, ref T b)
        {
            T held = a;
            a = b;
            b = held;
        }

        public static int TagToInt(object inObject)
        {
            return Convert.ToInt32((inObject as Control).Tag);
        }
    }
}
