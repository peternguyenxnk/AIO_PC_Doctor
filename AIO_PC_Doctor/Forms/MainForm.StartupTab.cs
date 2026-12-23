using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Startup tab UI (UWP / Startup / Autoruns hub), split out of MainForm.cs
    /// 2026-12-23 as the first one-hub incremental MainForm split (README Wave 3).
    /// The region below was moved verbatim - same partial class, same members,
    /// no behavior, layout, theme or language change. GetStartupItems /
    /// LoadStartupItemsAsync stay in MainForm.cs for now (next incremental step).
    /// </summary>
    public sealed partial class MainForm {
        #region Startup tab UI

        static class StartupNative {
            internal const int EM_SETCUEBANNER = 0x1501;

            [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
            internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        }

        readonly List<StartupCard> _startupCards = new List<StartupCard>();
        readonly HashSet<string> _startupMissing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ToolTip _startupTips;
        string[] _startupSortNames = { "Name", "Location", "Type" };
        bool _startupSortDescending;
        bool _startupSyncingSelectAll;
        bool _startupBackupOpen;
        int _startupIconLoad;

        private void InitStartupUi()
        {
            _startupTips = new ToolTip { InitialDelay = 400, ReshowDelay = 100, AutoPopDelay = 10000 };

            cmbStartupFilter.Items.AddRange(new object[]
            {
                "All sources",
                "Current user (HKCU)",
                "Local machine (HKLM)",
                "Local machine 32-bit",
                "Startup folder (user)",
                "Startup folder (all users)"
            });
            cmbStartupFilter.SelectedIndex = 0;

            cmbStartupStatus.Items.AddRange(new object[] { "Any status", "Enabled", "Disabled" });
            cmbStartupStatus.SelectedIndex = 0;

            // Windows 7 has no per-item enable/disable state (StartupApproved), so the controls are hidden there
            bool toggles = StartupApproval.IsSupported;
            cmbStartupStatus.Visible = toggles;
            enableStartupB.Visible = toggles;
            disableStartupB.Visible = toggles;

            cmbStartupSort.Items.AddRange(_startupSortNames);
            cmbStartupSort.SelectedIndex = 0;
            UpdateStartupSortGlyph();

            txtStartupSearch.HandleCreated += (s, e) => SetStartupSearchCue();
            if (txtStartupSearch.IsHandleCreated) SetStartupSearchCue();

            panelStartup.EmptyText = I18n.Pick("No startup items found", "Không tìm thấy mục khởi động");
            UpdateStartupFooter();
        }

        private void SetStartupSearchCue()
        {
            // Guard at the point of .Handle use, not only at callers:
            // reading .Handle on a hidden/pre-handle control forces
            // window-handle creation (handle-exhaustion class).
            if (txtStartupSearch.IsDisposed || !txtStartupSearch.IsHandleCreated) return;
            StartupNative.SendMessage(txtStartupSearch.Handle, StartupNative.EM_SETCUEBANNER, (IntPtr)1, "Search startup items");
        }

        private void ApplyStartupSortNames()
        {
            if (cmbStartupSort.Items.Count != _startupSortNames.Length) return;

            int selected = cmbStartupSort.SelectedIndex;
            for (int i = 0; i < _startupSortNames.Length; i++)
            {
                cmbStartupSort.Items[i] = _startupSortNames[i];
            }
            cmbStartupSort.SelectedIndex = selected;
        }

        private void UpdateStartupSortGlyph()
        {
            sortDirStartupB.Text = _startupSortDescending ? "\u2193" : "\u2191";
            _startupTips.SetToolTip(sortDirStartupB, _startupSortDescending
                ? AboutContent.Pick("Descending", "Giảm dần", "降序")
                : AboutContent.Pick("Ascending", "Tăng dần", "升序"));
        }

        private void PopulateStartupCards()
        {
            panelStartup.SuspendLayout();
            try
            {
                foreach (StartupCard old in _startupCards)
                {
                    old.CheckedChanged -= StartupCard_CheckedChanged;
                    old.ActionInvoked -= StartupCard_ActionInvoked;
                    _startupTips.SetToolTip(old, null);
                    old.Dispose();
                }
                _startupCards.Clear();
                panelStartup.Controls.Clear();

                StartupCard[] cards = new StartupCard[_startUpItems.Count];
                for (int i = 0; i < _startUpItems.Count; i++)
                {
                    StartupCard card = new StartupCard(_startUpItems[i]) { Tips = _startupTips };
                    card.CheckedChanged += StartupCard_CheckedChanged;
                    card.ActionInvoked += StartupCard_ActionInvoked;
                    cards[i] = card;
                }
                _startupCards.AddRange(cards);
                panelStartup.Controls.AddRange(cards);

                if (ThemeManager.Current != null)
                {
                    foreach (StartupCard card in cards) card.ApplyTheme(ThemeManager.Current);
                }
            }
            finally
            {
                panelStartup.ResumeLayout(false);
            }

            panelStartup.AutoScrollPosition = Point.Empty;
            ApplyStartupView();
            LoadStartupIcons();
        }

        private sealed class StartupIconBatch
        {
            internal readonly Dictionary<StartupCard, string> Paths = new Dictionary<StartupCard, string>();
            internal readonly List<StartupIcons.Result> Results = new List<StartupIcons.Result>();
        }

        private void LoadStartupIcons()
        {
            int load = ++_startupIconLoad;
            if (_startupCards.Count == 0) return;

            if (SynchronizationContext.Current == null)
            {
                if (!IsHandleCreated)
                {
                    EventHandler onHandle = null;
                    onHandle = (s, e) => { HandleCreated -= onHandle; if (load == _startupIconLoad) LoadStartupIcons(); };
                    HandleCreated += onHandle;
                    return;
                }
                BeginInvoke(new Action(() => { if (load == _startupIconLoad) LoadStartupIcons(); }));
                return;
            }

            StartupCard[] cards = _startupCards.ToArray();
            Task.Run(() =>
            {
                StartupIconBatch batch = new StartupIconBatch();
                HashSet<string> requested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, string> resolvedPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                // Resolving command lines can involve PATH probing and file-system access; keep it off the UI thread.
                foreach (StartupCard card in cards)
                {
                    string source = card.Item.FileLocation;
                    FolderStartupItem folder = card.Item as FolderStartupItem;
                    if (string.IsNullOrWhiteSpace(source) && folder != null) source = folder.Shortcut;

                    string path = null;
                    if (!string.IsNullOrWhiteSpace(source) && !resolvedPaths.TryGetValue(source, out path))
                    {
                        path = StartupIcons.ResolvePath(card.Item);
                        resolvedPaths.Add(source, path);
                    }

                    batch.Paths.Add(card, path);
                    if (path == null || !requested.Add(path)) continue;

                    Image cached;
                    if (!StartupIcons.TryGetCached(path, out cached))
                    {
                        StartupIcons.Result result = StartupIcons.Load(path);
                        StartupIcons.Store(result.Path, result.Icon);
                        result.Icon = null; // ownership was transferred to the shared cache
                        batch.Results.Add(result);
                    }
                }

                return batch;
            }).ContinueWith(t =>
            {
                if (t.Status != TaskStatus.RanToCompletion)
                {
                    if (t.Exception != null) Logger.LogError("MainForm.LoadStartupIcons", t.Exception.GetBaseException().Message, t.Exception.GetBaseException().StackTrace);
                    return;
                }

                StartupIconBatch batch = t.Result;
                if (IsDisposed || Disposing) return;

                foreach (StartupIcons.Result result in batch.Results)
                {
                    if (result.Missing) _startupMissing.Add(result.Path);
                    else _startupMissing.Remove(result.Path);
                }

                if (load != _startupIconLoad) return;
                foreach (KeyValuePair<StartupCard, string> entry in batch.Paths)
                {
                    if (entry.Value == null || entry.Key.IsDisposed) continue;

                    Image icon = null;
                    try { icon = StartupIcons.LoadCopy(entry.Value); }
                    catch (Exception ex) { Logger.LogError("MainForm.LoadStartupIcons", ex.Message, ex.StackTrace); }
                    entry.Key.SetIcon(icon, _startupMissing.Contains(entry.Value));
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private bool StartupMatchesFilter(StartupItem item)
        {
            if (StartupApproval.IsSupported)
            {
                bool enabled = !item.CanToggle || item.Enabled;
                if (cmbStartupStatus.SelectedIndex == 1 && !enabled) return false;
                if (cmbStartupStatus.SelectedIndex == 2 && enabled) return false;
            }

            switch (cmbStartupFilter.SelectedIndex)
            {
                case 1: return item.RegistryLocation == StartupItemLocation.HKCU;
                case 2: return item.RegistryLocation == StartupItemLocation.HKLM;
                case 3: return item.RegistryLocation == StartupItemLocation.HKLMWoW;
                case 4: return item.RegistryLocation == StartupItemLocation.CUStartupFolder;
                case 5: return item.RegistryLocation == StartupItemLocation.LMStartupFolder;
                default: return true;
            }
        }

        private static bool ContainsText(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ApplyStartupView()
        {
            string query = txtStartupSearch.Text.Trim();
            bool searching = query.Length > 0;
            int sort = cmbStartupSort.SelectedIndex;

            Func<StartupCard, string> key;
            if (sort == 1) key = c => c.Item.FileLocation ?? string.Empty;
            else if (sort == 2) key = c => c.Badge;
            else key = c => c.Item.Name ?? string.Empty;

            IEnumerable<StartupCard> ordered = _startupSortDescending
                ? _startupCards.OrderByDescending(key, StringComparer.CurrentCultureIgnoreCase)
                : _startupCards.OrderBy(key, StringComparer.CurrentCultureIgnoreCase);
            if (sort != 0)
            {
                ordered = ((IOrderedEnumerable<StartupCard>)ordered).ThenBy(c => c.Item.Name ?? string.Empty, StringComparer.CurrentCultureIgnoreCase);
            }
            List<StartupCard> order = ordered.ToList();

            panelStartup.SuspendLayout();
            foreach (StartupCard card in order)
            {
                StartupItem item = card.Item;
                bool visible = StartupMatchesFilter(item)
                    && (!searching || ContainsText(item.Name, query) || ContainsText(item.FileLocation, query) || ContainsText(card.Badge, query)
                        || (!card.IsItemEnabled && ContainsText(StartupCard.DisabledText, query)));
                card.Visible = visible;
            }
            panelStartup.ResumeLayout(false);

            panelStartup.EmptyText = (searching || cmbStartupFilter.SelectedIndex > 0 || cmbStartupStatus.SelectedIndex > 0) && _startupCards.Count > 0
                ? "No items match your search"
                : "No startup items found";
            panelStartup.SetOrder(order.Cast<Control>());
            UpdateStartupFooter();
        }

        private void UpdateStartupFooter()
        {
            int visible = 0, checkedVisible = 0, checkedTotal = 0, disabledVisible = 0, checkedOn = 0, checkedOff = 0;
            foreach (StartupCard card in _startupCards)
            {
                bool shown = LayoutUtil.IsShown(card);
                if (shown)
                {
                    visible++;
                    if (!card.IsItemEnabled) disabledVisible++;
                }
                if (card.Checked)
                {
                    checkedTotal++;
                    if (shown) checkedVisible++;
                    if (card.CanToggle)
                    {
                        if (card.Item.Enabled) checkedOn++;
                        else checkedOff++;
                    }
                }
            }

            string text = checkedTotal > 0
                ? string.Format(checkedTotal > checkedVisible ? "{0} selected ({1} hidden by filter)" : "{0} selected", checkedTotal, checkedTotal - checkedVisible)
                : string.Format(visible == 1 ? "{0} item" : "{0} items", visible);
            if (checkedTotal == 0 && disabledVisible > 0) text += string.Format("  \u00b7  {0} disabled", disabledVisible);
            lblStartupSelected.Text = text;
            removeStartupItemB.Enabled = checkedTotal > 0;
            clearStartupSelB.Visible = checkedTotal > 0;

            if (StartupApproval.IsSupported)
            {
                bool anyToggleable = checkedOn + checkedOff > 0;
                enableStartupB.Visible = anyToggleable;
                disableStartupB.Visible = anyToggleable;
                enableStartupB.Enabled = checkedOff > 0;
                disableStartupB.Enabled = checkedOn > 0;
            }
            chkStartupSelectAll.Enabled = visible > 0;

            _startupSyncingSelectAll = true;
            chkStartupSelectAll.Checked = visible > 0 && checkedVisible == visible;
            _startupSyncingSelectAll = false;

            LayoutStartupFooter();
        }

        private List<StartupCard> CheckedStartupCards()
        {
            return _startupCards.Where(c => c.Checked).ToList();
        }

        private void StartupCard_CheckedChanged(object sender, EventArgs e)
        {
            if (!_startupSyncingSelectAll) UpdateStartupFooter();
        }

        private void StartupCard_ActionInvoked(object sender, StartupCardActionEventArgs e)
        {
            StartupCard card = sender as StartupCard;
            if (card == null) return;

            switch (e.Action)
            {
                case StartupCardAction.LocateFile:
                    card.Item.LocateFile();
                    break;
                case StartupCardAction.LocateKey:
                    card.Item.LocateKey();
                    break;
                case StartupCardAction.Toggle:
                    SetStartupEnabled(new[] { card }, !card.Item.Enabled);
                    break;
                case StartupCardAction.Delete:
                    if (FluentMessageBox.Show(_removeStartupItemsMessage + Environment.NewLine + Environment.NewLine + card.Item.Name + Environment.NewLine, Constants.APP_NAME, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        card.Item.Remove();
                        GetStartupItems();
                    }
                    break;
            }
        }

        /// <summary>
        /// Writes the Task Manager enabled/disabled state for the given cards, then re-reads it so the UI
        /// always reflects what Windows actually stored.
        /// </summary>
        private void SetStartupEnabled(IEnumerable<StartupCard> cards, bool enabled)
        {
            int failed = 0;
            foreach (StartupCard card in cards)
            {
                if (!card.CanToggle || card.Item.Enabled == enabled) continue;
                if (!StartupApproval.SetEnabled(card.Item, enabled)) failed++;
                StartupApproval.Refresh(card.Item);
                card.RefreshState();
            }

            if (cmbStartupStatus.SelectedIndex > 0 || txtStartupSearch.TextLength > 0) ApplyStartupView();
            else UpdateStartupFooter();

            if (failed > 0)
            {
                FluentMessageBox.Show(string.Format("Could not change the state of {0} item(s). See the error log for details.", failed),
                    Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void enableStartupB_Click(object sender, EventArgs e)
        {
            SetStartupEnabled(CheckedStartupCards(), true);
        }

        private void disableStartupB_Click(object sender, EventArgs e)
        {
            SetStartupEnabled(CheckedStartupCards(), false);
        }

        private void cmbStartupStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyStartupView();
        }

        private void chkStartupSelectAll_Click(object sender, EventArgs e)
        {
            if (_startupSyncingSelectAll) return;

            bool check = chkStartupSelectAll.Checked;
            _startupSyncingSelectAll = true;
            foreach (StartupCard card in _startupCards)
            {
                if (LayoutUtil.IsShown(card)) card.Checked = check;
            }
            _startupSyncingSelectAll = false;
            UpdateStartupFooter();
        }

        private void clearStartupSelB_Click(object sender, EventArgs e)
        {
            _startupSyncingSelectAll = true;
            foreach (StartupCard card in _startupCards) card.Checked = false;
            _startupSyncingSelectAll = false;
            UpdateStartupFooter();
        }

        private void txtStartupSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyStartupView();
        }

        private void txtStartupSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && txtStartupSearch.TextLength > 0)
            {
                txtStartupSearch.Clear();
                e.Handled = e.SuppressKeyPress = true;
            }
        }

        private void cmbStartupFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyStartupView();
        }

        private void cmbStartupSort_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyStartupView();
        }

        private void sortDirStartupB_Click(object sender, EventArgs e)
        {
            _startupSortDescending = !_startupSortDescending;
            UpdateStartupSortGlyph();
            ApplyStartupView();
        }

        private void txtBackupTitle_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                button13_Click(doBackup, EventArgs.Empty);
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                HideBackupConfirm();
                e.Handled = e.SuppressKeyPress = true;
            }
        }

        private void startupTab_Layout(object sender, LayoutEventArgs e)
        {
            LayoutStartupTab();
        }

        private static int ButtonWidth(Control b, int min)
        {
            return Math.Max(min, TextRenderer.MeasureText(b.Text, b.Font).Width + Draw.SI(36));
        }

        private void LayoutStartupTab()
        {
            Size area = startupTab.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;

            int margin = Draw.SI(16), gap = Draw.SI(8), rowH = Draw.SI(36);
            int left = margin, right = area.Width - margin;
            int top = startupTitle.Bottom + Draw.SI(14);

            int x = right;
            foreach (Control b in new Control[] { backupStartupB, restoreStartupB, refreshStartupB })
            {
                int w = ButtonWidth(b, Draw.SI(96));
                x -= w;
                b.SetBounds(x, top, w, rowH);
                x -= gap;
            }

            int toolsRight = x - Draw.SI(16);
            bool status = StartupApproval.IsSupported;
            int filterW = Draw.SI(210), statusW = status ? Draw.SI(140) : 0, sortW = Draw.SI(150), dirW = rowH;
            int gaps = gap * (status ? 4 : 3);
            int searchW = toolsRight - left - filterW - statusW - sortW - dirW - gaps;
            if (searchW < Draw.SI(140))
            {
                int deficit = Draw.SI(140) - searchW;
                filterW = Math.Max(Draw.SI(140), filterW - deficit);
                searchW = Math.Max(Draw.SI(100), toolsRight - left - filterW - statusW - sortW - dirW - gaps);
            }

            txtStartupSearch.SetBounds(left, top + (rowH - txtStartupSearch.Height) / 2, searchW, txtStartupSearch.Height);
            x = left + searchW + gap;
            cmbStartupFilter.SetBounds(x, top + (rowH - cmbStartupFilter.Height) / 2, filterW, cmbStartupFilter.Height);
            x += filterW + gap;
            if (status)
            {
                cmbStartupStatus.SetBounds(x, top + (rowH - cmbStartupStatus.Height) / 2, statusW, cmbStartupStatus.Height);
                x += statusW + gap;
            }
            cmbStartupSort.SetBounds(x, top + (rowH - cmbStartupSort.Height) / 2, sortW, cmbStartupSort.Height);
            x += sortW + gap;
            sortDirStartupB.SetBounds(x, top, dirW, rowH);

            int y = top + rowH + Draw.SI(14);

            if (_startupBackupOpen)
            {
                int stripH = Draw.SI(56);
                startupBackupStrip.SetBounds(left, y, right - left, stripH);
                LayoutStartupBackupStrip();
                y += stripH + gap;
            }

            int footerH = Draw.SI(56);
            int footerTop = area.Height - margin - footerH;
            startupFooter.SetBounds(left, footerTop, right - left, footerH);
            LayoutStartupFooter();

            panelStartup.SetBounds(left, y, right - left, Math.Max(Draw.SI(60), footerTop - gap - y));
        }

        private void LayoutStartupBackupStrip()
        {
            Size s = startupBackupStrip.ClientSize;
            int pad = Draw.SI(16), gap = Draw.SI(10), btnH = Draw.SI(36);
            int mid = s.Height / 2;

            lblBackupTitle.Location = new Point(pad, mid - lblBackupTitle.Height / 2);
            int x = lblBackupTitle.Right + Draw.SI(12);

            int cancelW = ButtonWidth(cancelBackup, Draw.SI(96));
            int okW = ButtonWidth(doBackup, Draw.SI(96));
            int txtW = Math.Max(Draw.SI(140), Math.Min(Draw.SI(380), s.Width - x - okW - cancelW - gap * 2 - pad));

            txtBackupTitle.SetBounds(x, mid - txtBackupTitle.Height / 2, txtW, txtBackupTitle.Height);
            x += txtW + gap;
            doBackup.SetBounds(x, mid - btnH / 2, okW, btnH);
            x += okW + gap;
            cancelBackup.SetBounds(x, mid - btnH / 2, cancelW, btnH);
        }

        private void LayoutStartupFooter()
        {
            Size s = startupFooter.ClientSize;
            if (s.Width <= 0) return;

            int pad = Draw.SI(16), gap = Draw.SI(8), btnH = Draw.SI(36);
            int mid = s.Height / 2;

            chkStartupSelectAll.Location = new Point(pad, mid - chkStartupSelectAll.Height / 2);
            lblStartupSelected.Location = new Point(chkStartupSelectAll.Right + Draw.SI(20), mid - lblStartupSelected.Height / 2);

            int x = s.Width - pad;
            int delW = ButtonWidth(removeStartupItemB, Draw.SI(110));
            x -= delW;
            removeStartupItemB.SetBounds(x, mid - btnH / 2, delW, btnH);

            int clearW = ButtonWidth(clearStartupSelB, Draw.SI(88));
            x -= gap + clearW;
            clearStartupSelB.SetBounds(x, mid - btnH / 2, clearW, btnH);

            // Enable/Disable sit apart from the destructive actions
            x -= Draw.SI(20);
            foreach (Control b in new Control[] { disableStartupB, enableStartupB })
            {
                int w = ButtonWidth(b, Draw.SI(96));
                x -= w;
                b.SetBounds(x, mid - btnH / 2, w, btnH);
                x -= gap;
            }
        }

        #endregion
    }
}
