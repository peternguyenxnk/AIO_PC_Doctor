using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    // Apps workspace: two views share one tab page.
    //   * Downloader - searchable category cards plus a download bar.
    //   * Winget     - a self-contained panel under the same mode row.
    // Every control here is positioned by hand (see LayoutAppsTab and
    // friends) because the rows must be re-measured whenever language,
    // font or DPI changes; nothing on this tab may rely on docking.
    public sealed partial class MainForm {
        ScrollHost _appsHost;
        CardPanel _appsBar;
        CardPanel[] _appsCats;
        Panel[] _appsGroups;
        FluentLabel[] _appsCatCaps, _appsCatCounts;
        LinkLabel[] _appsCatToggles;
        TextBox _appsSearch;
        FluentLabel _appsSelected, _appsNoMatch, _appsError;
        LinkLabel _appsClear;
        int _appsTileW;
        bool _appsLayingOut, _appsBulk;
        FluentButton _appsModeDownload, _appsModeWinget;
        WingetPanel _wingetPanel;
        bool _appsWingetMode;
        // Whether the downloader currently has a selection. Kept apart
        // from _appsClear.Visible because Winget mode forces that link
        // hidden; switching back must restore it as it was.
        bool _appsHasSelection;

        // The "open downloads" button is only useful while the folder
        // named in the text box actually exists on disk.
        bool UpdateGoToDownloadsButtonState()
        {
            string folder = txtDownloadFolder.Text;
            bool available = !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder);
            goToDownloadsB.Enabled = available;
            return available;
        }

        void InitAppsUi()
        {
            appsTab.SuspendLayout();
            appsTab.AutoScroll = true;

            _appsHost = new ScrollHost();
            appsTab.Controls.Add(_appsHost);

            // Designer controls, adopted into the scrolling host. The
            // four categories stay in designer order everywhere below.
            _appsCats = new[] { cardSystemTools, cardInternet, cardCoding, cardSoundVideo };
            _appsGroups = new[] { groupSystemTools, groupInternet, groupCoding, groupSoundVideo };
            Label[] sources = { lblSystemTools, lblInternet, lblCoding, lblVideoSound };
            _appsCatCaps = new FluentLabel[4];
            _appsCatCounts = new FluentLabel[4];
            _appsCatToggles = new LinkLabel[4];
            for (int i = 0; i < 4; i++) AppsD_InitCategory(i, sources[i]);

            Reparent(appsTitle, appsTab);
            Reparent(btnGetFeed, appsTab);

            _appsSearch = new TextBox { Font = Typography.Get(11f, Typography.Weight.Regular) };
            appsTab.Controls.Add(_appsSearch);
            _appsSelected = NewLabel(appsTab, 10.5f, Typography.Weight.Semibold, LabelTone.Secondary);
            _appsClear = NewLink(appsTab);
            _appsClear.LinkClicked += (s, e) => SetAppsChecked(AllAppTiles(), false);

            _appsNoMatch = NewLabel(_appsHost, 10f, Typography.Weight.Regular, LabelTone.Secondary);
            _appsNoMatch.TextAlign = ContentAlignment.MiddleCenter;
            _appsNoMatch.Visible = false;

            // Feed failures are reported through a card-styled label in
            // the host; the designer original stays parked, hidden,
            // inside its collapsed panel.
            _appsError = Mirror(txtFeedError, _appsHost, 11f, Typography.Weight.Semibold, LabelTone.Secondary, LayoutAppsTab);
            _appsError.TextAlign = ContentAlignment.MiddleCenter;
            _appsError.Visible = false;
            Reparent(txtFeedError, panel10);

            AppsD_InitDownloadBar();

            tableApps.Visible = false;
            panel10.Visible = false;
            panelCommonApps.Visible = false;

            _appsSearch.TextChanged += (s, e) => ApplyAppsFilter();
            _appsSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { _appsSearch.Clear(); e.SuppressKeyPress = true; }
            };
            linkWarnings.VisibleChanged += (s, e) => LayoutAppsTab();

            AppsD_InitWingetMode();

            appsTab.ResumeLayout(false);
            appsTab.Layout += (s, e) => LayoutAppsTab();
            _appsHost.Resize += (s, e) => LayoutAppsCards();
        }

        // One category card: caption mirrored from the designer label,
        // a live count, and a select-all / clear link.
        void AppsD_InitCategory(int index, Label source)
        {
            CardPanel card = _appsCats[index];
            Reparent(card, _appsHost);
            card.Padding = Padding.Empty;
            card.Margin = Padding.Empty;

            Panel group = _appsGroups[index];
            group.AutoScroll = false;
            group.Dock = DockStyle.None;
            group.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            _appsCatCaps[index] = Mirror(source, card, 12f, Typography.Weight.Semibold, LabelTone.Primary, LayoutAppsTab);
            _appsCatCounts[index] = NewLabel(card, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _appsCatToggles[index] = NewLink(card);
            _appsCatToggles[index].LinkClicked += (s, e) => ToggleAppsCategory(index);
            source.Visible = false;
        }

        // Bottom bar: every designer control from the old common-apps
        // panel moves into one card, restyled to the tab's type scale.
        void AppsD_InitDownloadBar()
        {
            _appsBar = NewCard(appsTab);
            foreach (Control c in panelCommonApps.Controls.Cast<Control>().ToArray()) Reparent(c, _appsBar);
            txtDownloadFolder.TextChanged += (s, e) => UpdateGoToDownloadsButtonState();
            btnDownloadApps.Kind = ButtonKind.Primary;
            foreach (Label l in new[] { setDownDirLbl, bitPref })
            {
                l.AutoSize = true;
                l.Font = Typography.Get(9.5f, Typography.Weight.Semibold);
            }
            txtDownloadStatus.AutoSize = false;
            txtDownloadStatus.AutoEllipsis = true;
            txtDownloadStatus.Font = Typography.Get(9.5f, Typography.Weight.Regular);
            linkWarnings.AutoSize = true;
            linkWarnings.Font = Typography.Get(9.5f, Typography.Weight.Regular);
            txtDownloadFolder.Font = Typography.Get(11f, Typography.Weight.Regular);
        }

        // Mode switch plus the Winget panel. Both mode buttons and the
        // panel are anchored top-left with docking off: LayoutAppsTab
        // places them explicitly on every pass, and a docked child
        // would be stretched back over the rows above it.
        void AppsD_InitWingetMode()
        {
            _appsModeDownload = PanelUi.Button(string.Empty, 130, ButtonKind.Primary,
                () => SetAppsWingetMode(false));
            _appsModeWinget = PanelUi.Button(string.Empty, 110, ButtonKind.Standard,
                () => SetAppsWingetMode(true));
            foreach (FluentButton modeBtn in new[] { _appsModeDownload, _appsModeWinget })
            {
                modeBtn.Dock = DockStyle.None;
                modeBtn.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            }
            appsTab.Controls.Add(_appsModeDownload);
            appsTab.Controls.Add(_appsModeWinget);
            _wingetPanel = new WingetPanel
            {
                Visible = false,
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            appsTab.Controls.Add(_wingetPanel);
        }

        void RefreshAppsStrings()
        {
            if (_appsHost == null) return;
            SetCue(_appsSearch, T("appsSearch", "Search apps"));
            _appsClear.Text = T("appsClearSelection", "Clear selection");
            _appsNoMatch.Text = T("appsNoMatch", "No apps match your search.");
            if (_modernTips != null)
            {
                _modernTips.SetToolTip(changeDownDirB, T("appsBrowseFolder", "Choose the download folder"));
                _modernTips.SetToolTip(btnGetFeed, T("appsRefreshTip", "Download the latest app list"));
            }
            if (_appsModeDownload != null)
            {
                SetAppsModeButton(_appsModeDownload,
                    I18n.Pick("App downloader", "Tải ứng dụng"), 130);
                SetAppsModeButton(_appsModeWinget, "Winget", 110);
            }
            if (_wingetPanel != null) _wingetPanel.RefreshLanguage();
            UpdateAppsSelection();
            // Strings changed size with the language; bounds measured
            // for the previous one must not carry over.
            LayoutAppsTab();
        }

        void SetAppsModeButton(FluentButton btn, string text, int minWidth)
        {
            btn.Text = text;
            Size size = PanelUi.MeasuredButtonSize(text, btn.Font, minWidth, 34);
            btn.Width = size.Width;
            btn.Height = size.Height;
            // Neighbours are placed by hand, so a wider label needs a
            // full re-place rather than a local resize.
            LayoutAppsTab();
        }

        void SetAppsWingetMode(bool winget)
        {
            _appsWingetMode = winget;
            if (_appsModeDownload != null)
                _appsModeDownload.Kind = winget ? ButtonKind.Standard : ButtonKind.Primary;
            if (_appsModeWinget != null)
                _appsModeWinget.Kind = winget ? ButtonKind.Primary : ButtonKind.Standard;
            // Each view starts scrolled to its top; carrying the old
            // offset across could hide the mode row itself.
            appsTab.AutoScrollPosition = Point.Empty;
            LayoutAppsTab();
            if (winget && _wingetPanel != null) _wingetPanel.EnsureChecked();
        }

        IEnumerable<AppCard> AppTiles(int category)
        {
            return _appsGroups[category].Controls.OfType<AppCard>();
        }

        IEnumerable<AppCard> AllAppTiles()
        {
            return _appsGroups.Take(4).SelectMany(group => group.Controls.OfType<AppCard>());
        }

        // Bulk enable/disable while an operation owns the tab: tiles,
        // the clear-selection link and the per-category toggles.
        void SetAppsSelectionEnabled(bool enabled)
        {
            if (_appsGroups == null) return;

            foreach (AppCard card in AllAppTiles()) card.Enabled = enabled;
            if (_appsClear != null) _appsClear.Enabled = enabled;
            if (_appsCatToggles != null)
            {
                foreach (LinkLabel toggle in _appsCatToggles) toggle.Enabled = enabled;
            }
        }

        string AppsD_Query()
        {
            return _appsSearch == null ? string.Empty : _appsSearch.Text.Trim();
        }

        bool AppMatches(AppCard card)
        {
            string q = AppsD_Query();
            return q.Length == 0 || card.appTitle.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Called once the feed has built its tiles: fix each tile's
        // sizing behaviour, wire selection tracking, and pick a tile
        // width from the widest app name (clamped to a sane range).
        void OnAppsFeedPopulated()
        {
            if (_appsHost == null) return;

            int widest = 0;
            foreach (AppCard card in AllAppTiles())
            {
                card.StretchToHost = false;
                card.AutoSize = false;
                card.appTitle.AutoSize = false;
                card.Cursor = Cursors.Hand;
                card.appTitle.CheckedChanged += (s, e) => { if (!_appsBulk) UpdateAppsSelection(); };
                widest = Math.Max(widest, card.appTitle.GetPreferredSize(Size.Empty).Width);
            }
            // Room for icon, gaps and the check glyph beside the name.
            _appsTileW = Math.Max(Draw.SI(170), Math.Min(Draw.SI(300), widest + Draw.SI(56)));

            ApplyAppsFilter();
        }

        void ApplyAppsFilter()
        {
            if (_appsHost == null) return;
            foreach (AppCard card in AllAppTiles()) card.Visible = AppMatches(card);
            UpdateAppsSelection();
        }

        // Bulk check/uncheck without a selection recount per tile; one
        // recount at the end reflects the final state.
        void SetAppsChecked(IEnumerable<AppCard> cards, bool value)
        {
            _appsBulk = true;
            try
            {
                foreach (AppCard card in cards.ToArray()) card.appTitle.Checked = value;
            }
            finally
            {
                _appsBulk = false;
            }
            UpdateAppsSelection();
        }

        // Toggle acts on the tiles the current search shows: select
        // them all, unless they already all are selected.
        void ToggleAppsCategory(int category)
        {
            AppCard[] shown = AppTiles(category).Where(AppMatches).ToArray();
            SetAppsChecked(shown, !shown.All(c => c.appTitle.Checked));
        }

        void UpdateAppsSelection()
        {
            if (_appsHost == null) return;

            int selected = AllAppTiles().Count(c => c.appTitle.Checked);
            _appsSelected.Tone = selected > 0 ? LabelTone.Accent : LabelTone.Secondary;
            _appsSelected.Text = selected > 0
                ? string.Format(T("appsSelectedCount", "{0} selected"), selected)
                : T("appsNoneSelected", "No apps selected");
            _appsHasSelection = selected > 0;
            _appsClear.Visible = _appsHasSelection && !_appsWingetMode;

            for (int i = 0; i < 4; i++) AppsD_RefreshCategorySummary(i);
            LayoutAppsTab();
        }

        void AppsD_RefreshCategorySummary(int category)
        {
            AppCard[] all = AppTiles(category).ToArray();
            int on = all.Count(c => c.appTitle.Checked);
            _appsCatCounts[category].Text = on > 0
                ? string.Format(T("appsCatSelected", "{0} of {1} selected"), on, all.Length)
                : string.Format(T("appsCatTotal", "{0} apps"), all.Length);

            AppCard[] shown = all.Where(AppMatches).ToArray();
            _appsCatToggles[category].Text = shown.Length > 0 && shown.All(c => c.appTitle.Checked)
                ? T("appsClearCategory", "Clear")
                : T("appsSelectAll", "Select all");
        }

        // Whole-tab layout. Rows are measured from current text and
        // fonts on every pass and stack vertically when they no longer
        // fit side by side, so nothing clips or overlaps at narrow
        // widths or high DPI. The _appsLayingOut flag makes the pass
        // re-entrancy safe (placing controls raises layout events).
        void LayoutAppsTab()
        {
            if (_appsLayingOut || _appsBar == null) return;
            Size area = appsTab.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;
            _appsLayingOut = true;
            appsTab.SuspendLayout();
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12), bh = Draw.SI(32);
                int innerW = Math.Max(0, area.Width - margin * 2);
                int y = margin;
                bool winget = _appsWingetMode && _wingetPanel != null;

                // Winget mode keeps a single banner (the panel's own
                // status line). The downloader title and feed button
                // reserve no row there at all.
                appsTitle.Visible = !winget;
                btnGetFeed.Visible = !winget;
                if (!winget) y = AppsD_LayoutTitleRow(area, margin, gap, bh, innerW, y);

                y = AppsD_LayoutModeRow(margin, innerW, y);

                if (winget)
                {
                    AppsD_LayoutWingetView(area, margin, innerW, y);
                    return;
                }
                AppsD_ShowDownloaderView();

                y = AppsD_LayoutSearchRow(area, margin, gap, bh, innerW, y);

                // The download bar anchors to the bottom of the
                // viewport; the card host takes whatever is between,
                // with a minimum height the tab can scroll to.
                int barH = LayoutAppsBar(innerW);
                int minHost = Draw.SI(160);
                int barY = Math.Max(y + minHost + gap, area.Height - margin - barH);
                Place(_appsBar, margin, barY, innerW, barH);
                Place(_appsHost, margin, y, innerW, barY - gap - y);
                appsTab.AutoScrollMinSize = new Size(0, y + minHost + gap + barH + margin);
            }
            finally
            {
                appsTab.ResumeLayout(false);
                _appsLayingOut = false;
            }
            if (!_appsWingetMode) LayoutAppsCards();
        }

        // Title left, feed-refresh button right. Both heights are
        // measured: a fixed row height centred a taller title font
        // into negative offsets and clipped its top. When the pair
        // cannot share a row, the button drops below the title.
        int AppsD_LayoutTitleRow(Size area, int margin, int gap, int bh, int innerW, int y)
        {
            int rb = Math.Min(innerW, ButtonWidth(btnGetFeed, Draw.SI(110)));
            int feedH = Math.Max(bh, PanelUi.MeasuredButtonSize(
                btnGetFeed.Text, btnGetFeed.Font, 110, 32).Height);
            Size ts = appsTitle.GetPreferredSize(Size.Empty);
            int titleH = Math.Max(ts.Height,
                appsTitle.Font.Height + Draw.SI(4));
            if (ts.Width + gap + rb <= innerW)
            {
                int tw = Math.Min(ts.Width, innerW - rb - gap);
                titleH = Math.Max(titleH,
                    PanelUi.PreferredTextHeight(appsTitle, Math.Max(1, tw)));
                int rowH = Math.Max(titleH, feedH);
                Place(appsTitle, margin - Draw.SI(4),
                    y + (rowH - titleH) / 2, tw, titleH);
                Place(btnGetFeed, area.Width - margin - rb,
                    y + (rowH - feedH) / 2, rb, feedH);
                return y + rowH + Draw.SI(10);
            }
            int narrowTw = Math.Min(ts.Width, innerW);
            titleH = Math.Max(titleH,
                PanelUi.PreferredTextHeight(appsTitle, Math.Max(1, narrowTw)));
            Place(appsTitle, margin - Draw.SI(4), y, narrowTw, titleH);
            y += titleH + Draw.SI(8);
            Place(btnGetFeed, margin, y, rb, feedH);
            return y + feedH + Draw.SI(10);
        }

        // Downloader / Winget switch. Re-measured from the live text
        // each pass and capped to the row width (wrapped text then
        // grows the height); the pair stacks when it cannot fit.
        int AppsD_LayoutModeRow(int margin, int innerW, int y)
        {
            if (_appsModeDownload == null || _appsModeWinget == null) return y;

            Size ms1 = PanelUi.MeasuredButtonSize(
                _appsModeDownload.Text, _appsModeDownload.Font, 130, 34);
            Size ms2 = PanelUi.MeasuredButtonSize(
                _appsModeWinget.Text, _appsModeWinget.Font, 110, 34);
            int mw1 = Math.Min(innerW, ms1.Width);
            int mw2 = Math.Min(innerW, ms2.Width);
            int mh1 = Math.Max(ms1.Height, PanelUi.PreferredTextHeight(
                _appsModeDownload, Math.Max(1, mw1)));
            int mh2 = Math.Max(ms2.Height, PanelUi.PreferredTextHeight(
                _appsModeWinget, Math.Max(1, mw2)));
            if (mw1 + Draw.SI(8) + mw2 <= innerW)
            {
                int mh = Math.Max(mh1, mh2);
                Place(_appsModeDownload, margin, y, mw1, mh);
                Place(_appsModeWinget, margin + mw1 + Draw.SI(8), y, mw2, mh);
                return y + mh + Draw.SI(10);
            }
            Place(_appsModeDownload, margin, y, mw1, mh1);
            Place(_appsModeWinget, margin, y + mh1 + Draw.SI(8), mw2, mh2);
            return y + mh1 + Draw.SI(8) + mh2 + Draw.SI(10);
        }

        // Winget view: downloader chrome hidden, panel filling the
        // rest of the viewport. On short or narrow windows the panel
        // keeps a usable minimum height (its toolbars wrap) and the
        // tab scrolls; the scroll extent is the panel's real bottom.
        void AppsD_LayoutWingetView(Size area, int margin, int innerW, int y)
        {
            _appsHost.Visible = false;
            _appsBar.Visible = false;
            _appsSearch.Visible = false;
            _appsSelected.Visible = false;
            _appsClear.Visible = false;
            _wingetPanel.Visible = true;
            int panelMinH = Math.Max(_wingetPanel.MinimumSize.Height,
                innerW < Draw.SI(560) ? Draw.SI(720)
                : innerW < Draw.SI(780) ? Draw.SI(620) : 0);
            int panelH = Math.Max(panelMinH, area.Height - margin - y);
            Place(_wingetPanel, margin, y, innerW, panelH);
            appsTab.AutoScrollMinSize = new Size(0, y + panelH + margin);
        }

        void AppsD_ShowDownloaderView()
        {
            if (_wingetPanel != null) _wingetPanel.Visible = false;
            _appsHost.Visible = true;
            _appsBar.Visible = true;
            _appsSearch.Visible = true;
            _appsSelected.Visible = true;
            _appsClear.Visible = _appsHasSelection;
        }

        // Search box left, selection summary and clear link right.
        // Measured like the title row; the summary stacks under the
        // search box when the row is too narrow for both.
        int AppsD_LayoutSearchRow(Size area, int margin, int gap, int bh, int innerW, int y)
        {
            int sh = _appsSearch.PreferredHeight;
            int selH = Math.Max(Draw.SI(20),
                _appsSelected.Font.Height + Draw.SI(4));
            int selW = TextWidth(_appsSelected) + Draw.SI(4);
            Size cs = _appsClear.Visible
                ? _appsClear.GetPreferredSize(Size.Empty) : Size.Empty;
            int sw = Math.Min(innerW,
                Math.Max(Draw.SI(160), Math.Min(Draw.SI(320), innerW / 2)));
            int rightW = selW + (cs.Width > 0 ? cs.Width + Draw.SI(14) : 0);
            if (sw + gap + rightW <= innerW)
            {
                int rowH = Math.Max(bh, Math.Max(sh, Math.Max(selH, cs.Height)));
                Place(_appsSearch, margin, y + (rowH - sh) / 2, sw, sh);
                int right = area.Width - margin;
                if (_appsClear.Visible)
                {
                    Place(_appsClear, right - cs.Width,
                        y + (rowH - cs.Height) / 2, cs.Width, cs.Height);
                    right -= cs.Width + Draw.SI(14);
                }
                int lw = Math.Max(0, Math.Min(selW, right - margin - sw - gap));
                Place(_appsSelected, right - lw, y + (rowH - selH) / 2, lw, selH);
                return y + rowH + Draw.SI(10);
            }
            int searchRowH = Math.Max(bh, sh);
            Place(_appsSearch, margin, y + (searchRowH - sh) / 2, innerW, sh);
            y += searchRowH + Draw.SI(6);
            int summaryRowH = Math.Max(selH, cs.Height);
            int summaryW = Math.Min(selW, Math.Max(0,
                innerW - (cs.Width > 0 ? cs.Width + Draw.SI(14) : 0)));
            Place(_appsSelected, margin, y + (summaryRowH - selH) / 2, summaryW, selH);
            if (_appsClear.Visible)
                Place(_appsClear, area.Width - margin - cs.Width,
                    y + (summaryRowH - cs.Height) / 2, cs.Width, cs.Height);
            return y + summaryRowH + Draw.SI(10);
        }

        // Tile grid geometry shared by the height estimate and the
        // real placement, so the two can never disagree.
        int AppsD_Columns(int inner)
        {
            int tg = Draw.SI(8);
            return Math.Max(1, (inner + tg) / (Math.Max(1, _appsTileW) + tg));
        }

        static int AppsD_Rows(int tiles, int cols)
        {
            return (tiles + cols - 1) / cols;
        }

        int AppsCategoryHeight(int category, int w)
        {
            int pad = Draw.SI(16), tg = Draw.SI(8), tileH = Draw.SI(58); // name + short description line
            int inner = w - pad * 2;
            int n = AppTiles(category).Count(AppMatches);
            int rows = AppsD_Rows(n, AppsD_Columns(inner));
            return pad + Draw.SI(34) + Math.Max(0, rows * (tileH + tg) - tg) + pad;
        }

        int AppsD_CardsTotalHeight(bool[] show, int w, int gap)
        {
            int total = 0;
            for (int i = 0; i < 4; i++)
                if (show[i]) total += AppsCategoryHeight(i, w) + gap;
            return total;
        }

        // Stack the visible category cards inside the scrolling host.
        // If they overflow, reserve room for the vertical scrollbar
        // first and re-measure at the narrower width.
        void LayoutAppsCards()
        {
            if (_appsHost == null || _appsLayingOut) return;
            int hostW = _appsHost.Width, hostH = _appsHost.Height;
            if (hostW <= 0 || hostH <= 0) return;
            _appsLayingOut = true;
            _appsHost.SuspendLayout();
            try
            {
                int gap = Draw.SI(12);
                bool any = AllAppTiles().Any();
                bool[] show = new bool[4];
                for (int i = 0; i < 4; i++) show[i] = AppTiles(i).Any(AppMatches);
                int total = AppsD_CardsTotalHeight(show, hostW, gap);

                int w = hostW;
                if (total - gap > hostH)
                {
                    w = hostW - SystemInformation.VerticalScrollBarWidth - Draw.SI(4);
                    total = AppsD_CardsTotalHeight(show, w, gap);
                }

                int y = _appsHost.AutoScrollPosition.Y;
                for (int i = 0; i < 4; i++)
                {
                    _appsCats[i].Visible = show[i];
                    if (!show[i]) continue;
                    int h = AppsCategoryHeight(i, w);
                    Place(_appsCats[i], 0, y, w, h);
                    LayoutAppsCategory(i, w);
                    y += h + gap;
                }

                // Empty states, in priority order: loading placeholder,
                // then feed error (no tiles at all), then no-match.
                bool loadingShown = LayoutAppsLoading(any, hostW, hostH);
                _appsError.Visible = !any && !loadingShown;
                _appsNoMatch.Visible = any && !show.Any(s => s);
                if (_appsError.Visible) Place(_appsError, 0, 0, hostW, Math.Min(hostH, Draw.SI(120)));
                if (_appsNoMatch.Visible) Place(_appsNoMatch, 0, 0, hostW, Draw.SI(80));

                _appsHost.AutoScrollMinSize = new Size(0, Math.Max(0, total - gap));
            }
            finally
            {
                _appsHost.ResumeLayout(false);
                _appsLayingOut = false;
            }
        }

        // Inside one card: header row (caption, count, toggle link)
        // above an even tile grid of the tiles matching the search.
        void LayoutAppsCategory(int category, int w)
        {
            int pad = Draw.SI(16), tg = Draw.SI(8), tileH = Draw.SI(58); // name + short description line
            int inner = w - pad * 2;

            LinkLabel toggle = _appsCatToggles[category];
            Size ls = toggle.GetPreferredSize(Size.Empty);
            Place(toggle, w - pad - ls.Width, pad + (Draw.SI(24) - ls.Height) / 2, ls.Width, ls.Height);

            FluentLabel cap = _appsCatCaps[category], count = _appsCatCounts[category];
            int capW = Math.Min(TextWidth(cap) + Draw.SI(4), inner - ls.Width - Draw.SI(12));
            Place(cap, pad, pad, capW, Draw.SI(24));
            int cx = pad + capW + Draw.SI(10);
            Place(count, cx, pad + Draw.SI(4), Math.Max(0, w - pad - ls.Width - Draw.SI(12) - cx), Draw.SI(20));

            int cols = AppsD_Columns(inner);
            int tileW = (inner - (cols - 1) * tg) / cols;
            AppCard[] shown = AppTiles(category).Where(AppMatches).ToArray();
            int rows = AppsD_Rows(shown.Length, cols);

            Panel group = _appsGroups[category];
            Place(group, pad, pad + Draw.SI(34), inner, Math.Max(0, rows * (tileH + tg) - tg));
            group.SuspendLayout();
            for (int i = 0; i < shown.Length; i++)
            {
                Rectangle r = new Rectangle((i % cols) * (tileW + tg), (i / cols) * (tileH + tg), tileW, tileH);
                if (shown[i].Bounds != r) shown[i].Bounds = r;
            }
            group.ResumeLayout(false);
        }

        // Download bar, laid out in two bands: inputs (folder,
        // bitness, auto-install) then status/progress with the action
        // buttons. Returns the bar height for the given width.
        int LayoutAppsBar(int w)
        {
            int pad = Draw.SI(16), inner = w - pad * 2;
            int y = AppsD_LayoutBarInputs(pad, inner);
            return AppsD_LayoutBarActions(pad, inner, y);
        }

        // Input band. Folder field, bitness radios and the
        // auto-install option share one row while the folder keeps a
        // usable minimum width; otherwise the options wrap below it.
        // Returns the y just under the band.
        int AppsD_LayoutBarInputs(int pad, int inner)
        {
            int y = pad;
            int bh = Draw.SI(32), colGap = Draw.SI(28);

            int capH = setDownDirLbl.GetPreferredSize(Size.Empty).Height;
            int th = txtDownloadFolder.PreferredHeight;
            Size r64 = c64.GetPreferredSize(Size.Empty), r32 = c32.GetPreferredSize(Size.Empty);
            Size ai = cAutoInstall.GetPreferredSize(Size.Empty);
            int bitW = Math.Max(bitPref.GetPreferredSize(Size.Empty).Width, r64.Width + Draw.SI(16) + r32.Width);
            int browseW = Draw.SI(40);
            int folderMin = Draw.SI(260);
            bool oneRow = inner - bitW - ai.Width - colGap * 2 >= folderMin;

            int folderW = oneRow ? inner - bitW - ai.Width - colGap * 2 : inner;
            Size fs = setDownDirLbl.GetPreferredSize(Size.Empty);
            Place(setDownDirLbl, pad, y, Math.Min(fs.Width, folderW), capH);
            int iy = y + capH + Draw.SI(6);
            Place(txtDownloadFolder, pad, iy + (bh - th) / 2, folderW - browseW - Draw.SI(6), th);
            Place(changeDownDirB, pad + folderW - browseW, iy, browseW, bh);

            int bx, by;
            if (oneRow)
            {
                bx = pad + folderW + colGap;
                by = y;
            }
            else
            {
                bx = pad;
                by = iy + bh + Draw.SI(12);
            }
            Size bs = bitPref.GetPreferredSize(Size.Empty);
            Place(bitPref, bx, by, Math.Min(bs.Width, inner), capH);
            int ry = by + capH + Draw.SI(6);
            Place(c64, bx, ry + (bh - r64.Height) / 2, r64.Width, r64.Height);
            Place(c32, bx + r64.Width + Draw.SI(16), ry + (bh - r32.Height) / 2, r32.Width, r32.Height);

            int ax = bx + bitW + colGap;
            if (!oneRow && ax + ai.Width > pad + inner) ax = pad + inner - ai.Width;
            Place(cAutoInstall, ax, ry + (bh - ai.Height) / 2, ai.Width, ai.Height);

            return ry + bh + Draw.SI(14);
        }

        // Status band: status text (with the warnings link at its
        // right edge) and progress bar on the left, download / open
        // buttons on the right - stacked under the status when the
        // remaining width gets too small. Returns total bar height.
        int AppsD_LayoutBarActions(int pad, int inner, int y)
        {
            int bh = Draw.SI(32);

            int b1 = ButtonWidth(btnDownloadApps, Draw.SI(120)), b2 = ButtonWidth(goToDownloadsB, Draw.SI(120));
            int buttonsW = b1 + b2 + Draw.SI(8);
            bool stack = inner - buttonsW - Draw.SI(16) < Draw.SI(200);
            int statusW = stack ? inner : inner - buttonsW - Draw.SI(16);

            int wl = linkWarnings.Visible ? linkWarnings.GetPreferredSize(Size.Empty).Width : 0;
            int lh = Draw.SI(20);
            int statusTextWidth = Math.Max(0, statusW - (wl > 0 ? wl + Draw.SI(12) : 0));
            // Assign bounds directly rather than through Place: this
            // designer Label can keep its old width after reparenting,
            // which would make AutoEllipsis collapse the status text
            // to a few characters.
            txtDownloadStatus.Bounds = new Rectangle(pad, y, statusTextWidth, lh);
            if (wl > 0)
            {
                Size ws = linkWarnings.GetPreferredSize(Size.Empty);
                Place(linkWarnings, pad + statusW - ws.Width, y + (lh - ws.Height) / 2, ws.Width, ws.Height);
            }
            Place(progressDownloader, pad, y + lh + Draw.SI(4), statusW, Draw.SI(6));

            int buttonsY = stack ? y + lh + Draw.SI(20) : y + (lh + Draw.SI(10) - bh) / 2;
            if (!stack) buttonsY = Math.Max(y - Draw.SI(2), buttonsY);
            Place(btnDownloadApps, pad + inner - b1, buttonsY, b1, bh);
            Place(goToDownloadsB, pad + inner - b1 - Draw.SI(8) - b2, buttonsY, b2, bh);

            int bottom = Math.Max(y + lh + Draw.SI(10), buttonsY + bh);
            return bottom + pad;
        }
    }
}
