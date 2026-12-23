using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Security Operations (AiSOC) hub - the 14th sidebar
    /// workspace, after Compliance &amp; Policy and Threat &amp;
    /// Privacy in SECURITY &amp; COMPLIANCE
    /// (docs/FEATURE_PLAN_AISOC_TASKMANAGER.md sections 3 and 9).
    ///
    /// Phase 1, rules only, local-first: correlates CIS FAILs and the
    /// last YARA verdict the operator already produced into a triage
    /// queue with an explainable score, indicative MITRE ATT&amp;CK
    /// context, signal health (ran / stale / not run / error - never
    /// fake green) and deep links to the owning panels. It has no
    /// scanner of its own, no auto-fix, no cloud call and no AI
    /// summary; acknowledge/suppress/export are human-approved,
    /// reason-required and written to the local decision ledger.
    /// No collection runs at startup: first collect on first open,
    /// on a background task, and the CIS probe reuses the CIS tab's
    /// own read-only engine.</summary>
    internal sealed class AiSocPanel : SuppCPanelBase {
        /// <summary>Deep-link navigation, wired by MainForm to the
        /// owning workspace ("cis", "yara", "playbooks", "reports").
        /// Returns false when the target cannot be shown.</summary>
        internal Func<string, bool> NavigateRequested;

        AiSocCore.CollectResult _collect;
        List<AiSocLedgerEntry> _ledger = new List<AiSocLedgerEntry>();
        bool _busy;

        TabPage _tabTriage, _tabFindings, _tabHealth, _tabLedger;
        PanelUi.BufferedListView _lvIncidents, _lvFindings, _lvHealth, _lvLedger;
        TextBox _detail;
        TextBox _reason;
        FluentButton _refreshBtn, _openBtn, _ackBtn, _suppressBtn, _exportBtn;

        internal AiSocPanel()
        {
            TableLayoutPanel root = Root(4);
            root.Controls.Add(HeaderBar(
                "SECURITY & COMPLIANCE", "BẢO MẬT & TUÂN THỦ", "安全与合规",
                "Security Operations (AiSOC)",
                "Vận hành bảo mật (AiSOC)",
                "安全运营 (AiSOC)",
                "Local triage queue correlating CIS hardening gaps and the last YARA verdict, with an explainable score and indicative MITRE ATT&CK context. AiSOC never scans, fixes, quarantines or sends anything to the cloud; actions stay in the owning panel behind its confirmation. No findings never means this PC is safe.",
                "Hàng đợi phân loại cục bộ, liên hệ các lỗ hổng CIS và kết quả YARA gần nhất, với điểm số giải thích được và ngữ cảnh MITRE ATT&CK mang tính tham khảo. AiSOC không tự quét, sửa, cách ly hay gửi gì lên đám mây; hành động vẫn ở panel sở hữu với xác nhận của nó. Không có phát hiện không bao giờ nghĩa là máy này an toàn.",
                "本地分诊队列：将 CIS 加固缺口与上次 YARA 结果关联，给出可解释的评分和指示性 MITRE ATT&CK 背景。AiSOC 不会自行扫描、修复、隔离或向云端发送任何内容；操作仍在所属页面中经其确认进行。没有发现绝不意味着这台电脑安全。",
                ModuleKind.Security), 0, 0);

            FlowLayoutPanel bar = PanelUi.Toolbar();
            _refreshBtn = Btn(bar, "Refresh signals", "Làm mới tín hiệu",
                "刷新信号", 150, ButtonKind.Primary, RefreshSignals);
            _openBtn = Btn(bar, "Open owning panel", "Mở panel sở hữu",
                "打开所属页面", 180, ButtonKind.Standard, OpenOwningPanel);
            Btn(bar, "Open playbooks", "Mở kịch bản IT", "打开剧本",
                150, ButtonKind.Subtle, () => Navigate("playbooks"));
            Caption(bar, "Reason (required):", "Lý do (bắt buộc):",
                "原因（必填）：");
            _reason = Box(bar, 220);
            _ackBtn = Btn(bar, "Acknowledge", "Ghi nhận", "确认知悉",
                140, ButtonKind.Standard, () => Decide("acknowledge"));
            _suppressBtn = Btn(bar, "Suppress 7 days", "Ẩn 7 ngày",
                "抑制 7 天", 150, ButtonKind.Standard,
                () => Decide("suppress"));
            _exportBtn = Btn(bar, "Export redacted", "Xuất bản đã che",
                "导出脱敏报告", 160, ButtonKind.Subtle, ExportRedacted);
            Btn(bar, "Copy summary", "Sao chép tóm tắt", "复制摘要",
                150, ButtonKind.Subtle, CopySummary);
            root.Controls.Add(bar, 0, 1);

            _lvIncidents = PanelUi.ListView(
                new[] { "Score", "Severity", "Incident", "Findings",
                    "Sources", "MITRE (indicative)" },
                new[] { 80, 110, 420, 90, 130, 260 });
            _lvFindings = PanelUi.ListView(
                new[] { "Severity", "Source", "Finding", "Evidence",
                    "MITRE (indicative)", "Operator" },
                new[] { 110, 90, 380, 380, 240, 130 });
            _lvHealth = PanelUi.ListView(
                new[] { "Source", "State", "Findings", "Observed (UTC)",
                    "Detail" },
                new[] { 120, 130, 100, 170, 620 });
            _lvLedger = PanelUi.ListView(
                new[] { "When (UTC)", "Action", "Finding", "Reason",
                    "Expires (UTC)" },
                new[] { 170, 130, 340, 420, 170 });
            foreach (PanelUi.BufferedListView lv in new[] {
                    _lvIncidents, _lvFindings, _lvHealth, _lvLedger }) {
                lv.FullRowSelect = true;
                lv.MultiSelect = false;
            }
            _lvIncidents.SelectedIndexChanged += (s, e) => ShowSelectedDetail();
            _lvFindings.SelectedIndexChanged += (s, e) => ShowSelectedDetail();
            _lvIncidents.DoubleClick += (s, e) => OpenOwningPanel();
            _lvFindings.DoubleClick += (s, e) => OpenOwningPanel();

            _detail = PanelUi.LogBox(string.Empty);
            _detail.MinimumSize = new Size(0, Draw.SI(120));
            _detail.Height = Draw.SI(120);
            TableLayoutPanel triageLayout = new TableLayoutPanel {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Margin = new Padding(0), Padding = new Padding(0)
            };
            triageLayout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100f));
            triageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            triageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            triageLayout.Controls.Add(_lvIncidents, 0, 0);
            triageLayout.Controls.Add(_detail, 0, 1);

            _tabTriage = Page(triageLayout);
            _tabFindings = Page(_lvFindings);
            _tabHealth = Page(_lvHealth);
            _tabLedger = Page(_lvLedger);
            MoonTabs tabs = PanelUi.Tabs(
                _tabTriage, _tabFindings, _tabHealth, _tabLedger);
            root.Controls.Add(tabs, 0, 2);
            root.Controls.Add(MakeStatus(), 0, 3);

            RefreshLanguage();
            ApplyTheme(ThemeManager.Current);
        }

        static TabPage Page(Control content)
        {
            var page = new TabPage { Padding = new Padding(0) };
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            return page;
        }

        protected override void OnFirstOpen() { RefreshSignals(); }

        LanguageCode Lang
        {
            get {
                return OptionsHelper.CurrentOptions != null
                    ? OptionsHelper.CurrentOptions.LanguageCode
                    : LanguageCode.EN;
            }
        }

        internal override void RefreshLanguage()
        {
            base.RefreshLanguage();
            if (_tabTriage == null) return;
            _tabTriage.Text = L3("Triage queue", "Hàng đợi phân loại",
                "分诊队列");
            _tabFindings.Text = L3("Findings", "Phát hiện", "发现");
            _tabHealth.Text = L3("Signal health", "Tình trạng tín hiệu",
                "信号健康");
            _tabLedger.Text = L3("Decision ledger", "Sổ quyết định",
                "决策台账");
            SetColumns(_lvIncidents,
                L3("Score", "Điểm", "评分"),
                L3("Severity", "Mức độ", "严重程度"),
                L3("Incident", "Sự cố", "事件"),
                L3("Findings", "Phát hiện", "发现数"),
                L3("Sources", "Nguồn", "来源"),
                L3("MITRE (indicative)", "MITRE (tham khảo)",
                    "MITRE（指示性）"));
            SetColumns(_lvFindings,
                L3("Severity", "Mức độ", "严重程度"),
                L3("Source", "Nguồn", "来源"),
                L3("Finding", "Phát hiện", "发现"),
                L3("Evidence", "Bằng chứng", "证据"),
                L3("MITRE (indicative)", "MITRE (tham khảo)",
                    "MITRE（指示性）"),
                L3("Operator", "Người vận hành", "操作员"));
            SetColumns(_lvHealth,
                L3("Source", "Nguồn", "来源"),
                L3("State", "Trạng thái", "状态"),
                L3("Findings", "Phát hiện", "发现数"),
                L3("Observed (UTC)", "Thời điểm (UTC)", "观测时间 (UTC)"),
                L3("Detail", "Chi tiết", "详情"));
            SetColumns(_lvLedger,
                L3("When (UTC)", "Thời gian (UTC)", "时间 (UTC)"),
                L3("Action", "Hành động", "操作"),
                L3("Finding", "Phát hiện", "发现"),
                L3("Reason", "Lý do", "原因"),
                L3("Expires (UTC)", "Hết hạn (UTC)", "到期 (UTC)"));
            RenderAll();
        }

        static void SetColumns(ListView lv, params string[] texts)
        {
            if (lv == null) return;
            for (int i = 0; i < texts.Length && i < lv.Columns.Count; i++)
                lv.Columns[i].Text = texts[i];
        }

        // ---------------- collection (background) ----------------

        async void RefreshSignals()
        {
            if (_busy) return;
            _busy = true;
            UpdateButtons();
            SetStatus(L3(
                "Collecting signals (CIS probe + last YARA verdict + history)...",
                "Đang thu thập tín hiệu (kiểm tra CIS + kết quả YARA gần nhất + lịch sử)...",
                "正在收集信号（CIS 检查 + 上次 YARA 结果 + 历史记录）..."));
            try {
                AiSocCore.CollectResult collect =
                    await Task.Run(() => AiSocCore.CollectLive());
                List<AiSocLedgerEntry> ledger =
                    await Task.Run(() => AiSocCore.LoadLedger());
                _collect = collect;
                _ledger = ledger;
                AiSocCore.AppendDecision("collect", string.Empty,
                    string.Empty,
                    collect.Findings.Count + " finding(s), " +
                    collect.Incidents.Count + " incident(s)", null);
                _ledger = AiSocCore.LoadLedger();
                RenderAll();
                SetStatus(StatusSummary());
            } catch (Exception ex) {
                AppLog.Error("AiSocPanel.RefreshSignals", ex);
                SetStatus(L3(
                    "Signal collection failed; nothing was changed. See the app log.",
                    "Thu thập tín hiệu thất bại; chưa thay đổi gì. Xem nhật ký ứng dụng.",
                    "信号收集失败；未做任何更改。请查看应用日志。"));
            } finally {
                _busy = false;
                UpdateButtons();
            }
        }

        string StatusSummary()
        {
            if (_collect == null) return string.Empty;
            return string.Format(CultureInfo.InvariantCulture,
                L3("{0} finding(s) in {1} incident(s), collected {2} UTC. Select an incident for its score breakdown; double-click opens the owning panel. AiSOC itself changes nothing.",
                   "{0} phát hiện trong {1} sự cố, thu thập lúc {2} UTC. Chọn một sự cố để xem chi tiết điểm; nhấp đúp mở panel sở hữu. Bản thân AiSOC không thay đổi gì.",
                   "{0} 个发现，归入 {1} 个事件，收集于 {2} UTC。选择事件查看评分明细；双击打开所属页面。AiSOC 本身不做任何更改。"),
                _collect.Findings.Count, _collect.Incidents.Count,
                AiSocCore.FormatUtc(_collect.CollectedUtc));
        }

        void UpdateButtons()
        {
            foreach (FluentButton b in new[] {
                    _refreshBtn, _openBtn, _ackBtn, _suppressBtn, _exportBtn })
                if (b != null) b.Enabled = !_busy;
        }

        // ---------------- rendering ----------------

        void RenderAll()
        {
            if (_lvIncidents == null) return;
            RenderIncidents();
            RenderFindings();
            RenderHealth();
            RenderLedger();
            ShowSelectedDetail();
        }

        void RenderIncidents()
        {
            _lvIncidents.BeginUpdate();
            try {
                _lvIncidents.Items.Clear();
                if (_collect == null) return;
                foreach (AiSocIncident incident in _collect.Incidents) {
                    var sources = new List<string>();
                    var mitre = new List<string>();
                    foreach (AiSocFinding f in incident.Findings) {
                        string source = AiSocCore.SourceToken(f.Source);
                        if (!sources.Contains(source)) sources.Add(source);
                        if (!string.IsNullOrEmpty(f.MitreTechniqueId) &&
                            !mitre.Contains(f.MitreTechniqueId))
                            mitre.Add(f.MitreTechniqueId);
                    }
                    var item = new ListViewItem(
                        incident.Score.ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(SeverityText(incident.MaxSeverity));
                    item.SubItems.Add(incident.Title(Lang));
                    item.SubItems.Add(incident.Findings.Count.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(string.Join(" + ", sources.ToArray()));
                    item.SubItems.Add(mitre.Count > 0
                        ? string.Join(", ", mitre.ToArray()) : "N/A");
                    item.Tag = incident;
                    _lvIncidents.Items.Add(item);
                }
            } finally { _lvIncidents.EndUpdate(); }
        }

        void RenderFindings()
        {
            _lvFindings.BeginUpdate();
            try {
                _lvFindings.Items.Clear();
                if (_collect == null) return;
                var sorted = new List<AiSocFinding>(_collect.Findings);
                sorted.Sort((a, b) => {
                    int bySeverity = b.Severity.CompareTo(a.Severity);
                    return bySeverity != 0 ? bySeverity
                        : string.Compare(a.Id, b.Id, StringComparison.Ordinal);
                });
                foreach (AiSocFinding f in sorted) {
                    string decision = AiSocCore.DecisionFor(
                        f.Id, _ledger, DateTime.UtcNow);
                    var item = new ListViewItem(SeverityText(f.Severity));
                    item.SubItems.Add(AiSocCore.SourceToken(f.Source));
                    item.SubItems.Add(f.Title(Lang));
                    item.SubItems.Add(f.Evidence);
                    item.SubItems.Add(f.MitreText);
                    item.SubItems.Add(decision == "suppress"
                        ? L3("Suppressed", "Đã ẩn", "已抑制")
                        : decision == "acknowledge"
                            ? L3("Acknowledged", "Đã ghi nhận", "已确认知悉")
                            : L3("Open", "Đang mở", "待处理"));
                    item.Tag = f;
                    _lvFindings.Items.Add(item);
                }
            } finally { _lvFindings.EndUpdate(); }
        }

        void RenderHealth()
        {
            _lvHealth.BeginUpdate();
            try {
                _lvHealth.Items.Clear();
                if (_collect == null) return;
                foreach (AiSocSignalHealth h in _collect.Health) {
                    var item = new ListViewItem(
                        AiSocCore.SourceToken(h.Source));
                    item.SubItems.Add(StateText(h.State));
                    item.SubItems.Add(h.FindingCount.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(AiSocCore.FormatUtc(h.ObservedUtc));
                    item.SubItems.Add(h.Detail(Lang));
                    item.Tag = h;
                    _lvHealth.Items.Add(item);
                }
            } finally { _lvHealth.EndUpdate(); }
        }

        void RenderLedger()
        {
            _lvLedger.BeginUpdate();
            try {
                _lvLedger.Items.Clear();
                foreach (AiSocLedgerEntry e in _ledger) {
                    var item = new ListViewItem(
                        AiSocCore.FormatUtc(e.CreatedUtc));
                    item.SubItems.Add(ActionText(e.Action));
                    item.SubItems.Add(string.IsNullOrEmpty(e.FindingId)
                        ? "-" : e.FindingId);
                    item.SubItems.Add(e.Reason ?? string.Empty);
                    item.SubItems.Add(e.ExpiresUtc.HasValue
                        ? AiSocCore.FormatUtc(e.ExpiresUtc.Value) : "-");
                    item.Tag = e;
                    _lvLedger.Items.Add(item);
                }
            } finally { _lvLedger.EndUpdate(); }
        }

        static string SeverityText(AiSocSeverity severity)
        {
            switch (severity) {
                case AiSocSeverity.Critical:
                    return L3("Critical", "Nghiêm trọng", "严重");
                case AiSocSeverity.High: return L3("High", "Cao", "高");
                case AiSocSeverity.Medium:
                    return L3("Medium", "Trung bình", "中");
                case AiSocSeverity.Low: return L3("Low", "Thấp", "低");
                default: return L3("Info", "Thông tin", "信息");
            }
        }

        static string StateText(AiSocSignalState state)
        {
            switch (state) {
                case AiSocSignalState.Ran:
                    return L3("Ran", "Đã chạy", "已运行");
                case AiSocSignalState.Stale:
                    return L3("Stale", "Đã cũ", "已过期");
                case AiSocSignalState.NotRun:
                    return L3("Not run", "Chưa chạy", "未运行");
                case AiSocSignalState.NotApplicable:
                    return "N/A";
                default: return L3("Error", "Lỗi", "错误");
            }
        }

        static string ActionText(string action)
        {
            switch (action) {
                case "collect": return L3("Collect", "Thu thập", "收集");
                case "acknowledge":
                    return L3("Acknowledge", "Ghi nhận", "确认知悉");
                case "suppress": return L3("Suppress", "Ẩn", "抑制");
                case "export": return L3("Export", "Xuất", "导出");
                default: return action ?? string.Empty;
            }
        }

        AiSocIncident SelectedIncident
        {
            get {
                return _lvIncidents != null &&
                    _lvIncidents.SelectedItems.Count > 0
                    ? _lvIncidents.SelectedItems[0].Tag as AiSocIncident
                    : null;
            }
        }

        AiSocFinding SelectedFinding
        {
            get {
                if (_lvFindings != null &&
                    _lvFindings.SelectedItems.Count > 0)
                    return _lvFindings.SelectedItems[0].Tag as AiSocFinding;
                AiSocIncident incident = SelectedIncident;
                return incident != null && incident.Findings.Count > 0
                    ? incident.Findings[0] : null;
            }
        }

        void ShowSelectedDetail()
        {
            if (_detail == null) return;
            AiSocIncident incident = SelectedIncident;
            if (incident == null) {
                _detail.Text = _collect == null
                    ? L3("Collecting signals...", "Đang thu thập tín hiệu...",
                        "正在收集信号...")
                    : _collect.Incidents.Count == 0
                        ? L3("No incidents from the signals that ran. Check Signal health before drawing conclusions - a source that did not run proves nothing, and no findings never means this PC is safe.",
                             "Không có sự cố từ các tín hiệu đã chạy. Hãy xem Tình trạng tín hiệu trước khi kết luận - nguồn chưa chạy không chứng minh điều gì, và không có phát hiện không bao giờ nghĩa là máy này an toàn.",
                             "已运行的信号未产生事件。下结论前请查看信号健康——未运行的来源不能证明任何事，没有发现绝不意味着这台电脑安全。")
                        : L3("Select an incident to see its explainable score breakdown and evidence.",
                             "Chọn một sự cố để xem chi tiết điểm số và bằng chứng.",
                             "选择一个事件以查看可解释的评分明细和证据。");
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine(incident.Title(Lang) + "  [" + incident.Score +
                "/100, " + SeverityText(incident.MaxSeverity) + ", " +
                incident.RuleId + "]");
            sb.AppendLine(L3("Score breakdown (every contributor):",
                "Chi tiết điểm (mọi yếu tố đóng góp):",
                "评分明细（每个贡献项）："));
            foreach (string line in incident.ScoreBreakdown)
                sb.AppendLine("  " + line);
            sb.AppendLine(L3(
                "Evidence (MITRE mapping is indicative only, not proof a technique was used):",
                "Bằng chứng (ánh xạ MITRE chỉ mang tính tham khảo, không chứng minh kỹ thuật đã được dùng):",
                "证据（MITRE 映射仅为指示性，不证明该技术被使用过）："));
            foreach (AiSocFinding f in incident.Findings)
                sb.AppendLine("  - " + SeverityText(f.Severity) + " " +
                    AiSocCore.SourceToken(f.Source) + " " + f.Title(Lang) +
                    " | MITRE: " + f.MitreText + " | " + f.Evidence);
            sb.AppendLine(L3(
                "Next step: open the owning panel and act there (its confirmation and undo stay in charge). AiSOC performs no fix itself.",
                "Bước tiếp theo: mở panel sở hữu và xử lý tại đó (xác nhận và hoàn tác của nó vẫn quyết định). AiSOC không tự sửa gì.",
                "下一步：打开所属页面并在那里处理（其确认与撤销机制仍然有效）。AiSOC 本身不执行任何修复。"));
            _detail.Text = sb.ToString();
        }

        // ---------------- operator actions (human-approved) ----------------

        void Navigate(string target)
        {
            bool ok = false;
            try {
                ok = NavigateRequested != null && NavigateRequested(target);
            } catch (Exception ex) {
                AppLog.Error("AiSocPanel.Navigate." + target, ex);
            }
            if (!ok)
                SetStatus(L3(
                    "That workspace could not be opened from here; use the sidebar.",
                    "Không mở được không gian làm việc đó từ đây; hãy dùng thanh bên.",
                    "无法从这里打开该工作区；请使用侧边栏。"));
        }

        void OpenOwningPanel()
        {
            AiSocFinding finding = SelectedFinding;
            if (finding == null) {
                SetStatus(L3("Select an incident or finding first.",
                    "Hãy chọn một sự cố hoặc phát hiện trước.",
                    "请先选择一个事件或发现。"));
                return;
            }
            Navigate(finding.DeepLinkTarget);
        }

        void Decide(string action)
        {
            AiSocFinding finding = SelectedFinding;
            if (finding == null) {
                SetStatus(L3("Select an incident or finding first.",
                    "Hãy chọn một sự cố hoặc phát hiện trước.",
                    "请先选择一个事件或发现。"));
                return;
            }
            string reason = _reason != null ? (_reason.Text ?? string.Empty).Trim()
                : string.Empty;
            if (reason.Length == 0) {
                FluentMessageBox.Show(this, L3(
                    "A reason is required. It is written to the local decision ledger so the decision can be audited later; nothing is hidden or deleted.",
                    "Bắt buộc nhập lý do. Lý do được ghi vào sổ quyết định cục bộ để kiểm toán sau này; không có gì bị ẩn hay xóa.",
                    "必须填写原因。原因会写入本地决策台账以便日后审计；不会隐藏或删除任何内容。"),
                    L3("Security Operations (AiSOC)",
                        "Vận hành bảo mật (AiSOC)", "安全运营 (AiSOC)"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (_reason != null) _reason.Focus();
                return;
            }
            bool suppress = action == "suppress";
            DateTime? expires = suppress
                ? (DateTime?)DateTime.UtcNow.AddDays(7) : null;
            string question = string.Format(CultureInfo.InvariantCulture,
                suppress
                    ? L3("Suppress this finding for 7 days?\n\n{0}\nReason: {1}\n\nIt stays visible in Findings and the ledger, and returns automatically after expiry. Nothing on this PC is changed.",
                         "Ẩn phát hiện này trong 7 ngày?\n\n{0}\nLý do: {1}\n\nNó vẫn hiển thị trong Phát hiện và sổ quyết định, và tự quay lại sau khi hết hạn. Không thay đổi gì trên máy này.",
                         "将此发现抑制 7 天？\n\n{0}\n原因：{1}\n\n它仍会显示在发现列表和台账中，到期后自动恢复。本机不会有任何更改。")
                    : L3("Acknowledge this finding?\n\n{0}\nReason: {1}\n\nIt stays visible in Findings and the ledger. Nothing on this PC is changed.",
                         "Ghi nhận phát hiện này?\n\n{0}\nLý do: {1}\n\nNó vẫn hiển thị trong Phát hiện và sổ quyết định. Không thay đổi gì trên máy này.",
                         "确认知悉此发现？\n\n{0}\n原因：{1}\n\n它仍会显示在发现列表和台账中。本机不会有任何更改。"),
                finding.Title(Lang), reason);
            if (FluentMessageBox.Show(this, question,
                    L3("Security Operations (AiSOC)",
                        "Vận hành bảo mật (AiSOC)", "安全运营 (AiSOC)"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) !=
                    DialogResult.Yes)
                return;
            AiSocIncident incident = SelectedIncident;
            bool written = AiSocCore.AppendDecision(action, finding.Id,
                incident != null ? incident.Id : string.Empty,
                reason, expires);
            if (!written) {
                SetStatus(L3(
                    "The decision was not recorded (reason/expiry refused or ledger unwritable). Nothing was changed.",
                    "Quyết định chưa được ghi (lý do/thời hạn bị từ chối hoặc không ghi được sổ). Chưa thay đổi gì.",
                    "决策未记录（原因/到期被拒绝或台账不可写）。未做任何更改。"));
                return;
            }
            _ledger = AiSocCore.LoadLedger();
            if (_reason != null) _reason.Text = string.Empty;
            RenderAll();
            SetStatus(suppress
                ? L3("Suppressed for 7 days and recorded in the ledger.",
                     "Đã ẩn 7 ngày và ghi vào sổ quyết định.",
                     "已抑制 7 天并记录到台账。")
                : L3("Acknowledged and recorded in the ledger.",
                     "Đã ghi nhận và ghi vào sổ quyết định.",
                     "已确认知悉并记录到台账。"));
        }

        void ExportRedacted()
        {
            if (_collect == null) {
                SetStatus(L3("Refresh signals first, then export.",
                    "Hãy làm mới tín hiệu trước, rồi xuất.",
                    "请先刷新信号，再导出。"));
                return;
            }
            using (var dialog = new SaveFileDialog()) {
                dialog.Filter = L3("Text file (*.txt)|*.txt|All files (*.*)|*.*",
                    "Tệp văn bản (*.txt)|*.txt|Mọi tệp (*.*)|*.*",
                    "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*");
                dialog.FileName = "aisoc-export-" +
                    DateTime.UtcNow.ToString("yyyyMMdd-HHmm",
                        CultureInfo.InvariantCulture) + ".txt";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try {
                    string text = AiSocCore.BuildRedactedExport(
                        _collect, _ledger, ReportRedactionHelper.Load());
                    File.WriteAllText(dialog.FileName, text,
                        new UTF8Encoding(false));
                    AiSocCore.AppendDecision("export", string.Empty,
                        string.Empty,
                        "redacted export, " + _collect.Incidents.Count +
                        " incident(s)", null);
                    _ledger = AiSocCore.LoadLedger();
                    RenderLedger();
                    SetStatus(L3("Redacted export written to ",
                            "Đã xuất bản đã che tới ",
                            "脱敏导出已写入 ") + dialog.FileName);
                } catch (Exception ex) {
                    AppLog.Error("AiSocPanel.ExportRedacted", ex);
                    SetStatus(L3(
                        "Export failed; see the app log. Nothing was sent anywhere.",
                        "Xuất thất bại; xem nhật ký ứng dụng. Không gửi đi đâu cả.",
                        "导出失败；请查看应用日志。未向任何地方发送。"));
                }
            }
        }

        void CopySummary()
        {
            if (_collect == null) {
                SetStatus(L3("Refresh signals first.",
                    "Hãy làm mới tín hiệu trước.", "请先刷新信号。"));
                return;
            }
            try {
                string text = AiSocCore.BuildRedactedExport(
                    _collect, _ledger, ReportRedactionHelper.Load());
                Clipboard.SetText(text);
                SetStatus(L3(
                    "Redacted summary copied to the clipboard.",
                    "Đã sao chép tóm tắt đã che vào bộ nhớ tạm.",
                    "脱敏摘要已复制到剪贴板。"));
            } catch (Exception ex) {
                AppLog.Error("AiSocPanel.CopySummary", ex);
                SetStatus(L3("Copy failed; see the app log.",
                    "Sao chép thất bại; xem nhật ký ứng dụng.",
                    "复制失败；请查看应用日志。"));
            }
        }
    }
}
