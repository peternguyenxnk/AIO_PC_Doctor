using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>One process holding a file open, as shown by <see cref="LockerList"/>.</summary>
    internal sealed class LockerRow {
        internal int Pid;
        // Together with Pid this identifies the process instance, so a
        // recycled PID is never mistaken for the original process.
        internal DateTime StartTime;
        internal string Name;
        internal string Path;
        internal Bitmap Icon;
        internal bool Checked;
    }

    /// <summary>
    /// Owner-drawn, checkable process table (process, PID, path) with a
    /// pinned header. Clicking a row toggles its check; double-clicking
    /// opens the row instead. The list owns the row icons and disposes
    /// them when rows are replaced.
    /// </summary>
    internal sealed class LockerList : ScrollableControl, IThemeable {
        const TextFormatFlags CellText =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        const TextFormatFlags PathText =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix;

        readonly List<LockerRow> _rows = new List<LockerRow>();
        readonly ToolTip _tip = new ToolTip { InitialDelay = 500, ReshowDelay = 100, AutoPopDelay = 15000 };

        string _emptyText = string.Empty;
        string _processHeading = "Process";
        string _pidHeading = "PID";
        string _pathHeading = "Path";
        string _tipText;
        int _hover = -1;
        int _focus = -1;

        public event EventHandler CheckedChanged;
        public event EventHandler<LockerRow> RowActivated;

        public LockerList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            AutoScroll = true;
        }

        internal IList<LockerRow> Rows { get { return _rows; } }
        internal int RowHeight { get { return Draw.SI(36); } }
        int HeaderHeight { get { return Draw.SI(30); } }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string EmptyText
        {
            get { return _emptyText; }
            set { _emptyText = value ?? string.Empty; Invalidate(); }
        }

        internal void SetColumns(string process, string pid, string path)
        {
            _processHeading = process;
            _pidHeading = pid;
            _pathHeading = path;
            Invalidate();
        }

        internal int CheckedCount
        {
            get
            {
                int count = 0;
                foreach (LockerRow row in _rows) if (row.Checked) count++;
                return count;
            }
        }

        internal void SetRows(IEnumerable<LockerRow> rows)
        {
            ReleaseIcons();
            _rows.Clear();
            if (rows != null) _rows.AddRange(rows);

            _hover = -1;
            _focus = _rows.Count > 0 ? 0 : -1;
            AutoScrollMinSize = new Size(0, HeaderHeight + _rows.Count * RowHeight);
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        internal void SetAll(bool on)
        {
            bool changed = false;
            foreach (LockerRow row in _rows)
            {
                if (row.Checked == on) continue;
                row.Checked = on;
                changed = true;
            }
            if (!changed) return;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = Parent != null ? Parent.BackColor : palette.Layer1;
            ThemeManager.ThemeScrollbars(this);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseIcons();
                _rows.Clear();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }

        void ReleaseIcons()
        {
            foreach (LockerRow row in _rows)
                if (row.Icon != null) row.Icon.Dispose();
        }

        // The pinned header would go stale under the native scroll blit,
        // so every scroll repaints the whole surface.
        protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Invalidate();
            TrackHover(PointToClient(MousePosition));
        }

        /// <summary>Left edges of the three columns; the path takes the rest.</summary>
        struct Columns {
            internal int Name;
            internal int Pid;
            internal int Path;
        }

        Columns ComputeColumns()
        {
            Columns c;
            c.Name = Draw.SI(40);
            // The process column grows with the window, within limits, so
            // the path column keeps the remaining space.
            int nameWidth = Math.Max(Draw.SI(130),
                Math.Min(Draw.SI(240), (ClientSize.Width - c.Name) * 30 / 100));
            c.Pid = c.Name + nameWidth;
            c.Path = c.Pid + Draw.SI(76);
            return c;
        }

        int RowAt(Point point)
        {
            if (point.Y < HeaderHeight) return -1;
            int index = (point.Y - HeaderHeight - AutoScrollPosition.Y) / RowHeight;
            return index >= 0 && index < _rows.Count ? index : -1;
        }

        void TrackHover(Point point)
        {
            int row = RowAt(point);
            if (row != _hover)
            {
                _hover = row;
                Invalidate();
            }

            string tip = row >= 0 ? _rows[row].Path : null;
            if (tip != _tipText)
            {
                _tipText = tip;
                _tip.SetToolTip(this, string.IsNullOrEmpty(tip) ? null : tip);
            }

            Cursor = row >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            TrackHover(e.Location);
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hover != -1)
            {
                _hover = -1;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int row = RowAt(e.Location);
            if (row < 0) return;
            _focus = row;
            Toggle(row);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int row = RowAt(e.Location);
            if (row < 0) return;
            // The first click of the pair already toggled the check;
            // undo it so opening a row never changes the selection.
            Toggle(row);
            RowActivated?.Invoke(this, _rows[row]);
        }

        void Toggle(int index)
        {
            _rows[index].Checked = !_rows[index].Checked;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Up || key == Keys.Down || key == Keys.Space
                || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_rows.Count == 0) return;

            if (e.KeyCode == Keys.Down)
            {
                MoveFocus(Math.Min(_rows.Count - 1, _focus + 1));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                MoveFocus(Math.Max(0, _focus - 1));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space && _focus >= 0)
            {
                Toggle(_focus);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.A && e.Control)
            {
                SetAll(true);
                e.Handled = true;
            }
        }

        void MoveFocus(int index)
        {
            _focus = index;
            int top = HeaderHeight + index * RowHeight + AutoScrollPosition.Y;
            int offset = -AutoScrollPosition.Y;
            if (top < HeaderHeight) offset -= HeaderHeight - top;
            else if (top + RowHeight > ClientSize.Height) offset += top + RowHeight - ClientSize.Height;
            AutoScrollPosition = new Point(0, Math.Max(0, offset));
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (_rows.Count == 0)
            {
                PaintEmpty(g, palette);
                return;
            }

            Columns columns = ComputeColumns();
            PaintRows(g, palette, columns, e.ClipRectangle);
            PaintHeader(g, palette, columns);
        }

        void PaintEmpty(Graphics g, Palette palette)
        {
            Rectangle area = new Rectangle(Draw.SI(16), 0,
                Math.Max(0, ClientSize.Width - Draw.SI(32)), ClientSize.Height);
            TextRenderer.DrawText(g, _emptyText, Typography.Get(10.5f, Typography.Weight.Regular),
                area, palette.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        void PaintRows(Graphics g, Palette palette, Columns columns, Rectangle clip)
        {
            Font font = Typography.Get(10f, Typography.Weight.Regular);
            int width = ClientSize.Width;
            int rowHeight = RowHeight;
            int scroll = AutoScrollPosition.Y;

            g.SetClip(new Rectangle(0, HeaderHeight, width,
                Math.Max(0, ClientSize.Height - HeaderHeight)));
            int first = Math.Max(0, -scroll / rowHeight);
            for (int i = first; i < _rows.Count; i++)
            {
                Rectangle row = new Rectangle(0, HeaderHeight + i * rowHeight + scroll, width, rowHeight);
                if (row.Top > clip.Bottom) break;
                PaintRow(g, palette, columns, font, _rows[i], row, i);
            }
            g.ResetClip();
        }

        void PaintRow(Graphics g, Palette palette, Columns columns, Font font,
            LockerRow entry, Rectangle row, int index)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = entry.Checked
                ? ColorMath.Blend(BackColor, palette.Accent, 0.12)
                : index == _hover
                    ? ColorMath.Blend(BackColor, palette.TextPrimary, 0.06)
                    : Color.Empty;
            if (!fill.IsEmpty) FillRounded(g, fill,
                new RectangleF(row.X, row.Y + 1, row.Width - 1, row.Height - 2), Draw.S(5));

            if (Focused && index == _focus)
            {
                using (GraphicsPath outline = Draw.RoundedRect(
                    new RectangleF(row.X + 0.5f, row.Y + 1.5f, row.Width - 2, row.Height - 3), Draw.S(5)))
                using (Pen pen = new Pen(palette.StrokeStrong))
                    g.DrawPath(pen, outline);
            }

            PaintCheckBox(g, palette, entry, row, index);
            g.SmoothingMode = SmoothingMode.None;

            int iconSide = Draw.SI(20);
            if (entry.Icon != null)
            {
                InterpolationMode previous = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(entry.Icon, new Rectangle(columns.Name,
                    row.Y + (row.Height - iconSide) / 2, iconSide, iconSide));
                g.InterpolationMode = previous;
            }

            int nameLeft = columns.Name + iconSide + Draw.SI(10);
            TextRenderer.DrawText(g, entry.Name, font,
                new Rectangle(nameLeft, row.Y,
                    Math.Max(0, columns.Pid - nameLeft - Draw.SI(8)), row.Height),
                palette.TextPrimary, CellText);
            TextRenderer.DrawText(g, entry.Pid.ToString(), font,
                new Rectangle(columns.Pid, row.Y,
                    Math.Max(0, columns.Path - columns.Pid - Draw.SI(8)), row.Height),
                palette.TextSecondary, CellText);
            TextRenderer.DrawText(g, entry.Path ?? string.Empty, font,
                new Rectangle(columns.Path, row.Y,
                    Math.Max(0, ClientSize.Width - columns.Path - Draw.SI(10)), row.Height),
                palette.TextSecondary, PathText);
        }

        void PaintCheckBox(Graphics g, Palette palette, LockerRow entry, Rectangle row, int index)
        {
            int side = Draw.SI(18);
            RectangleF box = new RectangleF(Draw.SI(12),
                row.Y + (row.Height - side) / 2f, side, side);

            using (GraphicsPath shape = Draw.RoundedRect(box, Draw.S(4)))
            {
                if (entry.Checked)
                {
                    using (SolidBrush fill = new SolidBrush(palette.Accent))
                        g.FillPath(fill, shape);
                    using (Pen tick = new Pen(palette.OnAccent, Draw.S(1.6f)) {
                        StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        g.DrawLines(tick, new[] {
                            new PointF(box.X + box.Width * 0.26f, box.Y + box.Height * 0.52f),
                            new PointF(box.X + box.Width * 0.43f, box.Y + box.Height * 0.69f),
                            new PointF(box.X + box.Width * 0.75f, box.Y + box.Height * 0.33f)
                        });
                    }
                }
                else
                {
                    bool hovered = index == _hover;
                    using (SolidBrush fill = new SolidBrush(
                        hovered ? palette.ControlHover : palette.ControlFill))
                        g.FillPath(fill, shape);
                    using (Pen edge = new Pen(hovered ? palette.TextSecondary : palette.StrokeStrong))
                        g.DrawPath(edge, shape);
                }
            }
        }

        void PaintHeader(Graphics g, Palette palette, Columns columns)
        {
            Font headingFont = Typography.Get(9f, Typography.Weight.Semibold);
            int width = ClientSize.Width;
            int height = HeaderHeight;

            using (SolidBrush fill = new SolidBrush(BackColor))
                g.FillRectangle(fill, 0, 0, width, height);

            TextRenderer.DrawText(g, _processHeading, headingFont,
                new Rectangle(columns.Name, 0,
                    Math.Max(0, columns.Pid - columns.Name - Draw.SI(8)), height),
                palette.TextSecondary, CellText);
            TextRenderer.DrawText(g, _pidHeading, headingFont,
                new Rectangle(columns.Pid, 0,
                    Math.Max(0, columns.Path - columns.Pid - Draw.SI(8)), height),
                palette.TextSecondary, CellText);
            TextRenderer.DrawText(g, _pathHeading, headingFont,
                new Rectangle(columns.Path, 0,
                    Math.Max(0, width - columns.Path - Draw.SI(10)), height),
                palette.TextSecondary, CellText);

            using (Pen rule = new Pen(palette.Stroke))
                g.DrawLine(rule, 0, height - 1, width, height - 1);
        }

        static void FillRounded(Graphics g, Color color, RectangleF bounds, float radius)
        {
            using (GraphicsPath shape = Draw.RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, shape);
        }
    }
}
