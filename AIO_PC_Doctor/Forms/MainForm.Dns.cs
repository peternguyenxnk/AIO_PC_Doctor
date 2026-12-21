using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        CardPanel _dnsAdapterCard, _dnsProviderCard, _dnsCurrentCard;
        FluentLabel _dnsAdapterCap, _dnsProviderCap, _dnsProviderHint, _dnsCurrentCap, _dnsCopyHint;
        Timer _dnsCopiedTimer;
        bool _dnsLayingOut;

        void InitDnsUi()
        {
            // The three cards are assembled in reading order: pick an adapter,
            // pick a provider (or type addresses), then inspect what is live.
            // Designer controls keep their identity; only their parent changes.
            tabPage2.AutoScroll = true;
            tabPage2.SuspendLayout();

            FluentLabel Caption(CardPanel card)
            {
                return NewLabel(card, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            }
            FluentLabel Note(CardPanel card)
            {
                return NewLabel(card, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            }
            void Adopt(CardPanel card, params Control[] controls)
            {
                foreach (Control control in controls) Reparent(control, card);
            }

            _dnsAdapterCard = NewCard(tabPage2);
            _dnsAdapterCap = Caption(_dnsAdapterCard);
            Adopt(_dnsAdapterCard, boxAdapter, chkAllNics);

            _dnsProviderCard = NewCard(tabPage2);
            _dnsProviderCap = Caption(_dnsProviderCard);
            _dnsProviderHint = Note(_dnsProviderCard);
            _dnsProviderHint.AutoSize = false;
            Adopt(_dnsProviderCard,
                boxDNS, chkCustomDns, label10, txtDns4A, txtDns4B,
                label12, txtDns6A, txtDns6B, btnSetDns);
            ((FluentButton)btnSetDns).Kind = ButtonKind.Primary;

            _dnsCurrentCard = NewCard(tabPage2);
            _dnsCurrentCap = Caption(_dnsCurrentCard);
            _dnsCopyHint = Note(_dnsCurrentCard);
            Adopt(_dnsCurrentCard,
                label1, linkDNSv4, linkDNSv4A, label3, linkDNSv6, linkDNSv6A,
                flushCacheB, btnOpenNetwork);

            // Static captions and the copyable addresses share two text styles.
            foreach (Label caption in new Label[] { label10, label12, label1, label3 })
            {
                caption.AutoSize = true;
                caption.Font = Typography.Get(9.5f, Typography.Weight.Semibold);
            }
            foreach (LinkLabel address in new[] { linkDNSv4, linkDNSv4A, linkDNSv6, linkDNSv6A })
            {
                address.AutoSize = true;
                address.Font = Typography.Get(10.5f, Typography.Weight.Regular);
            }

            // "Copied" is transient feedback: after two seconds the hint
            // returns to telling the user that an address can be selected.
            _dnsCopiedTimer = new Timer { Interval = 2000 };
            _dnsCopiedTimer.Tick += (s, e) =>
            {
                _dnsCopiedTimer.Stop();
                _dnsCopyHint.Tone = LabelTone.Secondary;
                _dnsCopyHint.Text = T("dnsCopyHint", "Select an address to copy it");
            };

            boxDNS.SelectedIndexChanged += (s, e) => UpdateDnsHint();
            boxDNS.TextChanged += (s, e) => UpdateDnsHint();
            chkCustomDns.CheckedChanged += (s, e) => LayoutDnsTab();

            tabPage2.ResumeLayout(false);
            tabPage2.Layout += (s, e) => LayoutDnsTab();
        }

        void RefreshDnsStrings()
        {
            _dnsAdapterCap.Text = T("dnsAdapter", "Network adapter");
            _dnsProviderCap.Text = T("dnsProvider", "DNS provider");
            _dnsCurrentCap.Text = T("dnsCurrent", "Current DNS servers");
            _dnsCopyHint.Tone = LabelTone.Secondary;
            _dnsCopyHint.Text = T("dnsCopyHint", "Select an address to copy it");

            // Preferred/alternate cues repeat for the IPv4 and IPv6 pairs.
            TextBox[] boxes = { txtDns4A, txtDns4B, txtDns6A, txtDns6B };
            string[] cues =
            {
                T("dnsPreferred", "Preferred"), T("dnsAlternate", "Alternate"),
                T("dnsPreferred", "Preferred"), T("dnsAlternate", "Alternate")
            };
            for (int i = 0; i < boxes.Length; i++) SetCue(boxes[i], cues[i]);
            UpdateDnsHint();
        }

        void FlashDnsCopied()
        {
            if (_dnsCopyHint == null) return;
            _dnsCopiedTimer.Stop();
            _dnsCopyHint.Tone = LabelTone.Success;
            _dnsCopyHint.Text = T("dnsCopied", "Copied to clipboard");
            _dnsCopiedTimer.Start();
            LayoutDnsTab();
        }

        void UpdateDnsHint()
        {
            if (_dnsProviderHint == null) return;

            // Provider catalogue as data: display name, IPv4 pair, IPv6 pair.
            // Rows are scanned in order, so the first matching name wins.
            object[][] providers =
            {
                new object[] { Constants.CloudflareDNS, PingerHelper.CloudflareDNSv4, PingerHelper.CloudflareDNSv6 },
                new object[] { Constants.OpenDNS, PingerHelper.OpenDNSv4, PingerHelper.OpenDNSv6 },
                new object[] { Constants.Quad9DNS, PingerHelper.Quad9DNSv4, PingerHelper.Quad9DNSv6 },
                new object[] { Constants.GoogleDNS, PingerHelper.GoogleDNSv4, PingerHelper.GoogleDNSv6 },
                new object[] { Constants.AlternateDNS, PingerHelper.AlternateDNSv4, PingerHelper.AlternateDNSv6 },
                new object[] { Constants.AdguardDNS, PingerHelper.AdguardDNSv4, PingerHelper.AdguardDNSv6 },
                new object[] { Constants.CleanBrowsingDNS, PingerHelper.CleanBrowsingDNSv4, PingerHelper.CleanBrowsingDNSv6 },
                new object[] { Constants.CleanBrowsingAdultFilterDNS, PingerHelper.CleanBrowsingAdultDNSv4, PingerHelper.CleanBrowsingAdultDNSv6 }
            };

            string selected = boxDNS.Text;
            object[] match = providers.FirstOrDefault(row => selected == (string)row[0]);

            string Join(string[] addresses)
            {
                return string.Join(", ", (addresses ?? new string[0])
                    .Where(address => !string.IsNullOrEmpty(address)));
            }

            if (selected == Constants.AutomaticDNS)
                _dnsProviderHint.Text = T("dnsAutoHint", "Use the DNS servers provided by your network (DHCP).");
            else if (match != null)
                _dnsProviderHint.Text = "IPv4: " + Join((string[])match[1])
                    + Environment.NewLine + "IPv6: " + Join((string[])match[2]);
            else
                _dnsProviderHint.Text = string.Empty;
            LayoutDnsTab();
        }

        void LayoutDnsTab()
        {
            if (_dnsLayingOut || _dnsCurrentCard == null) return;
            Size area = tabPage2.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;

            _dnsLayingOut = true;
            tabPage2.SuspendLayout();
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12);
                int innerW = area.Width - margin * 2;
                int top = dnsTitle.Bottom + Draw.SI(14);
                int bottom;

                // Wide pages put the live servers beside the two choice cards;
                // narrow pages stack all three in the same reading order.
                if (innerW >= Draw.SI(760))
                {
                    int leftW = (innerW - gap) / 2;
                    int rightW = innerW - gap - leftW;

                    int adapterH = LayoutDnsAdapter(leftW);
                    Place(_dnsAdapterCard, margin, top, leftW, adapterH);

                    int providerH = LayoutDnsProvider(leftW);
                    Place(_dnsProviderCard, margin, top + adapterH + gap, leftW, providerH);

                    int currentH = LayoutDnsCurrent(rightW);
                    Place(_dnsCurrentCard, margin + leftW + gap, top, rightW, currentH);

                    bottom = Math.Max(top + adapterH + gap + providerH, top + currentH);
                }
                else
                {
                    // Each card reports its own height for the offered width;
                    // the cursor simply walks down the page.
                    Func<int, int>[] sections = { LayoutDnsAdapter, LayoutDnsProvider, LayoutDnsCurrent };
                    CardPanel[] cards = { _dnsAdapterCard, _dnsProviderCard, _dnsCurrentCard };
                    int y = top;
                    for (int i = 0; i < cards.Length; i++)
                    {
                        int height = sections[i](innerW);
                        Place(cards[i], margin, y, innerW, height);
                        y += height + gap;
                    }
                    bottom = y - gap;
                }

                Size min = new Size(0, bottom - tabPage2.AutoScrollPosition.Y + margin);
                if (tabPage2.AutoScrollMinSize != min) tabPage2.AutoScrollMinSize = min;
            }
            finally
            {
                tabPage2.ResumeLayout(false);
                _dnsLayingOut = false;
            }
        }

        int LayoutDnsAdapter(int w)
        {
            int pad = Draw.SI(16), y = pad, inner = w - pad * 2;

            Place(_dnsAdapterCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(30);
            Place(boxAdapter, pad, y, inner, boxAdapter.Height);
            y += boxAdapter.Height + Draw.SI(10);

            int checkH = chkAllNics.GetPreferredSize(Size.Empty).Height;
            Place(chkAllNics, pad, y, inner, checkH);
            return y + checkH + pad;
        }

        int LayoutDnsProvider(int w)
        {
            int pad = Draw.SI(16), y = pad, inner = w - pad * 2;

            Place(_dnsProviderCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(30);

            int checkH = chkCustomDns.GetPreferredSize(Size.Empty).Height;
            Place(chkCustomDns, pad, y, inner, checkH);
            y += checkH + Draw.SI(10);

            // Exactly one input style is visible: the provider list with its
            // address hint, or the four manual address boxes.
            bool custom = chkCustomDns.Checked;
            boxDNS.Visible = !custom;
            _dnsProviderHint.Visible = !custom && _dnsProviderHint.Text.Length > 0;
            foreach (Control c in new Control[] { label10, txtDns4A, txtDns4B, label12, txtDns6A, txtDns6B })
                c.Visible = custom;

            if (!custom)
            {
                Place(boxDNS, pad, y, inner, boxDNS.Height);
                y += boxDNS.Height + Draw.SI(8);
                if (_dnsProviderHint.Visible)
                {
                    int hintH = TextRenderer.MeasureText(_dnsProviderHint.Text, _dnsProviderHint.Font,
                        new Size(inner, 0), TextFormatFlags.WordBreak).Height;
                    Place(_dnsProviderHint, pad, y, inner, hintH);
                    y += hintH + Draw.SI(8);
                }
            }
            else
            {
                // IPv4 and IPv6 rows are identical in shape: caption, then
                // preferred and alternate boxes side by side.
                int half = (inner - Draw.SI(8)) / 2;
                Control[][] rows =
                {
                    new Control[] { label10, txtDns4A, txtDns4B },
                    new Control[] { label12, txtDns6A, txtDns6B }
                };
                foreach (Control[] row in rows)
                {
                    int captionH = row[0].GetPreferredSize(Size.Empty).Height;
                    Place(row[0], pad, y, inner, captionH);
                    y += captionH + Draw.SI(4);
                    Place(row[1], pad, y, half, row[1].Height);
                    Place(row[2], pad + half + Draw.SI(8), y, inner - half - Draw.SI(8), row[2].Height);
                    y += row[1].Height + Draw.SI(10);
                }
            }

            int buttonW = ButtonWidth(btnSetDns, Draw.SI(120)), buttonH = Draw.SI(36);
            y += Draw.SI(4);
            Place(btnSetDns, w - pad - buttonW, y, buttonW, buttonH);
            return y + buttonH + pad;
        }

        int LayoutDnsCurrent(int w)
        {
            int pad = Draw.SI(16), y = pad, inner = w - pad * 2;

            Place(_dnsCurrentCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(26);
            Place(_dnsCopyHint, pad, y, inner, _dnsCopyHint.PreferredHeight);
            y += _dnsCopyHint.PreferredHeight + Draw.SI(12);

            // One caption column, wide enough for the longer of IPv4/IPv6,
            // then preferred and alternate addresses on successive rows.
            int labelW = Math.Max(label1.PreferredWidth, label3.PreferredWidth) + Draw.SI(12);
            int rowH = Draw.SI(26);
            Control[][] groups =
            {
                new Control[] { label1, linkDNSv4, linkDNSv4A },
                new Control[] { label3, linkDNSv6, linkDNSv6A }
            };
            foreach (Control[] group in groups)
            {
                int captionH = group[0].GetPreferredSize(Size.Empty).Height;
                Place(group[0], pad, y + (rowH - captionH) / 2, labelW, captionH);
                for (int i = 1; i < group.Length; i++)
                {
                    Size preferred = group[i].PreferredSize;
                    Place(group[i], pad + labelW, y + (rowH - preferred.Height) / 2,
                        Math.Min(preferred.Width, inner - labelW), preferred.Height);
                    y += rowH;
                }
                y += Draw.SI(8);
            }

            // Flush / open-settings sit side by side when they fit, else stack.
            int buttonH = Draw.SI(36), gap = Draw.SI(8);
            int flushW = ButtonWidth(flushCacheB, Draw.SI(120));
            int openW = ButtonWidth(btnOpenNetwork, Draw.SI(120));
            y += Draw.SI(4);
            if (flushW + gap + openW <= inner)
            {
                Place(flushCacheB, pad, y, flushW, buttonH);
                Place(btnOpenNetwork, pad + flushW + gap, y, openW, buttonH);
                y += buttonH;
            }
            else
            {
                Place(flushCacheB, pad, y, Math.Min(flushW, inner), buttonH);
                y += buttonH + gap;
                Place(btnOpenNetwork, pad, y, Math.Min(openW, inner), buttonH);
                y += buttonH;
            }
            return y + pad;
        }
    }
}
