using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        // One rendered result row. The tone travels with the text so the
        // list can colour failures and summaries without re-parsing them.
        sealed class PingLine {
            internal readonly string Text;
            internal readonly LabelTone Tone;

            internal PingLine(string text, LabelTone tone = LabelTone.Primary)
            {
                Text = text;
                Tone = tone;
            }

            public override string ToString() { return Text; }
        }

        CardPanel _pingInputCard, _pingResultsCard;
        StatTile _pingMin, _pingAvg, _pingMax, _pingLoss;
        MoonSelect _pingCount;
        FluentLabel _pingCountCap, _pingProgress;
        CancellationTokenSource _pingCts;
        string _pingIdleText;
        bool _pingLayingOut;

        void InitPingerUi()
        {
            tabPage1.SuspendLayout();

            void Adopt(CardPanel card, params Control[] controls)
            {
                foreach (Control control in controls) Reparent(control, card);
            }

            _pingInputCard = NewCard(tabPage1);
            Adopt(_pingInputCard, lblPinger, txtPingInput, btnPing, copyIPB, copyB, btnShodan);
            lblPinger.AutoSize = true;
            lblPinger.Font = Typography.Get(9.5f, Typography.Weight.Semibold);
            txtPingInput.Font = Typography.Get(11f, Typography.Weight.Regular);
            txtPingInput.TextAlign = HorizontalAlignment.Left;
            ((FluentButton)btnPing).Kind = ButtonKind.Primary;

            _pingCountCap = NewLabel(_pingInputCard, 9.5f, Typography.Weight.Semibold, LabelTone.Primary);
            _pingCount = new MoonSelect { DropDownStyle = ComboBoxStyle.DropDownList };
            _pingCount.Items.AddRange(new object[] { "4", "9", "16", "32" });
            _pingCount.SelectedIndex = 1;
            _pingInputCard.Controls.Add(_pingCount);

            // Summary tiles live directly on the page, between the two cards.
            StatTile[] tiles = { new StatTile(), new StatTile(), new StatTile(), new StatTile() };
            _pingMin = tiles[0];
            _pingAvg = tiles[1];
            _pingMax = tiles[2];
            _pingLoss = tiles[3];
            tabPage1.Controls.AddRange(tiles);

            _pingResultsCard = NewCard(tabPage1);
            Adopt(_pingResultsCard, lblResults, btnExport, listPingResults);
            lblResults.AutoSize = true;
            lblResults.Font = Typography.Get(11f, Typography.Weight.Semibold);
            _pingProgress = NewLabel(_pingResultsCard, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            listPingResults.ItemColor = item =>
            {
                PingLine line = item as PingLine;
                bool plain = line == null || line.Tone == LabelTone.Primary
                    || ThemeManager.Current == null;
                return plain ? (Color?)null : Tones.Of(line.Tone, ThemeManager.Current);
            };
            panel7.Visible = false;
            ResetPingStats();

            tabPage1.ResumeLayout(false);
            tabPage1.Layout += (s, e) => LayoutPingerTab();
        }

        void RefreshPingerStrings()
        {
            _pingCountCap.Text = T("pingCount", "Pings");

            StatTile[] tiles = { _pingMin, _pingAvg, _pingMax, _pingLoss };
            string[] captions =
            {
                T("min", "Min"), T("avg", "Average"),
                T("max", "Max"), T("pingLoss", "Packet loss")
            };
            for (int i = 0; i < tiles.Length; i++) tiles[i].Caption = captions[i];

            listPingResults.EmptyText = T("pingEmpty", "Enter an IP address or domain name and select Ping.");
            SetCue(txtPingInput, T("pingCue", "e.g. 1.1.1.1 or example.com"));
            // While a run is active the button says Stop; only remember the
            // idle caption when no run owns the button text.
            if (_pingCts == null) _pingIdleText = btnPing.Text;
            _modernTips.SetToolTip(copyIPB, T("pingCopyInputTip", "Copy what you typed"));
            _modernTips.SetToolTip(copyB, T("pingCopyIpTip", "Copy the resolved IP address"));
            LayoutPingerTab();
        }

        void ResetPingStats()
        {
            foreach (StatTile tile in new[] { _pingMin, _pingAvg, _pingMax, _pingLoss })
            {
                tile.Value = "-";
                tile.ValueTone = LabelTone.Primary;
            }
            _pingProgress.Text = string.Empty;
        }

        void UpdatePingStats(List<PingReply> ok, int sent)
        {
            if (ok.Count > 0)
            {
                _pingMin.Value = ok.Min(reply => reply.RoundtripTime) + " ms";
                _pingMax.Value = ok.Max(reply => reply.RoundtripTime) + " ms";
                _pingAvg.Value = ok.Average(reply => reply.RoundtripTime).ToString("F1") + " ms";
            }
            if (sent > 0)
            {
                int loss = (int)Math.Round((sent - ok.Count) * 100.0 / sent);
                _pingLoss.Value = loss + "%";
                _pingLoss.ValueTone = loss == 0 ? LabelTone.Success
                    : loss == 100 ? LabelTone.Danger
                    : LabelTone.Accent;
            }
        }

        void TogglePing()
        {
            // The same button starts and stops: a live token means stop.
            if (_pingCts != null)
            {
                _pingCts.Cancel();
                return;
            }

            string host = txtPingInput.Text.Trim();
            if (string.IsNullOrEmpty(host)) return;
            int count = int.Parse(_pingCount.SelectedItem?.ToString() ?? "9");

            _pingResults = new List<PingReply>();
            listPingResults.Items.Clear();
            ResetPingStats();
            _shodanIP = string.Empty;

            CancellationTokenSource cts = new CancellationTokenSource();
            _pingCts = cts;
            _pingIdleText = btnPing.Text;
            btnPing.Text = T("pingStop", "Stop");
            btnShodan.Enabled = false;
            _pingCount.Enabled = false;
            _pingProgress.Text = OptionsHelper.TranslationList["pinging"]?.ToString();
            LayoutPingerTab();

            Task.Run(() =>
            {
                List<PingReply> ok = new List<PingReply>();
                int sent = 0;

                void AddLine(PingLine line)
                {
                    listPingResults.Items.Add(line);
                }
                void ScrollToEnd()
                {
                    listPingResults.TopIndex = Math.Max(0, listPingResults.Items.Count - 1);
                }

                // A first probe decides whether the host resolves at all;
                // the counted run below then paces itself one second apart.
                if (PingerHelper.PingHost(host) == null)
                {
                    UI(() => AddLine(new PingLine(
                        string.Format("{0} [{1}]", OptionsHelper.TranslationList["hostNotFound"], host),
                        LabelTone.Danger)));
                }
                else
                {
                    UI(() =>
                    {
                        AddLine(new PingLine(
                            string.Format("{0}", OptionsHelper.TranslationList["pinging"]),
                            LabelTone.Secondary));
                        AddLine(new PingLine(string.Empty));
                    });

                    for (int i = 0; i < count && !cts.IsCancellationRequested; i++)
                    {
                        if (cts.Token.WaitHandle.WaitOne(1000)) break;
                        PingReply reply = PingerHelper.PingHost(host);
                        sent++;

                        bool answered = reply != null && reply.Address != null
                            && reply.Status == IPStatus.Success;
                        PingLine line;
                        if (!answered)
                        {
                            line = new PingLine(
                                reply == null
                                    ? OptionsHelper.TranslationList["timeout"].ToString()
                                    : reply.Status.ToString(),
                                LabelTone.Danger);
                        }
                        else
                        {
                            ok.Add(reply);
                            line = new PingLine(string.Format(
                                "{0} - {1}: {2} ms - TTL: {3}",
                                reply.Status, OptionsHelper.TranslationList["latency"],
                                reply.RoundtripTime,
                                reply.Options != null ? reply.Options.Ttl : 0));
                        }

                        // Publish an immutable snapshot: the UI thread reads
                        // these while the worker keeps appending to its list.
                        string ip = reply?.Address?.ToString();
                        int done = sent;
                        List<PingReply> snapshot = ok.ToList();
                        UI(() =>
                        {
                            if (!string.IsNullOrEmpty(ip)) _shodanIP = ip;
                            _pingResults.Clear();
                            _pingResults.AddRange(snapshot);
                            AddLine(line);
                            ScrollToEnd();
                            UpdatePingStats(snapshot, done);
                            _pingProgress.Text = done + " / " + count;
                            LayoutPingerTab();
                        });
                    }

                    UI(() =>
                    {
                        AddLine(new PingLine(string.Empty));
                        if (ok.Count > 0)
                        {
                            AddLine(new PingLine(string.Format(
                                "{0} = {1}, {2} = {3}, {4} = {5:F2}",
                                OptionsHelper.TranslationList["min"], ok.Min(reply => reply.RoundtripTime),
                                OptionsHelper.TranslationList["max"], ok.Max(reply => reply.RoundtripTime),
                                OptionsHelper.TranslationList["avg"], ok.Average(reply => reply.RoundtripTime)),
                                LabelTone.Accent));
                        }
                        else
                        {
                            AddLine(new PingLine(
                                OptionsHelper.TranslationList["timeout"].ToString(),
                                LabelTone.Danger));
                        }
                        ScrollToEnd();
                    });
                }

                // Whatever happened above, hand the controls back exactly once.
                UI(() =>
                {
                    _pingCts = null;
                    cts.Dispose();
                    btnPing.Text = _pingIdleText;
                    btnShodan.Enabled = true;
                    _pingCount.Enabled = true;
                    if (sent == 0) _pingProgress.Text = string.Empty;
                    LayoutPingerTab();
                });
            });
        }

        void LayoutPingerTab()
        {
            if (_pingLayingOut || _pingResultsCard == null) return;
            Size area = tabPage1.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;

            _pingLayingOut = true;
            tabPage1.SuspendLayout();
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12), pad = Draw.SI(16);
                int btnH = Draw.SI(36), g = Draw.SI(8);
                int innerW = area.Width - margin * 2;
                int y = pingerTitle.Bottom + Draw.SI(14);

                // --- input card: host box, count picker, Ping, then helpers
                int cw = innerW - pad * 2, iy = pad;
                int countW = Draw.SI(80);
                // Wide enough for the Stop caption too, so the button does
                // not change size when a run starts.
                int pingW = Math.Max(
                    ButtonWidth(btnPing, Draw.SI(110)),
                    TextRenderer.MeasureText(T("pingStop", "Stop"), btnPing.Font).Width + Draw.SI(36));
                int txtW = cw - countW - pingW - g * 2;

                Place(lblPinger, pad, iy, txtW, lblPinger.PreferredHeight);
                Place(_pingCountCap, pad + txtW + g, iy, countW, _pingCountCap.PreferredHeight);
                iy += Math.Max(lblPinger.PreferredHeight, _pingCountCap.PreferredHeight) + Draw.SI(6);

                Place(txtPingInput, pad, iy + (btnH - txtPingInput.Height) / 2, txtW, txtPingInput.Height);
                Place(_pingCount, pad + txtW + g, iy + (btnH - _pingCount.Height) / 2, countW, _pingCount.Height);
                Place(btnPing, pad + cw - pingW, iy, pingW, btnH);
                iy += btnH + g;

                int x = pad;
                foreach (Control button in new Control[] { copyIPB, copyB, btnShodan })
                {
                    int bw = ButtonWidth(button, Draw.SI(96));
                    Place(button, x, iy, bw, btnH);
                    x += bw + g;
                }
                iy += btnH + pad;
                Place(_pingInputCard, margin, y, innerW, iy);
                y += iy + gap;

                // --- four equal summary tiles; the last absorbs the remainder
                int tileH = Draw.SI(70), tileW = (innerW - gap * 3) / 4;
                StatTile[] tiles = { _pingMin, _pingAvg, _pingMax, _pingLoss };
                for (int i = 0; i < tiles.Length; i++)
                {
                    int width = i == 3 ? innerW - 3 * (tileW + gap) : tileW;
                    Place(tiles[i], margin + i * (tileW + gap), y, width, tileH);
                }
                y += tileH + gap;

                // --- results card fills whatever height remains
                int rh = Math.Max(Draw.SI(160), area.Height - margin - y);
                Place(_pingResultsCard, margin, y, innerW, rh);

                int exportW = ButtonWidth(btnExport, Draw.SI(96)), titleH = Draw.SI(32);
                Place(lblResults, pad, pad + (titleH - lblResults.PreferredHeight) / 2,
                    lblResults.PreferredWidth, lblResults.PreferredHeight);
                Place(btnExport, innerW - pad - exportW, pad, exportW, titleH);
                int progressW = _pingProgress.PreferredWidth;
                Place(_pingProgress, btnExport.Left - g - progressW,
                    pad + (titleH - _pingProgress.PreferredHeight) / 2,
                    progressW, _pingProgress.PreferredHeight);

                int listY = pad + titleH + g;
                Place(listPingResults, pad, listY, innerW - pad * 2, rh - listY - pad);
            }
            finally
            {
                tabPage1.ResumeLayout(false);
                _pingLayingOut = false;
            }
        }
    }
}
