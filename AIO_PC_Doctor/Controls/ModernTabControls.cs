using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Small owner-drawn building blocks shared by the modern tab
    // surfaces: toned labels, a scrolling host, an activity bar,
    // statistic tiles, the pivot header strip used over hidden native
    // tab headers, a chevron, and the cleaner category breakdown.

    internal enum LabelTone { Primary, Secondary, Accent, Danger, Success }

    internal static class Tones
    {
        internal static Color Success(Palette p)
        {
            return p.IsDark ? Color.FromArgb(108, 203, 95) : Color.FromArgb(15, 123, 15);
        }

        internal static Color Warning(Palette p)
        {
            return p.IsDark ? Color.FromArgb(252, 225, 0) : Color.FromArgb(157, 93, 0);
        }

        internal static Color Of(LabelTone tone, Palette p)
        {
            if (tone == LabelTone.Secondary) return p.TextSecondary;
            if (tone == LabelTone.Accent) return p.AccentText;
            if (tone == LabelTone.Danger) return p.Danger;
            if (tone == LabelTone.Success) return Success(p);
            return p.TextPrimary;
        }
    }

    static class TabPaintKit
    {
        // Surface colour a control should clear itself with: the
        // parent's, so it blends in, or a palette fallback.
        internal static Color SurfaceOf(Control control, Color fallback)
        {
            return control.Parent != null ? control.Parent.BackColor : fallback;
        }

        internal static void FillRounded(Graphics g, RectangleF bounds, float radius, Color fill)
        {
            using (GraphicsPath path = Draw.RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(fill))
                g.FillPath(brush, path);
        }

        // SetStyle is protected, so callers apply this in their own
        // constructor: SetStyle(TabPaintKit.OwnerDrawnStyles, true).
        internal const ControlStyles OwnerDrawnStyles =
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw;
    }

    /// <summary>
    /// Label with an explicit colour role and a pinned font (the
    /// theme's legacy-font remapping is not applied to it).
    /// </summary>
    internal sealed class FluentLabel : Label, IThemeable
    {
        LabelTone _tone;
        Font _pinnedFont;

        public FluentLabel(Font font, LabelTone tone = LabelTone.Primary)
        {
            AutoSize = true;
            UseMnemonic = false;
            _pinnedFont = font;
            _tone = tone;
            base.Font = font;
            // Colours are set explicitly at creation so a label can
            // never inherit designer white text on a light surface
            // before the theme walk reaches it; ApplyTheme recolours
            // it on every later theme change.
            ForeColor = Tones.Of(tone, ThemeManager.Current);
            BackColor = ThemeManager.Current.WindowBg;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LabelTone Tone
        {
            get { return _tone; }
            set
            {
                _tone = value;
                if (ThemeManager.Current != null)
                    ForeColor = Tones.Of(value, ThemeManager.Current);
            }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font PinnedFont
        {
            get { return _pinnedFont; }
            set { _pinnedFont = value; base.Font = value; }
        }

        public void ApplyTheme(Palette palette)
        {
            if (!ReferenceEquals(base.Font, _pinnedFont)) base.Font = _pinnedFont;
            BackColor = TabPaintKit.SurfaceOf(this, palette.WindowBg);
            ForeColor = Tones.Of(_tone, palette);
        }
    }

    /// <summary>Plain auto-scrolling host that blends into its parent surface.</summary>
    internal sealed class ScrollHost : Panel, IThemeable
    {
        public ScrollHost()
        {
            AutoScroll = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = TabPaintKit.SurfaceOf(this, palette.WindowBg);
            ThemeManager.ThemeScrollbars(this);
        }
    }

    /// <summary>Thin indeterminate activity bar.</summary>
    internal sealed class BusyBar : Control, IThemeable
    {
        readonly Timer _ticker = new Timer { Interval = 16 };
        float _phase;
        bool _running, _tickerGone;

        public BusyBar()
        {
            SetStyle(TabPaintKit.OwnerDrawnStyles, true);
            _ticker.Tick += OnTick;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Running
        {
            get { return _running; }
            set
            {
                if (_running == value) return;
                _running = value;
                _phase = 0;
                SyncTicker();
                Invalidate();
            }
        }

        void OnTick(object sender, EventArgs e)
        {
            _phase = (_phase + 0.012f) % 1.6f;
            Invalidate();
        }

        // The timer only runs while the bar is actually on screen.
        void SyncTicker()
        {
            if (_tickerGone) return;
            bool shouldRun = _running && Visible && IsHandleCreated && !IsDisposed && !Disposing;
            if (_ticker.Enabled != shouldRun) _ticker.Enabled = shouldRun;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SyncTicker();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _ticker.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncTicker();
        }

        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_tickerGone)
            {
                _tickerGone = true;
                _ticker.Stop();
                _ticker.Tick -= OnTick;
                _ticker.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(TabPaintKit.SurfaceOf(this, palette.WindowBg));
            if (!_running) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float height = Math.Min(Height, Draw.S(3));
            float top = (Height - height) / 2f;
            float segment = Width * 0.3f;
            float left = (_phase - 0.3f) * Width;
            RectangleF bar = RectangleF.Intersect(
                new RectangleF(left, top, segment, height),
                new RectangleF(0, top, Width, height));
            if (bar.Width <= 0) return;

            TabPaintKit.FillRounded(g, bar, height / 2, palette.Accent);
        }
    }

    /// <summary>Small rounded tile showing a caption and a large value.</summary>
    internal sealed class StatTile : Control, IThemeable
    {
        string _caption = string.Empty;
        string _value = "-";
        LabelTone _valueTone = LabelTone.Primary;

        public StatTile()
        {
            SetStyle(TabPaintKit.OwnerDrawnStyles, true);
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Caption
        {
            get { return _caption; }
            set { _caption = value ?? string.Empty; Invalidate(); }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Value
        {
            get { return _value; }
            set { _value = value ?? string.Empty; Invalidate(); }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LabelTone ValueTone
        {
            get { return _valueTone; }
            set { _valueTone = value; Invalidate(); }
        }

        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(TabPaintKit.SurfaceOf(this, palette.WindowBg));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TabPaintKit.FillRounded(g,
                new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f),
                Draw.S(7), palette.Layer1);

            Font captionFont = Typography.Get(9f, Typography.Weight.Regular);
            Font valueFont = Typography.Get(16f, Typography.Weight.Display);
            int captionHeight = TextRenderer.MeasureText(g, "Ag", captionFont).Height;
            int valueHeight = TextRenderer.MeasureText(g, "Ag", valueFont).Height;
            int pad = Draw.SI(14);
            int top = (Height - captionHeight - valueHeight) / 2;
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.SingleLine |
                                          TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

            TextRenderer.DrawText(g, _caption, captionFont,
                new Rectangle(pad, top, Width - pad * 2, captionHeight),
                palette.TextSecondary, flags);
            TextRenderer.DrawText(g, _value, valueFont,
                new Rectangle(pad - Draw.SI(1), top + captionHeight, Width - pad * 2, valueHeight),
                Tones.Of(_valueTone, palette), flags);
        }
    }

    /// <summary>
    /// Pivot header for a TabControl whose native headers are hidden;
    /// wraps into stable rows (no Win32 row rotation).
    /// </summary>
    internal sealed class PivotStrip : Control, IThemeable
    {
        TabControl _host;
        readonly List<Rectangle> _cells = new List<Rectangle>();
        readonly List<TabPage> _watchedPages = new List<TabPage>();
        int _hovered = -1;

        public PivotStrip()
        {
            SetStyle(TabPaintKit.OwnerDrawnStyles, true);
            Font = Typography.Get(10.5f, Typography.Weight.Semibold);
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TabControl Tabs
        {
            get { return _host; }
            set
            {
                if (ReferenceEquals(_host, value)) return;
                UnwatchHost();
                _host = value;
                WatchHost();
                Relayout();
            }
        }

        void WatchHost()
        {
            if (_host == null) return;
            _host.SelectedIndexChanged += OnHostSelectionChanged;
            _host.ControlAdded += OnHostPagesChanged;
            _host.ControlRemoved += OnHostPagesChanged;
            RefreshWatchedPages();
        }

        void UnwatchHost()
        {
            if (_host != null)
            {
                _host.SelectedIndexChanged -= OnHostSelectionChanged;
                _host.ControlAdded -= OnHostPagesChanged;
                _host.ControlRemoved -= OnHostPagesChanged;
            }
            UnwatchPages();
        }

        void OnHostSelectionChanged(object sender, EventArgs e) { Invalidate(); }

        void OnHostPagesChanged(object sender, ControlEventArgs e)
        {
            RefreshWatchedPages();
            Relayout();
        }

        void OnPageCaptionChanged(object sender, EventArgs e) { Relayout(); }

        void RefreshWatchedPages()
        {
            UnwatchPages();
            if (_host == null) return;
            foreach (TabPage page in _host.TabPages)
            {
                page.TextChanged += OnPageCaptionChanged;
                _watchedPages.Add(page);
            }
        }

        void UnwatchPages()
        {
            foreach (TabPage page in _watchedPages)
                page.TextChanged -= OnPageCaptionChanged;
            _watchedPages.Clear();
        }

        int CellHeight { get { return Draw.SI(38); } }

        /// <summary>
        /// Recomputes the header rectangles for a width and returns
        /// the height the strip needs at that width.
        /// </summary>
        public int Measure(int width)
        {
            _cells.Clear();
            if (_host == null) return 0;

            int gap = Draw.SI(4), height = CellHeight;
            int x = 0, y = 0;
            foreach (TabPage page in _host.TabPages)
            {
                int cellWidth = TextRenderer.MeasureText(page.Text, Font, Size.Empty,
                                    TextFormatFlags.NoPrefix).Width + Draw.SI(28);
                if (x > 0 && x + cellWidth > width)
                {
                    x = 0;
                    y += height + gap;
                }
                _cells.Add(new Rectangle(x, y, cellWidth, height));
                x += cellWidth + gap;
            }
            return y + height + Draw.SI(6);
        }

        public void Relayout()
        {
            if (Parent != null) Parent.PerformLayout();
            else Measure(Width);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Measure(Width);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Relayout();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnwatchHost();
                _host = null;
            }
            base.Dispose(disposing);
        }

        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        int CellAt(Point point)
        {
            for (int i = 0; i < _cells.Count; i++)
                if (_cells[i].Contains(point)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hit = CellAt(e.Location);
            if (hit != _hovered)
            {
                _hovered = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hovered != -1) { _hovered = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int hit = CellAt(e.Location);
            if (hit >= 0 && _host != null && hit < _host.TabCount)
                _host.SelectedIndex = hit;
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            Color back = TabPaintKit.SurfaceOf(this, palette.WindowBg);
            g.Clear(back);
            if (_host == null) return;
            if (_cells.Count != _host.TabCount) Measure(Width);

            using (Pen line = new Pen(palette.Stroke))
                g.DrawLine(line, 0, Height - 1, Width, Height - 1);

            for (int i = 0; i < _cells.Count; i++)
                PaintCell(g, palette, back, i);
        }

        void PaintCell(Graphics g, Palette palette, Color back, int index)
        {
            Rectangle cell = _cells[index];
            bool selected = index == _host.SelectedIndex;
            bool hovered = index == _hovered;

            if (selected || hovered)
            {
                Color fill = selected
                    ? ColorMath.Blend(back, palette.Accent, palette.IsDark ? 0.22 : 0.14)
                    : palette.ControlHover;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                TabPaintKit.FillRounded(g,
                    new RectangleF(cell.X, cell.Y + Draw.S(2), cell.Width, cell.Height - Draw.S(4)),
                    Draw.S(5), fill);
                g.SmoothingMode = SmoothingMode.None;
            }

            Color text = selected || hovered ? palette.TextPrimary : palette.TextSecondary;
            TextRenderer.DrawText(g, _host.TabPages[index].Text, Font, cell, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            if (!selected) return;
            float thickness = Draw.S(3);
            float length = Math.Max(Draw.S(16), cell.Width * 0.35f);
            RectangleF bar = new RectangleF(
                cell.X + (cell.Width - length) / 2f,
                cell.Bottom - thickness - Draw.S(2), length, thickness);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            TabPaintKit.FillRounded(g, bar, thickness / 2f, palette.Accent);
        }
    }

    /// <summary>
    /// Expand/collapse chevron drawn with lines (no icon font needed,
    /// works on Windows 7+).
    /// </summary>
    internal sealed class ChevronGlyph : Control, IThemeable
    {
        bool _expanded = true, _hovered;

        public ChevronGlyph()
        {
            SetStyle(TabPaintKit.OwnerDrawnStyles, true);
            Cursor = Cursors.Hand;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Expanded
        {
            get { return _expanded; }
            set { _expanded = value; Invalidate(); }
        }

        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            Color back = TabPaintKit.SurfaceOf(this, palette.Layer1);
            g.Clear(back);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_hovered)
                TabPaintKit.FillRounded(g, new RectangleF(0, 0, Width - 1, Height - 1),
                    Draw.S(4), ColorMath.Blend(back, palette.TextPrimary, 0.08));

            float cx = Width / 2f, cy = Height / 2f;
            float s = Math.Min(Width, Height) * 0.16f;
            PointF[] points = _expanded
                ? new[]
                  {
                      new PointF(cx - s * 1.6f, cy - s * 0.8f),
                      new PointF(cx, cy + s * 0.8f),
                      new PointF(cx + s * 1.6f, cy - s * 0.8f)
                  }
                : new[]
                  {
                      new PointF(cx - s * 0.8f, cy - s * 1.6f),
                      new PointF(cx + s * 0.8f, cy),
                      new PointF(cx - s * 0.8f, cy + s * 1.6f)
                  };
            using (Pen pen = new Pen(palette.TextSecondary, Draw.S(1.4f))
                   { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, points);
        }
    }

    internal sealed class BreakdownRow
    {
        public string Name;
        public int Items;
        public long Bytes;
        public CheckState State;
        public Color Tint;
    }

    /// <summary>
    /// Category summary for the cleaner preview: one row per category
    /// with a check box, item count, size and a share bar.
    /// </summary>
    internal sealed class CleanBreakdown : Control, IThemeable
    {
        readonly List<BreakdownRow> _rows = new List<BreakdownRow>();
        int _hovered = -1;
        string _emptyText = string.Empty;
        string _itemsFormat = "{0} items";

        public event EventHandler<int> RowToggled;

        public CleanBreakdown()
        {
            SetStyle(TabPaintKit.OwnerDrawnStyles | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
        }

        internal IList<BreakdownRow> Rows { get { return _rows; } }

        internal int RowHeight { get { return Draw.SI(32); } }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string EmptyText
        {
            get { return _emptyText; }
            set { _emptyText = value ?? string.Empty; Invalidate(); }
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ItemsFormat
        {
            get { return _itemsFormat; }
            set { _itemsFormat = value ?? "{0}"; Invalidate(); }
        }

        internal void SetRows(IEnumerable<BreakdownRow> rows)
        {
            _rows.Clear();
            if (rows != null) _rows.AddRange(rows);
            _hovered = -1;
            Invalidate();
        }

        public void ApplyTheme(Palette palette)
        {
            Invalidate();
        }

        int RowAt(Point point)
        {
            if (point.Y < 0) return -1;
            int index = point.Y / RowHeight;
            return index < _rows.Count ? index : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = RowAt(e.Location);
            if (index != _hovered) { _hovered = index; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hovered != -1) { _hovered = -1; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int index = RowAt(e.Location);
            if (index < 0) return;
            _rows[index].State = _rows[index].State == CheckState.Checked
                ? CheckState.Unchecked : CheckState.Checked;
            Invalidate();
            EventHandler<int> handler = RowToggled;
            if (handler != null) handler(this, index);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            Color back = TabPaintKit.SurfaceOf(this, palette.Layer1);
            g.Clear(back);

            Font font = Typography.Get(10f, Typography.Weight.Regular);
            Font small = Typography.Get(9f, Typography.Weight.Regular);

            if (_rows.Count == 0)
            {
                TextRenderer.DrawText(g, _emptyText, font,
                    new Rectangle(0, 0, Width, Height), palette.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                return;
            }

            long largest = 1;
            foreach (BreakdownRow row in _rows)
                largest = Math.Max(largest, row.Bytes);

            for (int i = 0; i < _rows.Count; i++)
            {
                Rectangle bounds = new Rectangle(0, i * RowHeight, Width, RowHeight);
                if (bounds.Top > e.ClipRectangle.Bottom) break;
                PaintRow(g, palette, back, font, small, i, bounds, largest);
            }
        }

        void PaintRow(Graphics g, Palette palette, Color back, Font font, Font small,
                      int index, Rectangle bounds, long largest)
        {
            BreakdownRow row = _rows[index];
            int rowHeight = RowHeight;
            int box = Draw.SI(16);
            bool on = row.State != CheckState.Unchecked;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (index == _hovered)
                TabPaintKit.FillRounded(g,
                    new RectangleF(bounds.X, bounds.Y + 1, bounds.Width - 1, bounds.Height - 2),
                    Draw.S(4), ColorMath.Blend(back, palette.TextPrimary, 0.06));

            RectangleF checkBox = new RectangleF(
                Draw.SI(6), bounds.Y + (rowHeight - box) / 2f, box, box);
            PaintCheckBox(g, palette, row, checkBox, on);

            float dot = Draw.S(8);
            using (SolidBrush dotBrush = new SolidBrush(row.Tint))
                g.FillEllipse(dotBrush, checkBox.Right + Draw.S(12),
                    bounds.Y + (rowHeight - dot) / 2f, dot, dot);
            g.SmoothingMode = SmoothingMode.None;

            // Column layout, right to left: size, item count, share
            // bar, then whatever width remains for the name.
            int sizeWidth = Draw.SI(78), countWidth = Draw.SI(92);
            int nameX = (int)checkBox.Right + Draw.SI(28);
            int sizeX = bounds.Right - sizeWidth - Draw.SI(6);
            int countX = sizeX - countWidth;
            int barWidth = Math.Max(0, Math.Min(Draw.SI(140), (countX - nameX) / 3));
            int barX = countX - barWidth - Draw.SI(10);
            int nameWidth = Math.Max(0, (barWidth > 0 ? barX : countX) - nameX - Draw.SI(8));

            Color text = on ? palette.TextPrimary : palette.TextSecondary;
            const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            const TextFormatFlags right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            TextRenderer.DrawText(g, row.Name, font,
                new Rectangle(nameX, bounds.Y, nameWidth, rowHeight), text, left);

            if (barWidth > Draw.SI(24))
                PaintShareBar(g, palette, back, row, on, barX, bounds.Y, barWidth, rowHeight, largest);

            TextRenderer.DrawText(g,
                string.Format(_itemsFormat, row.Items.ToString("N0")), small,
                new Rectangle(countX, bounds.Y, countWidth, rowHeight),
                palette.TextSecondary, right);
            TextRenderer.DrawText(g, ByteSize.FromBytes(row.Bytes).ToString(), font,
                new Rectangle(sizeX, bounds.Y, sizeWidth, rowHeight), text, right);
        }

        void PaintCheckBox(Graphics g, Palette palette, BreakdownRow row,
                           RectangleF checkBox, bool on)
        {
            using (GraphicsPath outline = Draw.RoundedRect(checkBox, Draw.S(3.5f)))
            {
                if (on)
                {
                    using (SolidBrush fill = new SolidBrush(palette.Accent))
                        g.FillPath(fill, outline);
                }
                else
                {
                    using (Pen edge = new Pen(palette.TextSecondary, Draw.S(1)))
                        g.DrawPath(edge, outline);
                }
            }

            if (row.State == CheckState.Checked)
            {
                using (Pen mark = new Pen(palette.OnAccent, Draw.S(1.6f))
                       { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLines(mark, new[]
                    {
                        new PointF(checkBox.X + checkBox.Width * 0.25f,
                                   checkBox.Y + checkBox.Height * 0.52f),
                        new PointF(checkBox.X + checkBox.Width * 0.43f,
                                   checkBox.Y + checkBox.Height * 0.70f),
                        new PointF(checkBox.X + checkBox.Width * 0.76f,
                                   checkBox.Y + checkBox.Height * 0.32f)
                    });
                }
            }
            else if (row.State == CheckState.Indeterminate)
            {
                using (SolidBrush dash = new SolidBrush(palette.OnAccent))
                {
                    g.FillRectangle(dash,
                        checkBox.X + checkBox.Width * 0.27f,
                        checkBox.Y + checkBox.Height / 2f - Draw.S(0.8f),
                        checkBox.Width * 0.46f, Draw.S(1.6f));
                }
            }
        }

        void PaintShareBar(Graphics g, Palette palette, Color back, BreakdownRow row, bool on,
                           int barX, int rowTop, int barWidth, int rowHeight, long largest)
        {
            float barHeight = Draw.S(4);
            RectangleF track = new RectangleF(
                barX, rowTop + (rowHeight - barHeight) / 2f, barWidth, barHeight);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            TabPaintKit.FillRounded(g, track, barHeight / 2,
                ColorMath.Blend(back, palette.TextPrimary, 0.12));

            float fraction = (float)row.Bytes / largest;
            if (fraction > 0)
            {
                RectangleF fill = new RectangleF(track.X, track.Y,
                    Math.Max(barHeight, track.Width * fraction), barHeight);
                TabPaintKit.FillRounded(g, fill, barHeight / 2,
                    on ? row.Tint : ColorMath.Blend(back, row.Tint, 0.45));
            }
            g.SmoothingMode = SmoothingMode.None;
        }
    }
}
