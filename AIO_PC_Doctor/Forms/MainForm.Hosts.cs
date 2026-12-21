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
        bool _hostsLayingOut;

        static readonly Regex HostsDomainPattern = new Regex(@"^[A-Za-z0-9_\-\*]+(\.[A-Za-z0-9_\-\*]+)*\.?$", RegexOptions.Compiled);

        void InitHostsUi()
        {
            hostsEditorTab.SuspendLayout();
            hostsEditorTab.AutoScroll = true;

            FluentLabel Caption(CardPanel card)
            {
                return NewLabel(card, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            }
            void Adopt(Control parent, params Control[] controls)
            {
                foreach (Control control in controls) Reparent(control, parent);
            }

            // Entries list, with its own search box above the rows.
            _hostsListCard = NewCard(hostsEditorTab);
            _hostsListCap = Caption(_hostsListCard);
            _hostsCount = NewLabel(_hostsListCard, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _hostsSearch = new TextBox { Font = Typography.Get(10f, Typography.Weight.Regular) };
            _hostsListCard.Controls.Add(_hostsSearch);
            Adopt(_hostsListCard, refreshHostsB, listHostEntries, removeHostB, removeAllHostsB);

            // Add-entry form; the error line reserves no space while empty
            // because the layout only measures it when it has text.
            _hostsAddCard = NewCard(hostsEditorTab);
            _hostsAddCap = Caption(_hostsAddCard);
            _hostsError = NewLabel(_hostsAddCard, 9f, Typography.Weight.Regular, LabelTone.Danger);
            _hostsError.AutoSize = false;
            Adopt(_hostsAddCard, lblIP, txtIP, lblDomain, txtDomain, chkBlock, chkIncludeWww, addHostB);
            addHostB.Kind = ButtonKind.Primary;

            // Read-only protection for the hosts file itself.
            _hostsLockCard = NewCard(hostsEditorTab);
            _hostsLockCap = Caption(_hostsLockCard);
            _hostsLockState = NewLabel(_hostsLockCard, 9f, Typography.Weight.Semibold, LabelTone.Secondary);
            _hostsLockState.AutoSize = false;
            Adopt(_hostsLockCard, lblLock, chkReadOnly);

            // File-level actions stay as plain links under the page title.
            foreach (Control link in new Control[] { linkLocate, linkAdvancedEdit, linkRestoreDefault })
            {
                Reparent(link, hostsEditorTab);
                ((LinkLabel)link).AutoSize = true;
                link.Font = Typography.Get(9.5f, Typography.Weight.Regular);
            }

            foreach (Label caption in new Label[] { lblIP, lblDomain })
            {
                caption.AutoSize = true;
                caption.Font = Typography.Get(9.5f, Typography.Weight.Semibold);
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

            // Rows read "address : domain"; the badge names the well-known
            // destinations (blocked / loopback) without extra columns.
            listHostEntries.SelectionMode = SelectionMode.MultiExtended;
            listHostEntries.ColumnSeparator = " : ";
            listHostEntries.FirstColumnWidth = 130;
            listHostEntries.ItemBadge = item => HostsBadge(item.ToString(), out _);
            listHostEntries.ItemBadgeColor = item =>
            {
                bool danger;
                HostsBadge(item.ToString(), out danger);
                return danger ? ThemeManager.Current.Danger : ThemeManager.Current.TextSecondary;
            };
            listHostEntries.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && removeHostB.Enabled)
                {
                    removeHostB.PerformClick();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.A && e.Control)
                {
                    SelectAllHosts();
                    e.Handled = true;
                }
            };

            _hostsSearch.TextChanged += (s, e) => ApplyHostsFilter();
            _hostsSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    _hostsSearch.Clear();
                    e.SuppressKeyPress = true;
                }
            };

            // Enter in either field submits, exactly like the Add button;
            // editing either field dismisses the previous complaint.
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
            UpdateHostsCount();
            UpdateHostsLockState();
            LayoutHostsTab();
        }

        static string HostsBadge(string entry, out bool danger)
        {
            danger = false;
            int split = entry.IndexOf(" : ", StringComparison.Ordinal);
            if (split < 0) return null;
            string ip = entry.Substring(0, split).Trim();

            // Null-route addresses mean "blocked"; loopback means the name
            // is deliberately pointed back at this machine.
            switch (ip)
            {
                case "0.0.0.0":
                case "::":
                case "::0":
                    danger = true;
                    return T("hostsBlocked", "Blocked");
                case "127.0.0.1":
                case "::1":
                    return T("hostsLoopback", "Loopback");
                default:
                    return null;
            }
        }

        void ApplyHostsFilter()
        {
            string query = _hostsSearch == null ? string.Empty : _hostsSearch.Text.Trim();
            string[] items = query.Length == 0
                ? _hostsEntries.ToArray()
                : _hostsEntries
                    .Where(entry => entry.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToArray();

            listHostEntries.BeginUpdate();
            listHostEntries.Items.Clear();
            listHostEntries.Items.AddRange(items);
            listHostEntries.EndUpdate();
            UpdateHostsCount();
        }

        void SelectAllHosts()
        {
            listHostEntries.BeginUpdate();
            for (int i = 0; i < listHostEntries.Items.Count; i++)
                listHostEntries.SetSelected(i, true);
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
            // Address first, then the name: whichever failed also receives
            // focus, so the correction starts in the right box.
            IPAddress parsed;
            string error = null;
            if (!IPAddress.TryParse(ip, out parsed))
                error = T("hostsInvalidIp", "Enter a valid IPv4 or IPv6 address.");
            else if (domain.Length > 253 || !HostsDomainPattern.IsMatch(domain))
                error = T("hostsInvalidDomain", "Enter a valid domain name, e.g. example.com.");

            if (_hostsError != null)
            {
                _hostsError.Text = error ?? string.Empty;
                LayoutHostsTab();
            }
            if (error == null) return true;

            if (_hostsError == null)
                FluentMessageBox.Show(this, error, Constants.APP_NAME,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            (parsed == null ? txtIP : txtDomain).Focus();
            return false;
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
                int minList = Draw.SI(260);

                // Link row tucked under the title, then the cards below it.
                int x = hostsTitle.Left + Draw.SI(2);
                int linkY = hostsTitle.Bottom + Draw.SI(2);
                foreach (LinkLabel link in new[] { linkLocate, linkAdvancedEdit, linkRestoreDefault })
                {
                    Size preferred = link.GetPreferredSize(Size.Empty);
                    Place(link, x, linkY, preferred.Width, preferred.Height);
                    x += preferred.Width + Draw.SI(18);
                }
                int top = linkLocate.Bottom + Draw.SI(12);

                if (innerW >= Draw.SI(560))
                {
                    // List on the left; add + protection stacked on the right.
                    // The list stretches to whichever column ends lower.
                    int rightW = Draw.SI(290), leftW = innerW - gap - rightW;
                    int addH = LayoutHostsAdd(rightW);
                    int lockH = LayoutHostsLock(rightW);
                    int sideH = addH + gap + lockH;
                    int listH = Math.Max(minList, Math.Max(area.Height - top - margin, sideH));

                    Place(_hostsListCard, margin, top, leftW, listH);
                    LayoutHostsList(leftW, listH);
                    Place(_hostsAddCard, margin + leftW + gap, top, rightW, addH);
                    Place(_hostsLockCard, margin + leftW + gap, top + addH + gap, rightW, lockH);
                    hostsEditorTab.AutoScrollMinSize =
                        new Size(0, top + Math.Max(minList, sideH) + margin);
                }
                else
                {
                    // Narrow: form, protection, then the list gets the rest.
                    int y = top;
                    int addH = LayoutHostsAdd(innerW);
                    Place(_hostsAddCard, margin, y, innerW, addH);
                    y += addH + gap;

                    int lockH = LayoutHostsLock(innerW);
                    Place(_hostsLockCard, margin, y, innerW, lockH);
                    y += lockH + gap;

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
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad, bh = Draw.SI(32);

            int countW = Math.Min(TextWidth(_hostsCount) + Draw.SI(4), inner / 2);
            Place(_hostsListCap, pad, y, inner - countW - Draw.SI(8), Draw.SI(24));
            Place(_hostsCount, w - pad - countW, y + Draw.SI(4), countW, Draw.SI(20));
            y += Draw.SI(32);

            int refreshW = ButtonWidth(refreshHostsB, Draw.SI(96));
            int searchH = _hostsSearch.PreferredHeight;
            Place(_hostsSearch, pad, y + (bh - searchH) / 2, inner - refreshW - Draw.SI(8), searchH);
            Place(refreshHostsB, w - pad - refreshW, y, refreshW, bh);
            y += bh + Draw.SI(10);

            // Rows fill the middle; delete actions are pinned to the footer.
            int footY = h - pad - bh;
            Place(listHostEntries, pad, y, inner, Math.Max(Draw.SI(80), footY - Draw.SI(10) - y));

            int removeW = ButtonWidth(removeHostB, Draw.SI(96));
            int removeAllW = ButtonWidth(removeAllHostsB, Draw.SI(96));
            Place(removeAllHostsB, w - pad - removeAllW, footY, removeAllW, bh);
            Place(removeHostB, w - pad - removeAllW - Draw.SI(8) - removeW, footY, removeW, bh);
        }

        int LayoutHostsAdd(int w)
        {
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad;

            Place(_hostsAddCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(34);

            // Address and domain fields share one shape: caption over box.
            Control[][] fields =
            {
                new Control[] { lblIP, txtIP },
                new Control[] { lblDomain, txtDomain }
            };
            foreach (Control[] field in fields)
            {
                int captionH = field[0].GetPreferredSize(Size.Empty).Height;
                Place(field[0], pad, y, inner, captionH);
                y += captionH + Draw.SI(4);
                Place(field[1], pad, y, inner, field[1].Height);
                y += field[1].Height + Draw.SI(12);
            }

            // The two options share a row only while both captions fit.
            Size blockSize = chkBlock.GetPreferredSize(Size.Empty);
            Size wwwSize = chkIncludeWww.GetPreferredSize(Size.Empty);
            int checkH = Math.Max(blockSize.Height, wwwSize.Height);
            if (blockSize.Width + Draw.SI(16) + wwwSize.Width <= inner)
            {
                Place(chkBlock, pad, y, blockSize.Width, checkH);
                Place(chkIncludeWww, pad + blockSize.Width + Draw.SI(16), y, wwwSize.Width, checkH);
                y += checkH + Draw.SI(8);
            }
            else
            {
                Place(chkBlock, pad, y, inner, checkH);
                y += checkH + Draw.SI(6);
                Place(chkIncludeWww, pad, y, inner, checkH);
                y += checkH + Draw.SI(8);
            }

            if (_hostsError.Text.Length > 0)
            {
                int errorH = TextRenderer.MeasureText(_hostsError.Text, _hostsError.Font,
                    new Size(inner, 0), TextFormatFlags.WordBreak).Height;
                _hostsError.Visible = true;
                Place(_hostsError, pad, y, inner, errorH);
                y += errorH + Draw.SI(8);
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

            int WrappedHeight(string text, Font font)
            {
                return TextRenderer.MeasureText(text, font,
                    new Size(inner, 0), TextFormatFlags.WordBreak).Height;
            }

            Place(_hostsLockCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(30);

            int noteH = WrappedHeight(lblLock.Text, lblLock.Font);
            Place(lblLock, pad, y, inner, noteH);
            y += noteH + Draw.SI(10);

            Size checkSize = chkReadOnly.GetPreferredSize(Size.Empty);
            Place(chkReadOnly, pad, y, Math.Min(checkSize.Width, inner), checkSize.Height);
            y += checkSize.Height + Draw.SI(6);

            int stateH = WrappedHeight(_hostsLockState.Text, _hostsLockState.Font);
            Place(_hostsLockState, pad, y, inner, stateH);
            return y + stateH + pad;
        }
    }
}
