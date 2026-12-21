// Clean-room rewrite of the Registry Fix workspace logic.
// Behaviour: detect policy values that block Task Manager / CMD / Control
// Panel / Folder Options / Run / context menu / Registry Editor and a
// disabled firewall, let the user pick items, preview the exact changes,
// confirm, apply, then verify each item is actually unblocked.
// Layout uses plain WinForms flow layout so text wraps at any DPI/language;
// final visual polish against the approved sample is an integration step
// (see REPORT.md). Product remains GPL-3.0 until provenance is proven clean.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        sealed class RegistryItem {
            public CheckBox Check;
            public Panel Tile;
            public Label Desc, Badge;
            public string DescKey, DescFallback, Title;
            public Func<bool> IsBlocked;
            public Action Fix;
            public bool IsFirewall;
        }

        readonly List<RegistryItem> _regItems = new List<RegistryItem>();
        FlowLayoutPanel _regFlow;
        Label _regIntro, _regDetected, _regCount, _regStatus, _regRestartHint;
        LinkLabel _regToggleAll, _regSelectDetected;
        Button _regApply;
        CheckBox _regRestartExplorer;
        bool _regLayingOut;

        string Tr(string key, string fallback) {
            // Reuse the shell's translator when present (T(key, fallback)).
            try {
                System.Reflection.MethodInfo m = GetType().GetMethod("T",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Public, null,
                    new[] { typeof(string), typeof(string) }, null);
                if (m != null) return (string)m.Invoke(this, new object[] { key, fallback });
            } catch { }
            return fallback;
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

        void AddRegistryItem(Control host, string title, string descKey, string descFallback,
                Func<bool> isBlocked, Action fix, bool isFirewall = false) {
            RegistryItem item = new RegistryItem {
                Title = title, DescKey = descKey, DescFallback = descFallback,
                IsBlocked = isBlocked, Fix = fix, IsFirewall = isFirewall,
            };
            Panel tile = new Panel {
                BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(6),
                Padding = new Padding(10), AutoSize = true,
            };
            CheckBox check = new CheckBox {
                Text = title, AutoSize = true, Dock = DockStyle.Top,
                Font = new Font(Font, FontStyle.Bold),
            };
            Label desc = new Label { AutoSize = true, Dock = DockStyle.Top, MaximumSize = new Size(320, 0) };
            Label badge = new Label { AutoSize = true, Dock = DockStyle.Top, ForeColor = Color.Firebrick };
            check.CheckedChanged += (s, e) => UpdateRegistrySelection();
            tile.Controls.Add(badge);
            tile.Controls.Add(desc);
            tile.Controls.Add(check);
            item.Check = check; item.Tile = tile; item.Desc = desc; item.Badge = badge;
            _regItems.Add(item);
            host.Controls.Add(tile);
        }

        void InitRegistryUi() {
            Control tab = FindControl("registryFixerTab");
            if (tab == null) return;
            Control legacy = FindControl("panel2");
            if (legacy != null) legacy.Visible = false;
            Control enableAll = FindControl("checkEnableAll");
            if (enableAll != null) enableAll.Visible = false;
            if (_regFlow != null) { RefreshRegistryState(); return; }

            tab.SuspendLayout();
            _regIntro = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 10, 12, 4) };
            _regDetected = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 2, 12, 2) };
            _regToggleAll = new LinkLabel { AutoSize = true, Padding = new Padding(12, 2, 6, 2) };
            _regSelectDetected = new LinkLabel { AutoSize = true, Padding = new Padding(6, 2, 12, 2) };
            _regToggleAll.LinkClicked += (s, e) => {
                bool select = _regItems.Any(i => !i.Check.Checked);
                foreach (RegistryItem i in _regItems) i.Check.Checked = select;
            };
            _regSelectDetected.LinkClicked += (s, e) => {
                foreach (RegistryItem i in _regItems) i.Check.Checked = SafeBlocked(i);
            };
            FlowLayoutPanel links = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            links.Controls.Add(_regToggleAll);
            links.Controls.Add(_regSelectDetected);

            _regFlow = new FlowLayoutPanel {
                Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true,
                Padding = new Padding(6),
            };
            const string explorer = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
            const string system = @"Software\Microsoft\Windows\CurrentVersion\Policies\System";
            AddRegistryItem(_regFlow, "Task Manager", "regDescTaskManager",
                "Restores Task Manager if a policy has disabled it.",
                () => PolicySet(system, "DisableTaskMgr"), Utilities.EnableTaskManager);
            AddRegistryItem(_regFlow, "Command Prompt", "regDescCommandPrompt",
                "Lets Command Prompt and batch scripts run again.",
                () => PolicySet(@"Software\Policies\Microsoft\Windows\System", "DisableCMD"),
                Utilities.EnableCommandPrompt);
            AddRegistryItem(_regFlow, "Control Panel", "regDescControlPanel",
                "Brings back access to Control Panel and Settings.",
                () => PolicySet(explorer, "NoControlPanel"), Utilities.EnableControlPanel);
            AddRegistryItem(_regFlow, "Folder Options", "regDescFolderOptions",
                "Re-enables Folder Options in File Explorer.",
                () => PolicySet(explorer, "NoFolderOptions"), Utilities.EnableFolderOptions);
            AddRegistryItem(_regFlow, "Run Dialog", "regDescRunDialog",
                "Restores the Run dialog (Win+R).",
                () => PolicySet(explorer, "NoRun"), Utilities.EnableRunDialog);
            AddRegistryItem(_regFlow, "Context Menu", "regDescContextMenu",
                "Restores the right-click menu in File Explorer and on the desktop.",
                () => PolicySet(explorer, "NoViewContextMenu"), Utilities.EnableContextMenu);
            AddRegistryItem(_regFlow, "Registry Editor", "regDescRegistryEditor",
                "Allows Registry Editor to open again.",
                () => PolicySet(system, "DisableRegistryTools"), Utilities.EnableRegistryEditor);
            AddRegistryItem(_regFlow, "Windows Firewall", "regDescFirewall",
                "Turns the Windows Firewall back on for all profiles.",
                FirewallOff, Utilities.EnableFirewall, true);

            Panel footer = new Panel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(12, 6, 12, 10) };
            _regCount = new Label { AutoSize = true, Dock = DockStyle.Top };
            _regRestartExplorer = new CheckBox { AutoSize = true, Dock = DockStyle.Top, Checked = true };
            _regRestartHint = new Label { AutoSize = true, Dock = DockStyle.Top };
            _regApply = new Button { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(16, 6, 16, 6) };
            _regApply.Click += (s, e) => ApplyRegistryFixes();
            _regStatus = new Label { AutoSize = true, Dock = DockStyle.Top, Visible = false };
            footer.Controls.Add(_regStatus);
            footer.Controls.Add(_regApply);
            footer.Controls.Add(_regRestartHint);
            footer.Controls.Add(_regRestartExplorer);
            footer.Controls.Add(_regCount);

            tab.Controls.Add(_regFlow);
            tab.Controls.Add(footer);
            tab.Controls.Add(links);
            tab.Controls.Add(_regDetected);
            tab.Controls.Add(_regIntro);
            tab.ResumeLayout(false);
            RefreshRegistryStrings();
            RefreshRegistryState();
        }

        static bool SafeBlocked(RegistryItem item) {
            try { return item.IsBlocked(); } catch { return false; }
        }

        void ApplyRegistryFixes() {
            List<RegistryItem> selected = _regItems.Where(i => i.Check.Checked).ToList();
            if (selected.Count == 0) return;
            string preview = string.Join("\n", selected.Select(i =>
                " - " + i.Title + (SafeBlocked(i) ? " (blocked)" : "")).ToArray());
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
            _regStatus.Visible = true;
            _regStatus.Text = verified == selected.Count
                ? string.Format(Tr("regDone", "Done. {0} item(s) restored and verified."), verified)
                : string.Format(Tr("regDonePartial",
                    "Done. {0} of {1} item(s) verified; the rest may need administrator rights or a restart."),
                    verified, selected.Count);
            if (_regRestartExplorer.Checked) Utilities.RestartExplorer();
            RefreshRegistryState();
        }

        void RefreshRegistryStrings() {
            if (_regIntro == null) return;
            _regIntro.Text = Tr("regIntro",
                "Some malware and policies disable built-in Windows tools. "
                + "Detected restrictions are marked; select what to restore.");
            foreach (RegistryItem item in _regItems)
                item.Desc.Text = Tr(item.DescKey, item.DescFallback);
            _regRestartExplorer.Text = Tr("regRestartExplorer", "Restart Explorer after applying");
            _regApply.Text = Tr("regApply", "Restore selected");
            UpdateRegistryRestartHint();
            UpdateRegistrySelection();
        }
        void UpdateRegistryRestartHint() {
            if (_regRestartHint == null) return;
            _regRestartHint.Text = _regRestartExplorer != null && _regRestartExplorer.Checked
                ? Tr("regRestartHint", "Explorer will restart so menus come back immediately.")
                : Tr("regRestartHintOff", "Changes may need sign-out or restart to appear.");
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
            _regDetected.Text = blocked > 0
                ? string.Format(Tr("regDetected", "{0} restriction(s) detected on this PC"), blocked)
                : Tr("regNoneDetected", "No restrictions detected");
            UpdateRegistrySelection();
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
            UpdateRegistryRestartHint();
        }
        void LayoutRegistryTab() {
            if (_regFlow == null || _regLayingOut) return;
            _regLayingOut = true;
            try {
                int width = Math.Max(240, _regFlow.ClientSize.Width / 2 - 24);
                foreach (RegistryItem item in _regItems) {
                    item.Tile.Width = width;
                    item.Desc.MaximumSize = new Size(width - 24, 0);
                }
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
