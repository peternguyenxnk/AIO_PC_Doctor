using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        // One collapsible group of related cleanup choices. The designer
        // owns the title, icon and check boxes; this record only gathers
        // the runtime chrome built around them so layout and state sync
        // can treat every group uniformly.
        sealed class CleanCategory {
            internal CardPanel Card;
            internal PictureBox Icon;
            internal Label Title;
            internal FluentLabel Count;
            internal MoonCheck Header;
            internal ChevronGlyph Chevron;
            internal CheckBox[] Boxes;
            internal bool Collapsed;
        }

        // Declarative description of a group, consumed once during
        // initialisation. Keeping the six groups in a table makes their
        // order (and therefore the on-screen order) auditable at a glance.
        sealed class CleanerCategorySpec {
            internal readonly Label Title;
            internal readonly PictureBox Icon;
            internal readonly CheckBox[] Boxes;

            internal CleanerCategorySpec(Label title, PictureBox icon, CheckBox[] boxes)
            {
                Title = title;
                Icon = icon;
                Boxes = boxes;
            }
        }

        readonly List<CleanCategory> _cleanCats = new List<CleanCategory>();
        ScrollHost _cleanCatHost, _cleanBreakHost;
        CardPanel _cleanSummary, _cleanBreakCard;
        FluentLabel _cleanStatus, _cleanBreakTitle, _cleanDetailsTitle, _cleanSelected;
        BusyBar _cleanBusyBar;
        CleanBreakdown _cleanBreakdown;
        bool _cleanLayingOut, _cleanCatSync;

        CheckBox[] CleanerBoxes()
        {
            List<CheckBox> all = new List<CheckBox>();
            foreach (CleanCategory cat in _cleanCats)
                all.AddRange(cat.Boxes);
            return all.ToArray();
        }

        // Construction runs in four passes, in the same order the controls
        // have always been created and reparented, so z-order is unchanged:
        // category column, summary card, breakdown card, details panel.
        void InitCleanerUi()
        {
            cleanerTab.AutoScroll = false;
            cleanerTab.SuspendLayout();

            BuildCleanerCategoryColumn();
            BuildCleanerSummaryCard();
            BuildCleanerBreakdownCard();
            BuildCleanerDetailsPanel();

            panel1.Visible = false;
            panel13.Visible = false;

            cleanerTab.ResumeLayout(false);
            cleanerTab.Layout += (s, e) => LayoutCleanerTab();
            _cleanCatHost.Resize += (s, e) => LayoutCleanCategories();
        }

        void BuildCleanerCategoryColumn()
        {
            _cleanCatHost = new ScrollHost();
            cleanerTab.Controls.Add(_cleanCatHost);

            CleanerCategorySpec[] groups =
            {
                new CleanerCategorySpec(label8, pictureBox2,
                    new[] { checkTemp, checkMiniDumps, checkErrorReports, checkBin }),
                new CleanerCategorySpec(label4, pictureBox9,
                    new[] { chromeCache, chromeCookies, chromeHistory, chromeSession, chromePws }),
                new CleanerCategorySpec(label5, pictureBox8,
                    new[] { firefoxCache, firefoxCookies, firefoxHistory }),
                new CleanerCategorySpec(label7, pictureBox11,
                    new[] { edgeCache, edgeCookies, edgeHistory, edgeSession }),
                new CleanerCategorySpec(label9, pictureBox4,
                    new[] { braveCache, braveCookies, braveHistory, braveSession, bravePasswords }),
                new CleanerCategorySpec(label6, pictureBox10,
                    new[] { IECache })
            };
            foreach (CleanerCategorySpec group in groups)
                AddCleanCategory(group.Title, group.Icon, group.Boxes);
        }

        void BuildCleanerSummaryCard()
        {
            _cleanSummary = NewCard(cleanerTab);
            Control[] inherited = { lblPretext, lblFootprint, btnWinClean, analyzeDriveB, cleanDriveB };
            foreach (Control c in inherited) Reparent(c, _cleanSummary);

            lblPretext.AutoSize = false;
            lblPretext.AutoEllipsis = true;
            lblPretext.Font = Typography.Get(10f, Typography.Weight.Regular);
            lblFootprint.AutoSize = false;
            lblFootprint.AutoEllipsis = true;
            lblFootprint.Font = Typography.Get(22f, Typography.Weight.Display);

            _cleanStatus = NewLabel(_cleanSummary, 10f, Typography.Weight.Regular, LabelTone.Secondary);
            _cleanStatus.AutoSize = false;
            _cleanStatus.AutoEllipsis = true;
            _cleanBusyBar = new BusyBar();
            _cleanSummary.Controls.Add(_cleanBusyBar);

            ((FluentButton)analyzeDriveB).Kind = ButtonKind.Standard;
            ((FluentButton)cleanDriveB).Kind = ButtonKind.Primary;
        }

        void BuildCleanerBreakdownCard()
        {
            _cleanBreakCard = NewCard(cleanerTab);
            _cleanBreakTitle = NewLabel(_cleanBreakCard, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            _cleanBreakHost = new ScrollHost();
            _cleanBreakCard.Controls.Add(_cleanBreakHost);
            _cleanBreakdown = new CleanBreakdown();
            _cleanBreakHost.Controls.Add(_cleanBreakdown);
            _cleanBreakdown.RowToggled += CleanBreakdown_RowToggled;
            _cleanBreakCard.Visible = false;
        }

        void BuildCleanerDetailsPanel()
        {
            panel14.Dock = DockStyle.None;
            panel14.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _cleanDetailsTitle = NewLabel(panel14, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            _cleanSelected = NewLabel(panel14, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _cleanSelected.AutoSize = false;
            _cleanSelected.AutoEllipsis = true;
            Reparent(checkSelectAll, panel14);
            checkSelectAll.AutoSize = true;
            listCleanPreview.Dock = DockStyle.None;
            listCleanPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            listCleanPreview.ItemCheck += listCleanPreview_ItemCheckModern;
            _cleanCheckTimer = new Timer { Interval = 120 };
            _cleanCheckTimer.Tick += (s, e) => { _cleanCheckTimer.Stop(); UpdateCleanSelection(); };
        }

        void AddCleanCategory(Label title, PictureBox icon, params CheckBox[] boxes)
        {
            CleanCategory cat = new CleanCategory { Boxes = boxes };
            cat.Card = NewCard(_cleanCatHost);
            cat.Card.Cursor = Cursors.Default;

            AdoptCleanerCategoryHeader(cat, title, icon);
            AdoptCleanerCategoryBoxes(cat);
            WireCleanerCategoryHeader(cat);

            _cleanCats.Add(cat);
            SyncCleanCategory(cat);
        }

        // Moves the designer title/icon into the card and adds the count,
        // tri-state header check and chevron, in that creation order.
        void AdoptCleanerCategoryHeader(CleanCategory cat, Label title, PictureBox icon)
        {
            Reparent(icon, cat.Card);
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            icon.Cursor = Cursors.Hand;
            cat.Icon = icon;

            Reparent(title, cat.Card);
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Font = Typography.Get(11.5f, Typography.Weight.Semibold);
            title.Cursor = Cursors.Hand;
            cat.Title = title;

            cat.Count = NewLabel(cat.Card, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            cat.Header = new MoonCheck { AutoCheck = false, Text = string.Empty, AutoSize = false, ThreeState = true };
            cat.Card.Controls.Add(cat.Header);
            cat.Chevron = new ChevronGlyph();
            cat.Card.Controls.Add(cat.Chevron);
        }

        void AdoptCleanerCategoryBoxes(CleanCategory cat)
        {
            foreach (CheckBox b in cat.Boxes)
            {
                Reparent(b, cat.Card);
                b.AutoSize = false;
                b.Font = Typography.Get(10.5f, Typography.Weight.Regular);
                b.CheckedChanged += (s, e) => { SyncCleanCategory(cat); RefreshCleanerStrings(); };
            }
        }

        void WireCleanerCategoryHeader(CleanCategory cat)
        {
            // The header check is manual (AutoCheck off): anything short of
            // fully checked selects the whole group, fully checked clears it.
            // _cleanCatSync suppresses per-box sync while the group flips.
            cat.Header.Click += (s, e) =>
            {
                bool on = cat.Header.CheckState != CheckState.Checked;
                _cleanCatSync = true;
                foreach (CheckBox b in cat.Boxes) b.Checked = on;
                _cleanCatSync = false;
                SyncCleanCategory(cat);
            };

            EventHandler toggle = (s, e) =>
            {
                cat.Collapsed = !cat.Collapsed;
                cat.Chevron.Expanded = !cat.Collapsed;
                LayoutCleanCategories();
            };
            cat.Chevron.Click += toggle;
            cat.Title.Click += toggle;
            cat.Icon.Click += toggle;
        }

        void SyncCleanCategory(CleanCategory cat)
        {
            if (_cleanCatSync) return;
            int on = 0;
            foreach (CheckBox b in cat.Boxes)
                if (b.Checked) on++;
            cat.Count.Text = on + "/" + cat.Boxes.Length;
            if (on == 0) cat.Header.CheckState = CheckState.Unchecked;
            else if (on == cat.Boxes.Length) cat.Header.CheckState = CheckState.Checked;
            else cat.Header.CheckState = CheckState.Indeterminate;
            cat.Header.Invalidate();
        }

        void RefreshCleanerStrings()
        {
            _cleanBreakTitle.Text = T("cleanerBreakdown", "Breakdown");
            _cleanDetailsTitle.Text = T("cleanerDetails", "Files to clean");
            _cleanBreakdown.ItemsFormat = T("cleanerItems", "{0} items");
            listCleanPreview.EmptyText = T("cleanerEmpty", "Pick categories on the left, then select Analyze to preview what will be removed.");
            foreach (CleanCategory cat in _cleanCats)
            {
                _modernTips.SetToolTip(cat.Header, T("cleanerToggleCategory", "Select or clear everything in this category"));
                _modernTips.SetToolTip(cat.Chevron, T("cleanerCollapse", "Expand or collapse"));
            }
            UpdateCleanSelection();
            if (listCleanPreview.Items.Count == 0)
                _cleanStatus.Text = CleanerGuideText();
            LayoutCleanerTab();
        }

        // Guidance shown while no preview exists: prompt to pick, or report
        // how many choices are picked and what Analyze will do. Deletion is
        // never implied before the explicit Clean press.
        string CleanerGuideText()
        {
            int picked = CleanerBoxes().Count(b => b.Checked);
            if (picked == 0)
                return T("cleanerGuide", "Tick categories on the left, then Analyze to preview exactly what will be removed. Nothing is deleted before you press Clean.");
            return string.Format(
                T("cleanerPicked", "{0} categor{1} selected. Press Analyze to preview files and size before cleaning."),
                picked, picked == 1 ? "y" : "ies");
        }

        // Two-column page: categories on the left; summary, optional
        // breakdown and the details list stacked on the right. The details
        // panel absorbs whatever height the cards above it leave behind.
        void LayoutCleanerTab()
        {
            if (_cleanLayingOut || _cleanSummary == null) return;
            Size area = cleanerTab.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;
            _cleanLayingOut = true;
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12);
                int innerH = area.Height - margin * 2;
                int innerW = area.Width - margin * 2;
                int leftW = Math.Max(Draw.SI(340), Math.Min(Draw.SI(560), innerW * 44 / 100));
                Place(_cleanCatHost, margin, margin, leftW, innerH);

                int rx = margin + leftW + gap;
                int rw = area.Width - margin - rx;
                int y = margin;

                int sumH = LayoutCleanSummary(rw);
                Place(_cleanSummary, rx, y, rw, sumH);
                y += sumH + gap;

                y += LayoutCleanerBreakdownCard(rx, y, rw, gap);

                int detailsH = Math.Max(Draw.SI(140), area.Height - margin - y);
                Place(panel14, rx, y, rw, detailsH);
                LayoutCleanDetails(rw, detailsH);
            }
            finally
            {
                _cleanLayingOut = false;
            }
            LayoutCleanCategories();
        }

        // Returns the vertical space consumed (card plus gap), or zero when
        // there is no breakdown to show. At most four rows are visible;
        // further rows scroll inside the host.
        int LayoutCleanerBreakdownCard(int x, int y, int w, int gap)
        {
            if (_cleanBreakdown.Rows.Count == 0)
            {
                _cleanBreakCard.Visible = false;
                return 0;
            }

            int pad = Draw.SI(16), titleH = Draw.SI(24);
            int rowsH = _cleanBreakdown.RowHeight * Math.Min(4, _cleanBreakdown.Rows.Count);
            int cardH = pad + titleH + Draw.SI(4) + rowsH + Draw.SI(10);
            _cleanBreakCard.Visible = true;
            Place(_cleanBreakCard, x, y, w, cardH);
            Place(_cleanBreakTitle, pad, pad, w - pad * 2, titleH);
            Place(_cleanBreakHost, Draw.SI(8), pad + titleH + Draw.SI(4), w - Draw.SI(16), rowsH);
            bool scroll = _cleanBreakdown.Rows.Count > 4;
            int bw = _cleanBreakHost.Width - (scroll ? SystemInformation.VerticalScrollBarWidth : 0);
            Place(_cleanBreakdown, 0, _cleanBreakHost.AutoScrollPosition.Y, bw,
                _cleanBreakdown.RowHeight * _cleanBreakdown.Rows.Count);
            return cardH + gap;
        }

        int LayoutCleanSummary(int w)
        {
            int pad = Draw.SI(16), gap = Draw.SI(8), btnH = Draw.SI(36);
            int y = pad;
            Place(lblPretext, pad, y, w - pad * 2, Draw.SI(20));
            y += Draw.SI(20);
            int footH = TextRenderer.MeasureText("0", lblFootprint.Font).Height + Draw.SI(4);
            Place(lblFootprint, pad, y, w - pad * 2, footH);
            y += footH;
            Place(_cleanStatus, pad, y, w - pad * 2, Draw.SI(20));
            y += Draw.SI(20) + Draw.SI(6);
            Place(_cleanBusyBar, pad, y, w - pad * 2, Draw.SI(3));
            y += Draw.SI(3) + Draw.SI(12);

            y += LayoutCleanerSummaryButtons(w, pad, gap, btnH, y);
            return y + pad;
        }

        // Analyze/Clean stay right-aligned as a pair; the Windows-cleanup
        // button shares their row when it fits, otherwise drops below them.
        // Returns the height the button block consumed.
        int LayoutCleanerSummaryButtons(int w, int pad, int gap, int btnH, int y)
        {
            int wWin = ButtonWidth(btnWinClean, Draw.SI(110));
            int wAn = ButtonWidth(analyzeDriveB, Draw.SI(110));
            int wCl = ButtonWidth(cleanDriveB, Draw.SI(110));
            int avail = w - pad * 2;
            bool oneRow = wWin + wAn + wCl + gap * 3 <= avail;

            if (oneRow) Place(btnWinClean, pad, y, wWin, btnH);
            Place(cleanDriveB, w - pad - wCl, y, wCl, btnH);
            Place(analyzeDriveB, w - pad - wCl - gap - wAn, y, wAn, btnH);
            if (oneRow) return btnH;

            Place(btnWinClean, w - pad - wWin, y + btnH + gap, wWin, btnH);
            return btnH + gap + btnH;
        }

        void LayoutCleanDetails(int w, int h)
        {
            int pad = Draw.SI(16), titleH = Draw.SI(24);
            int linkW = TextWidth(checkSelectAll) + Draw.SI(4);
            int titleW = Math.Min(TextWidth(_cleanDetailsTitle) + Draw.SI(8), w - pad * 2 - linkW);
            Place(_cleanDetailsTitle, pad, pad, titleW, titleH);
            Place(checkSelectAll, w - pad - linkW, pad + (titleH - checkSelectAll.Height) / 2, linkW, checkSelectAll.Height);
            int selX = pad + titleW + Draw.SI(8);
            Place(_cleanSelected, selX, pad + Draw.SI(2), Math.Max(0, w - pad - linkW - Draw.SI(8) - selX), titleH - Draw.SI(2));
            int listY = pad + titleH + Draw.SI(8);
            Place(listCleanPreview, pad, listY, w - pad * 2, h - listY - pad);
        }

        void LayoutCleanCategories()
        {
            if (_cleanCatHost == null || _cleanCatHost.Width <= 0) return;
            int gap = Draw.SI(10);

            // Measure first: if the stack overflows, reserve room for the
            // vertical scrollbar before placing any card.
            int total = 0;
            foreach (CleanCategory cat in _cleanCats)
                total += CleanCategoryHeight(cat, _cleanCatHost.Width) + gap;
            int w = _cleanCatHost.Width;
            if (total - gap > _cleanCatHost.Height)
                w -= SystemInformation.VerticalScrollBarWidth + Draw.SI(4);

            _cleanCatHost.SuspendLayout();
            int y = _cleanCatHost.AutoScrollPosition.Y;
            foreach (CleanCategory cat in _cleanCats)
            {
                int h = LayoutCleanCategory(cat, w);
                Place(cat.Card, 0, y, w, h);
                y += h + gap;
            }
            _cleanCatHost.ResumeLayout(true);
        }

        int CleanCategoryHeight(CleanCategory cat, int w)
        {
            int headerH = Draw.SI(44);
            if (cat.Collapsed) return headerH;
            int rows = CleanColumns(cat, w) == 2 ? (cat.Boxes.Length + 1) / 2 : cat.Boxes.Length;
            return headerH + rows * Draw.SI(28) + Draw.SI(10);
        }

        // Two columns only when every label fits its half; one long label
        // (in any language) switches the whole group to a single column.
        int CleanColumns(CleanCategory cat, int w)
        {
            int colW = (w - Draw.SI(32) - Draw.SI(8)) / 2;
            foreach (CheckBox b in cat.Boxes)
                if (b.GetPreferredSize(Size.Empty).Width > colW) return 1;
            return 2;
        }

        int LayoutCleanCategory(CleanCategory cat, int w)
        {
            LayoutCleanerCategoryHeader(cat, w);

            foreach (CheckBox b in cat.Boxes) b.Visible = !cat.Collapsed;
            if (cat.Collapsed) return Draw.SI(44);

            LayoutCleanerCategoryBoxes(cat, w);
            return CleanCategoryHeight(cat, w);
        }

        // Header reads left to right: icon, title, count, tri-state check,
        // chevron pinned to the right edge. The title takes the slack.
        void LayoutCleanerCategoryHeader(CleanCategory cat, int w)
        {
            int pad = Draw.SI(16), headerH = Draw.SI(44), icon = Draw.SI(20);
            Place(cat.Icon, pad, (headerH - icon) / 2, icon, icon);

            int chev = Draw.SI(24);
            Place(cat.Chevron, w - Draw.SI(10) - chev, (headerH - chev) / 2, chev, chev);

            Size hs = cat.Header.GetPreferredSize(Size.Empty);
            int hx = cat.Chevron.Left - Draw.SI(6) - hs.Width;
            Place(cat.Header, hx, (headerH - hs.Height) / 2, hs.Width, hs.Height);

            int countW = TextWidth(cat.Count) + Draw.SI(4);
            Place(cat.Count, hx - Draw.SI(6) - countW,
                (headerH - cat.Count.PreferredHeight) / 2, countW, cat.Count.PreferredHeight);

            int tx = pad + icon + Draw.SI(10);
            Place(cat.Title, tx, Draw.SI(4),
                Math.Max(0, cat.Count.Left - Draw.SI(8) - tx), headerH - Draw.SI(8));
        }

        void LayoutCleanerCategoryBoxes(CleanCategory cat, int w)
        {
            int pad = Draw.SI(16), headerH = Draw.SI(44);
            int cols = CleanColumns(cat, w);
            int colW = (w - pad * 2 - Draw.SI(8)) / cols, rowH = Draw.SI(28);
            for (int i = 0; i < cat.Boxes.Length; i++)
            {
                // Row-major fill: pairs sit side by side in two-column mode.
                int col = cols == 2 ? i % 2 : 0;
                int row = cols == 2 ? i / 2 : i;
                CheckBox b = cat.Boxes[i];
                int bh = b.GetPreferredSize(Size.Empty).Height;
                Place(b, pad + col * (colW + Draw.SI(8)),
                    headerH + row * rowH + (rowH - bh) / 2, colW, bh);
            }
        }
    }
}
