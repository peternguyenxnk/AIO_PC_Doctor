using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    /// <summary>
    /// Left-hand navigation rail mirroring a <see cref="TabControl"/>.
    /// Two presentation modes share one layout engine: a flat list of tab
    /// pages grouped by module, or a list of hubs (each hub fronts several
    /// pages and remembers the last one visited). One hub may be pinned to
    /// the foot of the rail (the About entry); it never scrolls away.
    /// Captions are read from the pages / hub definitions at paint time, so
    /// a language switch needs nothing more than a repaint.
    /// </summary>
    public sealed class SidebarNav : Control, IThemeable
    {
        // Row indices that are not part of the scrolling list.
        const int MenuRow = -1;    // hamburger toggle, pinned at the top
        const int PinnedRow = -3;  // pinned hub (About), pinned at the foot
        const int NoRow = -2;      // hit-test miss / nothing hovered

        // Unscaled layout metrics; every value passes through Draw.SI/Draw.S
        // at the point of use so DPI scaling stays in one place.
        const int DefaultExpandedWidth = 240;
        const int MinExpandedWidth = 120;
        const int CollapsedRailWidth = 56;
        const int RowHeight = 36;
        const int RowGap = 2;
        const int HeaderHeightExpanded = 26;
        const int HeaderHeightCollapsed = 12;
        const int RailTopPad = 8;
        const int RailSidePad = 8;
        const int MenuClearance = 6;   // gap between hamburger and first group
        const int ClipClearance = 4;   // scroll clip starts below the hamburger
        const int FooterClearance = 16;
        const int ContentTailPad = 14;
        const int EmptyContentPad = 12;
        const int IconSize = 15;
        const int IconInset = 12;
        const int LabelGap = 10;
        const int LabelTailPad = 8;
        const int BadgeReserve = 26;
        const int BadgeWidth = 20;
        const int BadgeHeight = 18;

        /// <summary>One navigation hub: a caption, an icon and its pages.</summary>
        public sealed class NavHub
        {
            public string Id;
            public string GroupEn;
            public string GroupVn;
            public string TitleEn;
            public string TitleVn;
            public string DescEn;
            public string DescVn;
            public Glyph Icon;
            public bool PinnedBottom;
            public readonly List<TabPage> Pages = new List<TabPage>();
            public TabPage LastSelectedPage;

            internal string GroupLabel(bool vn) { return Pick(vn, GroupEn, GroupVn); }
            internal string TitleLabel(bool vn) { return Pick(vn, TitleEn, TitleVn); }
            internal string DescLabel(bool vn) { return Pick(vn, DescEn, DescVn); }

            // Vietnamese falls back to English; English never falls back.
            static string Pick(bool vn, string en, string vnText)
            {
                if (vn) return vnText ?? en ?? string.Empty;
                return en ?? string.Empty;
            }
        }

        public enum Glyph
        {
            Default, Shield, Windows, Gear, Apps, Rocket, Download, Broom, Pulse, Globe, Wrench, Chip, Puzzle, Options,
            Refresh, Search, Power, Help, Heart, Code, Chat, Document, Bug, Bulb, User, Lock, Eye, Drive,
            Home, Gauge, Sliders, Checklist, History, Eraser, Bell, Network, Activity, Devices, Database, Key, Book, Toolbox, Send, Cloud
        }

        TabControl _tabs;
        bool _collapsed;
        int _expandedWidth = DefaultExpandedWidth;
        int _hover = NoRow;
        int _pressed = NoRow;
        int _scroll; // pixels of list content hidden above the clip region
        readonly ToolTip _tip = new ToolTip();
        readonly List<TabPage> _pages = new List<TabPage>();
        readonly List<NavHub> _hubs = new List<NavHub>();
        NavHub _pinnedHub;
        readonly Dictionary<string, Glyph> _pageGlyphs =
            new Dictionary<string, Glyph>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, ModuleKind> _pageModules =
            new Dictionary<string, ModuleKind>(StringComparer.OrdinalIgnoreCase);
        Font _groupFont;
        Font _selectedFont;

        public SidebarNav()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Dock = DockStyle.Left;
            Width = _expandedWidth;
            TabStop = true;
            Font = Typography.Get(10F, Typography.Weight.Regular);
        }

        [Category("Behavior")]
        [DefaultValue(null)]
        public TabControl TabControl
        {
            get { return _tabs; }
            set
            {
                if (ReferenceEquals(_tabs, value)) return;
                WireTabs(_tabs, false);
                _tabs = value;
                WireTabs(_tabs, true);
                RefreshItems();
            }
        }

        void WireTabs(TabControl tabs, bool attach)
        {
            if (tabs == null) return;
            if (attach)
            {
                tabs.SelectedIndexChanged += Tabs_SelectionChanged;
                tabs.ControlAdded += Tabs_ChildrenChanged;
                tabs.ControlRemoved += Tabs_ChildrenChanged;
            }
            else
            {
                tabs.SelectedIndexChanged -= Tabs_SelectionChanged;
                tabs.ControlAdded -= Tabs_ChildrenChanged;
                tabs.ControlRemoved -= Tabs_ChildrenChanged;
            }
        }

        [Category("Appearance")]
        [DefaultValue(false)]
        public bool Collapsed
        {
            get { return _collapsed; }
            set
            {
                if (_collapsed == value) return;
                _collapsed = value;
                Width = _collapsed ? Draw.SI(CollapsedRailWidth) : Draw.SI(_expandedWidth);
                Invalidate();
                EventHandler handler = CollapsedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        [Category("Layout")]
        [DefaultValue(DefaultExpandedWidth)]
        public int ExpandedWidth
        {
            get { return _expandedWidth; }
            set
            {
                _expandedWidth = Math.Max(MinExpandedWidth, value);
                if (!_collapsed) Width = Draw.SI(_expandedWidth);
            }
        }

        public event EventHandler CollapsedChanged;

        // ---- scaled metrics -------------------------------------------------
        int RowH { get { return Draw.SI(RowHeight); } }
        int HeaderH { get { return Draw.SI(_collapsed ? HeaderHeightCollapsed : HeaderHeightExpanded); } }
        int TopPad { get { return Draw.SI(RailTopPad); } }
        bool HubMode { get { return _hubs.Count > 0; } }
        int RowCount { get { return HubMode ? _hubs.Count : _pages.Count; } }
        int FooterH { get { return _pinnedHub != null ? RowH + Draw.SI(FooterClearance) : 0; } }
        int ClipTop { get { return RowBounds(MenuRow).Bottom + Draw.SI(ClipClearance); } }
        int ClipBottom { get { return Math.Max(ClipTop, Height - FooterH); } }

        Font GroupFont
        {
            get { return _groupFont ?? (_groupFont = Typography.Get(8.5f, Typography.Weight.Semibold)); }
        }

        Font SelectedFont
        {
            get { return _selectedFont ?? (_selectedFont = Typography.Emphasize(Font)); }
        }

        static bool Vietnamese
        {
            get
            {
                return OptionsHelper.CurrentOptions != null &&
                       OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN;
            }
        }

        // ---- flat-mode group captions --------------------------------------
        // EN/VN caption pairs per module. Pick() runs on every paint so a
        // language change is picked up without rebuilding anything.
        static readonly Dictionary<ModuleKind, string[]> ModuleCaptions =
            new Dictionary<ModuleKind, string[]>
            {
                { ModuleKind.Overview,    new[] { "OVERVIEW", "TỔNG QUAN" } },
                { ModuleKind.Hardening,   new[] { "SYSTEM & HARDENING", "HỆ THỐNG & TỐI ƯU" } },
                { ModuleKind.Security,    new[] { "SECURITY & AUDIT", "BẢO MẬT & KIỂM TRA" } },
                { ModuleKind.Monitoring,  new[] { "NETWORK & HARDWARE", "MẠNG & PHẦN CỨNG" } },
                { ModuleKind.Maintenance, new[] { "APPS & MAINTENANCE", "ỨNG DỤNG & BẢO TRÌ" } },
                { ModuleKind.Utilities,   new[] { "UTILITIES & TOOLS", "TIỆN ÍCH & CÔNG CỤ" } },
                { ModuleKind.Reporting,   new[] { "REPORTING & CONFIG", "BÁO CÁO & CẤU HÌNH" } },
            };

        static string ModuleCaption(ModuleKind kind)
        {
            // Paint path: a localization failure must never blank the rail.
            try
            {
                string[] pair;
                if (!ModuleCaptions.TryGetValue(kind, out pair)) return "SYSTEM";
                return I18n.Pick(pair[0], pair[1]);
            }
            catch
            {
                return kind.ToString().ToUpperInvariant();
            }
        }

        // ---- configuration --------------------------------------------------

        /// <summary>
        /// Replaces the hub list. A hub flagged <see cref="NavHub.PinnedBottom"/>
        /// is lifted out of the scrolling list and anchored to the foot of the
        /// rail; if several are flagged the last one wins. Passing null (or an
        /// empty list) returns the rail to flat per-page mode.
        /// </summary>
        public void ConfigureHubs(IList<NavHub> hubs)
        {
            _hubs.Clear();
            _pinnedHub = null;
            if (hubs != null)
            {
                foreach (NavHub hub in hubs)
                {
                    if (hub == null) continue;
                    if (hub.PinnedBottom) _pinnedHub = hub;
                    else _hubs.Add(hub);
                }
            }
            ClampScroll();
            Invalidate();
        }

        public NavHub FindHubFor(TabPage page)
        {
            if (page == null) return null;
            if (_pinnedHub != null && _pinnedHub.Pages.Contains(page)) return _pinnedHub;
            foreach (NavHub hub in _hubs)
                if (hub.Pages.Contains(page)) return hub;
            return null;
        }

        public void SetGlyph(TabPage page, Glyph glyph)
        {
            if (page == null) return;
            _pageGlyphs[page.Name] = glyph;
            Invalidate();
        }

        public void SetModule(TabPage page, ModuleKind module)
        {
            if (page == null) return;
            _pageModules[page.Name] = module;
            Invalidate();
        }

        public Glyph GetGlyph(TabPage page)
        {
            Glyph glyph;
            if (page != null && _pageGlyphs.TryGetValue(page.Name, out glyph)) return glyph;
            // Combined hosts are built after the per-tab classification pass,
            // so they carry their icons by name.
            if (page != null && page.Name == "cleanupFilesHostTab") return Glyph.Broom;
            if (page != null && page.Name == "appsHostTab") return Glyph.Apps;
            return Glyph.Default;
        }

        ModuleKind ModuleOf(TabPage page)
        {
            ModuleKind module;
            if (page != null && _pageModules.TryGetValue(page.Name, out module)) return module;
            if (page != null && (page.Name == "cleanupFilesHostTab" ||
                                 page.Name == "appsHostTab"))
                return ModuleKind.Maintenance;
            // Unclassified pages land in the last group rather than Overview,
            // so they can never split the first group header.
            return ModuleKind.Utilities;
        }

        /// <summary>Rebuilds the flat page list from the tab control.</summary>
        public void RefreshItems()
        {
            foreach (TabPage page in _pages) page.TextChanged -= Page_TextChanged;
            _pages.Clear();
            if (_tabs != null)
            {
                // Controls (not TabPages) is already current when
                // ControlAdded/ControlRemoved fire.
                foreach (Control child in _tabs.Controls)
                {
                    TabPage page = child as TabPage;
                    if (page == null) continue;
                    _pages.Add(page);
                    page.TextChanged += Page_TextChanged;
                }
            }
            Invalidate();
        }

        public void ApplyTheme(Palette palette)
        {
            _groupFont = null;
            BackColor = palette.Sidebar;
            ForeColor = palette.TextPrimary;
            Invalidate();
        }

        // ---- layout ---------------------------------------------------------

        bool OpensGroup(int index)
        {
            if (index < 0 || index >= RowCount) return false;
            if (index == 0) return true;
            if (HubMode)
                return !string.Equals(_hubs[index].GroupEn, _hubs[index - 1].GroupEn,
                                      StringComparison.OrdinalIgnoreCase);
            return ModuleOf(_pages[index]) != ModuleOf(_pages[index - 1]);
        }

        string GroupCaptionAt(int index)
        {
            if (index < 0 || index >= RowCount) return string.Empty;
            return HubMode ? _hubs[index].GroupLabel(Vietnamese)
                           : ModuleCaption(ModuleOf(_pages[index]));
        }

        /// <summary>Unscrolled top edge of a list row, group header included above it.</summary>
        int RowTop(int index)
        {
            int y = TopPad + RowH + Draw.SI(MenuClearance);
            int count = RowCount;
            for (int i = 0; i < index && i < count; i++)
                y += (OpensGroup(i) ? HeaderH : 0) + RowH + Draw.SI(RowGap);
            if (index >= 0 && index < count && OpensGroup(index)) y += HeaderH;
            return y;
        }

        Rectangle RowBounds(int index)
        {
            int pad = Draw.SI(RailSidePad);
            int width = Width - pad * 2;
            if (index == MenuRow) return new Rectangle(pad, TopPad, width, RowH);
            if (index == PinnedRow)
                return new Rectangle(pad, Height - RowH - Draw.SI(RailTopPad), width, RowH);
            return new Rectangle(pad, RowTop(index) - _scroll, width, RowH);
        }

        int ContentHeight
        {
            get
            {
                int count = RowCount;
                if (count == 0) return TopPad + RowH + Draw.SI(EmptyContentPad);
                return RowTop(count - 1) + RowH + Draw.SI(ContentTailPad);
            }
        }

        int MaxScroll { get { return Math.Max(0, ContentHeight - ClipBottom); } }

        void ClampScroll()
        {
            _scroll = Math.Max(0, Math.Min(_scroll, MaxScroll));
        }

        void EnsureVisible(int index)
        {
            if (index < 0 || index >= RowCount) return;
            Rectangle row = RowBounds(index);
            // Keep the group header on screen together with its first row.
            int topEdge = OpensGroup(index) ? row.Top - HeaderH : row.Top;
            if (topEdge < ClipTop) _scroll -= ClipTop - topEdge;
            else if (row.Bottom > ClipBottom) _scroll += row.Bottom - ClipBottom;
            ClampScroll();
        }

        int HitTest(Point point)
        {
            if (RowBounds(MenuRow).Contains(point)) return MenuRow;
            if (_pinnedHub != null && RowBounds(PinnedRow).Contains(point)) return PinnedRow;
            if (point.Y < ClipTop || point.Y > ClipBottom) return NoRow;
            for (int i = 0; i < RowCount; i++)
                if (RowBounds(i).Contains(point)) return i;
            return NoRow;
        }

        // ---- hub page resolution -------------------------------------------

        int LivePageCount(NavHub hub)
        {
            if (hub == null || _tabs == null) return 0;
            int count = 0;
            foreach (TabPage page in hub.Pages)
                if (page != null && _tabs.TabPages.Contains(page)) count++;
            return count;
        }

        /// <summary>Where activating a hub lands: its remembered page if still
        /// present, otherwise its first page that still exists.</summary>
        TabPage LandingPage(NavHub hub)
        {
            if (hub == null || _tabs == null) return null;
            if (hub.LastSelectedPage != null && _tabs.TabPages.Contains(hub.LastSelectedPage))
                return hub.LastSelectedPage;
            foreach (TabPage page in hub.Pages)
                if (page != null && _tabs.TabPages.Contains(page)) return page;
            return null;
        }

        void Activate(int index)
        {
            if (index == MenuRow)
            {
                Collapsed = !Collapsed;
                return;
            }
            if (_tabs == null) return;
            TabPage target = null;
            if (index == PinnedRow && _pinnedHub != null)
                target = LandingPage(_pinnedHub);
            else if (HubMode && index >= 0 && index < _hubs.Count)
                target = LandingPage(_hubs[index]);
            else if (!HubMode && index >= 0 && index < _pages.Count)
                target = _pages[index];
            if (target != null) _tabs.SelectedTab = target;
        }

        int SelectedRow
        {
            get
            {
                if (_tabs == null) return NoRow;
                return HubMode ? _hubs.IndexOf(FindHubFor(_tabs.SelectedTab))
                               : _pages.IndexOf(_tabs.SelectedTab);
            }
        }

        // ---- tab control notifications --------------------------------------

        void Page_TextChanged(object sender, EventArgs e) { Invalidate(); }

        void Tabs_ChildrenChanged(object sender, ControlEventArgs e) { RefreshItems(); }

        void Tabs_SelectionChanged(object sender, EventArgs e)
        {
            if (_tabs != null && _tabs.SelectedTab != null)
            {
                if (HubMode)
                {
                    NavHub hub = FindHubFor(_tabs.SelectedTab);
                    if (hub != null)
                    {
                        hub.LastSelectedPage = _tabs.SelectedTab;
                        int index = _hubs.IndexOf(hub);
                        if (index >= 0) EnsureVisible(index);
                    }
                }
                else
                {
                    EnsureVisible(_pages.IndexOf(_tabs.SelectedTab));
                }
            }
            Invalidate();
        }

        // ---- input ----------------------------------------------------------

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll <= 0) return;
            int step = RowH + Draw.SI(RowGap);
            _scroll -= Math.Sign(e.Delta) * step * Math.Max(1, Math.Abs(e.Delta) / 120);
            ClampScroll();
            _hover = HitTest(e.Location);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit == _hover) return;
            _hover = hit;
            Cursor = hit != NoRow ? Cursors.Hand : Cursors.Default;
            _tip.SetToolTip(this, CollapsedTooltip(hit));
            Invalidate();
        }

        // Captions are hidden while collapsed, so rows explain themselves
        // through a tooltip; expanded rows need none.
        string CollapsedTooltip(int hit)
        {
            if (!_collapsed) return null;
            if (hit >= 0) return HubMode ? _hubs[hit].TitleLabel(Vietnamese) : _pages[hit].Text;
            if (hit == PinnedRow && _pinnedHub != null) return _pinnedHub.TitleLabel(Vietnamese);
            return null;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = NoRow;
            _pressed = NoRow;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _pressed = HitTest(e.Location);
            Focus();
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            // Activate only when press and release land on the same row.
            if (e.Button == MouseButtons.Left && HitTest(e.Location) == _pressed)
                Activate(_pressed);
            _pressed = NoRow;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Up || key == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int count = RowCount;
            if (_tabs == null || count == 0) return;
            int selected = SelectedRow;
            int next;
            if (e.KeyCode == Keys.Down) next = Math.Min(count - 1, selected + 1);
            else if (e.KeyCode == Keys.Up) next = Math.Max(0, selected - 1);
            else return;
            Activate(next);
            EnsureVisible(next);
            e.Handled = true;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnFontChanged(EventArgs e)
        {
            _selectedFont = null;
            _groupFont = null;
            base.OnFontChanged(e);
        }

        // ---- painting -------------------------------------------------------

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(palette.Sidebar);

            TabPage selectedPage = _tabs != null ? _tabs.SelectedTab : null;
            NavHub selectedHub = HubMode ? FindHubFor(selectedPage) : null;
            int clipTop = ClipTop;
            int clipBottom = ClipBottom;

            // Scrolling rows pass underneath the hamburger and above the
            // pinned footer; both stay put.
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(new Rectangle(0, clipTop, Width, Math.Max(0, clipBottom - clipTop)));
                for (int i = 0; i < RowCount; i++)
                    PaintListRow(g, palette, i, selectedPage, selectedHub, clipTop, clipBottom);
            }
            finally
            {
                g.Restore(state);
            }

            PaintRow(g, palette, MenuRow, null, Glyph.Default, false, 0, true);

            if (_pinnedHub != null)
            {
                using (Pen separator = new Pen(palette.Stroke))
                    g.DrawLine(separator, 0, clipBottom, Width - 1, clipBottom);
                PaintRow(g, palette, PinnedRow, _pinnedHub.TitleLabel(Vietnamese),
                         _pinnedHub.Icon, _pinnedHub == selectedHub, 0, false);
            }

            PaintScrollThumb(g, palette);

            using (Pen edge = new Pen(palette.Stroke))
                g.DrawLine(edge, Width - 1, 0, Width - 1, Height);
        }

        void PaintListRow(Graphics g, Palette palette, int index, TabPage selectedPage,
                          NavHub selectedHub, int clipTop, int clipBottom)
        {
            Rectangle row = RowBounds(index);
            if (OpensGroup(index))
                PaintGroupHeader(g, palette, index, row, clipTop, clipBottom);
            if (row.Bottom < clipTop || row.Top > clipBottom) return;

            if (HubMode)
            {
                NavHub hub = _hubs[index];
                PaintRow(g, palette, index, hub.TitleLabel(Vietnamese), hub.Icon,
                         hub == selectedHub, LivePageCount(hub), false);
            }
            else
            {
                TabPage page = _pages[index];
                Glyph glyph;
                if (!_pageGlyphs.TryGetValue(page.Name, out glyph)) glyph = Glyph.Default;
                PaintRow(g, palette, index, page.Text, glyph, page == selectedPage, 0, false);
            }
        }

        void PaintGroupHeader(Graphics g, Palette palette, int index, Rectangle row,
                              int clipTop, int clipBottom)
        {
            int headerTop = row.Top - HeaderH;
            if (row.Top < clipTop || headerTop > clipBottom) return;
            if (_collapsed)
            {
                // No room for a caption: a hairline marks the group break,
                // except above the very first group.
                if (index == 0) return;
                int lineY = headerTop + HeaderH / 2;
                using (Pen separator = new Pen(palette.Stroke))
                    g.DrawLine(separator, Draw.SI(14), lineY, Width - Draw.SI(14), lineY);
                return;
            }
            Rectangle caption = new Rectangle(Draw.SI(14), headerTop + Draw.SI(6),
                                              Width - Draw.SI(24), HeaderH - Draw.SI(6));
            TextRenderer.DrawText(g, GroupCaptionAt(index), GroupFont, caption, palette.TextDisabled,
                TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void PaintScrollThumb(Graphics g, Palette palette)
        {
            if (MaxScroll <= 0 || Height <= 0) return;
            int track = Height - Draw.SI(16);
            int thumbHeight = Math.Max(Draw.SI(36), track * Height / Math.Max(1, ContentHeight));
            int thumbTop = Draw.SI(8) + (track - thumbHeight) * _scroll / MaxScroll;
            Rectangle thumb = new Rectangle(Width - Draw.SI(6), thumbTop, Draw.SI(3), thumbHeight);
            using (GraphicsPath path = Draw.RoundedRect(thumb, Draw.S(1.5f)))
            using (SolidBrush brush = new SolidBrush(palette.StrokeStrong))
                g.FillPath(brush, path);
        }

        /// <summary>
        /// The single row renderer behind hub rows, flat page rows, the
        /// hamburger and the pinned footer. <paramref name="subCount"/> above
        /// one adds the page-count badge; <paramref name="isMenu"/> swaps the
        /// glyph for the hamburger mark and suppresses the caption.
        /// </summary>
        void PaintRow(Graphics g, Palette palette, int index, string label, Glyph glyph,
                      bool selected, int subCount, bool isMenu)
        {
            Rectangle row = RowBounds(index);
            bool hover = _hover == index;
            bool pressed = hover && _pressed == index;
            Color accent = palette.IsDark ? palette.ToggleOnText : palette.ToggleOn;
            Color captionColor = selected || hover ? palette.TextPrimary : palette.TextSecondary;
            Color iconColor = selected ? accent : captionColor;

            if (selected || hover)
            {
                Color fill = selected
                    ? (palette.IsDark ? palette.Selection : palette.Layer1)
                    : (pressed ? palette.ControlPressed : palette.ControlHover);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF pill = new RectangleF(row.X + 0.5f, row.Y + 0.5f,
                                                 row.Width - 1f, row.Height - 1f);
                using (GraphicsPath path = Draw.RoundedRect(pill, Draw.S(7)))
                {
                    using (SolidBrush brush = new SolidBrush(fill))
                        g.FillPath(brush, path);
                    if (selected)
                    {
                        using (Pen border = new Pen(palette.IsDark ? palette.StrokeStrong
                                                                   : palette.Stroke, 1f))
                            g.DrawPath(border, path);
                    }
                }
            }

            if (selected)
            {
                float barHeight = Draw.S(16);
                RectangleF bar = new RectangleF(row.Left + Draw.S(1),
                                                row.Top + (row.Height - barHeight) / 2f,
                                                Draw.S(3), barHeight);
                using (GraphicsPath path = Draw.RoundedRect(bar, Draw.S(1.5f)))
                using (SolidBrush brush = new SolidBrush(accent))
                    g.FillPath(brush, path);
            }

            if (Focused && selected && ShowFocusCues)
            {
                RectangleF outline = new RectangleF(row.X + 0.5f, row.Y + 0.5f,
                                                    row.Width - 1, row.Height - 1);
                using (Pen focusPen = new Pen(palette.TextPrimary, 1f))
                using (GraphicsPath path = Draw.RoundedRect(outline, Draw.S(7)))
                    g.DrawPath(focusPen, path);
            }

            int iconSize = Draw.SI(IconSize);
            int iconX = _collapsed ? row.Left + (row.Width - iconSize) / 2
                                   : row.Left + Draw.SI(IconInset);
            Rectangle icon = new Rectangle(iconX, row.Top + (row.Height - iconSize) / 2,
                                           iconSize, iconSize);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (isMenu) PaintHamburger(g, icon, captionColor);
            else DrawGlyph(g, glyph, icon, iconColor);
            g.SmoothingMode = SmoothingMode.None;

            if (_collapsed || isMenu || string.IsNullOrEmpty(label)) return;

            int badgeReserve = subCount > 1 ? Draw.SI(BadgeReserve) : 0;
            int textX = icon.Right + Draw.SI(LabelGap);
            Rectangle textRect = new Rectangle(textX, row.Top,
                Math.Max(0, row.Right - textX - Draw.SI(LabelTailPad) - badgeReserve), row.Height);
            TextRenderer.DrawText(g, label, selected ? SelectedFont : Font, textRect, captionColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (subCount > 1) PaintBadge(g, palette, row, subCount, selected, accent);
        }

        void PaintBadge(Graphics g, Palette palette, Rectangle row, int subCount,
                        bool selected, Color accent)
        {
            int badgeW = Draw.SI(BadgeWidth);
            int badgeH = Draw.SI(BadgeHeight);
            Rectangle badge = new Rectangle(row.Right - Draw.SI(LabelTailPad) - badgeW,
                                            row.Top + (row.Height - badgeH) / 2, badgeW, badgeH);
            if (selected)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Draw.RoundedRect(
                           new RectangleF(badge.X, badge.Y, badge.Width, badge.Height), Draw.S(5)))
                using (SolidBrush brush = new SolidBrush(palette.Selection))
                    g.FillPath(brush, path);
                g.SmoothingMode = SmoothingMode.None;
            }
            TextRenderer.DrawText(g, subCount.ToString(),
                Typography.GetMono(8f, FontStyle.Bold), badge,
                selected ? accent : palette.TextDisabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        static void PaintHamburger(Graphics g, Rectangle bounds, Color color)
        {
            using (Pen pen = new Pen(color, Draw.S(1.4f)))
            {
                float firstY = bounds.Top + bounds.Height * 0.25f;
                float step = bounds.Height * 0.25f;
                for (int i = 0; i < 3; i++)
                    g.DrawLine(pen, bounds.Left + 1, firstY + i * step,
                               bounds.Right - 1, firstY + i * step);
            }
        }

        /// <summary>
        /// Paints a navigation glyph at any size. Glyphs are authored on a
        /// 16px grid and scaled uniformly to fit <paramref name="bounds"/>.
        /// </summary>
        public static void PaintGlyph(Graphics g, Glyph glyph, Rectangle bounds, Color color)
        {
            int baseSize = Draw.SI(16);
            float scale = Math.Min(bounds.Width, bounds.Height) / (float)baseSize;
            GraphicsState state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TranslateTransform(bounds.X, bounds.Y);
                g.ScaleTransform(scale, scale);
                DrawGlyph(g, glyph, new Rectangle(0, 0, baseSize, baseSize), color);
            }
            finally
            {
                g.Restore(state);
            }
        }

        // Per-glyph identity colors; anything unlisted uses the theme accent.
        // Every color is contrast-checked against the rail background before
        // it is handed back, so both themes stay legible.
        static readonly Dictionary<Glyph, Color> GlyphPalette = new Dictionary<Glyph, Color>
        {
            { Glyph.Home,      Color.FromArgb(37, 99, 235) },
            { Glyph.Gauge,     Color.FromArgb(220, 38, 38) },
            { Glyph.Windows,   Color.FromArgb(2, 132, 199) },
            { Glyph.Sliders,   Color.FromArgb(124, 58, 237) },
            { Glyph.Eye,       Color.FromArgb(8, 145, 178) },
            { Glyph.Checklist, Color.FromArgb(22, 163, 74) },
            { Glyph.History,   Color.FromArgb(217, 119, 6) },
            { Glyph.Globe,     Color.FromArgb(13, 148, 136) },
            { Glyph.Bug,       Color.FromArgb(190, 24, 93) },
            { Glyph.Eraser,    Color.FromArgb(234, 88, 12) },
            { Glyph.Bell,      Color.FromArgb(202, 138, 4) },
            { Glyph.Network,   Color.FromArgb(5, 150, 105) },
            { Glyph.Activity,  Color.FromArgb(79, 70, 229) },
            { Glyph.Chip,      Color.FromArgb(147, 51, 234) },
            { Glyph.Devices,   Color.FromArgb(2, 132, 199) },
            { Glyph.Download,  Color.FromArgb(22, 163, 74) },
            { Glyph.Apps,      Color.FromArgb(37, 99, 235) },
            { Glyph.Broom,     Color.FromArgb(217, 119, 6) },
            { Glyph.Lock,      Color.FromArgb(190, 24, 93) },
            { Glyph.Database,  Color.FromArgb(8, 145, 178) },
            { Glyph.Puzzle,    Color.FromArgb(124, 58, 237) },
            { Glyph.Key,       Color.FromArgb(202, 138, 4) },
            { Glyph.Book,      Color.FromArgb(13, 148, 136) },
            { Glyph.Toolbox,   Color.FromArgb(234, 88, 12) },
            { Glyph.Send,      Color.FromArgb(219, 39, 119) },
            { Glyph.Cloud,     Color.FromArgb(2, 132, 199) },
            { Glyph.Options,   Color.FromArgb(100, 116, 139) },
            { Glyph.Gear,      Color.FromArgb(100, 116, 139) },
        };

        internal static Color GlyphColor(Glyph glyph, Palette palette)
        {
            Color raw;
            if (!GlyphPalette.TryGetValue(glyph, out raw)) raw = palette.Accent;
            return ColorMath.EnsureContrast(raw, palette.Sidebar, 3.0,
                                            palette.IsDark ? Color.White : Color.Black);
        }

        /// <summary>
        /// Tiny coordinate helper for glyph authoring. Points are addressed
        /// as fractions of the icon box, with an optional pixel nudge, so a
        /// glyph reads as proportions instead of arithmetic. Pixel nudges
        /// keep the original 1-2px insets exact at every icon size.
        /// </summary>
        struct Sketch
        {
            readonly Graphics _g;
            readonly Pen _pen;
            readonly Brush _fill;
            readonly float _x, _y, _w, _h;

            public Sketch(Graphics g, Pen pen, Brush fill, Rectangle box)
            {
                _g = g;
                _pen = pen;
                _fill = fill;
                _x = box.X;
                _y = box.Y;
                _w = box.Width;
                _h = box.Height;
            }

            public float W { get { return _w; } }
            public float H { get { return _h; } }
            public float X(float fraction) { return _x + _w * fraction; }
            public float Y(float fraction) { return _y + _h * fraction; }

            public PointF P(float fx, float fy) { return new PointF(X(fx), Y(fy)); }
            public PointF P(float fx, float fy, float dx, float dy)
            {
                return new PointF(X(fx) + dx, Y(fy) + dy);
            }

            public void Seg(PointF a, PointF b) { _g.DrawLine(_pen, a, b); }
            public void Seg(float fx1, float fy1, float fx2, float fy2)
            {
                _g.DrawLine(_pen, P(fx1, fy1), P(fx2, fy2));
            }

            public void Chain(params PointF[] points) { _g.DrawLines(_pen, points); }
            public void Poly(params PointF[] points) { _g.DrawPolygon(_pen, points); }

            public void Box(float fx, float fy, float fw, float fh)
            {
                _g.DrawRectangle(_pen, X(fx), Y(fy), _w * fw, _h * fh);
            }

            public void BoxPx(float dx, float dy, float width, float height)
            {
                _g.DrawRectangle(_pen, _x + dx, _y + dy, width, height);
            }

            public void Oval(float fx, float fy, float fw, float fh)
            {
                _g.DrawEllipse(_pen, X(fx), Y(fy), _w * fw, _h * fh);
            }

            public void OvalPx(float dx, float dy, float width, float height)
            {
                _g.DrawEllipse(_pen, _x + dx, _y + dy, width, height);
            }

            public void Arc(float fx, float fy, float fw, float fh, float start, float sweep)
            {
                _g.DrawArc(_pen, X(fx), Y(fy), _w * fw, _h * fh, start, sweep);
            }

            public void ArcPx(float dx, float dy, float width, float height, float start, float sweep)
            {
                _g.DrawArc(_pen, _x + dx, _y + dy, width, height, start, sweep);
            }

            public void FillBoxPx(float dx, float dy, float width, float height)
            {
                _g.FillRectangle(_fill, _x + dx, _y + dy, width, height);
            }

            public void FillOval(float fx, float fy, float fw, float fh)
            {
                _g.FillEllipse(_fill, X(fx), Y(fy), _w * fw, _h * fh);
            }

            public void FillOvalPx(float dx, float dy, float width, float height)
            {
                _g.FillEllipse(_fill, _x + dx, _y + dy, width, height);
            }

            public RectangleF Rect(float fx, float fy, float fw, float fh)
            {
                return new RectangleF(X(fx), Y(fy), _w * fw, _h * fh);
            }

            public void RoundedBoxPx(float dx, float dy, float width, float height, float radius)
            {
                RectangleF rect = new RectangleF(_x + dx, _y + dy, width, height);
                using (GraphicsPath path = Draw.RoundedRect(rect, radius))
                    _g.DrawPath(_pen, path);
            }
        }

        static void DrawGlyph(Graphics g, Glyph glyph, Rectangle box, Color color)
        {
            using (Pen pen = new Pen(color, Draw.S(1.3f))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            using (SolidBrush brush = new SolidBrush(color))
            {
                Sketch s = new Sketch(g, pen, brush, box);
                switch (glyph)
                {
                    case Glyph.Shield:
                        using (GraphicsPath path = new GraphicsPath())
                        {
                            path.AddLines(new[] { s.P(0.5f, 0, 0, 1), s.P(1, 0.22f, -2, 0), s.P(1, 0.5f, -2, 0) });
                            path.AddBezier(s.P(1, 0.5f, -2, 0), s.P(1, 0.78f, -2, 0),
                                           s.P(0.7f, 1, 0, -2), s.P(0.5f, 1, 0, -1));
                            path.AddBezier(s.P(0.5f, 1, 0, -1), s.P(0.3f, 1, 0, -2),
                                           s.P(0, 0.78f, 2, 0), s.P(0, 0.5f, 2, 0));
                            path.AddLines(new[] { s.P(0, 0.5f, 2, 0), s.P(0, 0.22f, 2, 0) });
                            path.CloseFigure();
                            g.DrawPath(pen, path);
                        }
                        break;

                    case Glyph.Windows:
                        {
                            float gap = Draw.S(1.5f);
                            float pane = (s.W - 2 - gap) / 2;
                            for (int col = 0; col < 2; col++)
                                for (int row = 0; row < 2; row++)
                                    s.FillBoxPx(1 + col * (pane + gap), 1 + row * (pane + gap), pane, pane);
                        }
                        break;

                    case Glyph.Gear:
                    case Glyph.Options:
                        {
                            float outer = s.W / 2 - 1;
                            float inner = s.W * 0.34f;
                            for (int i = 0; i < 8; i++)
                            {
                                double angle = i * Math.PI / 4;
                                float cos = (float)Math.Cos(angle);
                                float sin = (float)Math.Sin(angle);
                                s.Seg(new PointF(s.X(0.5f) + cos * inner, s.Y(0.5f) + sin * inner),
                                      new PointF(s.X(0.5f) + cos * outer, s.Y(0.5f) + sin * outer));
                            }
                            s.OvalPx(s.W / 2 - inner, s.H / 2 - inner, inner * 2, inner * 2);
                            float hub = s.W * 0.13f;
                            s.OvalPx(s.W / 2 - hub, s.H / 2 - hub, hub * 2, hub * 2);
                        }
                        break;

                    case Glyph.Apps:
                        {
                            float cell = s.W * 0.36f;
                            s.BoxPx(1, 1, cell, cell);
                            s.BoxPx(s.W - 1 - cell, 1, cell, cell);
                            s.BoxPx(1, s.H - 1 - cell, cell, cell);
                            s.BoxPx(s.W - 1 - cell, s.H - 1 - cell, cell, cell);
                        }
                        break;

                    case Glyph.Rocket:
                        s.Poly(s.P(0.5f, 0, 0, 1), s.P(0.75f, 0.55f), s.P(0.5f, 0.7f), s.P(0.25f, 0.55f));
                        s.Seg(s.P(0.3f, 0.65f), s.P(0.18f, 1, 0, -1));
                        s.Seg(s.P(0.7f, 0.65f), s.P(0.82f, 1, 0, -1));
                        s.Seg(s.P(0.5f, 0.78f), s.P(0.5f, 1, 0, -1));
                        break;

                    case Glyph.Download:
                        s.Seg(s.P(0.5f, 0, 0, 1), s.P(0.5f, 0.68f));
                        s.Chain(s.P(0.22f, 0.42f), s.P(0.5f, 0.7f), s.P(0.78f, 0.42f));
                        s.Seg(s.P(0, 1, 1, -1), s.P(1, 1, -1, -1));
                        break;

                    case Glyph.Broom:
                        s.Seg(s.P(1, 0, -2, 1), s.P(0.45f, 0.55f));
                        s.Poly(s.P(0.3f, 0.42f), s.P(0.6f, 0.72f),
                               s.P(0.35f, 1, 0, -1), s.P(0, 0.7f, 1, 0));
                        break;

                    case Glyph.Pulse:
                        s.Chain(s.P(0, 0.5f, 1, 0), s.P(0.3f, 0.5f), s.P(0.42f, 0, 0, 2),
                                s.P(0.58f, 1, 0, -2), s.P(0.7f, 0.5f), s.P(1, 0.5f, -1, 0));
                        break;

                    case Glyph.Globe:
                        s.OvalPx(1, 1, s.W - 2, s.H - 2);
                        s.OvalPx(s.W * 0.3f, 1, s.W * 0.4f, s.H - 2);
                        s.Seg(s.P(0, 0.5f, 1, 0), s.P(1, 0.5f, -1, 0));
                        break;

                    case Glyph.Lock:
                        {
                            RectangleF body = s.Rect(0.16f, 0.44f, 0.68f, 0.52f);
                            using (GraphicsPath bodyPath = Draw.RoundedRect(body, Draw.S(2f)))
                                g.DrawPath(pen, bodyPath);
                            float shackleW = s.W * 0.44f;
                            using (GraphicsPath shackle = new GraphicsPath())
                            {
                                shackle.AddLine(s.P(0.5f, 0.44f, -shackleW / 2, 0),
                                                s.P(0.5f, 0.3f, -shackleW / 2, 0));
                                shackle.AddArc(s.X(0.5f) - shackleW / 2, s.Y(0) + 1,
                                               shackleW, shackleW, 180, 180);
                                shackle.AddLine(s.P(0.5f, 0.3f, shackleW / 2, 0),
                                                s.P(0.5f, 0.44f, shackleW / 2, 0));
                                g.DrawPath(pen, shackle);
                            }
                            float keyhole = Draw.S(2.2f);
                            s.FillOvalPx(s.W / 2 - keyhole / 2,
                                         s.H * 0.44f + body.Height * 0.38f, keyhole, keyhole);
                        }
                        break;

                    case Glyph.Wrench:
                        s.Seg(s.P(0, 1, 2, -2), s.P(0.6f, 0.4f));
                        s.ArcPx(s.W * 0.45f, 1, s.W * 0.5f, s.H * 0.5f, 120, 270);
                        break;

                    case Glyph.Chip:
                        s.Box(0.22f, 0.22f, 0.56f, 0.56f);
                        for (int i = 0; i < 3; i++)
                        {
                            float offset = 0.33f + i * 0.17f;
                            s.Seg(s.P(offset, 0, 0, 1), s.P(offset, 0.22f));
                            s.Seg(s.P(offset, 0.78f), s.P(offset, 1, 0, -1));
                            // Side pins reuse the width-based offset vertically.
                            s.Seg(s.P(0, 0, 1, s.W * offset), s.P(0.22f, 0, 0, s.W * offset));
                            s.Seg(s.P(0.78f, 0, 0, s.W * offset), s.P(1, 0, -1, s.W * offset));
                        }
                        break;

                    case Glyph.Puzzle:
                        s.BoxPx(1, s.H * 0.3f, s.W * 0.7f, s.H * 0.68f);
                        s.Oval(0.24f, 0, 0.24f, 0.29f);
                        s.Oval(0.71f, 0.52f, 0.27f, 0.24f);
                        break;

                    case Glyph.Refresh:
                        {
                            s.ArcPx(2, 2, s.W - 4, s.H - 4, -60, 300);
                            float tipX = s.X(0.5f) + (float)Math.Cos(-Math.PI / 3) * (s.W - 4) / 2;
                            float tipY = s.Y(0.5f) + (float)Math.Sin(-Math.PI / 3) * (s.H - 4) / 2;
                            s.Chain(new PointF(tipX - s.W * 0.3f, tipY - s.H * 0.08f),
                                    new PointF(tipX, tipY),
                                    new PointF(tipX + s.W * 0.02f, tipY - s.H * 0.3f));
                        }
                        break;

                    case Glyph.Search:
                        s.OvalPx(1, 1, s.W * 0.62f, s.H * 0.62f);
                        s.Seg(s.P(0.56f, 0.56f), s.P(1, 1, -1.5f, -1.5f));
                        break;

                    case Glyph.Power:
                        s.ArcPx(1.5f, 2.5f, s.W - 3, s.H - 3, -50, 280);
                        s.Seg(s.P(0.5f, 0, 0, 1), s.P(0.5f, 0.45f));
                        break;

                    case Glyph.Help:
                        s.OvalPx(1, 1, s.W - 2, s.H - 2);
                        s.Arc(0.36f, 0.24f, 0.28f, 0.26f, 180, 230);
                        s.Seg(0.5f, 0.5f, 0.5f, 0.6f);
                        s.FillOval(0.44f, 0.7f, 0.12f, 0.12f);
                        break;

                    case Glyph.Heart:
                        using (GraphicsPath path = new GraphicsPath())
                        {
                            PointF bottom = s.P(0.5f, 1, 0, -2);
                            PointF notch = s.P(0.5f, 0.3f);
                            path.AddBezier(bottom, s.P(-0.05f, 0.5f), s.P(0.15f, -0.05f), notch);
                            path.AddBezier(notch, s.P(0.85f, -0.05f), s.P(1.05f, 0.5f), bottom);
                            path.CloseFigure();
                            g.DrawPath(pen, path);
                        }
                        break;

                    case Glyph.Code:
                        s.Chain(s.P(0.3f, 0.25f), s.P(0, 0.5f, 1, 0), s.P(0.3f, 0.75f));
                        s.Chain(s.P(0.7f, 0.25f), s.P(1, 0.5f, -1, 0), s.P(0.7f, 0.75f));
                        s.Seg(0.58f, 0.15f, 0.42f, 0.85f);
                        break;

                    case Glyph.Chat:
                        s.RoundedBoxPx(1, 2, s.W - 2, s.H * 0.62f, s.W * 0.15f);
                        s.Chain(s.P(0.3f, 0.62f, 0, 2), s.P(0.25f, 1, 0, -1.5f), s.P(0.5f, 0.62f, 0, 2));
                        break;

                    case Glyph.Document:
                        s.Chain(s.P(0.62f, 0, 0, 1), s.P(0.18f, 0, 0, 1), s.P(0.18f, 1, 0, -1),
                                s.P(0.82f, 1, 0, -1), s.P(0.82f, 0.3f), s.P(0.62f, 0, 0, 1),
                                s.P(0.62f, 0.3f), s.P(0.82f, 0.3f));
                        s.Seg(0.33f, 0.55f, 0.67f, 0.55f);
                        s.Seg(0.33f, 0.75f, 0.67f, 0.75f);
                        break;

                    case Glyph.Bug:
                        s.Oval(0.28f, 0.3f, 0.44f, 0.62f);
                        s.Arc(0.35f, 0.12f, 0.3f, 0.3f, 180, 180);
                        s.Seg(0.5f, 0.45f, 0.5f, 0.88f);
                        s.Seg(s.P(0, 0.45f, 1, 0), s.P(0.28f, 0.52f));
                        s.Seg(s.P(1, 0.45f, -1, 0), s.P(0.72f, 0.52f));
                        s.Seg(s.P(0, 0.85f, 1, 0), s.P(0.3f, 0.75f));
                        s.Seg(s.P(1, 0.85f, -1, 0), s.P(0.7f, 0.75f));
                        break;

                    case Glyph.Bulb:
                        s.ArcPx(s.W * 0.2f, 1, s.W * 0.6f, s.H * 0.6f, 135, 270);
                        s.Seg(0.29f, 0.52f, 0.38f, 0.72f);
                        s.Seg(0.71f, 0.52f, 0.62f, 0.72f);
                        s.Seg(0.38f, 0.75f, 0.62f, 0.75f);
                        s.Seg(s.P(0.42f, 1, 0, -1.5f), s.P(0.58f, 1, 0, -1.5f));
                        break;

                    case Glyph.Eye:
                        using (GraphicsPath path = new GraphicsPath())
                        {
                            PointF left = s.P(0, 0.5f, 0.5f, 0);
                            PointF right = s.P(1, 0.5f, -0.5f, 0);
                            path.AddBezier(left, s.P(0.25f, 0.1f), s.P(0.75f, 0.1f), right);
                            path.AddBezier(right, s.P(0.75f, 0.9f), s.P(0.25f, 0.9f), left);
                            path.CloseFigure();
                            g.DrawPath(pen, path);
                        }
                        s.Oval(0.35f, 0.35f, 0.3f, 0.3f);
                        break;

                    case Glyph.Drive:
                        s.RoundedBoxPx(1, s.H * 0.2f, s.W - 2, s.H * 0.6f, s.W * 0.14f);
                        s.Seg(s.P(0, 0.52f, 1, 0), s.P(1, 0.52f, -1, 0));
                        s.Seg(0.18f, 0.66f, 0.42f, 0.66f);
                        s.FillOval(0.68f, 0.6f, 0.13f, 0.13f);
                        break;

                    case Glyph.User:
                        s.OvalPx(s.W * 0.32f, 1, s.W * 0.36f, s.H * 0.38f);
                        s.Arc(0.12f, 0.5f, 0.76f, 0.9f, 180, 180);
                        break;

                    case Glyph.Home:
                        s.Chain(s.P(0, 0.5f, 1, 0), s.P(0.5f, 0, 0, 1), s.P(1, 0.5f, -1, 0),
                                s.P(0.78f, 0.5f), s.P(0.78f, 1, 0, -1), s.P(0.22f, 1, 0, -1),
                                s.P(0.22f, 0.5f), s.P(0, 0.5f, 1, 0));
                        break;

                    case Glyph.Gauge:
                        s.ArcPx(1, 2, s.W - 2, s.H - 3, 180, 180);
                        s.Seg(0.5f, 0.72f, 0.72f, 0.38f);
                        s.FillOvalPx(s.W / 2 - 1.5f, s.H * 0.72f - 1.5f, 3, 3);
                        s.Seg(s.P(0, 1, 1, -1), s.P(1, 1, -1, -1));
                        break;

                    case Glyph.Sliders:
                        for (int i = 0; i < 3; i++)
                        {
                            float trackY = 0.25f + i * 0.25f;
                            s.Seg(s.P(0, trackY, 1, 0), s.P(1, trackY, -1, 0));
                            float knobX = i == 1 ? 0.3f : 0.68f;
                            s.FillOvalPx(s.W * knobX - 2, s.H * trackY - 2, 4, 4);
                        }
                        break;

                    case Glyph.Checklist:
                        s.BoxPx(s.W * 0.22f, 1, s.W * 0.62f, s.H - 2);
                        s.Chain(s.P(0.36f, 0.38f), s.P(0.48f, 0.5f), s.P(0.7f, 0.24f));
                        s.Seg(0.36f, 0.72f, 0.7f, 0.72f);
                        break;

                    case Glyph.History:
                        s.ArcPx(2, 2, s.W - 4, s.H - 4, 60, 300);
                        s.Chain(s.P(0.18f, 0, 0, 1), s.P(0.2f, 0.3f), s.P(0.48f, 0.24f));
                        s.Seg(0.5f, 0.3f, 0.5f, 0.5f);
                        s.Seg(0.5f, 0.5f, 0.68f, 0.62f);
                        break;

                    case Glyph.Eraser:
                        s.Poly(s.P(0.3f, 0.2f), s.P(1, 0.55f, -1, 0), s.P(0.68f, 1, 0, -1),
                               s.P(0, 1, 1, -1), s.P(0.3f, 0.2f));
                        s.Seg(s.P(0.3f, 0.72f), s.P(0.68f, 1, 0, -1));
                        break;

                    case Glyph.Bell:
                        s.ArcPx(s.W * 0.2f, 1, s.W * 0.6f, s.H * 0.72f, 180, 180);
                        s.Seg(0.2f, 0.45f, 0.14f, 0.78f);
                        s.Seg(0.8f, 0.45f, 0.86f, 0.78f);
                        s.Seg(0.14f, 0.78f, 0.86f, 0.78f);
                        s.FillOvalPx(s.W / 2 - 2, s.H * 0.84f, 4, 4);
                        break;

                    case Glyph.Network:
                        s.OvalPx(s.W * 0.38f, 1, s.W * 0.24f, s.H * 0.24f);
                        s.OvalPx(1, s.H * 0.72f, s.W * 0.24f, s.H * 0.24f);
                        s.Oval(0.75f, 0.72f, 0.24f, 0.24f);
                        s.Seg(s.P(0.5f, 0.25f), s.P(0.14f, 0.72f));
                        s.Seg(s.P(0.5f, 0.25f), s.P(0.86f, 0.72f));
                        s.Seg(0.25f, 0.84f, 0.75f, 0.84f);
                        break;

                    case Glyph.Activity:
                        s.Chain(s.P(0, 0.75f, 1, 0), s.P(0.3f, 0.75f), s.P(0.42f, 0.25f),
                                s.P(0.58f, 1, 0, -1), s.P(0.7f, 0.55f), s.P(1, 0.55f, -1, 0));
                        break;

                    case Glyph.Devices:
                        s.BoxPx(1, s.H * 0.18f, s.W * 0.62f, s.H * 0.5f);
                        s.Seg(s.P(0.2f, 1, 0, -1), s.P(0.45f, 1, 0, -1));
                        s.Box(0.68f, 0.38f, 0.28f, 0.58f);
                        break;

                    case Glyph.Database:
                        s.OvalPx(s.W * 0.18f, 1, s.W * 0.64f, s.H * 0.28f);
                        s.Chain(s.P(0.18f, 0.15f), s.P(0.18f, 0.85f),
                                s.P(0.82f, 0.85f), s.P(0.82f, 0.15f));
                        s.Arc(0.18f, 0.36f, 0.64f, 0.28f, 0, 180);
                        break;

                    case Glyph.Key:
                        s.OvalPx(1, s.H * 0.28f, s.W * 0.44f, s.H * 0.44f);
                        s.Seg(s.P(0.42f, 0.5f), s.P(1, 0.5f, -1, 0));
                        s.Seg(0.72f, 0.5f, 0.72f, 0.72f);
                        s.Seg(s.P(1, 0.5f, -1, 0), s.P(1, 0.78f, -1, 0));
                        break;

                    case Glyph.Book:
                        s.Chain(s.P(0.5f, 0.2f), s.P(0.2f, 0, 0, 1), s.P(0.2f, 1, 0, -1),
                                s.P(0.5f, 0.82f), s.P(0.8f, 1, 0, -1), s.P(0.8f, 0, 0, 1),
                                s.P(0.5f, 0.2f));
                        s.Seg(0.5f, 0.2f, 0.5f, 0.82f);
                        break;

                    case Glyph.Toolbox:
                        s.BoxPx(1, s.H * 0.34f, s.W - 2, s.H * 0.58f);
                        s.Arc(0.3f, 0.12f, 0.4f, 0.34f, 180, 180);
                        s.Seg(s.P(0, 0.58f, 1, 0), s.P(1, 0.58f, -1, 0));
                        s.Box(0.42f, 0.52f, 0.16f, 0.16f);
                        break;

                    case Glyph.Send:
                        s.Poly(s.P(0, 0.5f, 1, 0), s.P(1, 0, -1, 1), s.P(0.68f, 1, 0, -1),
                               s.P(0.48f, 0.62f), s.P(0, 0.5f, 1, 0));
                        s.Seg(s.P(0.48f, 0.62f), s.P(1, 0, -1, 1));
                        break;

                    case Glyph.Cloud:
                        s.Arc(0.08f, 0.38f, 0.42f, 0.42f, 90, 180);
                        s.Arc(0.3f, 0.16f, 0.46f, 0.52f, 180, 180);
                        s.Arc(0.58f, 0.4f, 0.36f, 0.4f, 270, 180);
                        s.Seg(0.28f, 0.8f, 0.76f, 0.8f);
                        break;

                    default:
                        s.OvalPx(2, 2, s.W - 4, s.H - 4);
                        break;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                TabControl = null;
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
