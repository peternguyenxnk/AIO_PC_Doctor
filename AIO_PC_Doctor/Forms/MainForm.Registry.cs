// Clean-room rewrite of the Registry Fix workspace logic.
// Behaviour: detect policy values that block Task Manager / CMD / Control
// Panel / Folder Options / Run / context menu / Registry Editor and a
// disabled firewall, let the user pick items, preview the exact changes,
// confirm, apply, then verify each item is actually unblocked.
// Layout follows the shared design system (CardPanel tiles, MoonCheck,
// FluentButton, Typography, Palette) with measured wrap heights and a
// resize-driven two/one-column grid, so nothing overlaps or clips in
// dark/light, EN/VI/zh-Hans, or at DPI 100/125/150%.
// Product remains GPL-3.0 until provenance is proven clean.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        sealed class RegistryItem {
            public MoonCheck Check;
            public CardPanel Tile;
            public Label Desc, Badge;
            public string TitleKey, TitleFallback, DescKey, DescFallback;
            public Func<bool> IsBlocked;
            public Action Fix;
            public bool IsFirewall;
            public string Title { get { return Check != null ? Check.Text : TitleFallback; } }
        }

        readonly List<RegistryItem> _regItems = new List<RegistryItem>();
        Panel _regRoot, _regHeader, _regFooter, _regScroll, _regContent;
        Label _regIntro, _regDetected, _regCount, _regStatus, _regRestartHint;
        LinkLabel _regToggleAll, _regSelectDetected;
        FluentButton _regApply;
        MoonCheck _regRestartExplorer;
        bool _regLayingOut, _regStatusOk;
        int _regBlockedCount;

        // Translation lookup with a built-in fallback. T(key, fallback)
        // is the shell's static translator (MainForm.ModernTabs.cs) over
        // Resources/i18n/{EN,VN,CN}.json. The previous implementation
        // searched for it by reflection with BindingFlags.Instance,
        // which never matches a static method, so every string silently
        // fell back to English. Integrator strings use Tr() too and are
        // fixed by the same change.
        static string Tr(string key, string fallback) {
            return T(key, fallback);
        }
        Control FindControl(string name) {
            Control[] found = Controls.Find(name, true);
            return found.Length > 0 ? found[0] : null;
        }

        static bool PolicySet(string path, string valueName) {
            foreach (string hive in new[] { "HKCU", "HKLM" }) {
                object value = TweakEngine.ReadValue(hive, path, valueName);
                if (value == null) continue;
                int n;
                if (int.TryParse(value.ToString(), out n)) { if (n != 0) return true; }
                else return true;
            }
            return false;
        }
        static bool FirewallOff() {
            foreach (string profile in new[] { "DomainProfile", "StandardProfile", "PublicProfile" }) {
                object value = TweakEngine.ReadValue("HKLM",
                    @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + profile,
                    "EnableFirewall");
                int n;
                if (value != null && int.TryParse(value.ToString(), out n) && n == 0) return true;
            }
            return false;
        }

        // Plain label with explicit palette colours from the first
        // paint (never inherited designer white-on-dark / black-on-
        // light); ThemeManager.SetRole lets the theme walk recolour it
        // on a dark/light switch.
        static Label RegLabel(Control parent, float pt,
                Typography.Weight weight, TextRole role) {
            Palette palette = ThemeManager.Current;
            Label label = new Label {
                AutoSize = false,
                UseMnemonic = false,
                Font = Typography.Get(pt, weight),
                ForeColor = ThemeManager.RoleColor(role, palette),
                BackColor = palette.WindowBg,
            };
            ThemeManager.SetRole(label, role);
            parent.Controls.Add(label);
            return label;
        }

        void AddRegistryItem(string titleKey, string titleFallback,
                string descKey, string descFallback,
                Func<bool> isBlocked, Action fix, bool isFirewall = false) {
            RegistryItem item = new RegistryItem {
                TitleKey = titleKey, TitleFallback = titleFallback,
                DescKey = descKey, DescFallback = descFallback,
                IsBlocked = isBlocked, Fix = fix, IsFirewall = isFirewall,
            };
            CardPanel tile = new CardPanel { Padding = new Padding(0) };
            MoonCheck check = new MoonCheck {
                Text = titleFallback, AutoSize = false,
                Font = Typography.Get(10.5f, Typography.Weight.Semibold),
                ForeColor = ThemeManager.Current.TextPrimary,
                BackColor = ThemeManager.Current.Layer1,
                TabIndex = _regItems.Count,
            };
            Label desc = RegLabel(tile, 9.5f, Typography.Weight.Regular, TextRole.Secondary);
            desc.BackColor = ThemeManager.Current.Layer1;
            Label badge = RegLabel(tile, 9f, Typography.Weight.Semibold, TextRole.Danger);
            badge.BackColor = ThemeManager.Current.Layer1;
            badge.Visible = false;
            tile.Controls.Add(check);
            check.CheckedChanged += (s, e) => UpdateRegistrySelection();
            item.Check = check; item.Tile = tile; item.Desc = desc; item.Badge = badge;
            _regItems.Add(item);
            _regContent.Controls.Add(tile);
        }

        void InitRegistryUi() {
            Control tab = FindControl("registryFixerTab");
            if (tab == null) return;
            // Legacy designer surface: the old panel, its Enable-all
            // checkbox, and the floating title label. The title was
            // never hidden before, so it painted over the new intro.
            foreach (string legacyName in new[] { "panel2", "registryTitle", "checkEnableAll" }) {
                Control legacy = FindControl(legacyName);
                if (legacy != null) legacy.Visible = false;
            }
            if (_regRoot != null) {
                RefreshRegistryStrings();
                RefreshRegistryState();
                return;
            }

            TabPage page = tab as TabPage;
            if (page != null) {
                // Docked header/footer/scroll own all sizing; tab-level
                // AutoScroll fought the dock layout and let the footer
                // drift over the tiles.
                page.AutoScroll = false;
                page.Padding = new Padding(0);
                page.BackColor = ThemeManager.Current.WindowBg;
            }

            tab.SuspendLayout();
            _regRoot = new Panel {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Current.WindowBg,
                AccessibleName = Tr("regTitle", "Registry Fix"),
            };
            _regHeader = new Panel { Dock = DockStyle.Top, BackColor = ThemeManager.Current.WindowBg };
            _regFooter = new Panel { Dock = DockStyle.Bottom, BackColor = ThemeManager.Current.WindowBg };
            _regScroll = new Panel {
                Dock = DockStyle.Fill, AutoScroll = true,
                BackColor = ThemeManager.Current.WindowBg,
            };
            _regContent = new Panel { BackColor = ThemeManager.Current.WindowBg };
            _regScroll.Controls.Add(_regContent);
            // Fill first, then Bottom/Top: dock layout runs in reverse
            // z-order, so the scroll area gets what is left.
            _regRoot.Controls.Add(_regScroll);
            _regRoot.Controls.Add(_regFooter);
            _regRoot.Controls.Add(_regHeader);

            _regIntro = RegLabel(_regHeader, 10f, Typography.Weight.Regular, TextRole.Secondary);
            _regDetected = RegLabel(_regHeader, 10.5f, Typography.Weight.Semibold, TextRole.Primary);
            _regToggleAll = NewLink(_regHeader);
            _regSelectDetected = NewLink(_regHeader);
            _regToggleAll.TabIndex = 20;
            _regSelectDetected.TabIndex = 21;
            _regToggleAll.LinkClicked += (s, e) => {
                bool select = _regItems.Any(i => !i.Check.Checked);
                foreach (RegistryItem i in _regItems) i.Check.Checked = select;
            };
            _regSelectDetected.LinkClicked += (s, e) => {
                foreach (RegistryItem i in _regItems) i.Check.Checked = SafeBlocked(i);
            };

            const string explorer = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
            const string system = @"Software\Microsoft\Windows\CurrentVersion\Policies\System";
            AddRegistryItem("regItemTaskManager", "Task Manager", "regDescTaskManager",
                "Restores Task Manager if a policy has disabled it.",
                () => PolicySet(system, "DisableTaskMgr"), Utilities.EnableTaskManager);
            AddRegistryItem("regItemCommandPrompt", "Command Prompt", "regDescCommandPrompt",
                "Lets Command Prompt and batch scripts run again.",
                () => PolicySet(@"Software\Policies\Microsoft\Windows\System", "DisableCMD"),
                Utilities.EnableCommandPrompt);
            AddRegistryItem("regItemControlPanel", "Control Panel", "regDescControlPanel",
                "Brings back access to Control Panel and Settings.",
                () => PolicySet(explorer, "NoControlPanel"), Utilities.EnableControlPanel);
            AddRegistryItem("regItemFolderOptions", "Folder Options", "regDescFolderOptions",
                "Re-enables Folder Options in File Explorer.",
                () => PolicySet(explorer, "NoFolderOptions"), Utilities.EnableFolderOptions);
            AddRegistryItem("regItemRunDialog", "Run Dialog", "regDescRunDialog",
                "Restores the Run dialog (Win+R).",
                () => PolicySet(explorer, "NoRun"), Utilities.EnableRunDialog);
            AddRegistryItem("regItemContextMenu", "Context Menu", "regDescContextMenu",
                "Restores the right-click menu in File Explorer and on the desktop.",
                () => PolicySet(explorer, "NoViewContextMenu"), Utilities.EnableContextMenu);
            AddRegistryItem("regItemRegistryEditor", "Registry Editor", "regDescRegistryEditor",
                "Allows Registry Editor to open again.",
                () => PolicySet(system, "DisableRegistryTools"), Utilities.EnableRegistryEditor);
            AddRegistryItem("regItemFirewall", "Windows Firewall", "regDescFirewall",
                "Turns the Windows Firewall back on for all profiles.",
                FirewallOff, Utilities.EnableFirewall, true);

            _regCount = RegLabel(_regFooter, 9.5f, Typography.Weight.Regular, TextRole.Secondary);
            _regRestartExplorer = new MoonCheck {
                AutoSize = false, Checked = true, TabIndex = 22,
                Font = Typography.Get(10f, Typography.Weight.Regular),
                ForeColor = ThemeManager.Current.TextPrimary,
                BackColor = ThemeManager.Current.WindowBg,
            };
            _regFooter.Controls.Add(_regRestartExplorer);
            _regRestartExplorer.CheckedChanged += (s, e) => UpdateRegistryRestartHint();
            _regRestartHint = RegLabel(_regFooter, 9f, Typography.Weight.Regular, TextRole.Secondary);
            _regApply = new FluentButton {
                Kind = ButtonKind.Primary, TabIndex = 23,
                Font = Typography.Get(10.5f, Typography.Weight.Semibold),
                Padding = new Padding(Draw.SI(12), 0, Draw.SI(12), 0),
                AccessibleName = Tr("regApply", "Restore selected"),
            };
            _regFooter.Controls.Add(_regApply);
            _regApply.Click += (s, e) => ApplyRegistryFixes();
            _regStatus = RegLabel(_regFooter, 9.5f, Typography.Weight.Semibold, TextRole.Primary);
            _regStatus.Visible = false;

            tab.Controls.Add(_regRoot);
            _regRoot.Resize += (s, e) => LayoutRegistryTab();
            tab.Resize += (s, e) => LayoutRegistryTab();
            ThemeManager.ThemeChanged += (s, e) => ApplyRegistryTheme();
            tab.ResumeLayout(false);
            ApplyRegistryTheme();
            RefreshRegistryStrings();
            RefreshRegistryState();
            LayoutRegistryTab();
        }

        // Explicit recolour for the pieces the generic theme walk
        // cannot infer (status success/danger, detected warning,
        // link colours, card-child surfaces). Runs at build time and
        // on every dark/light switch; the walk that follows a switch
        // agrees with these values.
        void ApplyRegistryTheme() {
            if (_regRoot == null) return;
            Palette p = ThemeManager.Current;
            foreach (Panel panel in new[] { _regRoot, _regHeader, _regFooter, _regScroll, _regContent })
                panel.BackColor = p.WindowBg;
            foreach (Label label in new[] { _regIntro, _regCount, _regRestartHint }) {
                label.ForeColor = p.TextSecondary;
                label.BackColor = p.WindowBg;
            }
            _regDetected.BackColor = p.WindowBg;
            _regDetected.ForeColor = _regBlockedCount > 0 ? p.Danger : p.TextPrimary;
            _regStatus.BackColor = p.WindowBg;
            _regStatus.ForeColor = _regStatusOk ? p.Success : p.Danger;
            foreach (LinkLabel link in new[] { _regToggleAll, _regSelectDetected }) {
                link.LinkColor = p.AccentText;
                link.ActiveLinkColor = p.AccentHover;
                link.VisitedLinkColor = p.AccentText;
                link.BackColor = p.WindowBg;
            }
            _regRestartExplorer.ForeColor = p.TextPrimary;
            _regRestartExplorer.BackColor = p.WindowBg;
            foreach (RegistryItem item in _regItems) {
                item.Tile.ApplyTheme(p);
                item.Check.ForeColor = p.TextPrimary;
                item.Check.BackColor = p.Layer1;
                item.Desc.ForeColor = p.TextSecondary;
                item.Desc.BackColor = p.Layer1;
                item.Badge.ForeColor = p.Danger;
                item.Badge.BackColor = p.Layer1;
            }
            _regApply.Invalidate();
            _regRoot.Invalidate(true);
        }

        static bool SafeBlocked(RegistryItem item) {
            try { return item.IsBlocked(); } catch { return false; }
        }

        void ApplyRegistryFixes() {
            List<RegistryItem> selected = _regItems.Where(i => i.Check.Checked).ToList();
            if (selected.Count == 0) return;
            string preview = string.Join("\n", selected.Select(i =>
                " - " + i.Title + (SafeBlocked(i)
                    ? " (" + Tr("regBlocked", "Blocked") + ")" : "")).ToArray());
            DialogResult answer = MessageBox.Show(this,
                Tr("regConfirm", "Restore the following?\n\n") + preview,
                Tr("regTitle", "Registry Fix"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
            UndoJournal.Begin("RegistryFix");
            foreach (RegistryItem item in selected) {
                try { item.Fix(); }
                catch (Exception ex) { Logger.LogError("MainForm.RegistryFix", ex.Message, ex.StackTrace); }
            }
            UndoJournal.Commit();
            int verified = selected.Count(i => !SafeBlocked(i));
            _regStatusOk = verified == selected.Count;
            _regStatus.Visible = true;
            // regDonePartial's {1} is the still-blocked count in all
            // three shipped translations, not the selected total.
            _regStatus.Text = _regStatusOk
                ? string.Format(Tr("regDone", "Done. {0} item(s) restored and verified."), verified)
                : string.Format(Tr("regDonePartial",
                    "Done. {0} of {1} item(s) verified; the rest may need administrator rights or a restart."),
                    verified, selected.Count - verified);
            ApplyRegistryTheme();
            if (_regRestartExplorer.Checked) Utilities.RestartExplorer();
            RefreshRegistryState();
        }

        void RefreshRegistryStrings() {
            if (_regIntro == null) return;
            _regIntro.Text = Tr("regIntro",
                "Some malware and policies disable built-in Windows tools. "
                + "Detected restrictions are marked; select what to restore.");
            foreach (RegistryItem item in _regItems) {
                item.Check.Text = Tr(item.TitleKey, item.TitleFallback);
                item.Check.AccessibleName = item.Check.Text;
                item.Desc.Text = Tr(item.DescKey, item.DescFallback);
            }
            _regRestartExplorer.Text = Tr("regRestartExplorer", "Restart Explorer after applying");
            _regApply.Text = Tr("regApply", "Restore selected");
            _regApply.AccessibleName = _regApply.Text;
            if (_regRoot != null) _regRoot.AccessibleName = Tr("regTitle", "Registry Fix");
            UpdateRegistryRestartHint();
            UpdateRegistrySelection();
            LayoutRegistryTab();
        }
        void UpdateRegistryRestartHint() {
            if (_regRestartHint == null) return;
            _regRestartHint.Text = _regRestartExplorer != null && _regRestartExplorer.Checked
                ? Tr("regRestartHint", "Explorer will restart so menus come back immediately.")
                : Tr("regRestartHintOff", "Changes may need sign-out or restart to appear.");
            LayoutRegistryTab();
        }
        void RefreshRegistryState() {
            if (_regDetected == null) return;
            int blocked = 0;
            foreach (RegistryItem item in _regItems) {
                bool isBlocked = SafeBlocked(item);
                if (isBlocked) blocked++;
                item.Badge.Visible = isBlocked;
                item.Badge.Text = item.IsFirewall
                    ? Tr("regFirewallOff", "Turned off") : Tr("regBlocked", "Blocked");
            }
            _regBlockedCount = blocked;
            _regDetected.Text = blocked > 0
                ? string.Format(Tr("regDetected", "{0} restriction(s) detected on this PC"), blocked)
                : Tr("regNoneDetected", "No restrictions detected");
            ApplyRegistryTheme();
            UpdateRegistrySelection();
            LayoutRegistryTab();
        }
        void UpdateRegistrySelection() {
            if (_regCount == null) return;
            int selected = _regItems.Count(i => i.Check.Checked);
            _regCount.Text = string.Format(Tr("regSelected", "{0} of {1} selected"),
                selected, _regItems.Count);
            _regToggleAll.Text = selected == _regItems.Count
                ? Tr("regClearAll", "Clear selection") : Tr("regSelectAll", "Select all");
            _regSelectDetected.Text = Tr("regSelectDetected", "Select detected");
            _regApply.Enabled = selected > 0;
            LayoutRegistryTab();
        }

        // Measured layout: every text block gets the height its
        // wrapped text needs at the current width/font, tiles form
        // equal-width columns (two, or one when narrow) with equal
        // row heights, and the badge row is always reserved so a
        // detected item never makes its tile jump. All sizes go
        // through Draw.SI, so DPI 125/150% scales geometry with the
        // point-sized fonts instead of squeezing text into fixed
        // 100%-DPI boxes.
        void LayoutRegistryTab() {
            if (_regRoot == null || _regLayingOut) return;
            int width = _regRoot.ClientSize.Width;
            int height = _regRoot.ClientSize.Height;
            if (width <= 0 || height <= 0) return;
            _regLayingOut = true;
            try {
                int margin = Draw.SI(16), gap = Draw.SI(12);
                int innerW = Math.Max(Draw.SI(220), width - margin * 2);

                int introH = WrapHeight(_regIntro, _regIntro.Text, innerW);
                int detectedH = WrapHeight(_regDetected, _regDetected.Text, innerW);
                int linkH = Draw.SI(24);
                int toggleW = TextWidth(_regToggleAll) + Draw.SI(6);
                int detectedLinkW = TextWidth(_regSelectDetected) + Draw.SI(6);
                bool linksOneRow = toggleW + gap + detectedLinkW <= innerW;
                int linksH = linksOneRow ? linkH : linkH * 2 + Draw.SI(2);
                int headerH = Draw.SI(12) + introH + Draw.SI(4) + detectedH
                    + Draw.SI(6) + linksH + Draw.SI(8);
                Place(_regHeader, 0, 0, width, headerH);
                int y = Draw.SI(12);
                Place(_regIntro, margin, y, innerW, introH);
                y += introH + Draw.SI(4);
                Place(_regDetected, margin, y, innerW, detectedH);
                y += detectedH + Draw.SI(6);
                Place(_regToggleAll, margin, y, Math.Min(toggleW, innerW), linkH);
                Place(_regSelectDetected,
                    linksOneRow ? margin + toggleW + gap : margin,
                    linksOneRow ? y : y + linkH + Draw.SI(2),
                    Math.Min(detectedLinkW, innerW), linkH);

                int countH = WrapHeight(_regCount, _regCount.Text, innerW);
                int restartH = Math.Max(Draw.SI(26),
                    WrapHeight(_regRestartExplorer, _regRestartExplorer.Text,
                        innerW - Draw.SI(30)));
                int hintH = WrapHeight(_regRestartHint, _regRestartHint.Text,
                    innerW - Draw.SI(30));
                int applyW = Math.Min(innerW,
                    Math.Max(Draw.SI(190), TextWidth(_regApply) + Draw.SI(40)));
                int applyH = Draw.SI(38);
                int statusH = _regStatus.Visible
                    ? WrapHeight(_regStatus, _regStatus.Text, innerW) + Draw.SI(8) : 0;
                int footerH = Draw.SI(10) + countH + Draw.SI(4) + restartH
                    + Draw.SI(2) + hintH + Draw.SI(10) + applyH + statusH + Draw.SI(12);
                Place(_regFooter, 0, height - footerH, width, footerH);
                y = Draw.SI(10);
                Place(_regCount, margin, y, innerW, countH);
                y += countH + Draw.SI(4);
                Place(_regRestartExplorer, margin, y, innerW, restartH);
                y += restartH + Draw.SI(2);
                Place(_regRestartHint, margin + Draw.SI(30), y,
                    innerW - Draw.SI(30), hintH);
                y += hintH + Draw.SI(10);
                Place(_regApply, margin, y, applyW, applyH);
                if (_regStatus.Visible)
                    Place(_regStatus, margin, y + applyH + Draw.SI(8), innerW,
                        statusH - Draw.SI(8));

                // Tiles: reserve the vertical scrollbar before sizing
                // columns so showing it never reflows text under it.
                int scrollW = _regScroll.ClientSize.Width;
                int scrollH = _regScroll.ClientSize.Height;
                if (scrollW <= 0) scrollW = width;
                int availW = Math.Max(Draw.SI(220),
                    scrollW - margin * 2 - SystemInformation.VerticalScrollBarWidth);
                int cols = availW >= Draw.SI(720) ? 2 : 1;
                int tileW = (availW - (cols - 1) * gap) / cols;
                int pad = Draw.SI(16);
                int textW = Math.Max(Draw.SI(120), tileW - pad * 2);
                int checkH = Draw.SI(28), badgeH = Draw.SI(20);
                int[] tileHeights = new int[_regItems.Count];
                for (int i = 0; i < _regItems.Count; i++) {
                    int descH = WrapHeight(_regItems[i].Desc,
                        _regItems[i].Desc.Text, textW);
                    tileHeights[i] = pad + checkH + Draw.SI(4) + descH
                        + Draw.SI(6) + badgeH + pad;
                }
                Point scrollPos = _regScroll.AutoScrollPosition;
                int contentY = Draw.SI(4);
                for (int rowStart = 0; rowStart < _regItems.Count; rowStart += cols) {
                    int rowH = 0;
                    for (int c = 0; c < cols && rowStart + c < _regItems.Count; c++)
                        rowH = Math.Max(rowH, tileHeights[rowStart + c]);
                    for (int c = 0; c < cols && rowStart + c < _regItems.Count; c++) {
                        RegistryItem item = _regItems[rowStart + c];
                        int tileX = margin + c * (tileW + gap);
                        Place(item.Tile, tileX, contentY, tileW, rowH);
                        Place(item.Check, pad, pad, textW, checkH);
                        int descH = tileHeights[rowStart + c]
                            - pad * 2 - checkH - Draw.SI(4) - Draw.SI(6) - badgeH;
                        Place(item.Desc, pad, pad + checkH + Draw.SI(4), textW, descH);
                        Place(item.Badge, pad, rowH - pad - badgeH, textW, badgeH);
                    }
                    contentY += rowH + gap;
                }
                int contentH = contentY - gap + Draw.SI(12);
                Place(_regContent, 0, 0, scrollW, Math.Max(contentH, scrollH));
                _regScroll.AutoScrollMinSize = new Size(0, contentH);
                if (scrollPos.Y < 0)
                    _regScroll.AutoScrollPosition = new Point(0, -scrollPos.Y);
            } finally { _regLayingOut = false; }
        }
    }

    // Tile control kept for shell/theme compatibility; plain panel with a
    // hover border. ApplyTheme accepts the shell palette object opaquely.
    internal sealed class RegistryTile : Panel {
        bool _hover;
        internal RegistryTile() {
            BorderStyle = BorderStyle.FixedSingle;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        internal void ApplyTheme(object palette) { Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if (_hover) {
                using (Pen pen = new Pen(SystemColors.Highlight, 2))
                    e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            }
        }
    }
}
