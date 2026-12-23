using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Full Network Monitoring &amp; Diagnostics Panel
    /// Tabs: Adapters (+ Live RX/TX Chart), Connections (PID), Listening Ports (PID),
    /// Process Sockets, ARP Table, DNS Cache (+ Flush), Wi-Fi Analyzer, and Subnet Scanner.
    /// </summary>
    public sealed class NetworkMonitorPanel : UserControl, IThemeable {
        sealed class ThemedListView : ListView {
            public ThemedListView()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            }
        }

        sealed class ThroughputChart : Control {
            const int MaxPoints = 60;
            readonly List<double> _rxHistory = new List<double>();
            readonly List<double> _txHistory = new List<double>();
            public string AdapterTitle { get; set; } = "All Active Adapters";
            public double LatestRxKBps { get; private set; }
            public double LatestTxKBps { get; private set; }

            public ThroughputChart()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            public void PushSample(double rxKBps, double txKBps)
            {
                LatestRxKBps = rxKBps;
                LatestTxKBps = txKBps;
                _rxHistory.Add(rxKBps);
                _txHistory.Add(txKBps);
                if (_rxHistory.Count > MaxPoints) _rxHistory.RemoveAt(0);
                if (_txHistory.Count > MaxPoints) _txHistory.RemoveAt(0);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Palette p = ThemeManager.Current;
                Graphics g = e.Graphics;
                g.Clear(p.Layer1);

                Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (Pen border = new Pen(p.Stroke))
                {
                    g.DrawRectangle(border, bounds);
                }

                string header = string.Format(
                    CultureInfo.InvariantCulture,
                    "Throughput ({0})   |   Download: {1}   |   Upload: {2}",
                    AdapterTitle,
                    FormatRate(LatestRxKBps),
                    FormatRate(LatestTxKBps));

                TextRenderer.DrawText(
                    g, header, Typography.Get(9.5f, Typography.Weight.Semibold),
                    new Rectangle(Draw.SI(10), Draw.SI(6), Math.Max(10, Width - Draw.SI(20)), Draw.SI(22)),
                    p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                Rectangle plot = new Rectangle(Draw.SI(10), Draw.SI(32), Math.Max(10, Width - Draw.SI(20)), Math.Max(10, Height - Draw.SI(42)));
                if (plot.Width < 20 || plot.Height < 20) return;

                using (Pen gridPen = new Pen(p.Stroke) { DashStyle = DashStyle.Dot })
                {
                    g.DrawLine(gridPen, plot.Left, plot.Top + plot.Height / 2, plot.Right, plot.Top + plot.Height / 2);
                    g.DrawLine(gridPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
                }

                double peak = 64.0;
                for (int i = 0; i < _rxHistory.Count; i++)
                {
                    if (_rxHistory[i] > peak) peak = _rxHistory[i];
                    if (_txHistory[i] > peak) peak = _txHistory[i];
                }
                peak *= 1.15;

                g.SmoothingMode = SmoothingMode.AntiAlias;
                DrawSeries(g, plot, _rxHistory, peak, ThemeManager.Current.Success);
                DrawSeries(g, plot, _txHistory, peak, p.Accent);
                g.SmoothingMode = SmoothingMode.None;

                TextRenderer.DrawText(
                    g, "Peak scale: " + FormatRate(peak),
                    Typography.Get(8.5f, Typography.Weight.Regular),
                    new Rectangle(plot.Right - Draw.SI(160), Draw.SI(6), Draw.SI(155), Draw.SI(22)),
                    p.TextSecondary,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            static void DrawSeries(Graphics g, Rectangle plot, List<double> values, double maxVal, Color color)
            {
                if (values.Count < 2 || maxVal <= 0) return;

                PointF[] pts = new PointF[values.Count];
                float stepX = (float)plot.Width / (MaxPoints - 1);
                int startOffset = MaxPoints - values.Count;

                for (int i = 0; i < values.Count; i++)
                {
                    float x = plot.Left + (startOffset + i) * stepX;
                    float ratio = (float)Math.Min(1.0, Math.Max(0.0, values[i] / maxVal));
                    float y = plot.Bottom - ratio * plot.Height;
                    pts[i] = new PointF(x, y);
                }

                using (Pen pen = new Pen(color, 2f))
                {
                    g.DrawLines(pen, pts);
                }
            }
        }

        static string L3(string en, string vn, string zh)
        {
            if (OptionsHelper.CurrentOptions == null) return en;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN) return vn;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.CN) return zh;
            return en;
        }

        /// <summary>Connection map: one owner-drawn control (one
        /// handle, no control-per-node). Center = this PC, spokes =
        /// top remote endpoints aggregated by process+remote host,
        /// spoke thickness/label = connection count. Honest scope:
        /// socket counts only; per-process bytes are not exposed by
        /// Windows to this app, so no bandwidth is invented.</summary>
        sealed class ConnectionMapControl : Control
        {
            public List<KeyValuePair<string, int>> Nodes =
                new List<KeyValuePair<string, int>>();
            public string EmptyText = string.Empty;
            public ConnectionMapControl()
            {
                DoubleBuffered = true;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                Palette p = ThemeManager.Current;
                Graphics g = e.Graphics;
                g.Clear(p.Layer1);
                using (Pen border = new Pen(p.Stroke))
                    g.DrawRectangle(border, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
                Font font = Typography.Get(9f, Typography.Weight.Regular);
                Font bold = Typography.Get(9.5f, Typography.Weight.Semibold);
                if (Nodes.Count == 0)
                {
                    TextRenderer.DrawText(g, EmptyText, font,
                        new Rectangle(Draw.SI(14), Draw.SI(14),
                            Math.Max(10, Width - Draw.SI(28)), Math.Max(10, Height - Draw.SI(28))),
                        p.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    return;
                }
                float cx = Width / 2f, cy = Height / 2f;
                float rx = Math.Max(Draw.SI(60), Width / 2f - Draw.SI(150));
                float ry = Math.Max(Draw.SI(50), Height / 2f - Draw.SI(44));
                int max = 1;
                foreach (var n in Nodes) if (n.Value > max) max = n.Value;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < Nodes.Count; i++)
                {
                    double angle = -Math.PI / 2 + 2 * Math.PI * i / Nodes.Count;
                    float x = cx + (float)(Math.Cos(angle) * rx);
                    float y = cy + (float)(Math.Sin(angle) * ry);
                    float wdt = 1f + 3f * Nodes[i].Value / max;
                    using (Pen spoke = new Pen(p.Accent, wdt))
                        g.DrawLine(spoke, cx, cy, x, y);
                    using (SolidBrush dot = new SolidBrush(p.Success))
                        g.FillEllipse(dot, x - Draw.SI(5), y - Draw.SI(5), Draw.SI(10), Draw.SI(10));
                    string label = Nodes[i].Key + "  x" + Nodes[i].Value;
                    int lw = Draw.SI(190);
                    int lx = (int)Math.Max(Draw.SI(4), Math.Min(Width - lw - Draw.SI(4),
                        x + (x >= cx ? Draw.SI(10) : -lw - Draw.SI(10))));
                    int ly = (int)Math.Max(Draw.SI(4), Math.Min(Height - Draw.SI(24), y - Draw.SI(11)));
                    TextRenderer.DrawText(g, label, font,
                        new Rectangle(lx, ly, lw, Draw.SI(22)), p.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                float r = Draw.SI(34);
                using (SolidBrush center = new SolidBrush(p.Accent))
                    g.FillEllipse(center, cx - r, cy - r, r * 2, r * 2);
                TextRenderer.DrawText(g, L3("This PC", "Máy này", "本机"), bold,
                    new Rectangle((int)(cx - r), (int)(cy - Draw.SI(11)), (int)(r * 2), Draw.SI(22)),
                    p.WindowBg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                g.SmoothingMode = SmoothingMode.None;
            }
        }

        Panel _toolbar;
        FluentButton _refreshBtn;
        CheckBox _autoRefreshChk;
        Label _filterLbl;
        TextBox _filterBox;
        Label _statusLbl;

        MoonTabs _tabs;
        TabPage _tabAdapters, _tabConnections, _tabPorts, _tabProcesses, _tabArp, _tabDns, _tabWifi, _tabScan;
        TabPage _tabTalkers, _tabMap;
        ThemedListView _lvTalkers;
        ConnectionMapControl _map;
        Label _talkersNote, _mapNote;
        FluentButton _adapterSettingsBtn, _adapterCopyBtn, _adapterPingBtn, _adapterRenewBtn;
        CheckBox _pauseChk;
        FluentButton _exportBtn;

        ThroughputChart _chart;
        ThemedListView _lvAdapters, _lvConnections, _lvPorts, _lvProcesses, _lvArp, _lvDns, _lvWifi, _lvScan;

        FluentButton _flushDnsBtn;
        FluentButton _scanWifiBtn;
        TextBox _subnetBox;
        Label _subnetLbl;
        FluentButton _startScanBtn;
        FluentButton _stopScanBtn;
        Label _scanStatusLbl;

        readonly System.Windows.Forms.Timer _timer;
        CancellationTokenSource _scanCts;
        bool _isScanning;

        public NetworkMonitorPanel()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;

            BuildUi();

            _timer = new System.Windows.Forms.Timer { Interval = 2000 };
            _timer.Tick += (s, e) =>
            {
                RefreshWidgets();
                if (!Visible || !IsHandleCreated || !_autoRefreshChk.Checked) return;
                RefreshActiveTab(true);
            };
            _timer.Start();

            ApplyTheme(ThemeManager.Current);
            // Warm up adapter delta baseline + load initial tab
            NetworkMonitor.GetNetworkAdapters();
            RefreshActiveTab(false);
        }

        // Deep link from Network > Toolbox (LAN Scanner / Wi-Fi
        // Analyzer / Connections buttons), menu, Overview and
        // playbooks: select one monitor section. Unknown/empty
        // targets keep the current section. Selecting fires
        // SelectedIndexChanged, which refreshes that section;
        // no scan starts by itself.
        internal void ShowSection(string section)
        {
            if (_tabs == null || string.IsNullOrEmpty(section)) return;
            TabPage page = null;
            switch (section)
            {
                case "adapters": page = _tabAdapters; break;
                case "connections": page = _tabConnections; break;
                case "ports": page = _tabPorts; break;
                case "processes": page = _tabProcesses; break;
                case "arp": page = _tabArp; break;
                case "dns": page = _tabDns; break;
                case "wifi": page = _tabWifi; break;
                case "lan": page = _tabScan; break;
                case "talkers": page = _tabTalkers; break;
                case "map": page = _tabMap; break;
            }
            if (page != null && _tabs.TabPages.Contains(page))
                _tabs.SelectedTab = page;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Dispose();
                }
                if (_scanCts != null)
                {
                    _scanCts.Cancel();
                    _scanCts.Dispose();
                    _scanCts = null;
                }
            }
            base.Dispose(disposing);
        }

        void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(Draw.SI(14), Draw.SI(10), Draw.SI(14), Draw.SI(10))
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // toolbar, never clips buttons
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // widgets (owner locked 2026-12-22)
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Controls.Add(root);

            // Top Toolbar
            _toolbar = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Draw.SI(10), Draw.SI(7), Draw.SI(10), Draw.SI(6)),
                BorderStyle = BorderStyle.FixedSingle
            };
            var barFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true // wrap, never clip at narrow width/DPI
            };

            _refreshBtn = MakeButton(L3("Refresh Now", "Làm mới ngay", "立即刷新"), 120, () => RefreshActiveTab(false));
            _autoRefreshChk = new CheckBox
            {
                Text = I18n.T("Live Auto-Refresh (2s)"),
                Checked = true,
                AutoSize = true,
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(12), Draw.SI(6), Draw.SI(12), 0)
            };
            _filterLbl = new Label
            {
                Text = I18n.T("Filter:"),
                AutoSize = true,
                Font = Typography.Get(9.5f, Typography.Weight.Semibold),
                Margin = new Padding(Draw.SI(6), Draw.SI(7), Draw.SI(4), 0)
            };
            _filterBox = new TextBox
            {
                Width = Draw.SI(185),
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(0, Draw.SI(4), Draw.SI(12), 0)
            };
            _filterBox.TextChanged += (s, e) => RefreshActiveTab(false);

            _statusLbl = new Label
            {
                Text = I18n.T("Ready"),
                AutoSize = true,
                Font = Typography.Get(9F, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(8), Draw.SI(7), 0, 0)
            };

            barFlow.Controls.AddRange(new Control[] { _refreshBtn, _autoRefreshChk, _filterLbl, _filterBox, _statusLbl });
            _toolbar.Controls.Add(barFlow);
            root.Controls.Add(_toolbar, 0, 0);

            // Tabs
            _tabs = new MoonTabs
            {
                Dock = DockStyle.Fill,
                Alignment = TabAlignment.Top,
                Font = Typography.Get(9.5f, Typography.Weight.Semibold),
                Margin = new Padding(0, Draw.SI(8), 0, 0)
            };

            _tabAdapters = BuildAdaptersTab();
            _tabConnections = BuildConnectionsTab();
            _tabPorts = BuildPortsTab();
            _tabProcesses = BuildProcessesTab();
            _tabArp = BuildArpTab();
            _tabDns = BuildDnsTab();
            _tabWifi = BuildWifiTab();
            _tabScan = BuildScanTab();
            _tabTalkers = BuildTalkersTab();
            _tabMap = BuildMapTab();

            _tabs.TabPages.AddRange(new[]
            {
                _tabAdapters, _tabConnections, _tabPorts, _tabProcesses,
                _tabTalkers, _tabMap, _tabArp, _tabDns, _tabWifi, _tabScan
            });
            _tabs.SelectedIndexChanged += (s, e) => RefreshActiveTab(false);
            root.Controls.Add(BuildWidgetStrip(), 0, 1);
            root.Controls.Add(_tabs, 0, 2);
        }


        Label _healthLbl, _alertLbl;
        Control BuildWidgetStrip()
        {
            var strip = new FlowLayoutPanel {
                Dock = DockStyle.Fill, AutoSize = true, WrapContents = true,
                Padding = new Padding(Draw.SI(10), Draw.SI(6), Draw.SI(10), Draw.SI(6)),
                BorderStyle = BorderStyle.FixedSingle
            };
            _healthLbl = new Label { AutoSize = true,
                Font = Typography.Get(10f, Typography.Weight.Semibold),
                Text = I18n.Pick("Internet health: checking...", "Sức khỏe internet: đang kiểm tra...") };
            _alertLbl = new Label { AutoSize = true,
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(16), 0, 0, 0) };
            var pause = _pauseChk = new CheckBox { AutoSize = true,
                Text = I18n.Pick("Pause", "Tạm dừng"),
                Margin = new Padding(Draw.SI(16), 0, 0, 0) };
            pause.CheckedChanged += (s2, e2) =>
            {
                if (pause.Checked) _timer.Stop(); else _timer.Start();
            };
            var interval = new ComboBox { Width = Draw.SI(80),
                DropDownStyle = ComboBoxStyle.DropDownList };
            interval.Items.AddRange(new object[] { "1s", "2s", "5s", "10s" });
            interval.SelectedIndex = 1;
            interval.SelectedIndexChanged += (s2, e2) =>
            {
                int[] ms = { 1000, 2000, 5000, 10000 };
                _timer.Interval = ms[interval.SelectedIndex];
            };
            var export = _exportBtn = MakeButton(I18n.Pick("Export snapshot", "Xuất snapshot"), 150, ExportSnapshot);
            strip.Controls.AddRange(new Control[] { _healthLbl, _alertLbl, pause, interval, export });
            return strip;
        }

        void PingLatency()
        {
            try {
                var ping = new System.Net.NetworkInformation.Ping();
                ping.PingCompleted += (snd, e) => {
                    // Do not assume the callback thread: marshal, and
                    // dispose the Ping (it was leaked every refresh).
                    PanelUi.Ui(this, () => {
                        try {
                            if (!IsDisposed && _healthLbl != null && !_healthLbl.IsDisposed && e.Reply != null &&
                                e.Reply.Status == System.Net.NetworkInformation.IPStatus.Success)
                                _healthLbl.Text += " · 1.1.1.1 " + e.Reply.RoundtripTime + " ms";
                        } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
                        finally { ping.Dispose(); }
                    });
                };
                ping.SendAsync("1.1.1.1", 1200, null);
            } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
        }
        void RefreshWidgets()
        {
            if (_healthLbl == null || _lvAdapters == null) return;
            int up = 0; string alert = string.Empty;
            foreach (ListViewItem item in _lvAdapters.Items)
            {
                string state = item.SubItems.Count > 1 ? item.SubItems[1].Text : string.Empty;
                string ip = item.SubItems.Count > 2 ? item.SubItems[2].Text : string.Empty;
                if (state.IndexOf("Up", StringComparison.OrdinalIgnoreCase) >= 0) up++;
                if (ip.StartsWith("169.254"))
                    alert = item.Text + I18n.Pick(": DHCP failed (169.254 address)",
                                                  ": DHCP thất bại (địa chỉ 169.254)");
            }
            _healthLbl.Text = I18n.Pick("Internet health: ", "Sức khỏe internet: ") +
                (up > 0 ? I18n.Pick("Online", "Trực tuyến") : I18n.Pick("Offline", "Ngoại tuyến")) +
                " (" + up + "/" + _lvAdapters.Items.Count + " adapters up)";
            _alertLbl.Text = alert.Length > 0
                ? I18n.Pick("Alert: ", "Cảnh báo: ") + alert
                : I18n.Pick("No alerts", "Không cảnh báo");
            PingLatency();
        }

        void ExportSnapshot()
        {
            try
            {
                string path = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "network-snapshot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("Adapter,State,IP,Gateway,Down,Up,TotalRX,TotalTX,LinkSpeed,MAC");
                foreach (ListViewItem item in _lvAdapters.Items)
                {
                    var cells = new System.Collections.Generic.List<string>();
                    foreach (ListViewItem.ListViewSubItem sub in item.SubItems)
                        cells.Add("\"" + (sub.Text ?? string.Empty).Replace("\"", "\"\"") + "\"");
                    sb.AppendLine(string.Join(",", cells));
                }
                System.IO.File.WriteAllText(path, sb.ToString());
                _statusLbl.Text = I18n.Pick("Snapshot saved: ", "Đã lưu snapshot: ") + path;
            }
            catch (Exception ex) { _statusLbl.Text = ex.Message; }
        }

        TabPage BuildAdaptersTab()
        {
            var page = new TabPage(I18n.T("Adapters"));
            var split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            split.RowCount = 3;
            split.RowStyles.Add(new RowStyle(SizeType.Absolute, Draw.SI(135)));
            split.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _chart = new ThroughputChart { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, Draw.SI(8)) };
            _lvAdapters = CreateListView(
                new[] { "Adapter", "Status", "IP Address (IPv4/IPv6)", "Gateway", "Down Rate", "Up Rate", "Total RX", "Total TX", "Link Speed", "MAC" },
                new[] { 150, 75, 125, 115, 95, 95, 90, 90, 90, 130 });

            // Adapter actions on the selected row (2026-12-23):
            // safe/read-only first; DHCP renew is the only change
            // and asks first. No disable/enable (can strand remote
            // sessions) - that stays in Windows adapter settings.
            var adapterBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            _adapterSettingsBtn = MakeButton(L3("Adapter settings", "Cài đặt adapter", "适配器设置"), 160, OpenAdapterSettings);
            _adapterCopyBtn = MakeButton(L3("Copy adapter info", "Sao chép thông tin adapter", "复制适配器信息"), 180, CopyAdapterInfo);
            _adapterPingBtn = MakeButton(L3("Ping gateway", "Ping gateway", "Ping 网关"), 130, PingGateway);
            _adapterRenewBtn = MakeButton(L3("Renew DHCP…", "Gia hạn DHCP…", "续订 DHCP…"), 140, RenewDhcp);
            adapterBar.Controls.AddRange(new Control[]
                { _adapterSettingsBtn, _adapterCopyBtn, _adapterPingBtn, _adapterRenewBtn });

            split.Controls.Add(_chart, 0, 0);
            split.Controls.Add(adapterBar, 0, 1);
            split.Controls.Add(_lvAdapters, 0, 2);
            page.Controls.Add(split);
            return page;
        }

        TabPage BuildConnectionsTab()
        {
            var page = new TabPage(I18n.T("Connections"));
            _lvConnections = CreateListView(
                new[] { "Proto", "Local Endpoint", "Remote Endpoint", "State", "PID", "Process Name" },
                new[] { 70, 190, 190, 120, 80, 210 });
            page.Controls.Add(_lvConnections);
            return page;
        }

        TabPage BuildPortsTab()
        {
            var page = new TabPage(I18n.T("Ports"));
            _lvPorts = CreateListView(
                new[] { "Port", "Protocol", "Bind Address", "State", "PID", "Process Name" },
                new[] { 85, 85, 175, 110, 85, 240 });
            page.Controls.Add(_lvPorts);
            return page;
        }

        TabPage BuildProcessesTab()
        {
            var page = new TabPage(I18n.T("Processes"));
            _lvProcesses = CreateListView(
                new[] { "Process Name", "PID", "Established TCP", "Listening TCP", "UDP Endpoints", "Total Sockets", "RAM (MB)" },
                new[] { 210, 80, 125, 120, 120, 115, 100 });
            page.Controls.Add(_lvProcesses);
            return page;
        }

        TabPage BuildTalkersTab()
        {
            var page = new TabPage(L3("Top Talkers", "Nhiều kết nối nhất", "连接最多"));
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _talkersNote = new Label
            {
                AutoSize = true,
                Font = Typography.Get(9f, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(4), Draw.SI(4), Draw.SI(4), Draw.SI(6)),
                Text = TalkersNoteText()
            };
            _lvTalkers = CreateListView(
                new[] { "#", "Process Name", "PID", "Established TCP", "Listening TCP",
                        "UDP Endpoints", "Total Sockets", "Share", "RAM (MB)" },
                new[] { 45, 210, 80, 125, 120, 120, 115, 90, 100 });
            layout.Controls.Add(_talkersNote, 0, 0);
            layout.Controls.Add(_lvTalkers, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        static string TalkersNoteText()
        {
            return L3("Ranked by socket count. Per-process bytes/bandwidth are not exposed to this app, so no bandwidth ranking is invented.",
                      "Xếp theo số socket. Byte/băng thông theo tiến trình không được công khai cho ứng dụng này, nên không bịa xếp hạng băng thông.",
                      "按套接字数量排名。Windows 未向本应用公开每进程字节/带宽，因此不编造带宽排名。");
        }

        TabPage BuildMapTab()
        {
            var page = new TabPage(L3("Connection Map", "Bản đồ kết nối", "连接图"));
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _mapNote = new Label
            {
                AutoSize = true,
                Font = Typography.Get(9f, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(4), Draw.SI(4), Draw.SI(4), Draw.SI(6)),
                Text = MapNoteText()
            };
            _map = new ConnectionMapControl { Dock = DockStyle.Fill };
            layout.Controls.Add(_mapNote, 0, 0);
            layout.Controls.Add(_map, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        static string MapNoteText()
        {
            return L3("Top remote endpoints by connection count (process + remote host). Counts only - not bandwidth, not geolocation.",
                      "Đầu xa nhiều kết nối nhất (tiến trình + máy xa). Chỉ là số lượng - không phải băng thông, không phải vị trí địa lý.",
                      "按连接数排序的远程端点（进程 + 远程主机）。仅为数量 - 不是带宽，也不是地理位置。");
        }

        TabPage BuildArpTab()
        {
            var page = new TabPage("ARP");
            _lvArp = CreateListView(
                new[] { "IPv4 Address", "MAC Address", "Vendor (OUI)", "Type", "Interface Idx" },
                new[] { 160, 170, 230, 110, 110 });
            page.Controls.Add(_lvArp);
            return page;
        }

        TabPage BuildDnsTab()
        {
            var page = new TabPage("DNS");
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // toolbar auto-height, never clipped
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var dnsBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            _flushDnsBtn = MakeButton("Flush DNS Cache", 150, () =>
            {
                bool ok = NetworkMonitor.FlushDnsCache();
                FluentMessageBox.Show(this,
                    ok ? "Windows DNS resolver cache flushed successfully." : "Failed to flush DNS cache.",
                    "DNS Cache", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                LoadDnsTab();
            });
            dnsBar.Controls.Add(_flushDnsBtn);

            _lvDns = CreateListView(
                new[] { "Record Name", "Type", "TTL (sec)", "Target / Data" },
                new[] { 290, 110, 100, 310 });

            layout.Controls.Add(dnsBar, 0, 0);
            layout.Controls.Add(_lvDns, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        TabPage BuildWifiTab()
        {
            var page = new TabPage("Wi-Fi");
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // toolbar auto-height, never clipped
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var wifiBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            _scanWifiBtn = MakeButton("Scan Wi-Fi Networks", 170, () => LoadWifiTab());
            wifiBar.Controls.Add(_scanWifiBtn);

            _lvWifi = CreateListView(
                new[] { "SSID", "Signal", "Channel", "Radio Type", "Authentication", "Primary BSSID", "AP Count" },
                new[] { 210, 90, 85, 110, 150, 160, 85 });

            layout.Controls.Add(wifiBar, 0, 0);
            layout.Controls.Add(_lvWifi, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        TabPage BuildScanTab()
        {
            var page = new TabPage(I18n.T("Scan"));
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0, Draw.SI(6), 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // toolbar auto-height, never clipped
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var scanBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };
            _subnetLbl = new Label
            {
                Text = I18n.T("Subnet Prefix (/24):"),
                AutoSize = true,
                Font = Typography.Get(9.5f, Typography.Weight.Semibold),
                Margin = new Padding(0, Draw.SI(7), Draw.SI(6), 0)
            };
            _subnetBox = new TextBox
            {
                Text = NetworkScanner.DetectLocalSubnetPrefix(),
                Width = Draw.SI(130),
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(0, Draw.SI(4), Draw.SI(10), 0)
            };
            _startScanBtn = MakeButton("Scan Subnet (1-254)", 165, () => FireAndForget(StartSubnetScanAsync()));
            _stopScanBtn = MakeButton("Cancel", 90, () => CancelSubnetScan());
            _stopScanBtn.Enabled = false;

            _scanStatusLbl = new Label
            {
                Text = I18n.T("Click 'Scan Subnet' to discover active hosts on your LAN."),
                AutoSize = true,
                Font = Typography.Get(9F, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(10), Draw.SI(7), 0, 0)
            };

            scanBar.Controls.AddRange(new Control[] { _subnetLbl, _subnetBox, _startScanBtn, _stopScanBtn, _scanStatusLbl });

            _lvScan = CreateListView(
                new[] { "IPv4 Address", "Latency", "MAC Address", "Vendor (OUI)", "Hostname" },
                new[] { 150, 95, 165, 210, 260 });

            layout.Controls.Add(scanBar, 0, 0);
            layout.Controls.Add(_lvScan, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        FluentButton MakeButton(string text, int width, Action onClick)
        {
            Font font = Typography.Get(10f, Typography.Weight.Semibold);
            Size size = PanelUi.MeasuredButtonSize(text, font, width, 34);
            var btn = new FluentButton
            {
                Text = text,
                Width = size.Width,
                Height = size.Height,
                Font = font,
                Margin = new Padding(0, 0, Draw.SI(6), Draw.SI(4))
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        ThemedListView CreateListView(string[] headers, int[] widths)
        {
            var lv = new ThemedListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                HideSelection = false,
                OwnerDraw = true,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Typography.Get(9F, Typography.Weight.Regular)
            };

            for (int i = 0; i < headers.Length; i++)
            {
                lv.Columns.Add(headers[i], Draw.SI(widths[i]));
            }

            lv.DrawColumnHeader += ListView_DrawColumnHeader;
            lv.DrawItem += (s, e) => { };
            lv.DrawSubItem += ListView_DrawSubItem;
            return lv;
        }

        void ListView_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            Palette p = ThemeManager.Current;
            using (SolidBrush bg = new SolidBrush(p.Layer2))
            using (Pen line = new Pen(p.Stroke))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
                e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
            }

            Rectangle r = new Rectangle(e.Bounds.X + Draw.SI(8), e.Bounds.Y, Math.Max(0, e.Bounds.Width - Draw.SI(10)), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Typography.Get(9F, Typography.Weight.Semibold), r, p.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void ListView_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Color bgCol = e.Item.Selected ? p.Selection : (e.ItemIndex % 2 == 0 ? p.Layer1 : p.WindowBg);
            using (SolidBrush bg = new SolidBrush(bgCol))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            Color fg = p.TextPrimary;
            string cell = e.SubItem.Text ?? string.Empty;

            if (string.Equals(cell, "Up", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cell, "Established", StringComparison.OrdinalIgnoreCase))
            {
                fg = ThemeManager.Current.Success;
            }
            else if (string.Equals(cell, "Down", StringComparison.OrdinalIgnoreCase))
            {
                fg = p.TextSecondary;
            }
            else if (string.Equals(cell, "Listen", StringComparison.OrdinalIgnoreCase))
            {
                fg = p.AccentText;
            }

            Rectangle r = new Rectangle(e.Bounds.X + Draw.SI(8), e.Bounds.Y, Math.Max(0, e.Bounds.Width - Draw.SI(10)), e.Bounds.Height);
            Font f = e.ColumnIndex == 0 ? Typography.Get(9F, Typography.Weight.Semibold) : Typography.Get(9F, Typography.Weight.Regular);
            TextRenderer.DrawText(e.Graphics, cell, f, r, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void RefreshActiveTab(bool fromTimer)
        {
            TabPage page = _tabs.SelectedTab;
            if (page == _tabAdapters) LoadAdaptersTab();
            else if (page == _tabConnections) LoadConnectionsTab();
            else if (page == _tabPorts) LoadPortsTab();
            else if (page == _tabProcesses) LoadProcessesTab();
            else if (page == _tabTalkers) LoadTalkersTab();
            else if (page == _tabMap) LoadMapTab();
            else if (page == _tabArp) { if (!fromTimer) LoadArpTab(); }
            else if (page == _tabDns) { if (!fromTimer) LoadDnsTab(); }
            else if (page == _tabWifi) { if (!fromTimer) LoadWifiTab(); }
            // Subnet scan is user-triggered only.
        }

        bool MatchesFilter(params string[] values)
        {
            string f = (_filterBox.Text ?? string.Empty).Trim();
            if (f.Length == 0) return true;
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i]) && values[i].IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        void LoadAdaptersTab()
        {
            var adapters = NetworkMonitor.GetNetworkAdapters();
            double totalRx = 0;
            double totalTx = 0;
            string keepAdapter = _lvAdapters.SelectedItems.Count == 1
                ? _lvAdapters.SelectedItems[0].Text : null;

            _lvAdapters.BeginUpdate();
            _lvAdapters.Items.Clear();

            foreach (var a in adapters)
            {
                if (string.Equals(a.Status, "Up", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(a.Type, "Loopback", StringComparison.OrdinalIgnoreCase))
                {
                    totalRx += a.DownloadKBps;
                    totalTx += a.UploadKBps;
                }

                string ip = a.IPv4Addresses.Count + a.IPv6Addresses.Count > 0
                    ? string.Join(", ", a.IPv4Addresses.Concat(a.IPv6Addresses).ToArray()) : "-";
                string gw = a.Gateways.Count > 0 ? string.Join(", ", a.Gateways) : "-";
                if (!MatchesFilter(a.Name, a.Description, a.Status, ip, a.MacAddress)) continue;

                var item = new ListViewItem(a.Name);
                item.SubItems.Add(a.Status);
                item.SubItems.Add(ip);
                item.SubItems.Add(gw);
                item.SubItems.Add(FormatRate(a.DownloadKBps));
                item.SubItems.Add(FormatRate(a.UploadKBps));
                item.SubItems.Add(FormatBytes(a.BytesReceived));
                item.SubItems.Add(FormatBytes(a.BytesSent));
                item.SubItems.Add(a.Speed > 0 ? ((a.Speed / 1000000) + " Mbps") : "-");
                item.SubItems.Add(string.IsNullOrEmpty(a.MacAddress) ? "-" : a.MacAddress);
                item.Tag = a;
                _lvAdapters.Items.Add(item);
                if (keepAdapter != null && a.Name == keepAdapter) item.Selected = true;
            }

            _lvAdapters.EndUpdate();
            _chart.PushSample(totalRx, totalTx);
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "Adapters: {0}  |  Updated {1:HH:mm:ss}", _lvAdapters.Items.Count, DateTime.Now);
        }

        void LoadConnectionsTab()
        {
            var conns = NetworkMonitor.GetActiveTcpConnections();
            conns.AddRange(NetworkMonitor.GetActiveUdpListeners());

            _lvConnections.BeginUpdate();
            _lvConnections.Items.Clear();

            foreach (var c in conns)
            {
                string pidStr = c.ProcessId.ToString(CultureInfo.InvariantCulture);
                if (!MatchesFilter(c.Protocol, c.LocalEndPoint, c.RemoteEndPoint, c.State, pidStr, c.ProcessName))
                    continue;

                var item = new ListViewItem(c.Protocol);
                item.SubItems.Add(c.LocalEndPoint);
                item.SubItems.Add(c.RemoteEndPoint);
                item.SubItems.Add(c.State);
                item.SubItems.Add(pidStr);
                item.SubItems.Add(c.ProcessName);
                _lvConnections.Items.Add(item);
            }

            _lvConnections.EndUpdate();
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "Connections: {0}  |  Updated {1:HH:mm:ss}", _lvConnections.Items.Count, DateTime.Now);
        }

        void LoadPortsTab()
        {
            var ports = NetworkMonitor.GetListeningPorts();

            _lvPorts.BeginUpdate();
            _lvPorts.Items.Clear();

            foreach (var p in ports)
            {
                string portStr = p.Port.ToString(CultureInfo.InvariantCulture);
                string pidStr = p.ProcessId.ToString(CultureInfo.InvariantCulture);
                if (!MatchesFilter(portStr, p.Protocol, p.Address, pidStr, p.ProcessName))
                    continue;

                var item = new ListViewItem(portStr);
                item.SubItems.Add(p.Protocol);
                item.SubItems.Add(p.Address);
                item.SubItems.Add(p.State);
                item.SubItems.Add(pidStr);
                item.SubItems.Add(p.ProcessName);
                _lvPorts.Items.Add(item);
            }

            _lvPorts.EndUpdate();
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "Listening Ports: {0}  |  Updated {1:HH:mm:ss}", _lvPorts.Items.Count, DateTime.Now);
        }

        void LoadProcessesTab()
        {
            var list = NetworkMonitor.GetProcessNetworkActivity();

            _lvProcesses.BeginUpdate();
            _lvProcesses.Items.Clear();

            foreach (var proc in list)
            {
                string pidStr = proc.ProcessId.ToString(CultureInfo.InvariantCulture);
                if (!MatchesFilter(proc.ProcessName, pidStr)) continue;

                var item = new ListViewItem(proc.ProcessName);
                item.SubItems.Add(pidStr);
                item.SubItems.Add(proc.EstablishedTcpCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.ListeningTcpCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.UdpEndpointCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.TotalSockets.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.WorkingSetMB.ToString(CultureInfo.InvariantCulture) + " MB");
                _lvProcesses.Items.Add(item);
            }

            _lvProcesses.EndUpdate();
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "Active Network Processes: {0}", _lvProcesses.Items.Count);
        }

        void LoadTalkersTab()
        {
            var list = NetworkMonitor.GetProcessNetworkActivity();
            list.Sort((x, y) => y.TotalSockets.CompareTo(x.TotalSockets));
            int total = 0;
            foreach (var proc in list) total += proc.TotalSockets;
            _lvTalkers.BeginUpdate();
            _lvTalkers.Items.Clear();
            int rank = 0;
            foreach (var proc in list)
            {
                string pidStr = proc.ProcessId.ToString(CultureInfo.InvariantCulture);
                if (!MatchesFilter(proc.ProcessName, pidStr)) continue;
                rank++;
                var item = new ListViewItem(rank.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.ProcessName);
                item.SubItems.Add(pidStr);
                item.SubItems.Add(proc.EstablishedTcpCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.ListeningTcpCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.UdpEndpointCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(proc.TotalSockets.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(total > 0
                    ? (100.0 * proc.TotalSockets / total).ToString("0.0", CultureInfo.InvariantCulture) + "%"
                    : "-");
                item.SubItems.Add(proc.WorkingSetMB.ToString(CultureInfo.InvariantCulture) + " MB");
                _lvTalkers.Items.Add(item);
                if (rank >= 25) break; // top talkers, not a full catalog
            }
            _lvTalkers.EndUpdate();
            _statusLbl.Text = L3("Top talkers by sockets: ", "Nhiều socket nhất: ", "套接字最多：") +
                _lvTalkers.Items.Count + "  |  " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        void LoadMapTab()
        {
            var conns = NetworkMonitor.GetActiveTcpConnections();
            conns.AddRange(NetworkMonitor.GetActiveUdpListeners());
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in conns)
            {
                string remote = string.IsNullOrEmpty(c.RemoteAddress) ? c.RemoteEndPoint : c.RemoteAddress;
                if (string.IsNullOrEmpty(remote) || remote == "*" || remote == "0.0.0.0" || remote == "::")
                    continue;
                if (!MatchesFilter(c.ProcessName, remote)) continue;
                string key = (string.IsNullOrEmpty(c.ProcessName) ? "?" : c.ProcessName) + " -> " + remote;
                int n; counts.TryGetValue(key, out n); counts[key] = n + 1;
            }
            var nodes = new List<KeyValuePair<string, int>>(counts);
            nodes.Sort((x, y) => y.Value.CompareTo(x.Value));
            if (nodes.Count > 12) nodes.RemoveRange(12, nodes.Count - 12);
            _map.Nodes = nodes;
            _map.EmptyText = L3("No remote connections to map yet. Open Connections or wait for auto-refresh.",
                                "Chưa có kết nối xa để vẽ. Mở Kết nối hoặc chờ tự làm mới.",
                                "尚无远程连接可绘制。打开连接或等待自动刷新。");
            _map.Invalidate();
            _statusLbl.Text = L3("Connection map nodes: ", "Nút bản đồ kết nối: ", "连接图节点：") +
                nodes.Count + "  |  " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        NetworkMonitor.NetworkAdapterInfo SelectedAdapter()
        {
            if (_lvAdapters == null || _lvAdapters.SelectedItems.Count != 1) return null;
            return _lvAdapters.SelectedItems[0].Tag as NetworkMonitor.NetworkAdapterInfo;
        }

        bool RequireAdapter(out NetworkMonitor.NetworkAdapterInfo adapter)
        {
            adapter = SelectedAdapter();
            if (adapter != null) return true;
            _statusLbl.Text = L3("Select an adapter first.", "Chọn một adapter trước.", "请先选择一个适配器。");
            return false;
        }

        void OpenAdapterSettings()
        {
            try
            {
                using (System.Diagnostics.Process.Start("ncpa.cpl")) { }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitorPanel.OpenAdapterSettings", ex.Message, ex.StackTrace);
                _statusLbl.Text = ex.Message;
            }
        }

        void CopyAdapterInfo()
        {
            NetworkMonitor.NetworkAdapterInfo a;
            if (!RequireAdapter(out a)) return;
            string text = a.Name + "\r\n" + a.Description + "\r\n" +
                "Status: " + a.Status + "  Type: " + a.Type + "\r\n" +
                "IPv4: " + string.Join(", ", a.IPv4Addresses.ToArray()) + "\r\n" +
                "IPv6: " + string.Join(", ", a.IPv6Addresses.ToArray()) + "\r\n" +
                "Gateway: " + string.Join(", ", a.Gateways.ToArray()) + "\r\n" +
                "DNS: " + string.Join(", ", a.DnsServers.ToArray()) + "\r\n" +
                "MAC: " + a.MacAddress;
            try
            {
                Clipboard.SetText(text);
                _statusLbl.Text = L3("Adapter info copied: ", "Đã sao chép thông tin adapter: ", "已复制适配器信息：") + a.Name;
            }
            catch (Exception ex) { _statusLbl.Text = ex.Message; }
        }

        void PingGateway()
        {
            NetworkMonitor.NetworkAdapterInfo a;
            if (!RequireAdapter(out a)) return;
            string gateway = a.Gateways.Count > 0 ? a.Gateways[0] : null;
            if (string.IsNullOrEmpty(gateway))
            {
                _statusLbl.Text = L3("No gateway on this adapter.", "Adapter này không có gateway.", "此适配器没有网关。");
                return;
            }
            _statusLbl.Text = L3("Pinging gateway ", "Đang ping gateway ", "正在 ping 网关 ") + gateway + "...";
            try
            {
                var ping = new System.Net.NetworkInformation.Ping();
                ping.PingCompleted += (snd, e) =>
                {
                  PanelUi.Ui(this, () =>
                  {
                    try
                    {
                        if (IsDisposed || _statusLbl == null || _statusLbl.IsDisposed) return;
                        _statusLbl.Text = e.Reply != null &&
                            e.Reply.Status == System.Net.NetworkInformation.IPStatus.Success
                            ? L3("Gateway ", "Gateway ", "网关 ") + gateway + ": " + e.Reply.RoundtripTime + " ms"
                            : L3("Gateway ", "Gateway ", "网关 ") + gateway + ": " +
                              (e.Reply != null ? e.Reply.Status.ToString() : "no reply");
                    }
                    catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
                    finally { ping.Dispose(); }
                  });
                };
                ping.SendAsync(gateway, 2000, null);
            }
            catch (Exception ex) { _statusLbl.Text = ex.Message; }
        }

        void RenewDhcp()
        {
            NetworkMonitor.NetworkAdapterInfo a;
            if (!RequireAdapter(out a)) return;
            DialogResult confirm = FluentMessageBox.Show(this,
                L3("Renew the DHCP lease for '", "Gia hạn DHCP cho '", "续订 '") + a.Name +
                L3("'? The connection will drop briefly. This needs administrator rights and only works on DHCP adapters.",
                   "'? Kết nối sẽ ngắt ngắn. Cần quyền quản trị và chỉ áp dụng adapter dùng DHCP.",
                   "' 的 DHCP 租约？连接会短暂中断。需要管理员权限，且仅适用于 DHCP 适配器。"),
                L3("Renew DHCP", "Gia hạn DHCP", "续订 DHCP"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;
            _adapterRenewBtn.Enabled = false;
            _statusLbl.Text = L3("Renewing DHCP for ", "Đang gia hạn DHCP cho ", "正在续订 DHCP：") + a.Name + "...";
            string name = a.Name;
            System.Threading.Tasks.Task.Run(() =>
            {
                string output;
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo("ipconfig", "/renew \"" + name + "\"")
                    {
                        UseShellExecute = false, RedirectStandardOutput = true,
                        RedirectStandardError = true, CreateNoWindow = true
                    };
                    using (var proc = System.Diagnostics.Process.Start(psi))
                    {
                        output = proc.StandardOutput.ReadToEnd() + proc.StandardError.ReadToEnd();
                        proc.WaitForExit(30000);
                    }
                }
                catch (Exception ex) { output = ex.Message; }
                PanelUi.Ui(this, () =>
                {
                    _adapterRenewBtn.Enabled = true;
                    bool ok = output.IndexOf("successfully", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              output.IndexOf("IPv4", StringComparison.OrdinalIgnoreCase) >= 0;
                    _statusLbl.Text = ok
                        ? L3("DHCP renew finished for ", "Đã gia hạn DHCP cho ", "DHCP 续订完成：") + name
                        : L3("DHCP renew may have failed (admin/DHCP?): ", "Gia hạn DHCP có thể đã thất bại (quyền quản trị/DHCP?): ", "DHCP 续订可能失败（管理员/DHCP？）：") + name;
                    Logger.LogError("NetworkMonitorPanel.RenewDhcp", name + ": " + output.Trim(), string.Empty);
                    LoadAdaptersTab();
                });
            });
        }

        void LoadArpTab()
        {
            var arp = NetworkMonitor.GetArpTable();

            _lvArp.BeginUpdate();
            _lvArp.Items.Clear();

            foreach (var a in arp)
            {
                if (!MatchesFilter(a.IPAddress, a.MacAddress, a.Vendor, a.EntryType)) continue;

                var item = new ListViewItem(a.IPAddress);
                item.SubItems.Add(a.MacAddress);
                item.SubItems.Add(a.Vendor ?? "Unknown");
                item.SubItems.Add(a.EntryType ?? "Dynamic");
                item.SubItems.Add(a.InterfaceIndex.ToString(CultureInfo.InvariantCulture));
                _lvArp.Items.Add(item);
            }

            _lvArp.EndUpdate();
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "ARP Entries: {0}", _lvArp.Items.Count);
        }

        void LoadDnsTab()
        {
            var dns = NetworkMonitor.GetDnsCache();

            _lvDns.BeginUpdate();
            _lvDns.Items.Clear();

            foreach (var d in dns)
            {
                if (!MatchesFilter(d.RecordName, d.RecordType, d.DataValue)) continue;

                var item = new ListViewItem(d.RecordName);
                item.SubItems.Add(string.IsNullOrEmpty(d.RecordType) ? "-" : d.RecordType);
                item.SubItems.Add(d.TTL.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(string.IsNullOrEmpty(d.DataValue) ? "-" : d.DataValue);
                _lvDns.Items.Add(item);
            }

            _lvDns.EndUpdate();
            _statusLbl.Text = string.Format(CultureInfo.InvariantCulture, "Cached DNS Records: {0}", _lvDns.Items.Count);
        }

        void LoadWifiTab()
        {
            string msg;
            var wifi = NetworkMonitor.GetWirelessNetworks(out msg);

            _lvWifi.BeginUpdate();
            _lvWifi.Items.Clear();

            foreach (var w in wifi)
            {
                if (!MatchesFilter(w.Ssid, w.PrimaryBssid, w.Security, w.RadioType)) continue;

                var item = new ListViewItem(w.Ssid);
                item.SubItems.Add(w.SignalPercent + "%");
                item.SubItems.Add(w.Channel);
                item.SubItems.Add(w.RadioType);
                item.SubItems.Add(w.Security);
                item.SubItems.Add(string.IsNullOrEmpty(w.PrimaryBssid) ? "-" : w.PrimaryBssid);
                item.SubItems.Add(w.BssidCount.ToString(CultureInfo.InvariantCulture));
                _lvWifi.Items.Add(item);
            }

            _lvWifi.EndUpdate();
            _statusLbl.Text = msg;
        }

        static void FireAndForget(Task task)
        {
            if (task == null) return;
            task.ContinueWith(t => AppLog.Error("NetworkMonitor.StartSubnetScanAsync",
                t.Exception.GetBaseException()), TaskContinuationOptions.OnlyOnFaulted);
        }

        async Task StartSubnetScanAsync()
        {
            if (_isScanning) return;
            _isScanning = true;
            _startScanBtn.Enabled = false;
            _stopScanBtn.Enabled = true;
            _lvScan.Items.Clear();

            if (_scanCts != null) _scanCts.Dispose();
            _scanCts = new CancellationTokenSource();

            string prefix = _subnetBox.Text.Trim();
            _scanStatusLbl.Text = I18n.Pick("Scanning ", "Đang quét ") + prefix + "1-254 (ICMP + ARP + Reverse DNS)...";

            try
            {
                var devices = await NetworkScanner.ScanLocalSubnetAsync(prefix, 450, _scanCts.Token);
                if (IsDisposed) return;

                // One native AddRange insert for up to 254 rows,
                // not a per-row Items.Add (handle/paint budget).
                // VirtualMode is NOT used: selection/columns
                // semantics would make that a redesign.
                var scanItems = new List<ListViewItem>(devices.Count);
                foreach (var d in devices)
                {
                    var item = new ListViewItem(d.IPAddress);
                    item.SubItems.Add(d.ResponseTimeMs + " ms");
                    item.SubItems.Add(d.MacAddress ?? "-");
                    item.SubItems.Add(d.Manufacturer ?? "Unknown");
                    item.SubItems.Add(d.Hostname ?? "-");
                    scanItems.Add(item);
                }
                _lvScan.BeginUpdate();
                try
                {
                    _lvScan.Items.Clear();
                    _lvScan.Items.AddRange(scanItems.ToArray());
                }
                finally { _lvScan.EndUpdate(); }

                if (_scanCts.IsCancellationRequested)
                {
                    _scanStatusLbl.Text = "Scan cancelled - partial results below (" + devices.Count + " host(s) found before cancel; unscanned hosts are unknown, not offline).";
                }
                else
                {
                    // Batch E item 16: persist finished scans to local history
                    // (Network > Toolbox > Tools > Scan History).
                    // RecordScan never throws into
                    // the scanner; a save failure only changes this status.
                    bool saved = NetworkExtrasHelper.RecordScan(prefix, devices);
                    _scanStatusLbl.Text = string.Format(CultureInfo.InvariantCulture,
                        "Scan complete: {0} active host(s) found.{1}", devices.Count,
                        saved ? " Saved to scan history (Network > Toolbox > Tools > Scan History)."
                              : " (Scan history could not be saved; see log.)");
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _scanStatusLbl.Text = I18n.Pick("Scan error: ", "Lỗi quét: ") + ex.Message;
            }
            finally
            {
                if (!IsDisposed)
                {
                    _isScanning = false;
                    _startScanBtn.Enabled = true;
                    _stopScanBtn.Enabled = false;
                }
            }
        }

        void CancelSubnetScan()
        {
            if (_scanCts != null && !_scanCts.IsCancellationRequested)
            {
                _scanCts.Cancel();
                _scanStatusLbl.Text = I18n.T("Cancelling scan...");
            }
        }

        static string FormatRate(double kbps)
        {
            if (kbps >= 1024.0)
                return (kbps / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) + " MB/s";
            return kbps.ToString("0.0", CultureInfo.InvariantCulture) + " KB/s";
        }

        static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L)
                return (bytes / 1073741824.0).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
            if (bytes >= 1048576L)
                return (bytes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            if (bytes >= 1024L)
                return (bytes / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = palette.WindowBg;
            ForeColor = palette.TextPrimary;

            _toolbar.BackColor = palette.Layer1;
            _autoRefreshChk.ForeColor = palette.TextPrimary;
            _filterLbl.ForeColor = palette.TextPrimary;
            _filterBox.BackColor = palette.InputFill;
            _filterBox.ForeColor = palette.TextPrimary;
            _statusLbl.ForeColor = palette.TextSecondary;

            _subnetLbl.ForeColor = palette.TextPrimary;
            _subnetBox.BackColor = palette.InputFill;
            _subnetBox.ForeColor = palette.TextPrimary;
            _scanStatusLbl.ForeColor = palette.TextSecondary;

            _tabs.ApplyTheme(palette);
            foreach (TabPage tp in new[] { _tabAdapters, _tabConnections, _tabPorts, _tabProcesses, _tabTalkers, _tabMap, _tabArp, _tabDns, _tabWifi, _tabScan })
            {
                tp.BackColor = palette.WindowBg;
                tp.ForeColor = palette.TextPrimary;
            }

            foreach (var lv in new[] { _lvAdapters, _lvConnections, _lvPorts, _lvProcesses, _lvTalkers, _lvArp, _lvDns, _lvWifi, _lvScan })
            {
                lv.BackColor = palette.Layer1;
                lv.ForeColor = palette.TextPrimary;
                ThemeManager.ThemeScrollbars(lv);
                lv.Invalidate();
            }

            foreach (var btn in new[] { _refreshBtn, _flushDnsBtn, _scanWifiBtn, _startScanBtn, _stopScanBtn,
                                        _adapterSettingsBtn, _adapterCopyBtn, _adapterPingBtn, _adapterRenewBtn, _exportBtn })
            {
                if (btn == null) continue;
                btn.ApplyTheme(palette);
            }

            if (_talkersNote != null) _talkersNote.ForeColor = palette.TextSecondary;
            if (_mapNote != null) _mapNote.ForeColor = palette.TextSecondary;
            if (_pauseChk != null) _pauseChk.ForeColor = palette.TextPrimary;
            if (_map != null) _map.Invalidate();
            _chart.Invalidate();
            Invalidate();
        }
        internal void RefreshLanguage()
        {
            // Was widgets-only: tab/button/header captions stayed in
            // the old language. Re-text everything this panel owns;
            // data rows reload on the next refresh tick.
            try
            {
                _tabAdapters.Text = I18n.T("Adapters");
                _tabConnections.Text = I18n.T("Connections");
                _tabPorts.Text = I18n.T("Ports");
                _tabProcesses.Text = I18n.T("Processes");
                _tabTalkers.Text = L3("Top Talkers", "Nhiều kết nối nhất", "连接最多");
                _tabMap.Text = L3("Connection Map", "Bản đồ kết nối", "连接图");
                _tabScan.Text = I18n.T("Scan");
                Retext(_refreshBtn, L3("Refresh Now", "Làm mới ngay", "立即刷新"), 120);
                _autoRefreshChk.Text = I18n.T("Live Auto-Refresh (2s)");
                _filterLbl.Text = I18n.T("Filter:");
                if (_pauseChk != null) _pauseChk.Text = L3("Pause", "Tạm dừng", "暂停");
                Retext(_exportBtn, L3("Export snapshot", "Xuất snapshot", "导出快照"), 150);
                Retext(_adapterSettingsBtn, L3("Adapter settings", "Cài đặt adapter", "适配器设置"), 160);
                Retext(_adapterCopyBtn, L3("Copy adapter info", "Sao chép thông tin adapter", "复制适配器信息"), 180);
                Retext(_adapterPingBtn, L3("Ping gateway", "Ping gateway", "Ping 网关"), 130);
                Retext(_adapterRenewBtn, L3("Renew DHCP…", "Gia hạn DHCP…", "续订 DHCP…"), 140);
                Retext(_flushDnsBtn, L3("Flush DNS Cache", "Xóa bộ nhớ đệm DNS", "清除 DNS 缓存"), 150);
                Retext(_scanWifiBtn, L3("Scan Wi-Fi Networks", "Quét mạng Wi-Fi", "扫描 Wi-Fi 网络"), 170);
                Retext(_startScanBtn, L3("Scan Subnet (1-254)", "Quét mạng con (1-254)", "扫描子网 (1-254)"), 165);
                Retext(_stopScanBtn, I18n.T("Cancel"), 90);
                if (_talkersNote != null) _talkersNote.Text = TalkersNoteText();
                if (_mapNote != null) _mapNote.Text = MapNoteText();
                _chart.AdapterTitle = L3("All Active Adapters", "Mọi adapter đang hoạt động", "所有活动适配器");
                _chart.Invalidate();
                if (_map != null) _map.Invalidate();
                RefreshWidgets();
                RefreshActiveTab(true); // timer-mode: no Wi-Fi/DNS/ARP rescan on language switch
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitorPanel.RefreshLanguage", ex.Message, ex.StackTrace);
            }
        }

        static void Retext(FluentButton btn, string text, int minWidth)
        {
            if (btn == null) return;
            btn.Text = text;
            Size size = PanelUi.MeasuredButtonSize(text, btn.Font, minWidth, 34);
            btn.Width = size.Width;
            btn.Height = size.Height;
        }
    }
}