using System;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        CardPanel _hostsListCard, _hostsAddCard, _hostsLockCard;
        FluentLabel _hostsListCap, _hostsCount, _hostsAddCap, _hostsError, _hostsLockCap, _hostsLockState;
        TextBox _hostsSearch;
        FluentButton _hostsToggleB, _hostsDiffB;
        // Backup-bar buttons are fields, not InitHostsBackupBar
        // locals, so RefreshHostsStrings can re-text them EN/VI/zh
        // on language switch (they froze at construction language).
        Button _hostsBackupB, _hostsRestoreB, _hostsOpenFolderB;
        FlowLayoutPanel _hostsBackupBar;
        bool _hostsLayingOut;

        static string HostsL3(string en, string vn, string zh)
        {
            if (OptionsHelper.CurrentOptions == null) return en;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN) return vn;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.CN) return zh;
            return en;
        }

        static readonly Regex HostsDomainPattern = new Regex(@"^[A-Za-z0-9_\-\*]+(\.[A-Za-z0-9_\-\*]+)*\.?$", RegexOptions.Compiled);

        void InitHostsUi()
        {
            hostsEditorTab.SuspendLayout();
            hostsEditorTab.AutoScroll = true;

            _hostsListCard = NewCard(hostsEditorTab);
            _hostsListCap = NewLabel(_hostsListCard, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            _hostsCount = NewLabel(_hostsListCard, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _hostsSearch = new TextBox { Font = Typography.Get(10f, Typography.Weight.Regular) };
            _hostsListCard.Controls.Add(_hostsSearch);
            foreach (Control c in new Control[] { refreshHostsB, listHostEntries, removeHostB, removeAllHostsB })
                Reparent(c, _hostsListCard);
            // Toggle on/off + diff vs latest backup (2026-12-23).
            // Search already existed above; these two were the gap.
            _hostsToggleB = PanelUi.Button(
                HostsL3("Enable / Disable", "Bật / Tắt", "启用 / 禁用"), 150,
                ButtonKind.Standard, ToggleSelectedHosts);
            _hostsDiffB = PanelUi.Button(
                HostsL3("Diff vs backup", "So với bản sao lưu", "与备份对比"), 150,
                ButtonKind.Standard, ShowHostsDiff);
            _hostsListCard.Controls.Add(_hostsToggleB);
            _hostsListCard.Controls.Add(_hostsDiffB);

            _hostsAddCard = NewCard(hostsEditorTab);
            _hostsAddCap = NewLabel(_hostsAddCard, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            _hostsError = NewLabel(_hostsAddCard, 9f, Typography.Weight.Regular, LabelTone.Danger);
            _hostsError.AutoSize = false;
            foreach (Control c in new Control[] { lblIP, txtIP, lblDomain, txtDomain, chkBlock, chkIncludeWww, addHostB })
                Reparent(c, _hostsAddCard);
            addHostB.Kind = ButtonKind.Primary;

            _hostsLockCard = NewCard(hostsEditorTab);
            _hostsLockCap = NewLabel(_hostsLockCard, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            _hostsLockState = NewLabel(_hostsLockCard, 9f, Typography.Weight.Semibold, LabelTone.Secondary);
            _hostsLockState.AutoSize = false;
            Reparent(lblLock, _hostsLockCard);
            Reparent(chkReadOnly, _hostsLockCard);

            foreach (Control c in new Control[] { linkLocate, linkAdvancedEdit, linkRestoreDefault })
            {
                Reparent(c, hostsEditorTab);
                ((LinkLabel)c).AutoSize = true;
                c.Font = Typography.Get(9.5f, Typography.Weight.Regular);
            }

            foreach (Label l in new Label[] { lblIP, lblDomain })
            {
                l.AutoSize = true;
                l.Font = Typography.Get(9.5f, Typography.Weight.Semibold);
            }
            lblLock.AutoSize = false;
            lblLock.Font = Typography.Get(9.5f, Typography.Weight.Regular);
            txtIP.Font = Typography.Get(10.5f, Typography.Weight.Regular);
            txtIP.TextAlign = HorizontalAlignment.Left;
            txtDomain.TextAlign = HorizontalAlignment.Left;
            txtDomain.Font = Typography.Get(10.5f, Typography.Weight.Regular);

            removeAllHostsB.Visible = true;
            panel4.Visible = false;
            panelList.Visible = false;

            listHostEntries.SelectionMode = SelectionMode.MultiExtended;
            listHostEntries.ColumnSeparator = " : ";
            listHostEntries.FirstColumnWidth = 130;
            listHostEntries.ItemBadge = o => HostsBadge(o.ToString(), out _);
            listHostEntries.ItemBadgeColor = o =>
            {
                bool danger;
                HostsBadge(o.ToString(), out danger);
                return danger ? ThemeManager.Current.Danger : ThemeManager.Current.TextSecondary;
            };
            listHostEntries.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && removeHostB.Enabled) { removeHostB.PerformClick(); e.Handled = true; }
                else if (e.KeyCode == Keys.A && e.Control) { SelectAllHosts(); e.Handled = true; }
            };

            listHostEntries.SelectedIndexChanged += (s, e) => UpdateHostsSelectionState();
            _hostsSearch.TextChanged += (s, e) => ApplyHostsFilter();
            _hostsSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { _hostsSearch.Clear(); e.SuppressKeyPress = true; }
            };

            KeyEventHandler addOnEnter = (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                if (addHostB.Enabled) addHostB.PerformClick();
            };
            txtIP.KeyDown += addOnEnter;
            txtDomain.KeyDown += addOnEnter;
            txtIP.TextChanged += (s, e) => ClearHostsError();
            txtDomain.TextChanged += (s, e) => ClearHostsError();
            chkReadOnly.CheckedChanged += (s, e) => UpdateHostsLockState();

            hostsEditorTab.ResumeLayout(false);
            hostsEditorTab.Layout += (s, e) => LayoutHostsTab();
        }

        void RefreshHostsStrings()
        {
            _hostsListCap.Text = T("hostsEntries", "Entries");
            _hostsAddCap.Text = T("hostsAddEntry", "Add entry");
            _hostsLockCap.Text = T("hostsProtection", "Protection");
            listHostEntries.EmptyText = T("hostsEmpty", "No custom entries in your hosts file.");
            SetCue(_hostsSearch, T("hostsSearch", "Search entries"));
            SetCue(txtIP, "0.0.0.0");
            SetCue(txtDomain, "example.com");
            if (_modernTips != null)
            {
                _modernTips.SetToolTip(chkBlock, T("hostsBlockTip", "Redirects the domain to 0.0.0.0 so it can't be reached"));
                _modernTips.SetToolTip(removeHostB, T("hostsDeleteTip", "Delete the selected entries (Del)"));
            }
            if (_hostsToggleB != null)
                _hostsToggleB.Text = HostsL3("Enable / Disable", "Bật / Tắt", "启用 / 禁用");
            if (_hostsDiffB != null)
                _hostsDiffB.Text = HostsL3("Diff vs backup", "So với bản sao lưu", "与备份对比");
            // Backup bar (InitHostsBackupBar): re-text EN/VI/zh here;
            // LayoutHostsTab below re-reserves the wrapped bar height
            // from the new PreferredSize, so longer VI/zh labels wrap
            // instead of clipping or covering the footer.
            if (_hostsBackupB != null)
                _hostsBackupB.Text = HostsL3("Backup hosts now", "Sao lưu hosts ngay", "立即备份 hosts");
            if (_hostsRestoreB != null)
                _hostsRestoreB.Text = HostsL3("Restore latest backup", "Khôi phục bản sao lưu mới nhất", "恢复最新备份");
            if (_hostsOpenFolderB != null)
                _hostsOpenFolderB.Text = HostsL3("Open hosts folder", "Mở thư mục hosts", "打开 hosts 文件夹");
            if (_modernTips != null && _hostsBackupB != null)
            {
                _modernTips.SetToolTip(_hostsBackupB, HostsL3(
                    "Copy hosts to a timestamped .aio-backup file beside it.",
                    "Sao chép hosts thành tệp .aio-backup có dấu thời gian bên cạnh.",
                    "将 hosts 复制为旁边带时间戳的 .aio-backup 文件。"));
                _modernTips.SetToolTip(_hostsRestoreB, HostsL3(
                    "Restore hosts from the latest .aio-backup file (asks first).",
                    "Khôi phục hosts từ tệp .aio-backup mới nhất (hỏi trước).",
                    "从最新 .aio-backup 文件恢复 hosts（先询问）。"));
                _modernTips.SetToolTip(_hostsOpenFolderB, HostsL3(
                    "Open the hosts folder in Explorer with hosts selected.",
                    "Mở thư mục hosts trong Explorer với hosts được chọn.",
                    "在资源管理器中打开 hosts 文件夹并选中 hosts。"));
            }
            if (_modernTips != null && _hostsToggleB != null)
            {
                _modernTips.SetToolTip(_hostsToggleB, HostsL3(
                    "Comment/uncomment the selected entries (backup first). Off entries stay listed and searchable.",
                    "Chú thích/bỏ chú thích mục đã chọn (sao lưu trước). Mục tắt vẫn hiện và tìm được.",
                    "注释/取消注释所选条目（先备份）。禁用条目仍显示且可搜索。"));
                _modernTips.SetToolTip(_hostsDiffB, HostsL3(
                    "Show entries added/removed since the latest hosts backup.",
                    "Hiện mục đã thêm/xóa so với bản sao lưu hosts mới nhất.",
                    "显示自最新 hosts 备份以来添加/删除的条目。"));
            }
            UpdateHostsCount();
            UpdateHostsLockState();
            UpdateHostsSelectionState();
            LayoutHostsTab();
        }

        void UpdateHostsSelectionState()
        {
            if (_hostsToggleB == null) return;
            bool locked = chkReadOnly != null && chkReadOnly.Checked;
            bool any = listHostEntries.SelectedItems.Count > 0;
            bool anyDisabled = false;
            foreach (object o in listHostEntries.SelectedItems)
                if (HostsHelper.IsDisabledDisplay(o.ToString())) anyDisabled = true;
            _hostsToggleB.Enabled = any && !locked;
            _hostsDiffB.Enabled = true; // read-only, works while locked
            // Legacy remove handler matches the plain entry text in
            // the file; an [off] row would not match, so block remove
            // for disabled selections instead of silently no-opping.
            if (anyDisabled) removeHostB.Enabled = false;
            else if (!locked) removeHostB.Enabled = true;
        }

        void ToggleSelectedHosts()
        {
            if (listHostEntries.SelectedItems.Count == 0) return;
            var selected = new System.Collections.Generic.List<string>();
            foreach (object o in listHostEntries.SelectedItems) selected.Add(o.ToString());
            try
            {
                int changed = HostsHelper.ToggleEntries(selected);
                GetHostsEntries();
                UpdateHostsSelectionState();
                if (changed == 0)
                    FluentMessageBox.Show(this, HostsL3(
                        "No matching entry was found in the hosts file; nothing changed.",
                        "Không tìm thấy mục khớp trong tệp hosts; không có gì thay đổi.",
                        "在 hosts 文件中未找到匹配条目；未做任何更改。"),
                        Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.ToggleSelectedHosts", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(this, HostsL3(
                    "Could not toggle entries (backup or write failed; hosts was not overwritten without a backup): ",
                    "Không bật/tắt được mục (sao lưu hoặc ghi thất bại; hosts không bị ghi đè khi chưa sao lưu): ",
                    "无法切换条目（备份或写入失败；未备份时不会覆盖 hosts）：") + ex.Message,
                    Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void ShowHostsDiff()
        {
            string backup;
            System.Collections.Generic.List<string> diff;
            try { diff = HostsHelper.DiffAgainstLatestBackup(out backup); }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.ShowHostsDiff", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(this, ex.Message, Constants.APP_NAME,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string body = backup == null
                ? HostsL3("No hosts backup found yet. Use Backup hosts now / Restore default first; diff needs a backup to compare against.",
                          "Chưa có bản sao lưu hosts. Hãy Sao lưu hosts ngay / Khôi phục mặc định trước; so sánh cần một bản sao lưu.",
                          "尚未找到 hosts 备份。请先立即备份 hosts / 恢复默认；对比需要一个备份。")
                : HostsL3("Compared with: ", "So với: ", "对比对象：") + backup + "\r\n\r\n" +
                  (diff.Count == 0
                    ? HostsL3("No entry differences since that backup.",
                              "Không có khác biệt mục nào so với bản sao lưu đó.",
                              "与该备份相比条目无差异。")
                    : string.Join("\r\n", diff.ToArray()) + "\r\n\r\n" +
                      HostsL3("+ added since backup   - removed since backup   [off] = disabled",
                              "+ đã thêm so với sao lưu   - đã xóa so với sao lưu   [off] = đang tắt",
                              "+ 自备份以来添加   - 自备份以来删除   [off] = 已禁用"));
            // Single read-only text surface: no control per diff row.
            using (var form = new Form
            {
                Text = HostsL3("Hosts diff vs latest backup", "Hosts so với bản sao lưu mới nhất", "Hosts 与最新备份对比"),
                Width = Draw.SI(640), Height = Draw.SI(440),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = ThemeManager.Current.WindowBg,
                ForeColor = ThemeManager.Current.TextPrimary
            })
            {
                var box = new TextBox
                {
                    Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                    ScrollBars = ScrollBars.Both, WordWrap = false,
                    Font = Typography.GetMono(9.5f, FontStyle.Regular),
                    BackColor = ThemeManager.Current.InputFill,
                    ForeColor = ThemeManager.Current.TextPrimary,
                    Text = body
                };
                form.Controls.Add(box);
                form.ShowDialog(this);
            }
        }

        static string HostsBadge(string entry, out bool danger)
        {
            danger = false;
            if (HostsHelper.IsDisabledDisplay(entry))
                return HostsL3("Off", "Tắt", "已禁用");
            int split = entry.IndexOf(" : ", StringComparison.Ordinal);
            if (split < 0) return null;
            string ip = entry.Substring(0, split).Trim();

            if (ip == "0.0.0.0" || ip == "::" || ip == "::0")
            {
                danger = true;
                return T("hostsBlocked", "Blocked");
            }
            if (ip == "127.0.0.1" || ip == "::1")
                return T("hostsLoopback", "Loopback");
            return null;
        }

        void ApplyHostsFilter()
        {
            string q = _hostsSearch == null ? string.Empty : _hostsSearch.Text.Trim();
            string[] items = q.Length == 0
                ? _hostsEntries.ToArray()
                : _hostsEntries.Where(x => x.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();

            listHostEntries.BeginUpdate();
            listHostEntries.Items.Clear();
            listHostEntries.Items.AddRange(items);
            listHostEntries.EndUpdate();
            UpdateHostsCount();
        }

        void SelectAllHosts()
        {
            listHostEntries.BeginUpdate();
            for (int i = 0; i < listHostEntries.Items.Count; i++) listHostEntries.SetSelected(i, true);
            listHostEntries.EndUpdate();
        }

        void UpdateHostsCount()
        {
            if (_hostsCount == null) return;
            int total = _hostsEntries.Count, shown = listHostEntries.Items.Count;
            _hostsCount.Text = shown == total
                ? string.Format(T("hostsCount", "{0} entries"), total)
                : string.Format(T("hostsCountFiltered", "{0} of {1} entries"), shown, total);
            LayoutHostsTab();
        }

        void UpdateHostsLockState()
        {
            if (_hostsLockState == null) return;
            bool locked = chkReadOnly.Checked;
            _hostsLockState.Tone = locked ? LabelTone.Success : LabelTone.Secondary;
            _hostsLockState.Text = locked
                ? T("hostsLocked", "Locked — changes are blocked")
                : T("hostsUnlocked", "Unlocked — the hosts file can be modified");
            _hostsSearch.Enabled = true;
            UpdateHostsSelectionState();
            LayoutHostsTab();
        }

        void ClearHostsError()
        {
            if (_hostsError == null || _hostsError.Text.Length == 0) return;
            _hostsError.Text = string.Empty;
            LayoutHostsTab();
        }

        bool ValidateHostsInput(string ip, string domain)
        {
            string error = null;
            IPAddress parsed;
            if (!IPAddress.TryParse(ip, out parsed))
                error = T("hostsInvalidIp", "Enter a valid IPv4 or IPv6 address.");
            else if (domain.Length > 253 || !HostsDomainPattern.IsMatch(domain))
                error = T("hostsInvalidDomain", "Enter a valid domain name, e.g. example.com.");

            if (_hostsError != null)
            {
                _hostsError.Text = error ?? string.Empty;
                LayoutHostsTab();
            }
            if (error != null)
            {
                if (_hostsError == null) FluentMessageBox.Show(this, error, Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                (parsed == null ? txtIP : txtDomain).Focus();
                return false;
            }
            return true;
        }

        void LayoutHostsTab()
        {
            if (_hostsLayingOut || _hostsLockCard == null) return;
            Size area = hostsEditorTab.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;
            _hostsLayingOut = true;
            hostsEditorTab.SuspendLayout();
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12);
                int innerW = area.Width - margin * 2;

                int x = hostsTitle.Left + Draw.SI(2), ly = hostsTitle.Bottom + Draw.SI(2);
                foreach (LinkLabel l in new[] { linkLocate, linkAdvancedEdit, linkRestoreDefault })
                {
                    Size ps = l.GetPreferredSize(Size.Empty);
                    Place(l, x, ly, ps.Width, ps.Height);
                    x += ps.Width + Draw.SI(18);
                }
                int top = linkLocate.Bottom + Draw.SI(12);
                int minList = Draw.SI(260);

                if (innerW >= Draw.SI(560))
                {
                    int rw = Draw.SI(290), lw = innerW - gap - rw;
                    int h1 = LayoutHostsAdd(rw);
                    int h2 = LayoutHostsLock(rw);
                    int listH = Math.Max(minList, Math.Max(area.Height - top - margin, h1 + gap + h2));
                    Place(_hostsListCard, margin, top, lw, listH);
                    LayoutHostsList(lw, listH);
                    Place(_hostsAddCard, margin + lw + gap, top, rw, h1);
                    Place(_hostsLockCard, margin + lw + gap, top + h1 + gap, rw, h2);
                    hostsEditorTab.AutoScrollMinSize = new Size(0, top + Math.Max(minList, h1 + gap + h2) + margin);
                }
                else
                {
                    int y = top;
                    int h1 = LayoutHostsAdd(innerW);
                    Place(_hostsAddCard, margin, y, innerW, h1);
                    y += h1 + gap;
                    int h2 = LayoutHostsLock(innerW);
                    Place(_hostsLockCard, margin, y, innerW, h2);
                    y += h2 + gap;
                    int listH = Math.Max(minList, area.Height - y - margin);
                    Place(_hostsListCard, margin, y, innerW, listH);
                    LayoutHostsList(innerW, listH);
                    hostsEditorTab.AutoScrollMinSize = new Size(0, y + minList + margin);
                }
            }
            finally
            {
                hostsEditorTab.ResumeLayout(false);
                _hostsLayingOut = false;
            }
        }

        void LayoutHostsList(int w, int h)
        {
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad;
            int cw = Math.Min(TextWidth(_hostsCount) + Draw.SI(4), inner / 2);
            Place(_hostsListCap, pad, y, inner - cw - Draw.SI(8), Draw.SI(24));
            Place(_hostsCount, w - pad - cw, y + Draw.SI(4), cw, Draw.SI(20));
            y += Draw.SI(32);

            int bh = Draw.SI(32);
            int rb = ButtonWidth(refreshHostsB, Draw.SI(96));
            int sh = _hostsSearch.PreferredHeight;
            Place(_hostsSearch, pad, y + (bh - sh) / 2, inner - rb - Draw.SI(8), sh);
            Place(refreshHostsB, w - pad - rb, y, rb, bh);
            y += bh + Draw.SI(10);

            int b1 = ButtonWidth(removeHostB, Draw.SI(96)), b2 = ButtonWidth(removeAllHostsB, Draw.SI(96));
            int b3 = _hostsToggleB == null ? 0 : ButtonWidth(_hostsToggleB, Draw.SI(130));
            int b4 = _hostsDiffB == null ? 0 : ButtonWidth(_hostsDiffB, Draw.SI(130));
            bool twoRows = b1 + b2 + b3 + b4 + Draw.SI(24) > inner;
            // Backup bar (InitHostsBackupBar, after InitHostsUi) is
            // a reserved row under the footer, never a docked
            // overlay on it. Height follows the wrapped button
            // rows at this width (narrow / long language / DPI).
            int barReserve = 0;
            if (_hostsBackupBar != null)
            {
                int barW = _hostsBackupBar.Padding.Horizontal, rowH = bh;
                foreach (Control btn in _hostsBackupBar.Controls)
                {
                    barW += btn.PreferredSize.Width + btn.Margin.Horizontal;
                    rowH = Math.Max(rowH, btn.PreferredSize.Height + btn.Margin.Vertical);
                }
                int rows = Math.Max(1, (barW + inner - 1) / Math.Max(1, inner));
                int barH = rows * rowH + _hostsBackupBar.Padding.Vertical;
                Place(_hostsBackupBar, pad, h - pad - barH, inner, barH);
                barReserve = barH + Draw.SI(8);
            }
            int footY = h - pad - bh - barReserve;
            int listBottom = twoRows ? footY - bh - Draw.SI(18) : footY - Draw.SI(10);
            Place(listHostEntries, pad, y, inner, Math.Max(Draw.SI(80), listBottom - y));

            if (_hostsToggleB != null) Place(_hostsToggleB, pad, twoRows ? footY - bh - Draw.SI(8) : footY, b3, bh);
            if (_hostsDiffB != null) Place(_hostsDiffB, pad + b3 + Draw.SI(8), twoRows ? footY - bh - Draw.SI(8) : footY, b4, bh);
            Place(removeAllHostsB, w - pad - b2, footY, b2, bh);
            Place(removeHostB, w - pad - b2 - Draw.SI(8) - b1, footY, b1, bh);
        }

        int LayoutHostsAdd(int w)
        {
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad;
            Place(_hostsAddCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(34);

            foreach (Control[] pair in new[] { new Control[] { lblIP, txtIP }, new Control[] { lblDomain, txtDomain } })
            {
                Size ls = pair[0].GetPreferredSize(Size.Empty);
                Place(pair[0], pad, y, inner, ls.Height);
                y += ls.Height + Draw.SI(4);
                Place(pair[1], pad, y, inner, pair[1].Height);
                y += pair[1].Height + Draw.SI(12);
            }

            Size c1 = chkBlock.GetPreferredSize(Size.Empty), c2 = chkIncludeWww.GetPreferredSize(Size.Empty);
            int ch = Math.Max(c1.Height, c2.Height);
            if (c1.Width + Draw.SI(16) + c2.Width <= inner)
            {
                Place(chkBlock, pad, y, c1.Width, ch);
                Place(chkIncludeWww, pad + c1.Width + Draw.SI(16), y, c2.Width, ch);
                y += ch + Draw.SI(8);
            }
            else
            {
                Place(chkBlock, pad, y, inner, ch);
                y += ch + Draw.SI(6);
                Place(chkIncludeWww, pad, y, inner, ch);
                y += ch + Draw.SI(8);
            }

            if (_hostsError.Text.Length > 0)
            {
                int eh = TextRenderer.MeasureText(_hostsError.Text, _hostsError.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height;
                _hostsError.Visible = true;
                Place(_hostsError, pad, y, inner, eh);
                y += eh + Draw.SI(8);
            }
            else
            {
                _hostsError.Visible = false;
            }

            int bh = Draw.SI(32), bw = ButtonWidth(addHostB, Draw.SI(110));
            y += Draw.SI(4);
            Place(addHostB, w - pad - bw, y, bw, bh);
            return y + bh + pad;
        }

        int LayoutHostsLock(int w)
        {
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad;
            Place(_hostsLockCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(30);

            int lh = TextRenderer.MeasureText(lblLock.Text, lblLock.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height;
            Place(lblLock, pad, y, inner, lh);
            y += lh + Draw.SI(10);

            Size cs = chkReadOnly.GetPreferredSize(Size.Empty);
            Place(chkReadOnly, pad, y, Math.Min(cs.Width, inner), cs.Height);
            y += cs.Height + Draw.SI(6);

            int sh = TextRenderer.MeasureText(_hostsLockState.Text, _hostsLockState.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height;
            Place(_hostsLockState, pad, y, inner, sh);
            return y + sh + pad;
        }
    }
}
