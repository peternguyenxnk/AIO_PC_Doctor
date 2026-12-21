using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    // Declaration order is the column order: header hit-testing casts a
    // column index straight to this enum.
    internal enum ActivitySort { Path, Kind, Count, LastSeen }

    /// <summary>
    /// Owner-drawn table of file-activity rows (path, kind, count, last
    /// seen). The header stays pinned while rows scroll beneath it; header
    /// clicks sort, and the full path is offered as a tooltip.
    /// </summary>
    internal sealed class ActivityList : ScrollableControl, IThemeable {
        const TextFormatFlags CellText =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        const TextFormatFlags PathText =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix;

        readonly List<ActivityEntry> _view = new List<ActivityEntry>();
        readonly ToolTip _tip = new ToolTip { InitialDelay = 500, ReshowDelay = 100, AutoPopDelay = 15000 };
        readonly string[] _headings = { "Path", "Type", "Count", "Last seen" };
        readonly string[] _kindNames = { "Created", "Modified", "Deleted", "Renamed" };

        IList<ActivityEntry> _source;
        ActivityEntry _selected;
        string _filter = string.Empty;
        string _emptyText = string.Empty;
        string _tipText;
        int _hoverRow = -1;
        int _hoverHeading = -1;
        ActivitySort _sort = ActivitySort.LastSeen;
        bool _descending = true;

        public event EventHandler<ActivityEntry> RowActivated;
        public event EventHandler<ActivityEntry> RowMenuRequested;
        public event EventHandler SelectionChanged;

        public ActivityList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable, true);
            TabStop = true;
            AutoScroll = true;
        }

        internal int RowHeight { get { return Draw.SI(34); } }
        int HeaderHeight { get { return Draw.SI(30); } }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string EmptyText
        {
            get { return _emptyText; }
            set { _emptyText = value ?? string.Empty; Invalidate(); }
        }

        internal ActivityEntry Selected { get { return _selected; } }
        internal int VisibleCount { get { return _view.Count; } }
        internal IList<ActivityEntry> View { get { return _view; } }

        internal void SetColumns(string path, string kind, string count, string lastSeen)
        {
            _headings[0] = path;
            _headings[1] = kind;
            _headings[2] = count;
            _headings[3] = lastSeen;
            Invalidate();
        }

        internal void SetKindNames(string created, string modified, string deleted, string renamed)
        {
            _kindNames[0] = created;
            _kindNames[1] = modified;
            _kindNames[2] = deleted;
            _kindNames[3] = renamed;
            Invalidate();
        }

        internal string KindName(ActivityKind kind) { return _kindNames[(int)kind]; }

        internal string Filter
        {
            get { return _filter; }
            set
            {
                string next = (value ?? string.Empty).Trim();
                if (next == _filter) return;
                _filter = next;
                Rebuild();
            }
        }

        internal void SetSource(IList<ActivityEntry> source)
        {
            _source = source;
            Rebuild();
        }

        /// <summary>Re-applies filter and sort after the source changed.</summary>
        internal void Rebuild()
        {
            _view.Clear();
            if (_source != null)
            {
                foreach (ActivityEntry entry in _source)
                    if (_filter.Length == 0 || Matches(entry)) _view.Add(entry);
            }
            _view.Sort(CompareRows);

            if (_selected != null && !_view.Contains(_selected))
            {
                _selected = null;
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
            if (_hoverRow >= _view.Count) _hoverRow = -1;

            AutoScrollMinSize = new Size(0, HeaderHeight + _view.Count * RowHeight);
            Invalidate();
        }

        bool Matches(ActivityEntry entry)
        {
            return Contains(entry.Path)
                || (entry.OldPath != null && Contains(entry.OldPath))
                || Contains(KindName(entry.Kind));
        }

        bool Contains(string text)
        {
            return text.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        int CompareRows(ActivityEntry a, ActivityEntry b)
        {
            int order;
            switch (_sort)
            {
                case ActivitySort.Kind: order = a.Kind.CompareTo(b.Kind); break;
                case ActivitySort.Count: order = a.Count.CompareTo(b.Count); break;
                case ActivitySort.LastSeen: order = a.LastSeen.CompareTo(b.LastSeen); break;
                default: order = 0; break;
            }
            // Stable, predictable ordering inside equal keys: by path,
            // then by kind. Direction applies to the whole comparison.
            if (order == 0) order = string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
            if (order == 0) order = a.Kind.CompareTo(b.Kind);
            return _descending ? -order : order;
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = Parent != null ? Parent.BackColor : palette.Layer1;
            ThemeManager.ThemeScrollbars(this);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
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

        /// <summary>Left edges of the fixed-width columns; path takes the rest.</summary>
        struct Columns {
            internal int Path;
            internal int Kind;
            internal int Count;
            internal int Time;
            internal int Right;
        }

        Columns ComputeColumns()
        {
            Columns c;
            c.Path = Draw.SI(12);
            c.Right = ClientSize.Width - Draw.SI(10);
            c.Time = c.Right - Draw.SI(110);
            c.Count = c.Time - Draw.SI(72);
            c.Kind = c.Count - Draw.SI(108);
            return c;
        }

        int RowAt(Point point)
        {
            if (point.Y < HeaderHeight) return -1;
            int index = (point.Y - HeaderHeight - AutoScrollPosition.Y) / RowHeight;
            return index >= 0 && index < _view.Count ? index : -1;
        }

        int HeadingAt(Point point)
        {
            if (point.Y < 0 || point.Y >= HeaderHeight) return -1;
            Columns c = ComputeColumns();
            if (point.X >= c.Time) return (int)ActivitySort.LastSeen;
            if (point.X >= c.Count) return (int)ActivitySort.Count;
            if (point.X >= c.Kind) return (int)ActivitySort.Kind;
            return (int)ActivitySort.Path;
        }

        void TrackHover(Point point)
        {
            int row = RowAt(point);
            int heading = HeadingAt(point);
            if (row != _hoverRow || heading != _hoverHeading)
            {
                _hoverRow = row;
                _hoverHeading = heading;
                Invalidate();
            }

            string tip = null;
            if (row >= 0)
            {
                ActivityEntry entry = _view[row];
                tip = entry.OldPath != null ? entry.OldPath + "  →  " + entry.Path : entry.Path;
            }
            if (tip != _tipText)
            {
                _tipText = tip;
                _tip.SetToolTip(this, tip);
            }

            Cursor = row >= 0 || heading >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            TrackHover(e.Location);
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverRow != -1 || _hoverHeading != -1)
            {
                _hoverRow = -1;
                _hoverHeading = -1;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
            int row = RowAt(e.Location);
            if (row >= 0 && (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right))
                Select(_view[row]);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left)
            {
                int heading = HeadingAt(e.Location);
                if (heading >= 0) SortBy((ActivitySort)heading);
            }
            else if (e.Button == MouseButtons.Right && RowAt(e.Location) >= 0 && _selected != null)
            {
                RowMenuRequested?.Invoke(this, _selected);
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            int row = RowAt(e.Location);
            if (row >= 0) RowActivated?.Invoke(this, _view[row]);
        }

        void SortBy(ActivitySort column)
        {
            if (_sort == column)
            {
                _descending = !_descending;
            }
            else
            {
                _sort = column;
                // Counts and timestamps read best largest/newest first.
                _descending = column == ActivitySort.Count || column == ActivitySort.LastSeen;
            }
            Rebuild();
            if (_selected != null) Reveal(_view.IndexOf(_selected));
        }

        void Select(ActivityEntry entry)
        {
            if (_selected == entry) return;
            _selected = entry;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Up || key == Keys.Down || key == Keys.Home || key == Keys.End
                || key == Keys.PageUp || key == Keys.PageDown || key == Keys.Enter
                || key == Keys.Apps || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_view.Count == 0) return;

            int current = _selected == null ? -1 : _view.IndexOf(_selected);
            int page = Math.Max(1, (ClientSize.Height - HeaderHeight) / RowHeight - 1);
            int next;
            switch (e.KeyCode)
            {
                case Keys.Down: next = Math.Min(_view.Count - 1, current + 1); break;
                case Keys.Up: next = Math.Max(0, current - 1); break;
                case Keys.Home: next = 0; break;
                case Keys.End: next = _view.Count - 1; break;
                case Keys.PageDown: next = Math.Min(_view.Count - 1, current + page); break;
                case Keys.PageUp: next = Math.Max(0, current - page); break;
                case Keys.Enter:
                    if (_selected != null) RowActivated?.Invoke(this, _selected);
                    e.Handled = true;
                    return;
                case Keys.Apps:
                    if (_selected != null) RowMenuRequested?.Invoke(this, _selected);
                    e.Handled = true;
                    return;
                default:
                    return;
            }

            e.Handled = true;
            if (next < 0) return;
            Select(_view[next]);
            Reveal(next);
        }

        /// <summary>Client-area rectangle of the selected row, for anchoring a keyboard context menu.</summary>
        internal Rectangle SelectedBounds()
        {
            int index = _selected == null ? -1 : _view.IndexOf(_selected);
            if (index < 0) return Rectangle.Empty;
            return new Rectangle(0, HeaderHeight + index * RowHeight + AutoScrollPosition.Y,
                ClientSize.Width, RowHeight);
        }

        void Reveal(int index)
        {
            if (index < 0) return;
            int top = HeaderHeight + index * RowHeight + AutoScrollPosition.Y;
            int offset = -AutoScrollPosition.Y;
            if (top < HeaderHeight) offset -= HeaderHeight - top;
            else if (top + RowHeight > ClientSize.Height) offset += top + RowHeight - ClientSize.Height;
            AutoScrollPosition = new Point(0, Math.Max(0, offset));
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        static Color KindInk(ActivityKind kind, Palette palette)
        {
            switch (kind)
            {
                case ActivityKind.Created: return Tones.Success(palette);
                case ActivityKind.Deleted: return palette.Danger;
                case ActivityKind.Renamed: return Tones.Warning(palette);
                default: return palette.AccentText;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            Columns columns = ComputeColumns();
            if (_view.Count == 0) PaintEmpty(g, palette);
            PaintRows(g, palette, columns);
            PaintHeader(g, palette, columns);
        }

        void PaintEmpty(Graphics g, Palette palette)
        {
            Rectangle area = new Rectangle(Draw.SI(16), HeaderHeight,
                Math.Max(0, ClientSize.Width - Draw.SI(32)),
                Math.Max(0, ClientSize.Height - HeaderHeight));
            TextRenderer.DrawText(g, _emptyText, Typography.Get(10.5f, Typography.Weight.Regular),
                area, palette.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        void PaintRows(Graphics g, Palette palette, Columns columns)
        {
            Font font = Typography.Get(10f, Typography.Weight.Regular);
            Font pillFont = Typography.Get(8.5f, Typography.Weight.Semibold);
            int width = ClientSize.Width;
            int rowHeight = RowHeight;
            int scroll = AutoScrollPosition.Y;

            g.SetClip(new Rectangle(0, HeaderHeight, width,
                Math.Max(0, ClientSize.Height - HeaderHeight)));
            int first = Math.Max(0, -scroll / rowHeight);
            for (int i = first; i < _view.Count; i++)
            {
                Rectangle row = new Rectangle(0, HeaderHeight + i * rowHeight + scroll, width, rowHeight);
                if (row.Top > ClientSize.Height) break;
                PaintRow(g, palette, columns, font, pillFont, _view[i], row, i);
            }
            g.ResetClip();
        }

        void PaintRow(Graphics g, Palette palette, Columns columns, Font font, Font pillFont,
            ActivityEntry entry, Rectangle row, int index)
        {
            bool selected = entry == _selected;
            Color back = BackColor;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = selected
                ? ColorMath.Blend(back, palette.Accent, Focused ? 0.16 : 0.10)
                : index == _hoverRow
                    ? ColorMath.Blend(back, palette.TextPrimary, 0.06)
                    : Color.Empty;
            if (!fill.IsEmpty) FillRounded(g, fill,
                new RectangleF(row.X, row.Y + 1, row.Width - 1, row.Height - 2), Draw.S(5));

            if (selected && Focused)
            {
                float bar = Draw.S(3);
                FillRounded(g, palette.Accent,
                    new RectangleF(row.X + Draw.S(2), row.Y + row.Height * 0.3f, bar, row.Height * 0.4f),
                    bar / 2);
            }

            PaintKindPill(g, palette, columns, pillFont, entry, row);
            g.SmoothingMode = SmoothingMode.None;

            PaintPath(g, palette, columns, font, entry, row);
            TextRenderer.DrawText(g, entry.Count.ToString("N0"), font,
                new Rectangle(columns.Count, row.Y,
                    Math.Max(0, columns.Time - columns.Count - Draw.SI(8)), row.Height),
                palette.TextSecondary, CellText);
            TextRenderer.DrawText(g, entry.LastSeen.ToLongTimeString(), font,
                new Rectangle(columns.Time, row.Y,
                    Math.Max(0, columns.Right - columns.Time), row.Height),
                palette.TextSecondary, CellText);
        }

        void PaintKindPill(Graphics g, Palette palette, Columns columns, Font pillFont,
            ActivityEntry entry, Rectangle row)
        {
            Color ink = KindInk(entry.Kind, palette);
            string name = KindName(entry.Kind);
            Size measured = TextRenderer.MeasureText(g, name, pillFont, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int pillHeight = Draw.SI(20);
            int pillWidth = Math.Min(columns.Count - columns.Kind - Draw.SI(8),
                measured.Width + Draw.SI(16));
            RectangleF pill = new RectangleF(columns.Kind,
                row.Y + (row.Height - pillHeight) / 2f, pillWidth, pillHeight);

            FillRounded(g, ColorMath.Blend(BackColor, ink, palette.IsDark ? 0.20 : 0.14),
                pill, pillHeight / 2f);
            g.SmoothingMode = SmoothingMode.None;
            TextRenderer.DrawText(g, name, pillFont, Rectangle.Round(pill), ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        void PaintPath(Graphics g, Palette palette, Columns columns, Font font,
            ActivityEntry entry, Rectangle row)
        {
            Rectangle area = new Rectangle(columns.Path, row.Y,
                Math.Max(0, columns.Kind - columns.Path - Draw.SI(12)), row.Height);

            if (entry.OldPath != null)
            {
                // Renames show "old name → new path"; the old name may take
                // at most half the cell so the new path stays readable.
                string prefix = FileName(entry.OldPath) + "  →  ";
                int prefixWidth = Math.Min(area.Width / 2,
                    TextRenderer.MeasureText(g, prefix, font, Size.Empty,
                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width);
                TextRenderer.DrawText(g, prefix, font,
                    new Rectangle(area.X, area.Y, prefixWidth, row.Height),
                    palette.TextSecondary, CellText | TextFormatFlags.NoPadding);
                area = new Rectangle(area.X + prefixWidth, area.Y,
                    Math.Max(0, area.Width - prefixWidth), row.Height);
            }

            TextRenderer.DrawText(g, entry.Path, font, area, palette.TextPrimary, PathText);
        }

        void PaintHeader(Graphics g, Palette palette, Columns columns)
        {
            Font headingFont = Typography.Get(9f, Typography.Weight.Semibold);
            int width = ClientSize.Width;
            int height = HeaderHeight;

            using (SolidBrush fill = new SolidBrush(BackColor))
                g.FillRectangle(fill, 0, 0, width, height);

            int[] edges = { columns.Path, columns.Kind, columns.Count, columns.Time, columns.Right };
            for (int c = 0; c < _headings.Length; c++)
            {
                Rectangle cell = new Rectangle(edges[c], 0,
                    Math.Max(0, edges[c + 1] - edges[c] - Draw.SI(8)), height);
                bool active = (int)_sort == c;
                Color ink = active || _hoverHeading == c
                    ? palette.TextPrimary
                    : palette.TextSecondary;
                Size measured = TextRenderer.MeasureText(g, _headings[c], headingFont, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _headings[c], headingFont, cell, ink,
                    CellText | TextFormatFlags.NoPadding);

                if (active && measured.Width + Draw.SI(14) < cell.Width)
                    PaintSortChevron(g, ink, cell.X + measured.Width + Draw.S(9), height / 2f);
            }

            using (Pen rule = new Pen(palette.Stroke))
                g.DrawLine(rule, 0, height - 1, width, height - 1);
        }

        void PaintSortChevron(Graphics g, Color ink, float centerX, float centerY)
        {
            float half = Draw.S(3);
            float tipY = _descending ? centerY + half / 2 : centerY - half / 2;
            float wingY = _descending ? centerY - half / 2 : centerY + half / 2;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(ink, Draw.S(1.3f)) {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawLines(pen, new[] {
                    new PointF(centerX - half, wingY),
                    new PointF(centerX, tipY),
                    new PointF(centerX + half, wingY)
                });
            }
            g.SmoothingMode = SmoothingMode.None;
        }

        static void FillRounded(Graphics g, Color color, RectangleF bounds, float radius)
        {
            using (GraphicsPath shape = Draw.RoundedRect(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, shape);
        }

        static string FileName(string path)
        {
            try { return Path.GetFileName(path); }
            catch (ArgumentException) { return path; }
        }
    }
}
