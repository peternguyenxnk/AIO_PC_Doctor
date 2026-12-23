using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Wi-Fi Optimizer integrated inside the existing Wi-Fi Analyzer tab.
    /// Read-only: uses only real Windows data (netsh wlan + gateway Ping).
    /// Keeps the app's approved fonts, Palette, and PanelUi conventions.
    /// </summary>
    internal sealed class WifiAnalyzerPanel : SuppCPanelBase {
        readonly List<WifiOptimizerHelper.SignalSample> _history =
            new List<WifiOptimizerHelper.SignalSample>();
        readonly Timer _monitorTimer = new Timer();
        WifiOptimizerHelper.WifiScanSnapshot _snapshot;
        bool _busy;
        bool _monitoring;
        WifiOptimizerHelper.WifiBand _chartBand = WifiOptimizerHelper.WifiBand.Band24GHz;

        // Top KPI cards
        Label _kpiHealthVal, _kpiHealthLbl;
        Label _kpiApsVal, _kpiApsLbl;
        Label _kpiConnVal, _kpiConnLbl;
        Label _kpiWeakVal, _kpiWeakLbl;
        Panel[] _kpiCards;

        // Controls
        FluentButton _scanBtn, _monitorBtn, _htmlBtn, _csvBtn;
        MoonTabs _tabs;
        TabPage _aboutPage, _overviewPage, _metricsPage, _envPage, _channelsPage, _coveragePage;
        TextBox _aboutBox;
        Label _overviewSummary;
        Label _limitBanner;
        PanelUi.BufferedListView _deductionsList;
        SignalHistoryCanvas _historyCanvas;
        PanelUi.BufferedListView _metricsList;
        PanelUi.BufferedListView _envList;
        ComboBox _bandCombo;
        Label _channelAdvice;
        ChannelChartCanvas _channelCanvas;
        Label _coverageSummary;
        CoverageChartCanvas _coverageCanvas;

        static int LangIndex
        {
            get
            {
                if (OptionsHelper.CurrentOptions == null) return 0;
                if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN) return 1;
                if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.CN) return 2;
                return 0;
            }
        }

        internal WifiAnalyzerPanel()
        {
            _monitorTimer.Interval = 5000;
            _monitorTimer.Tick += (s, e) => { if (!_busy) Scan(); };

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Header
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Toolbar
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // KPI cards
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // Tabs
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Status

            root.Controls.Add(HeaderBar(
                "NETWORK", "MẠNG", "网络",
                "Wi-Fi Analyzer & Optimizer", "Phân tích & Tối ưu Wi-Fi", "Wi-Fi 分析与优化",
                "Real-time read-only Wi-Fi health, channel overlap, coverage estimate and history from Windows. Never modifies settings.",
                "Đánh giá sức khỏe Wi-Fi, chồng kênh, ước tính phủ sóng và lịch sử tín hiệu từ dữ liệu thật Windows. Chỉ đọc, không tự sửa cấu hình.",
                "基于 Windows 真实数据的只读 Wi-Fi 健康评分、信道重叠、覆盖估计与历史趋势。从不修改配置。",
                ModuleKind.Monitoring), 0, 0);

            FlowLayoutPanel bar = PanelUi.Toolbar();
            _scanBtn = Btn(bar, "Scan again", "Quét lại", "重新扫描", 120, ButtonKind.Primary, Scan);
            _monitorBtn = Btn(bar, "Start monitor", "Theo dõi sóng", "开始监控", 136, ButtonKind.Standard, ToggleMonitor);
            _htmlBtn = Btn(bar, "Export HTML", "Xuất HTML", "导出 HTML", 124, ButtonKind.Standard, () => ExportReport(true));
            _csvBtn = Btn(bar, "Export CSV", "Xuất CSV", "导出 CSV", 118, ButtonKind.Standard, () => ExportReport(false));
            root.Controls.Add(bar, 0, 1);

            root.Controls.Add(BuildKpiRow(), 0, 2);
            root.Controls.Add(BuildTabs(), 0, 3);
            root.Controls.Add(MakeStatus(), 0, 4);

            Controls.Add(root);
            ApplyTheme(ThemeManager.Current);
            RefreshTexts();
        }

        Control BuildKpiRow()
        {
            TableLayoutPanel row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, Draw.SI(2), 0, Draw.SI(6)),
                Padding = new Padding(0)
            };
            for (int i = 0; i < 4; i++)
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            Panel c0 = MakeKpiCard(out _kpiHealthLbl, out _kpiHealthVal);
            Panel c1 = MakeKpiCard(out _kpiApsLbl, out _kpiApsVal);
            Panel c2 = MakeKpiCard(out _kpiConnLbl, out _kpiConnVal);
            Panel c3 = MakeKpiCard(out _kpiWeakLbl, out _kpiWeakVal);
            _kpiCards = new[] { c0, c1, c2, c3 };

            row.Controls.Add(c0, 0, 0);
            row.Controls.Add(c1, 1, 0);
            row.Controls.Add(c2, 2, 0);
            row.Controls.Add(c3, 3, 0);
            return row;
        }

        static Panel MakeKpiCard(out Label lbl, out Label val)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                MinimumSize = new Size(Draw.SI(120), Draw.SI(64)),
                Height = Draw.SI(68),
                Margin = new Padding(0, 0, Draw.SI(6), 0),
                Padding = new Padding(Draw.SI(10), Draw.SI(8), Draw.SI(10), Draw.SI(6))
            };
            lbl = PanelUi.Label("-", 8.5f, Typography.Weight.Semibold, true);
            lbl.Dock = DockStyle.Top;
            lbl.Height = Draw.SI(18);
            lbl.AutoEllipsis = true;
            val = PanelUi.Label("N/A", 14f, Typography.Weight.Display, false);
            val.Dock = DockStyle.Fill;
            val.AutoEllipsis = true;
            card.Controls.Add(val);
            card.Controls.Add(lbl);
            return card;
        }

        Control BuildTabs()
        {
            _aboutPage = new TabPage { Name = "wifiAboutPage" };
            _aboutBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = true,
                BorderStyle = BorderStyle.None,
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                Margin = new Padding(Draw.SI(8))
            };
            _aboutPage.Controls.Add(_aboutBox);

            _overviewPage = new TabPage { Name = "wifiOverviewPage" };
            _overviewPage.Controls.Add(BuildOverviewTab());

            _metricsPage = new TabPage { Name = "wifiMetricsPage" };
            _metricsList = PanelUi.ListView(
                new[] { "Metric", "Value", "Note" },
                new[] { 230, 210, 460 });
            _metricsPage.Controls.Add(_metricsList);

            _envPage = new TabPage { Name = "wifiEnvironmentPage" };
            _envList = PanelUi.ListView(
                new[] { "SSID", "BSSID", "Band", "Channel", "Width", "Signal", "Security" },
                new[] { 210, 145, 78, 72, 76, 118, 190 });
            List = _envList;
            _envPage.Controls.Add(_envList);

            _channelsPage = new TabPage { Name = "wifiChannelsPage" };
            _channelsPage.Controls.Add(BuildChannelsTab());

            _coveragePage = new TabPage { Name = "wifiCoveragePage" };
            _coveragePage.Controls.Add(BuildCoverageTab());

            // About stands FIRST on the left, never auto-opened.
            _tabs = PanelUi.Tabs(_aboutPage, _overviewPage, _metricsPage, _envPage, _channelsPage, _coveragePage);
            _tabs.SelectedTab = _overviewPage;
            return _tabs;
        }

        Control BuildOverviewTab()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(Draw.SI(4))
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));

            _overviewSummary = PanelUi.Label(string.Empty, 10f, Typography.Weight.Semibold, false);
            _overviewSummary.AutoSize = true;
            _overviewSummary.Margin = new Padding(0, Draw.SI(2), 0, Draw.SI(4));

            _limitBanner = PanelUi.Label(string.Empty, 8.75f, Typography.Weight.Regular, true);
            _limitBanner.AutoSize = true;
            _limitBanner.Margin = new Padding(0, 0, 0, Draw.SI(6));

            _deductionsList = PanelUi.ListView(
                new[] { "Pts", "Finding", "Recommendation" },
                new[] { 60, 390, 440 });

            _historyCanvas = new SignalHistoryCanvas { Dock = DockStyle.Fill };

            panel.Controls.Add(_overviewSummary, 0, 0);
            panel.Controls.Add(_limitBanner, 0, 1);
            panel.Controls.Add(_deductionsList, 0, 2);
            panel.Controls.Add(_historyCanvas, 0, 3);
            panel.Resize += (s, e) =>
            {
                int w = Math.Max(Draw.SI(180), panel.ClientSize.Width - Draw.SI(16));
                _overviewSummary.MaximumSize = new Size(w, 0);
                _limitBanner.MaximumSize = new Size(w, 0);
            };
            return panel;
        }

        Control BuildChannelsTab()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(Draw.SI(4))
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            FlowLayoutPanel top = PanelUi.Toolbar();
            _bandCombo = PanelUi.Combo(new[] { "2.4 GHz", "5 GHz", "6 GHz" }, 0, 120);
            _bandCombo.SelectedIndexChanged += (s, e) =>
            {
                _chartBand = _bandCombo.SelectedIndex == 1
                    ? WifiOptimizerHelper.WifiBand.Band5GHz
                    : _bandCombo.SelectedIndex == 2
                        ? WifiOptimizerHelper.WifiBand.Band6GHz
                        : WifiOptimizerHelper.WifiBand.Band24GHz;
                RenderChannels();
            };
            top.Controls.Add(_bandCombo);

            _channelCanvas = new ChannelChartCanvas { Dock = DockStyle.Fill };

            _channelAdvice = PanelUi.Label(string.Empty, 9.25f, Typography.Weight.Regular, false);
            _channelAdvice.AutoSize = true;
            _channelAdvice.Margin = new Padding(0, Draw.SI(6), 0, Draw.SI(2));

            panel.Controls.Add(top, 0, 0);
            panel.Controls.Add(_channelCanvas, 0, 1);
            panel.Controls.Add(_channelAdvice, 0, 2);
            panel.Resize += (s, e) =>
            {
                int w = Math.Max(Draw.SI(180), panel.ClientSize.Width - Draw.SI(16));
                _channelAdvice.MaximumSize = new Size(w, 0);
            };
            return panel;
        }

        Control BuildCoverageTab()
        {
            TableLayoutPanel panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(Draw.SI(4))
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _coverageSummary = PanelUi.Label(string.Empty, 9.5f, Typography.Weight.Semibold, false);
            _coverageSummary.AutoSize = true;
            _coverageSummary.Margin = new Padding(0, Draw.SI(2), 0, Draw.SI(6));

            _coverageCanvas = new CoverageChartCanvas { Dock = DockStyle.Fill };

            panel.Controls.Add(_coverageSummary, 0, 0);
            panel.Controls.Add(_coverageCanvas, 0, 1);
            panel.Resize += (s, e) =>
            {
                int w = Math.Max(Draw.SI(180), panel.ClientSize.Width - Draw.SI(16));
                _coverageSummary.MaximumSize = new Size(w, 0);
            };
            return panel;
        }

        internal void SelectSubTab(string key)
        {
            if (_tabs == null) return;
            switch ((key ?? string.Empty).ToLowerInvariant())
            {
                case "about": _tabs.SelectedTab = _aboutPage; break;
                case "overview": _tabs.SelectedTab = _overviewPage; break;
                case "metrics": _tabs.SelectedTab = _metricsPage; break;
                case "environment": _tabs.SelectedTab = _envPage; break;
                case "channels": _tabs.SelectedTab = _channelsPage; break;
                case "coverage": _tabs.SelectedTab = _coveragePage; break;
            }
        }

        protected override void OnFirstOpen() { Scan(); }

        internal override void RefreshLanguage()
        {
            base.RefreshLanguage();
            RefreshTexts();
            RenderAll();
        }

        void RefreshTexts()
        {
            if (_tabs == null) return;
            _aboutPage.Text = L3("About", "Giới thiệu", "关于");
            _overviewPage.Text = L3("Overview", "Tổng quan", "概览");
            _metricsPage.Text = L3("Metrics", "Chỉ số", "指标");
            _envPage.Text = L3("Environment", "Môi trường sóng", "无线环境");
            _channelsPage.Text = L3("Channels", "Kênh", "信道");
            _coveragePage.Text = L3("Coverage", "Phủ sóng", "覆盖");

            _kpiHealthLbl.Text = L3("WI-FI HEALTH", "SỨC KHỎE WI-FI", "WI-FI 健康度");
            _kpiApsLbl.Text = L3("ACCESS POINTS", "ĐIỂM PHÁT THẤY", "可见接入点");
            _kpiConnLbl.Text = L3("CONNECTED", "ĐANG KẾT NỐI", "当前连接");
            _kpiWeakLbl.Text = L3("WEAK SIGNAL", "TÍN HIỆU YẾU", "弱信号网络");

            _monitorBtn.Text = _monitoring
                ? L3("Stop monitor", "Dừng theo dõi", "停止监控")
                : L3("Start monitor", "Theo dõi sóng", "开始监控");

            if (_metricsList.Columns.Count == 3)
            {
                _metricsList.Columns[0].Text = L3("Metric", "Chỉ số", "指标");
                _metricsList.Columns[1].Text = L3("Value", "Giá trị", "数值");
                _metricsList.Columns[2].Text = L3("Note / Reason", "Ghi chú / Lý do", "说明 / 原因");
            }
            if (_envList.Columns.Count == 7)
            {
                _envList.Columns[0].Text = "SSID";
                _envList.Columns[1].Text = "BSSID";
                _envList.Columns[2].Text = L3("Band", "Băng tần", "频段");
                _envList.Columns[3].Text = L3("Channel", "Kênh", "信道");
                _envList.Columns[4].Text = L3("Width", "Độ rộng", "频宽");
                _envList.Columns[5].Text = L3("Signal", "Tín hiệu", "信号");
                _envList.Columns[6].Text = L3("Security", "Bảo mật", "安全性");
            }
            if (_deductionsList.Columns.Count == 3)
            {
                _deductionsList.Columns[0].Text = L3("Pts", "Điểm", "扣分");
                _deductionsList.Columns[1].Text = L3("Cause / Finding", "Nguyên nhân trừ điểm", "扣分原因");
                _deductionsList.Columns[2].Text = L3("Recommendation", "Khuyến nghị xử lý", "优化建议");
            }

            _aboutBox.Text = AboutWifiText();
        }

        static string AboutWifiText()
        {
            int lang = LangIndex;
            if (lang == 1)
                return "GIỚI THIỆU WI-FI OPTIMIZER & LÝ THUYẾT CƠ BẢN\r\n\r\n" +
                    "• dBm & RSSI: dBm là mức công suất tuyệt đối theo thang logarit (thường từ -30 dBm rất mạnh tới -90 dBm rất yếu; mỗi 3 dB là gấp đôi công suất). Windows trả % tín hiệu do driver ước lượng, nên giá trị dBm trên app được ghi rõ là ước tính.\r\n" +
                    "• Kênh & Độ rộng kênh (Channel / Width): Băng 2.4 GHz chỉ có kênh 1, 6, 11 không chồng lấn ở độ rộng 20 MHz. Băng 5 GHz và 6 GHz có nhiều kênh không chồng lấn hơn nhưng suy hao qua tường mạnh hơn. Độ rộng 40/80/160 MHz tăng tốc độ tối đa nhưng dễ nhiễu hơn ở môi trường đông AP.\r\n" +
                    "• Nhiễu & Chồng kênh: Các AP cùng kênh (co-channel) hoặc chồng lấn (adjacent-channel ở 2.4 GHz) phải chia sẻ thời gian truyền sóng, làm tăng độ trễ và tụt tốc độ.\r\n" +
                    "• Công suất phát (Tx Power) & EIRP: EIRP là công suất bức xạ thực tế sau khi cộng độ lợi ăng-ten (Tx Power + Antenna Gain - Loss). Windows không đọc được Tx Power/EIRP thật của AP từ xa.\r\n" +
                    "• Chuyển vùng (Roaming): Thiết bị quyết định chuyển sang AP mạnh hơn khi di chuyển. Để đo chính xác roaming events cần dữ liệu từ bộ điều khiển (như UniFi Controller).\r\n\r\n" +
                    "GIỚI HẠN DỮ LIỆU TỪ WINDOWS:\r\n" +
                    "• Ứng dụng chỉ đọc dữ liệu thật qua netsh wlan và Ping gateway, không tự sửa cấu hình Wi-Fi/router/AP.\r\n" +
                    "• Khi chưa kết nối bộ điều khiển Wi-Fi: số thiết bị trên từng AP, tín hiệu từng thiết bị, công suất phát thật, cân bằng tải, roaming và airtime đều ghi N/A, không suy đoán.\r\n" +
                    "• Điểm phủ sóng là ước tính tại vị trí máy đang đứng, không thay thế bản đồ nhiệt khảo sát chuyên dụng.";
            if (lang == 2)
                return "WI-FI 优化与基础理论说明\r\n\r\n" +
                    "• dBm 与 RSSI：dBm 是对数功率单位（通常 -30 dBm 极强至 -90 dBm 极弱；每差 3 dB 功率相差约一倍）。Windows 返回的是驱动估算的百分比，本应用显示的 dBm 为估算值。\r\n" +
                    "• 信道与频宽：2.4 GHz 在 20 MHz 下仅 1、6、11 信道互不重叠。5 GHz 与 6 GHz 非重叠信道更多，但穿墙衰减更明显。40/80/160 MHz 频宽更高吞吐，但在高密度环境中更易受干扰。\r\n" +
                    "• 干扰与重叠：同频或相邻重叠 AP 需争用空口时间，导致延迟上升、吞吐下降。\r\n" +
                    "• 发射功率（Tx Power）与 EIRP：EIRP 为实际等效全向辐射功率。Windows 无法直接读取远端 AP 的真实 Tx Power/EIRP。\r\n" +
                    "• 漫游（Roaming）：客户端移动时切换 AP 的行为，需控制器（如 UniFi Controller）才能准确统计。\r\n\r\n" +
                    "WINDOWS 数据限制：\r\n" +
                    "• 仅通过 netsh wlan 和网关 Ping 读取真实数据，从不修改 Wi-Fi 或路由器配置。\r\n" +
                    "• 未连接控制器时，每个 AP 的终端数、终端信号、真实发射功率、负载均衡、漫游事件与空口占用均显示 N/A，绝不猜测。\r\n" +
                    "• 覆盖评分为当前机位估计值，不等同于专业多点热图勘测。";
            return "WI-FI OPTIMIZER & FUNDAMENTALS\r\n\r\n" +
                "• dBm & RSSI: dBm is a logarithmic power scale (typically -30 dBm very strong to -90 dBm unusable; every 3 dB doubles/halves power). Windows exposes driver-estimated signal %, so dBm values shown here are labeled as estimates.\r\n" +
                "• Channel & Width: On 2.4 GHz only channels 1, 6, and 11 are non-overlapping at 20 MHz. 5 GHz and 6 GHz offer more non-overlapping spectrum with higher wall attenuation. Wider channels (40/80/160 MHz) raise peak speed but increase interference risk in dense spaces.\r\n" +
                "• Interference & Overlap: Co-channel and overlapping APs contend for the same airtime, increasing latency and lowering throughput.\r\n" +
                "• Tx Power & EIRP: EIRP is effective radiated power including antenna gain and cable loss. A Windows client scan cannot read an AP's real Tx Power or EIRP.\r\n" +
                "• Roaming: Moving between APs can only be measured accurately with controller telemetry (e.g., UniFi Controller).\r\n\r\n" +
                "WINDOWS SCAN LIMITS:\r\n" +
                "• Read-only via netsh wlan and gateway Ping. This tool never changes Wi-Fi, AP, or router settings.\r\n" +
                "• Without a connected Wi-Fi controller, per-AP client counts, per-client signals, real Tx Power, load balancing, roaming events, and airtime utilization are honestly shown as N/A and never guessed.\r\n" +
                "• Coverage score is an estimate at the PC's current location, not a multi-point RF heatmap survey.";
        }

        void ToggleMonitor()
        {
            _monitoring = !_monitoring;
            if (_monitoring)
            {
                _monitorTimer.Start();
                if (!_busy) Scan();
            }
            else
            {
                _monitorTimer.Stop();
            }
            RefreshTexts();
        }

        // Event/timer entry stays void; the work is async Task
        // with the fault observed + logged (never async void).
        void Scan()
        {
            Task task = ScanAsync();
            task.ContinueWith(t => AppLog.Error("WifiAnalyzer.Scan",
                t.Exception.GetBaseException()), TaskContinuationOptions.OnlyOnFaulted);
        }

        async Task ScanAsync()
        {
            if (_busy) return;
            _busy = true;
            _scanBtn.Enabled = false;
            SetStatus(L3("Scanning Wi-Fi via Windows…", "Đang quét Wi-Fi từ Windows…", "正在读取 Windows Wi-Fi 数据…"));
            WifiOptimizerHelper.WifiScanSnapshot snap = null;
            try
            {
                snap = await WithTimeout(() => WifiOptimizerHelper.CaptureSnapshot(), 15000);
            }
            catch (TimeoutException)
            {
                SetStatus(L3("Wi-Fi scan timed out.", "Quét Wi-Fi quá thời gian chờ.", "Wi-Fi 扫描超时。"));
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
            }
            _busy = false;
            if (IsDisposed) return;
            _scanBtn.Enabled = true;

            if (snap != null)
            {
                _snapshot = snap;
                var iface = snap.Interface;
                _history.Add(new WifiOptimizerHelper.SignalSample
                {
                    Timestamp = snap.Timestamp,
                    Connected = iface != null && iface.Connected,
                    SignalPercent = iface != null && iface.Connected ? iface.SignalPercent : 0,
                    EstimatedDbm = iface != null && iface.Connected ? iface.EstimatedDbm : -100,
                    IsWeak = iface == null || !iface.Connected || iface.SignalPercent < WifiOptimizerHelper.WeakSignalThreshold
                });
                if (_history.Count > WifiOptimizerHelper.MaxHistorySamples)
                    _history.RemoveAt(0);

                RenderAll();
                SetStatus(snap.StatusMessage);
            }
        }

        void RenderAll()
        {
            int lang = LangIndex;
            if (_snapshot == null)
            {
                _limitBanner.Text = new WifiOptimizerHelper.DisconnectedControllerProvider().LimitationSummary(lang);
                _overviewSummary.Text = L3("Press 'Scan again' to collect live Wi-Fi data from Windows.",
                    "Bấm 'Quét lại' để thu thập dữ liệu Wi-Fi thật từ Windows.",
                    "点击“重新扫描”采集 Windows 实时 Wi-Fi 数据。");
                _coverageSummary.Text = _overviewSummary.Text;
                return;
            }

            var h = _snapshot.Health;
            var iface = _snapshot.Interface;
            _kpiHealthVal.Text = h.Score.ToString(CultureInfo.InvariantCulture) + "/100";
            _kpiApsVal.Text = h.TotalBssids.ToString(CultureInfo.InvariantCulture);
            _kpiConnVal.Text = iface != null && iface.Connected && !string.IsNullOrEmpty(iface.Ssid)
                ? iface.Ssid : "N/A";
            _kpiWeakVal.Text = h.WeakCount.ToString(CultureInfo.InvariantCulture);

            string verdict = h.Score >= 85
                ? L3("Healthy", "Tốt", "良好")
                : h.Score >= 65
                    ? L3("Fair — minor tuning advised", "Trung bình — nên tinh chỉnh nhẹ", "一般 — 建议适当调整")
                    : L3("Needs attention", "Cần xử lý", "需要关注");
            _overviewSummary.Text = L3("Health verdict: ", "Kết luận sức khỏe: ", "健康结论：") +
                h.Score + "/100 (" + verdict + ")";
            _limitBanner.Text = _snapshot.Controller.LimitationSummary(lang);

            _deductionsList.BeginUpdate();
            _deductionsList.Items.Clear();
            if (h.Deductions.Count == 0)
            {
                var ok = new ListViewItem("0");
                ok.SubItems.Add(L3("No major issues detected from Windows scan.", "Không phát hiện vấn đề lớn từ dữ liệu quét Windows.", "未发现明显问题。"));
                ok.SubItems.Add(L3("Keep monitoring periodically.", "Tiếp tục theo dõi định kỳ.", "建议定期监控。"));
                _deductionsList.Items.Add(ok);
            }
            else
            {
                foreach (var d in h.Deductions)
                {
                    var item = new ListViewItem("-" + d.Points);
                    item.SubItems.Add(d.Reason(lang));
                    item.SubItems.Add(d.Fix(lang));
                    _deductionsList.Items.Add(item);
                }
            }
            _deductionsList.EndUpdate();

            _historyCanvas.SetData(_history, lang);
            RenderMetrics();
            RenderEnvironment();
            RenderChannels();
            RenderCoverage();
        }

        void RenderMetrics()
        {
            var iface = _snapshot.Interface;
            _metricsList.BeginUpdate();
            _metricsList.Items.Clear();
            string naWidth = L3("Not exposed by Windows netsh for this driver", "Windows netsh không trả độ rộng kênh cho card/driver này", "当前网卡驱动下 Windows netsh 未提供频宽");
            string ctrlOnly = L3("Requires Wi-Fi controller (e.g., UniFi)", "Cần kết nối bộ điều khiển Wi-Fi (VD: UniFi)", "需要连接 Wi-Fi 控制器（如 UniFi）");

            AddMetric(L3("Signal (connected)", "Tín hiệu hiện tại", "当前信号"),
                iface.Connected ? iface.SignalPercent + "% (~" + iface.EstimatedDbm + " dBm)" : "N/A",
                iface.Connected ? L3("Estimated from driver %", "Ước tính từ % của driver", "由驱动百分比估算") : (iface.Reason ?? "Disconnected"));
            AddMetric(L3("Band", "Băng tần", "频段"),
                iface.Connected ? WifiOptimizerHelper.BandLabel(iface.Band) : "N/A", string.Empty);
            AddMetric(L3("Channel", "Kênh", "信道"),
                iface.Connected && iface.Channel > 0 ? iface.Channel.ToString(CultureInfo.InvariantCulture) : "N/A", string.Empty);
            AddMetric(L3("Channel width", "Độ rộng kênh", "信道频宽"),
                iface.ChannelWidthMhz.HasValue ? iface.ChannelWidthMhz.Value + " MHz" : "N/A",
                iface.ChannelWidthMhz.HasValue ? string.Empty : naWidth);
            AddMetric(L3("Link speed (Rx / Tx)", "Tốc độ liên kết (Rx / Tx)", "链路速率 (Rx / Tx)"),
                iface.Connected && (iface.RxRateMbps.HasValue || iface.TxRateMbps.HasValue)
                    ? (iface.RxRateMbps.HasValue ? iface.RxRateMbps.Value.ToString("0.#", CultureInfo.InvariantCulture) : "N/A") + " / " +
                      (iface.TxRateMbps.HasValue ? iface.TxRateMbps.Value.ToString("0.#", CultureInfo.InvariantCulture) : "N/A") + " Mbps"
                    : "N/A", string.Empty);
            AddMetric(L3("Security", "Bảo mật", "安全性"),
                iface.Connected ? (iface.Authentication ?? "Unknown") + (string.IsNullOrEmpty(iface.Encryption) ? "" : " / " + iface.Encryption) : "N/A",
                iface.Connected && SuppCHelpers.IsWeakSecurity(iface.Authentication)
                    ? L3("Weak security", "Bảo mật yếu", "弱安全性") : string.Empty);
            AddMetric(L3("Gateway latency", "Độ trễ cổng mạng", "网关延迟"),
                iface.GatewayLatencyMs.HasValue ? iface.GatewayLatencyMs.Value + " ms" : "N/A",
                iface.GatewayLatencyMs.HasValue ? (iface.GatewayAddress ?? string.Empty) : (iface.GatewayLatencyNote ?? string.Empty));
            AddMetric(L3("Clients per AP", "Số thiết bị / AP", "每 AP 终端数"), "N/A", ctrlOnly);
            AddMetric(L3("Real Tx Power / EIRP", "Công suất phát thật / EIRP", "真实发射功率 / EIRP"), "N/A", ctrlOnly);
            AddMetric(L3("Airtime / Load balance / Roaming", "Chiếm sóng / Cân bằng tải / Roaming", "空口占用 / 负载均衡 / 漫游"), "N/A", ctrlOnly);
            _metricsList.EndUpdate();
        }

        void AddMetric(string name, string value, string note)
        {
            var item = new ListViewItem(name);
            item.SubItems.Add(value);
            item.SubItems.Add(note);
            _metricsList.Items.Add(item);
        }

        void RenderEnvironment()
        {
            _envList.BeginUpdate();
            _envList.Items.Clear();
            foreach (var b in _snapshot.Bssids)
            {
                var item = new ListViewItem(b.Ssid + (b.IsConnected ? " ★" : string.Empty));
                item.SubItems.Add(b.Bssid ?? "N/A");
                item.SubItems.Add(WifiOptimizerHelper.BandLabel(b.Band));
                item.SubItems.Add(b.Channel > 0 ? b.Channel.ToString(CultureInfo.InvariantCulture) : "N/A");
                item.SubItems.Add(b.ChannelWidthMhz.HasValue ? b.ChannelWidthMhz.Value + " MHz" : "N/A");
                item.SubItems.Add(b.SignalPercent + "% (~" + b.EstimatedDbm + ")");
                string sec = WifiOptimizerHelper.SecurityDisplay(b);
                if (b.IsWeakSecurity) sec += " ⚠";
                item.SubItems.Add(sec);
                _envList.Items.Add(item);
            }
            _envList.EndUpdate();
        }

        void RenderChannels()
        {
            if (_snapshot == null) return;
            List<WifiOptimizerHelper.ChannelMetric> metrics = _chartBand == WifiOptimizerHelper.WifiBand.Band5GHz
                ? _snapshot.Channels5
                : _chartBand == WifiOptimizerHelper.WifiBand.Band6GHz
                    ? _snapshot.Channels6
                    : _snapshot.Channels24;
            _channelCanvas.SetData(metrics, _chartBand, LangIndex);

            var rec = metrics.FirstOrDefault(m => m.IsRecommended);
            if (metrics.All(m => m.DirectCount == 0 && m.OverlapCount == 0))
            {
                _channelAdvice.Text = L3("No APs detected on ", "Không thấy AP nào ở băng tần ", "未检测到频段 ") +
                    WifiOptimizerHelper.BandLabel(_chartBand) + ".";
            }
            else if (rec != null)
            {
                _channelAdvice.Text = L3("Recommended ", "Kênh gợi ý tốt hơn (", "建议信道（") +
                    WifiOptimizerHelper.BandLabel(_chartBand) +
                    L3(" channel: ", "): kênh ", "）：") + rec.Channel +
                    L3(" (lowest estimated interference score: ", " (điểm nhiễu ước tính thấp nhất: ", "（最低干扰评分：") +
                    rec.InterferenceScore + "). " +
                    L3("Set it manually on your router/AP — this tool is read-only.",
                       "Hãy tự đặt trên router/AP — công cụ này chỉ đọc.",
                       "请在路由器/AP 上手动设置 — 本工具仅只读。");
            }
        }

        void RenderCoverage()
        {
            if (_snapshot == null) return;
            var h = _snapshot.Health;
            _coverageSummary.Text = L3("Estimated coverage score at this PC's location: ",
                "Điểm phủ sóng ước tính tại vị trí máy đang đứng: ",
                "当前机位覆盖估计评分：") + h.CoverageScore + "/100  —  " +
                L3("Estimate only from local Windows scan; not a multi-point RF heatmap.",
                   "Chỉ là ước tính từ điểm quét tại máy này, không phải bản đồ nhiệt nhiều vị trí.",
                   "仅为本机扫描估计，不等同多点射频热图。");
            _coverageCanvas.SetData(h, LangIndex);
        }

        void ExportReport(bool html)
        {
            if (_snapshot == null)
            {
                SetStatus(L3("Run a scan before exporting.", "Hãy quét trước khi xuất báo cáo.", "导出前请先扫描。"));
                return;
            }
            using (var sfd = new SaveFileDialog
            {
                Filter = html ? "HTML report (*.html)|*.html" : "CSV file (*.csv)|*.csv",
                FileName = "wifi-optimizer-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + (html ? ".html" : ".csv")
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                var redaction = ReportRedactionHelper.Load();
                string content = html
                    ? WifiOptimizerHelper.ExportHtml(_snapshot, redaction, LangIndex)
                    : WifiOptimizerHelper.ExportCsv(_snapshot, redaction);
                File.WriteAllText(sfd.FileName, content, Encoding.UTF8);
                SetStatus(L3("Exported: ", "Đã xuất báo cáo: ", "已导出：") + sfd.FileName);
            }
        }

        public override void ApplyTheme(Palette p)
        {
            base.ApplyTheme(p);
            if (_kpiCards != null)
            {
                foreach (Panel card in _kpiCards)
                {
                    card.BackColor = p.Layer1;
                    card.ForeColor = p.TextPrimary;
                }
            }
            if (_aboutBox != null)
            {
                _aboutBox.BackColor = p.Layer1;
                _aboutBox.ForeColor = p.TextPrimary;
            }
            if (_historyCanvas != null) _historyCanvas.ApplyTheme(p);
            if (_channelCanvas != null) _channelCanvas.ApplyTheme(p);
            if (_coverageCanvas != null) _coverageCanvas.ApplyTheme(p);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _monitorTimer.Stop();
                _monitorTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------------- Custom GDI+ Charts (app fonts & palette) ----------------

        sealed class SignalHistoryCanvas : Control {
            List<WifiOptimizerHelper.SignalSample> _samples = new List<WifiOptimizerHelper.SignalSample>();
            int _lang;
            Palette _palette = ThemeManager.Current;

            public SignalHistoryCanvas()
            {
                DoubleBuffered = true;
                MinimumSize = new Size(200, Draw.SI(130));
            }

            public void ApplyTheme(Palette p) { _palette = p; BackColor = p.Layer1; Invalidate(); }

            public void SetData(List<WifiOptimizerHelper.SignalSample> samples, int lang)
            {
                _samples = samples ?? new List<WifiOptimizerHelper.SignalSample>();
                _lang = lang;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var p = _palette;
                int padL = Draw.SI(38), padR = Draw.SI(16), padT = Draw.SI(26), padB = Draw.SI(24);
                Rectangle plot = new Rectangle(padL, padT, Math.Max(10, Width - padL - padR), Math.Max(10, Height - padT - padB));

                string title = _lang == 1 ? "Theo dõi tín hiệu theo thời gian (đánh dấu đỏ = yếu / mất kết nối)"
                    : _lang == 2 ? "信号时间趋势（红点 = 弱信号或断开）"
                    : "Signal over time (red marker = weak or disconnected)";
                var font = Typography.Get(8.5f, Typography.Weight.Regular); // cached, do not dispose
                using (var titleBrush = new SolidBrush(p.TextPrimary))
                using (var mutedBrush = new SolidBrush(p.TextSecondary))
                using (var gridPen = new Pen(p.Stroke, 1f))
                {
                    g.DrawString(title, font, titleBrush, padL, Draw.SI(4));
                    g.DrawRectangle(gridPen, plot);
                    for (int pct = 0; pct <= 100; pct += 25)
                    {
                        int y = plot.Bottom - (int)(plot.Height * (pct / 100f));
                        g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                        g.DrawString(pct + "%", font, mutedBrush, Draw.SI(4), y - Draw.SI(7));
                    }
                    if (_samples.Count == 0) return;

                    using (var linePen = new Pen(p.Accent, 2f))
                    using (var weakBrush = new SolidBrush(p.Danger))
                    using (var okBrush = new SolidBrush(p.Accent))
                    {
                        PointF? prev = null;
                        for (int i = 0; i < _samples.Count; i++)
                        {
                            var s = _samples[i];
                            float x = _samples.Count == 1
                                ? plot.Left + plot.Width / 2f
                                : plot.Left + (plot.Width * (float)i / (_samples.Count - 1));
                            float y = plot.Bottom - (plot.Height * (s.SignalPercent / 100f));
                            PointF cur = new PointF(x, y);
                            if (prev.HasValue && s.Connected) g.DrawLine(linePen, prev.Value, cur);
                            Brush dot = s.IsWeak || !s.Connected ? weakBrush : okBrush;
                            g.FillEllipse(dot, x - 4, y - 4, 8, 8);
                            prev = s.Connected ? (PointF?)cur : null;
                        }
                    }
                }
            }
        }

        sealed class ChannelChartCanvas : Control {
            List<WifiOptimizerHelper.ChannelMetric> _metrics = new List<WifiOptimizerHelper.ChannelMetric>();
            WifiOptimizerHelper.WifiBand _band;
            int _lang;
            Palette _palette = ThemeManager.Current;

            public ChannelChartCanvas()
            {
                DoubleBuffered = true;
                MinimumSize = new Size(200, Draw.SI(160));
            }

            public void ApplyTheme(Palette p) { _palette = p; BackColor = p.Layer1; Invalidate(); }

            public void SetData(List<WifiOptimizerHelper.ChannelMetric> metrics, WifiOptimizerHelper.WifiBand band, int lang)
            {
                _metrics = metrics ?? new List<WifiOptimizerHelper.ChannelMetric>();
                _band = band;
                _lang = lang;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var p = _palette;
                int padL = Draw.SI(20), padR = Draw.SI(16), padT = Draw.SI(28), padB = Draw.SI(28);
                Rectangle plot = new Rectangle(padL, padT, Math.Max(10, Width - padL - padR), Math.Max(10, Height - padT - padB));

                string title = WifiOptimizerHelper.BandLabel(_band) +
                    (_lang == 1 ? " — mức nhiễu ước tính theo kênh (xanh = gợi ý)"
                    : _lang == 2 ? " — 信道干扰评分估计（绿 = 建议）"
                    : " — estimated interference score per channel (green = recommended)");
                var font = Typography.Get(8.5f, Typography.Weight.Regular); // cached, do not dispose
                using (var textBrush = new SolidBrush(p.TextPrimary))
                using (var mutedBrush = new SolidBrush(p.TextSecondary))
                using (var gridPen = new Pen(p.Stroke, 1f))
                {
                    g.DrawString(title, font, textBrush, padL, Draw.SI(4));
                    g.DrawLine(gridPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
                    if (_metrics.Count == 0) return;

                    int maxScore = Math.Max(100, _metrics.Max(m => m.InterferenceScore));
                    float slot = (float)plot.Width / _metrics.Count;
                    float barW = Math.Max(6f, slot * 0.62f);

                    using (var recBrush = new SolidBrush(p.Success))
                    using (var busyBrush = new SolidBrush(p.Accent))
                    {
                        for (int i = 0; i < _metrics.Count; i++)
                        {
                            var m = _metrics[i];
                            float x = plot.Left + i * slot + (slot - barW) / 2f;
                            float h = plot.Height * ((float)m.InterferenceScore / maxScore);
                            if (m.InterferenceScore > 0 && h < 4f) h = 4f;
                            Brush b = m.IsRecommended ? recBrush : busyBrush;
                            if (h > 0)
                                g.FillRectangle(b, x, plot.Bottom - h, barW, h);
                            string chLbl = m.Channel.ToString(CultureInfo.InvariantCulture);
                            g.DrawString(chLbl, font, m.IsRecommended ? recBrush : mutedBrush, x, plot.Bottom + Draw.SI(4));
                        }
                    }
                }
            }
        }

        sealed class CoverageChartCanvas : Control {
            WifiOptimizerHelper.HealthReport _report;
            int _lang;
            Palette _palette = ThemeManager.Current;

            public CoverageChartCanvas()
            {
                DoubleBuffered = true;
                MinimumSize = new Size(200, Draw.SI(160));
            }

            public void ApplyTheme(Palette p) { _palette = p; BackColor = p.Layer1; Invalidate(); }

            public void SetData(WifiOptimizerHelper.HealthReport report, int lang)
            {
                _report = report;
                _lang = lang;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (_report == null) return;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var p = _palette;
                int[] vals = { _report.DistWeak, _report.DistFair, _report.DistGood, _report.DistExcellent };
                string[] labels = _lang == 1
                    ? new[] { "Yếu (<40%)", "Trung bình (40-59%)", "Tốt (60-79%)", "Rất tốt (80%+)" }
                    : _lang == 2
                        ? new[] { "弱 (<40%)", "一般 (40-59%)", "良好 (60-79%)", "极佳 (80%+)" }
                        : new[] { "Weak (<40%)", "Fair (40-59%)", "Good (60-79%)", "Excellent (80%+)" };
                Color[] colors = {
                    p.Danger,
                    p.Warning,
                    p.Accent,
                    p.Success
                };

                int maxVal = Math.Max(1, vals.Max());
                int padL = Draw.SI(160), padR = Draw.SI(48), padT = Draw.SI(20);
                int rowH = Math.Max(Draw.SI(32), (Height - padT * 2) / 4);
                var font = Typography.Get(9.25f, Typography.Weight.Regular); // cached, do not dispose
                using (var textBrush = new SolidBrush(p.TextPrimary))
                using (var trackBrush = new SolidBrush(p.Stroke))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        int y = padT + i * rowH + Draw.SI(6);
                        int barH = Math.Max(Draw.SI(18), rowH - Draw.SI(16));
                        int barMaxW = Math.Max(20, Width - padL - padR);
                        int barW = (int)(barMaxW * ((float)vals[i] / maxVal));
                        g.DrawString(labels[i], font, textBrush, Draw.SI(12), y + Draw.SI(2));
                        g.FillRectangle(trackBrush, padL, y, barMaxW, barH);
                        if (barW > 0)
                            using (var br = new SolidBrush(colors[i]))
                                g.FillRectangle(br, padL, y, barW, barH);
                        g.DrawString(vals[i].ToString(CultureInfo.InvariantCulture), font, textBrush, padL + barMaxW + Draw.SI(8), y + Draw.SI(2));
                    }
                }
            }
        }
    }
}
