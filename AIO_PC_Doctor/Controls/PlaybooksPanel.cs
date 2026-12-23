using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// PlaybooksPanel — Guided Remediation category (R2).
    ///
    /// Flow enforced by the UI (owner safety flow, 2026-12-19):
    /// pick playbook -> Start begins with READ-ONLY checks only ->
    /// before the first Change step is opened or marked done, the
    /// user must explicitly confirm and a System Restore Point is
    /// created+verified (continuing without one is a separate
    /// explicit choice) -> one change at a time -> Verify ->
    /// Evidence/Report -> Finish, or Rollback guidance.
    /// Evidence-only playbooks change nothing and never demand a
    /// restore point. Every event is audit-logged.
    ///
    /// Playbooks contain NO remediation code of their own: steps link to
    /// Cleaner / Network / Startup / Drivers / Overview / Diagnostics /
    /// Software / Alerts tabs via NavigateRequested (MainForm maps keys
    /// to tabs). Rollback = per-step undo text + Restore &amp; Undo tab +
    /// the restore point created at start, with honest limits printed.
    /// </summary>
    public sealed class PlaybooksPanel : UserControl, IThemeable {
        internal event Func<string, bool> NavigateRequested; // returns true only when the target tab actually opened

        readonly ToolTip _toolTip = new ToolTip();
        Label _status;
        bool _busy;

        PanelUi.BufferedListView _playbookList;
        PanelUi.BufferedListView _stepList;
        TextBox _detail;
        FluentButton _startBtn;
        FluentButton _openToolBtn;
        FluentButton _doneBtn;
        FluentButton _skipBtn;
        FluentButton _verifyBtn;
        FluentButton _rollbackBtn;
        FluentButton _finishBtn;
        FluentButton _evidenceBtn;
        FluentButton _printerBtn;
        FluentButton _updateBtn;
        FluentButton _bsodBtn;
        Panel _header;
        ComboBox _groupFilter;
        TextBox _searchBox;
        Label _quickLbl;
        bool _loadingCatalog;

        List<Playbook> _catalog = new List<Playbook>();
        Playbook _active;
        bool _restorePointCreated;
        bool _changeGatePassed;
        readonly HashSet<int> _doneSteps = new HashSet<int>();
        readonly HashSet<int> _skippedSteps = new HashSet<int>();

        public PlaybooksPanel()
        {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            _toolTip.Popup += OnToolTipPopup;
            _toolTip.InitialDelay = 450;
            _toolTip.AutoPopDelay = 12000;
            BuildUi();
            ApplyTheme(ThemeManager.Current);
            LoadCatalog();
        }

        void BuildUi()
        {
            Padding = new Padding(Draw.SI(14), Draw.SI(10), Draw.SI(14), Draw.SI(10));
            TableLayoutPanel root = PanelUi.Rows(74, 42, 0, 0, 118, 30);
            _header = PanelUi.Header(
                L3("GUIDED REMEDIATION", "KHẮC PHỤC CÓ HƯỚNG DẪN", "指导修复"),
                L3("Remediation Playbooks", "Playbook khắc phục", "修复操作手册"),
                L3("Read-only checks first, confirm before any change, then verify and collect evidence.",
                  "Kiểm tra chỉ đọc trước, xác nhận trước mọi thay đổi, rồi kiểm chứng và thu thập bằng chứng.",
                  "先只读检查，任何更改前先确认，然后验证并收集证据。"));
            root.Controls.Add(_header, 0, 0);

            FlowLayoutPanel bar = PanelUi.Toolbar();
            // Grouping + search first (2026-12-23): catalog is grouped
            // Network/Mail/Performance/System/Security/Onboarding in
            // the ListView itself (ListViewGroup = no extra handles);
            // this combo + search only filter which groups show.
            _searchBox = new TextBox
            {
                Width = Draw.SI(190),
                Font = Typography.Get(10f, Typography.Weight.Regular),
                Margin = new Padding(0, Draw.SI(4), Draw.SI(8), Draw.SI(4)),
                AccessibleName = L3("Search playbooks", "Tìm playbook", "搜索操作手册")
            };
            _searchBox.TextChanged += (s2, e2) => { if (!_loadingCatalog) LoadCatalog(); };
            _groupFilter = PanelUi.Combo(GroupFilterItems(), 0, 190);
            _groupFilter.SelectedIndexChanged += (s2, e2) => { if (!_loadingCatalog) LoadCatalog(); };
            _quickLbl = PanelUi.Label(L3("Quick:", "Nhanh:", "快捷："),
                9.5f, Typography.Weight.Semibold, true);
            _startBtn = PanelUi.Button(I18n.T("Start Playbook (read-only checks first)"), 340,
                ButtonKind.Primary, StartPlaybook);
            _openToolBtn = PanelUi.Button(I18n.T("Open Linked Tool"), 170, ButtonKind.Standard,
                OpenLinkedTool);
            _doneBtn = PanelUi.Button(I18n.T("Mark Step Done"), 150, ButtonKind.Standard,
                () => MarkStep(true));
            _skipBtn = PanelUi.Button(I18n.T("Skip Step"), 110, ButtonKind.Subtle,
                () => MarkStep(false));
            _verifyBtn = PanelUi.Button(I18n.T("Verify Result"), 140, ButtonKind.Standard,
                VerifyResult);
            _rollbackBtn = PanelUi.Button(I18n.T("Rollback Guidance"), 180, ButtonKind.Subtle,
                RollbackGuidance);
            _finishBtn = PanelUi.Button(I18n.T("Finish Playbook"), 160, ButtonKind.Standard,
                FinishPlaybook);
            _evidenceBtn = PanelUi.Button(I18n.T("Evidence / Report"), 170, ButtonKind.Standard,
                OpenEvidenceReport);
            _printerBtn = PanelUi.Button(I18n.T("Printer Troubleshooter"), 220,
                ButtonKind.Standard, () => OpenTroubleshooters(0));
            _updateBtn = PanelUi.Button(I18n.T("Windows Update Troubleshooter"), 280,
                ButtonKind.Standard, () => OpenTroubleshooters(1));
            _bsodBtn = PanelUi.Button(I18n.T("Crash Dumps (BSOD)"), 200,
                ButtonKind.Standard, () => OpenTroubleshooters(2));
            Hover(_printerBtn,
                "What it does: read-only printer checks (spooler, default, offline, stuck queue), then confirmed fixes.",
                "Kiểm tra máy in chỉ đọc (spooler, mặc định, offline, hàng đợi kẹt), rồi sửa có xác nhận.",
                "只读打印机检查（后台处理程序、默认打印机、脱机、卡住的队列），然后确认修复。");
            Hover(_updateBtn,
                "What it does: read-only Windows Update checks, then confirmed cache reset / scan.",
                "Kiểm tra Windows Update chỉ đọc, rồi đặt lại bộ nhớ đệm / quét có xác nhận.",
                "只读 Windows 更新检查，然后确认重置缓存/扫描。");
            Hover(_bsodBtn,
                "What it does: read-only crash-dump triage with bugcheck explanation. No certain root-cause claims.",
                "Phân tích crash dump chỉ đọc kèm giải thích mã lỗi. Không khẳng định chắc nguyên nhân.",
                "只读崩溃转储分析及错误代码解释。不肯定断言根本原因。");
            Hover(_startBtn,
                "What it does: starts the playbook with read-only checks.\nCaution: before the first change step you must confirm, and a verified restore point is created then.",
                "Bắt đầu playbook với kiểm tra chỉ đọc. Trước bước thay đổi đầu tiên bạn phải xác nhận và điểm khôi phục được tạo khi đó.",
                "以只读检查开始操作手册。第一个更改步骤前必须确认，届时创建已验证的还原点。");
            Hover(_evidenceBtn,
                "What it does: opens Reports, Alerts & Audit > Reports & Dispatch to export evidence for the ticket.\nCaution: exporting changes nothing on this PC.",
                "Mở Báo cáo, Cảnh báo & Kiểm toán > Báo cáo & Gửi đi để xuất bằng chứng cho ticket.",
                "打开报告、警报与审计 > 报告与分发，导出工单证据。");
            Hover(_rollbackBtn,
                "What it does: shows per-step undo + restore options.\nCaution: read limits before using System Restore.",
                "Hiển thị cách hoàn tác từng bước và khôi phục.",
                "显示每步撤销和恢复选项。");
            // One consistent toolbar style (rule 4): measured buttons,
            // primary first, workflow left-to-right, quick
            // troubleshooters last behind a label; wraps as a whole
            // because PanelUi.Toolbar is AutoSize in an AutoSize row.
            bar.Controls.AddRange(new Control[]
            {
                _searchBox, _groupFilter,
                _startBtn, _openToolBtn, _doneBtn, _skipBtn,
                _verifyBtn, _evidenceBtn, _rollbackBtn, _finishBtn,
                _quickLbl, _printerBtn, _updateBtn, _bsodBtn
            });
            root.Controls.Add(bar, 0, 1);

            _playbookList = PanelUi.ListView(
                new[] { I18n.T("Playbook"), I18n.T("Symptom"), I18n.T("Steps") },
                new[] { 320, 640, 80 });
            _playbookList.SelectedIndexChanged += (s, e) => OnPlaybookSelected();
            root.Controls.Add(_playbookList, 0, 2);

            _stepList = PanelUi.ListView(
                new[] { "#", I18n.T("Step"), I18n.T("Type"), I18n.T("Linked tool"), I18n.T("State") },
                new[] { 50, 520, 130, 220, 140 });
            _stepList.SelectedIndexChanged += (s, e) => UpdateStepDetail();
            root.Controls.Add(_stepList, 0, 3);

            _detail = PanelUi.LogBox(
                I18n.T("Pick a playbook. Safety flow: read-only checks first -> confirm before " +
                "the first change (verified restore point then) -> one change at a time -> " +
                "verify -> evidence/report -> rollback if verification fails. Every step is audit-logged. " +
                "Restore-point limits: rolls back system files/registry/drivers, NOT personal " +
                "files and not secure-erase/deleted data."));
            root.Controls.Add(_detail, 0, 4);

            _status = PanelUi.Label(I18n.T("Ready."), 9f, Typography.Weight.Regular, true);
            root.Controls.Add(_status, 0, 5);
            Controls.Add(root);
        }


        // EN/VI/zh for every string owned by this panel and for the
        // catalog data (rule 1, 2026-12-23): titles, symptoms, step
        // titles/details, undo text and linked-tool labels all carry
        // three languages in PlaybookHelper. Empty VI/zh falls back
        // to EN, never to a stale previous language.
        static string L3(string en, string vn, string zh)
        {
            if (OptionsHelper.CurrentOptions == null) return en;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN)
                return string.IsNullOrEmpty(vn) ? en : vn;
            if (OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.CN)
                return string.IsNullOrEmpty(zh) ? en : zh;
            return en;
        }

        static readonly string[] GroupKeys =
            { "network", "mail", "performance", "system", "security", "onboarding" };

        static string GroupKeyFor(string id)
        {
            switch (id)
            {
                case "network-broken":
                case "wifi-captive-portal":
                case "vpn-remote-access":
                case "domain-trust": return "network";
                case "outlook-profile":
                case "teams-cache": return "mail";
                case "slow-startup":
                case "disk-full":
                case "high-cpu-memory": return "performance";
                case "suspected-malware":
                case "bsod-evidence": return "security";
                case "new-employee-setup": return "onboarding";
                default: return "system"; // update, driver, printer, future ids
            }
        }

        static string GroupName(string key)
        {
            switch (key)
            {
                case "network": return L3("Network", "Mạng", "网络");
                case "mail": return L3("Mail & Collaboration", "Thư & cộng tác", "邮件与协作");
                case "performance": return L3("Performance", "Hiệu năng", "性能");
                case "security": return L3("Security", "Bảo mật", "安全");
                case "onboarding": return L3("Onboarding", "Nhân viên mới", "入职");
                default: return L3("System", "Hệ thống", "系统");
            }
        }

        string[] GroupFilterItems()
        {
            var items = new List<string>();
            items.Add(L3("All groups", "Tất cả nhóm", "全部组"));
            foreach (string key in GroupKeys) items.Add(GroupName(key));
            return items.ToArray();
        }

        void Hover(Control control, string english, string vietnamese, string chinese)
        {
            // Resolve language at display time, never frozen at
            // construction: switching EN/VI/zh after the panel is
            // built must retranslate tooltips too (2026-12-22).
            control.Tag = new[] { english, vietnamese, chinese };
            _toolTip.SetToolTip(control, L3(english, vietnamese, chinese));
        }

        void OnToolTipPopup(object sender, PopupEventArgs e)
        {
            string[] pair = e.AssociatedControl != null
                ? e.AssociatedControl.Tag as string[] : null;
            if (pair != null && pair.Length >= 2)
                _toolTip.SetToolTip(e.AssociatedControl,
                    L3(pair[0], pair[1], pair.Length > 2 ? pair[2] : pair[0]));
        }

        void SetStatus(string text)
        {
            PanelUi.Ui(this, () => { _status.Text = text; });
        }

        void LoadCatalog()
        {
            if (_loadingCatalog) return;
            _loadingCatalog = true;
            try
            {
                if (_catalog.Count == 0) _catalog = PlaybookHelper.Catalog();
                Playbook keep = _active ?? SelectedPlaybook();
                string keepId = keep != null ? keep.Id : null;
                string group = _groupFilter != null && _groupFilter.SelectedIndex > 0
                    ? GroupKeys[_groupFilter.SelectedIndex - 1] : null;
                string q = _searchBox == null ? string.Empty
                    : (_searchBox.Text ?? string.Empty).Trim();
                _playbookList.ShowGroups = true;
                _playbookList.BeginUpdate();
                _playbookList.Items.Clear();
                _playbookList.Groups.Clear();
                var groups = new Dictionary<string, ListViewGroup>();
                var counts = new Dictionary<string, int>();
                foreach (string key in GroupKeys) counts[key] = 0;
                foreach (Playbook p in _catalog)
                {
                    string key = GroupKeyFor(p.Id);
                    if (group != null && key != group) continue;
                    if (q.Length > 0 &&
                        p.TitleEn.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        p.TitleVn.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        p.SymptomEn.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        p.SymptomVn.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        p.TitleZh.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        p.SymptomZh.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    ListViewGroup grp;
                    if (!groups.TryGetValue(key, out grp))
                    {
                        grp = new ListViewGroup(key, GroupName(key));
                        groups[key] = grp;
                        _playbookList.Groups.Add(grp);
                    }
                    counts[key]++;
                    ListViewItem item = new ListViewItem(new[]
                    {
                        L3(p.TitleEn, p.TitleVn, p.TitleZh),
                        L3(p.SymptomEn, p.SymptomVn, p.SymptomZh),
                        p.Steps.Count.ToString()
                    });
                    item.Tag = p;
                    item.Group = grp;
                    _playbookList.Items.Add(item);
                }
                // Group headers carry the count once (rule 6).
                foreach (KeyValuePair<string, ListViewGroup> kv in groups)
                    kv.Value.Header = GroupName(kv.Key) + " (" + counts[kv.Key] + ")";
                _playbookList.EndUpdate();
                ListViewItem select = null;
                foreach (ListViewItem row in _playbookList.Items)
                {
                    Playbook book = row.Tag as Playbook;
                    if (book != null && book.Id == keepId) { select = row; break; }
                }
                if (select == null && _playbookList.Items.Count > 0)
                    select = _playbookList.Items[0];
                if (select != null)
                {
                    select.Selected = true;
                    select.EnsureVisible();
                }
                else
                {
                    _stepList.Items.Clear();
                    _detail.Text = L3("No playbook matches this group/search.",
                        "Không có playbook nào khớp nhóm/tìm kiếm này.",
                        "没有操作手册符合此组/搜索。");
                }
            }
            finally { _loadingCatalog = false; }
            UpdateToolbarState();
        }

        void UpdateToolbarState()
        {
            bool hasSelection = SelectedPlaybook() != null;
            bool running = _active != null;
            if (_startBtn == null) return;
            _startBtn.Enabled = hasSelection && !running && !_busy;
            _openToolBtn.Enabled = running && !_busy;
            _doneBtn.Enabled = running && !_busy;
            _skipBtn.Enabled = running && !_busy;
            _verifyBtn.Enabled = running && !_busy;
            _finishBtn.Enabled = running && !_busy;
            _rollbackBtn.Enabled = (running || hasSelection) && !_busy;
            _evidenceBtn.Enabled = (running || hasSelection) && !_busy;
        }

        internal void OpenUpdatePlaybook()
        {
            foreach (ListViewItem row in _playbookList.Items)
            {
                Playbook book = row.Tag as Playbook;
                if (book != null && book.Id == "update-failed")
                {
                    row.Selected = true;
                    row.EnsureVisible();
                    return;
                }
            }
        }

        Playbook SelectedPlaybook()
        {
            if (_playbookList.SelectedItems.Count != 1) return null;
            return _playbookList.SelectedItems[0].Tag as Playbook;
        }

        void OnPlaybookSelected()
        {
            Playbook p = SelectedPlaybook();
            if (p == null) return;
            if (_active != null && !string.Equals(_active.Id, p.Id, StringComparison.Ordinal))
            {
                // Switching catalog selection does not abandon the active
                // run silently; steps below still show the active one.
                SetStatus(L3("Playbook '", "Playbook '", "操作手册 '") +
                    L3(_active.TitleEn, _active.TitleVn, _active.TitleZh) +
                    L3("' is active. Finish it before starting another.",
                       "' đang chạy. Hoàn thành trước khi bắt đầu cái khác.",
                       "' 正在运行。完成后再开始另一个。"));
                RenderSteps(_active);
                return;
            }
            RenderSteps(p);
            UpdateToolbarState();
            _detail.Text = L3(p.TitleEn, p.TitleVn, p.TitleZh) + "\r\n" +
                L3(p.SymptomEn, p.SymptomVn, p.SymptomZh) + "\r\n\r\n" +
                L3("Press Start Playbook: read-only checks come first. Before the first " +
                  "change step you confirm explicitly and a verified restore point is created.",
                  "Bấm Bắt đầu Playbook: kiểm tra chỉ đọc trước. Trước bước thay đổi đầu tiên " +
                  "bạn xác nhận rõ ràng và điểm khôi phục được tạo, kiểm chứng.",
                  "按开始操作手册：先只读检查。第一个更改步骤前您明确确认，并创建已验证的还原点。");
        }

        void RenderSteps(Playbook p)
        {
            PanelUi.Ui(this, () =>
            {
                _stepList.BeginUpdate();
                _stepList.Items.Clear();
                for (int i = 0; i < p.Steps.Count; i++)
                {
                    PlaybookStep step = p.Steps[i];
                    string state = _active == null
                        ? L3("not started", "chưa bắt đầu", "未开始")
                        : _doneSteps.Contains(i) ? L3("DONE", "XONG", "完成")
                        : _skippedSteps.Contains(i) ? L3("SKIPPED", "ĐÃ BỎ QUA", "已跳过")
                        : L3("pending", "đang chờ", "待处理");
                    ListViewItem item = new ListViewItem(new[]
                    {
                        (i + 1).ToString(),
                        L3(step.TitleEn, step.TitleVn, step.TitleZh),
                        step.Kind == PlaybookStepKind.Change
                            ? L3("CHANGE (confirm)", "THAY ĐỔI (xác nhận)", "更改（确认）")
                            : step.Kind == PlaybookStepKind.Evidence
                                ? L3("EVIDENCE", "BẰNG CHỨNG", "证据")
                                : L3("READ-ONLY", "CHỈ ĐỌC", "只读"),
                        step.NavigateLabel.Length > 0
                            ? L3(step.NavigateLabel, step.NavigateLabelVn, step.NavigateLabelZh)
                            : L3("(manual)", "(thủ công)", "（手动）"),
                        state
                    });
                    item.Tag = i;
                    _stepList.Items.Add(item);
                }
                _stepList.EndUpdate();
            });
        }

        int SelectedStepIndex()
        {
            if (_stepList.SelectedItems.Count != 1) return -1;
            object tag = _stepList.SelectedItems[0].Tag;
            return tag is int ? (int)tag : -1;
        }

        void UpdateStepDetail()
        {
            Playbook p = _active ?? SelectedPlaybook();
            int index = SelectedStepIndex();
            if (p == null || index < 0 || index >= p.Steps.Count) return;
            PlaybookStep step = p.Steps[index];
            _detail.Text = L3("Step ", "Bước ", "步骤 ") +
                (index + 1) + "/" + p.Steps.Count + ": " +
                L3(step.TitleEn, step.TitleVn, step.TitleZh) + "\r\n\r\n" +
                L3(step.DetailEn, step.DetailVn, step.DetailZh) +
                (step.UndoEn.Length > 0
                    ? L3("\r\n\r\nUndo for this step: ", "\r\n\r\nHoàn tác bước này: ",
                         "\r\n\r\n此步骤的撤销：") +
                      L3(step.UndoEn, step.UndoVn, step.UndoZh)
                    : L3("\r\n\r\nRead-only step: nothing to undo.",
                        "\r\n\r\nBước chỉ đọc: không có gì để hoàn tác.",
                        "\r\n\r\n只读步骤：无需撤销。"));
        }

        void StartPlaybook()
        {
            if (_busy) return;
            Playbook p = SelectedPlaybook();
            if (p == null)
            {
                SetStatus(L3("Select a playbook first.", "Chọn playbook trước.", "请先选择操作手册。"));
                return;
            }
            if (_active != null)
            {
                SetStatus(L3("Finish the active playbook first.", "Hoàn thành playbook đang chạy trước.", "请先完成正在运行的操作手册。"));
                return;
            }
            // Read-only checks first: starting changes nothing and
            // creates no restore point. The confirmation + verified
            // restore point gate runs before the first Change step
            // (EnsureChangeGate), so evidence-only playbooks never
            // demand one.
            _active = p;
            _restorePointCreated = false;
            _changeGatePassed = false;
            _doneSteps.Clear();
            _skippedSteps.Clear();
            AuditChainHelper.Append("PlaybookStarted",
                p.Id + " (" + p.TitleEn + "), read-only checks first.");
            RenderSteps(p);
            if (_stepList.Items.Count > 0) _stepList.Items[0].Selected = true;
            UpdateStepDetail();
            UpdateToolbarState();
            SetStatus(L3("Playbook started: ", "Đã bắt đầu playbook: ", "已开始操作手册：") +
                L3(p.TitleEn, p.TitleVn, p.TitleZh) +
                L3(" (read-only checks first; confirm before any change).",
                   " (kiểm tra chỉ đọc trước; xác nhận trước mọi thay đổi).",
                   "（先只读检查；任何更改前先确认）。"));
        }

        // Gate before the first Change step: explicit confirmation,
        // then a verified restore point. Continuing without one is
        // a separate explicit choice. ReadOnly/Evidence steps and
        // later Change steps pass straight through.
        void EnsureChangeGate(int index, Action proceed)
        {
            Playbook p = _active;
            if (p == null || index < 0 || index >= p.Steps.Count) return;
            if (p.Steps[index].Kind != PlaybookStepKind.Change || _changeGatePassed)
            {
                proceed();
                return;
            }
            if (_busy) return;
            DialogResult confirm = FluentMessageBox.Show(this,
                L3("Step " + (index + 1) + " CHANGES this PC:\r\n" +
                  p.Steps[index].TitleEn + "\r\n\r\n" +
                  "Confirm to proceed. A System Restore Point will be " +
                  "created and verified first; read-only checks are done.",
                  "Bước " + (index + 1) + " THAY ĐỔI máy này:\r\n" +
                  p.Steps[index].TitleVn + "\r\n\r\n" +
                  "Xác nhận để tiếp tục. System Restore Point sẽ được tạo " +
                  "và kiểm chứng trước; kiểm tra chỉ đọc đã xong.",
                  "步骤 " + (index + 1) + " 将更改此电脑：\r\n" +
                  p.Steps[index].TitleZh + "\r\n\r\n" +
                  "确认继续。将先创建并验证系统还原点；只读检查已完成。"),
                L3("Confirm change step", "Xác nhận bước thay đổi", "确认更改步骤"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                AuditChainHelper.Append("PlaybookChangeDeclined",
                    p.Id + " step " + (index + 1) + ": user declined change confirmation.");
                SetStatus(L3("Change step not confirmed - nothing was changed.",
                    "Chưa xác nhận bước thay đổi - không có gì bị thay đổi.",
                    "未确认更改步骤——未更改任何内容。"));
                return;
            }
            _busy = true;
            SetStatus(L3("Creating System Restore Point (verified)...",
                "Đang tạo điểm khôi phục hệ thống (kiểm chứng)...",
                "正在创建系统还原点（已验证）..."));
            string description = "AIO Playbook: " + p.TitleEn;
            Task.Run(() =>
            {
                string message;
                bool created = TweakUndoHelper.CreateRestorePointVerified(
                    description, out message);
                PanelUi.Ui(this, () =>
                {
                    _busy = false;
                    if (!created)
                    {
                        DialogResult choice = FluentMessageBox.Show(this,
                            L3("Restore point could NOT be created/verified:\r\n",
                               "Không tạo/kiểm chứng được điểm khôi phục:\r\n",
                               "无法创建/验证还原点：\r\n") + message +
                            L3("\r\n\r\nContinue the change WITHOUT a restore point? " +
                            "Rollback will then rely only on per-step undo. (Windows " +
                            "throttles restore points to one per 24 h by default - a " +
                            "recent point may already cover you; check Restore & Undo.)",
                            "\r\n\r\nTiếp tục thay đổi KHÔNG có điểm khôi phục? " +
                            "Hoàn tác sẽ chỉ dựa vào cách hoàn tác từng bước. (Windows " +
                            "mặc định giới hạn một điểm khôi phục mỗi 24 giờ - điểm gần đây " +
                            "có thể đã bao phủ; kiểm tra Khôi phục & Hoàn tác.)",
                            "\r\n\r\n在没有还原点的情况下继续更改？回滚将仅依赖每步撤销。" +
                            "（Windows 默认每 24 小时限制一个还原点——最近的还原点可能已覆盖；" +
                            "请检查恢复与撤销。）"),
                            L3("Playbook safety", "An toàn playbook", "操作手册安全"),
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning);
                        if (choice != DialogResult.Yes)
                        {
                            AuditChainHelper.Append("PlaybookChangeAborted",
                                p.Id + " step " + (index + 1) +
                                ": aborted, restore point failed: " + message);
                            SetStatus(L3("Change step not started (no restore point).",
                                "Chưa bắt đầu bước thay đổi (không có điểm khôi phục).",
                                "未开始更改步骤（无还原点）。"));
                            return;
                        }
                    }
                    _restorePointCreated = created;
                    _changeGatePassed = true;
                    AuditChainHelper.Append("PlaybookChangeConfirmed",
                        p.Id + " step " + (index + 1) + ", restore point " +
                        (created ? "created+verified" : "NOT created, user continued") + ".");
                    proceed();
                });
            });
        }

        void OpenTroubleshooters(int tab)
        {
            using (TroubleshootersForm form = new TroubleshootersForm(tab))
                form.ShowDialog(this);
        }

        void OpenEvidenceReport()
        {
            Func<string, bool> handler = NavigateRequested;
            bool opened = handler != null && handler("reports");
            Playbook p = _active ?? SelectedPlaybook();
            AuditChainHelper.Append(opened ? "PlaybookEvidenceOpened" : "PlaybookEvidenceOpenFailed",
                (p != null ? p.Id : "(none)") +
                ": Reports & Dispatch evidence/report link.");
            SetStatus(opened
                ? L3("Opened Reports & Dispatch - export the HTML report as ticket evidence.",
                     "Đã mở Báo cáo & Gửi đi - xuất báo cáo HTML làm bằng chứng ticket.",
                     "已打开报告与分发——导出 HTML 报告作为工单证据。")
                : L3("Could not open Reports & Dispatch (target not available).",
                     "Không mở được Báo cáo & Gửi đi (đích không khả dụng).",
                     "无法打开报告与分发（目标不可用）。"));
        }

        void OpenLinkedTool()
        {
            Playbook p = _active ?? SelectedPlaybook();
            int index = SelectedStepIndex();
            if (p == null || index < 0 || index >= p.Steps.Count)
            {
                SetStatus(L3("Select a step first.", "Chọn bước trước.", "请先选择步骤。"));
                return;
            }
            PlaybookStep step = p.Steps[index];
            EnsureChangeGate(index, () => OpenLinkedToolConfirmed(p, index));
        }

        void OpenLinkedToolConfirmed(Playbook p, int index)
        {
            PlaybookStep step = p.Steps[index];
            if (step.NavigateTo.Length == 0)
            {
                SetStatus(L3("This is a manual step (Windows Settings / physical check).",
                    "Đây là bước thủ công (Cài đặt Windows / kiểm tra vật lý).",
                    "这是手动步骤（Windows 设置/实物检查）。"));
                return;
            }
            Func<string, bool> handler = NavigateRequested;
            bool opened = handler != null && handler(step.NavigateTo);
            AuditChainHelper.Append(opened ? "PlaybookStepToolOpened" : "PlaybookStepToolOpenFailed",
                p.Id + " step " + (index + 1) + " -> " + step.NavigateTo +
                (opened ? string.Empty : " (target tab not found/disabled)"));
            SetStatus(opened
                ? L3("Opened linked tool for step ", "Đã mở công cụ liên kết cho bước ",
                     "已打开步骤的链接工具 ") + (index + 1) +
                  L3(". Return here to mark it done.", ". Quay lại đây để đánh dấu xong.",
                     "。返回此处标记完成。")
                : L3("Could not open the linked tool for step ",
                     "Không mở được công cụ liên kết cho bước ",
                     "无法打开步骤的链接工具 ") + (index + 1) +
                  L3(" (target '", " (đích '", "（目标 '") + step.NavigateTo +
                  L3("' not available). Do this step manually.",
                     "' không khả dụng). Làm bước này thủ công.",
                     "' 不可用）。请手动完成此步骤。"));
        }

        void MarkStep(bool done)
        {
            if (_active == null)
            {
                SetStatus(L3("Start the playbook first (read-only checks).",
                    "Bắt đầu playbook trước (kiểm tra chỉ đọc).",
                    "请先开始操作手册（只读检查）。"));
                return;
            }
            int index = SelectedStepIndex();
            if (index < 0)
            {
                SetStatus(L3("Select a step first.", "Chọn bước trước.", "请先选择步骤。"));
                return;
            }
            if (done)
            {
                EnsureChangeGate(index, () => MarkStepConfirmed(true, index));
                return;
            }
            MarkStepConfirmed(false, index);
        }

        void MarkStepConfirmed(bool done, int index)
        {
            if (done)
            {
                _doneSteps.Add(index);
                _skippedSteps.Remove(index);
            }
            else
            {
                _skippedSteps.Add(index);
                _doneSteps.Remove(index);
            }
            AuditChainHelper.Append(done ? "PlaybookStepDone" : "PlaybookStepSkipped",
                _active.Id + " step " + (index + 1) + ": " +
                _active.Steps[index].TitleEn);
            RenderSteps(_active);
            if (index + 1 < _stepList.Items.Count)
                _stepList.Items[index + 1].Selected = true;
            SetStatus(L3("Step ", "Bước ", "步骤 ") + (index + 1) +
                (done ? L3(" done.", " xong.", " 完成。")
                      : L3(" skipped.", " đã bỏ qua.", " 已跳过。")) +
                L3(" Progress: ", " Tiến độ: ", " 进度：") + _doneSteps.Count +
                L3(" done, ", " xong, ", " 完成，") + _skippedSteps.Count +
                L3(" skipped, of ", " bỏ qua, trên ", " 跳过，共 ") +
                _active.Steps.Count + ".");
        }

        void VerifyResult()
        {
            if (_active == null)
            {
                SetStatus(L3("Start the playbook first.", "Bắt đầu playbook trước.", "请先开始操作手册。"));
                return;
            }
            int remaining = _active.Steps.Count - _doneSteps.Count - _skippedSteps.Count;
            _detail.Text = L3("Verification checklist for '", "Danh sách kiểm chứng cho '",
                    "验证清单 '") +
                L3(_active.TitleEn, _active.TitleVn, _active.TitleZh) + "':\r\n" +
                L3("- Reproduce the original symptom: is it gone?\r\n",
                   "- Tái hiện triệu chứng ban đầu: đã hết chưa?\r\n",
                   "- 重现原始症状：是否已消失？\r\n") +
                L3("- Steps done: ", "- Bước đã xong: ", "- 已完成步骤：") +
                _doneSteps.Count + L3(", skipped: ", ", bỏ qua: ", "，跳过：") +
                _skippedSteps.Count + L3(", remaining: ", ", còn lại: ", "，剩余：") +
                remaining + ".\r\n" +
                L3("- If NOT fixed: use Rollback Guidance, then escalate with a Reports & " +
                "Dispatch HTML report attached (Evidence / Report button).\r\n",
                   "- Nếu CHƯA sửa được: dùng Hướng dẫn hoàn tác, rồi chuyển cấp kèm báo cáo " +
                "HTML Báo cáo & Gửi đi (nút Bằng chứng / Báo cáo).\r\n",
                   "- 如未修复：使用回滚指南，然后附上报告与分发 HTML 报告升级（证据/报告按钮）。\r\n") +
                L3("- If fixed: Finish Playbook (audit-logged).",
                   "- Nếu đã sửa: Hoàn thành Playbook (ghi kiểm toán).",
                   "- 如已修复：完成操作手册（审计记录）。");
            AuditChainHelper.Append("PlaybookVerify",
                _active.Id + ": verification checklist shown, " + remaining +
                " step(s) remaining.");
            SetStatus(remaining == 0
                ? L3("All steps handled - verify the symptom, then Finish.",
                     "Đã xử lý mọi bước - kiểm chứng triệu chứng, rồi Hoàn thành.",
                     "所有步骤已处理——验证症状，然后完成。")
                : remaining + L3(" step(s) still pending.", " bước còn chờ.", " 个步骤仍待处理。"));
        }

        void RollbackGuidance()
        {
            Playbook p = _active ?? SelectedPlaybook();
            if (p == null)
            {
                SetStatus(L3("Select a playbook first.", "Chọn playbook trước.", "请先选择操作手册。"));
                return;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(L3("Rollback guidance - ", "Hướng dẫn hoàn tác - ", "回滚指南 - ") +
                L3(p.TitleEn, p.TitleVn, p.TitleZh));
            sb.AppendLine();
            for (int i = 0; i < p.Steps.Count; i++)
            {
                if (p.Steps[i].UndoEn.Length == 0) continue;
                sb.AppendLine(L3("Step ", "Bước ", "步骤 ") + (i + 1) + " (" +
                    L3(p.Steps[i].TitleEn, p.Steps[i].TitleVn, p.Steps[i].TitleZh) +
                    "): " + L3(p.Steps[i].UndoEn, p.Steps[i].UndoVn, p.Steps[i].UndoZh));
            }
            sb.AppendLine();
            sb.AppendLine(L3("App-level undo: History & Recovery > Restore & Undo subtab (tweak history, Global " +
                "Restore Defaults, restore-point list).",
                "Hoàn tác cấp ứng dụng: Lịch sử & Khôi phục > tab Khôi phục & Hoàn tác (lịch sử tinh chỉnh, " +
                "Khôi phục mặc định toàn cục, danh sách điểm khôi phục).",
                "应用级撤销：历史与恢复 > 恢复与撤销子选项卡（调整历史、全局恢复默认、还原点列表）。"));
            sb.AppendLine(_restorePointCreated
                ? L3("System Restore: the point created at playbook start is available in " +
                  "Restore & Undo / Windows System Restore. It rolls back system " +
                  "files, registry and drivers - NOT personal files.",
                  "Khôi phục hệ thống: điểm tạo khi bắt đầu playbook có trong " +
                  "Khôi phục & Hoàn tác / Windows System Restore. Nó quay lại tệp hệ thống, " +
                  "registry và driver - KHÔNG phải tệp cá nhân.",
                  "系统还原：操作手册开始时创建的还原点可在恢复与撤销/Windows 系统还原中使用。" +
                  "它回滚系统文件、注册表和驱动程序——不回滚个人文件。")
                : L3("System Restore: NO restore point was created for this run; use " +
                  "per-step undo above or an earlier point from Restore & Undo.",
                  "Khôi phục hệ thống: KHÔNG có điểm khôi phục nào được tạo cho lần chạy này; dùng " +
                  "cách hoàn tác từng bước ở trên hoặc điểm sớm hơn từ Khôi phục & Hoàn tác.",
                  "系统还原：本次运行未创建还原点；请使用上述每步撤销或恢复与撤销中的较早还原点。"));
            _detail.Text = sb.ToString();
            AuditChainHelper.Append("PlaybookRollbackGuidance", p.Id +
                ": rollback guidance shown.");
            SetStatus(L3("Rollback guidance shown. Nothing was changed by viewing it.",
                "Đã hiện hướng dẫn hoàn tác. Xem không thay đổi gì.",
                "已显示回滚指南。查看不会更改任何内容。"));
        }

        void FinishPlaybook()
        {
            if (_active == null)
            {
                SetStatus(L3("No active playbook.", "Không có playbook đang chạy.", "没有正在运行的操作手册。"));
                return;
            }
            DialogResult fixedChoice = FluentMessageBox.Show(this,
                L3("Is the original problem fixed?\r\n\r\nYes = finish as resolved. " +
                "No = finish as NOT resolved (rollback/escalation still available).",
                "Vấn đề ban đầu đã sửa chưa?\r\n\r\nCó = hoàn thành đã giải quyết. " +
                "Không = hoàn thành CHƯA giải quyết (vẫn hoàn tác/chuyển cấp được).",
                "原始问题已修复吗？\r\n\r\n是 = 以已解决完成。" +
                "否 = 以未解决完成（仍可回滚/升级）。"),
                L3("Finish playbook", "Hoàn thành playbook", "完成操作手册"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (fixedChoice == DialogResult.Cancel) return;
            bool resolved = fixedChoice == DialogResult.Yes;
            AuditChainHelper.Append("PlaybookFinished",
                _active.Id + ": " + (resolved ? "RESOLVED" : "NOT resolved") +
                ", " + _doneSteps.Count + " done, " + _skippedSteps.Count +
                " skipped, restore point " +
                (_restorePointCreated ? "created" : "not created") + ".");
            _detail.Text = L3("Playbook '", "Playbook '", "操作手册 '") +
                L3(_active.TitleEn, _active.TitleVn, _active.TitleZh) +
                L3("' finished: ", "' đã hoàn thành: ", "' 已完成：") +
                (resolved ? L3("RESOLVED.", "ĐÃ GIẢI QUYẾT.", "已解决。")
                          : L3("NOT resolved - see Rollback Guidance " +
                    "and consider a Reports & Dispatch report for escalation.",
                    "CHƯA giải quyết - xem Hướng dẫn hoàn tác " +
                    "và cân nhắc báo cáo Báo cáo & Gửi đi để chuyển cấp.",
                    "未解决——请查看回滚指南，并考虑用报告与分发报告升级。")) +
                L3("\r\nAudit-logged. The restore point (if created) remains available " +
                "in Restore & Undo until Windows ages it out.",
                "\r\nĐã ghi kiểm toán. Điểm khôi phục (nếu đã tạo) vẫn có trong " +
                "Khôi phục & Hoàn tác cho tới khi Windows tự loại bỏ.",
                "\r\n已审计记录。还原点（如已创建）保留在恢复与撤销中，直到 Windows 将其淘汰。");
            SetStatus(L3("Playbook finished (", "Playbook đã hoàn thành (", "操作手册已完成（") +
                (resolved ? L3("resolved", "đã giải quyết", "已解决")
                          : L3("not resolved", "chưa giải quyết", "未解决")) + ").");
            _active = null;
            _restorePointCreated = false;
            _changeGatePassed = false;
            _doneSteps.Clear();
            _skippedSteps.Clear();
            Playbook selected = SelectedPlaybook();
            if (selected != null) RenderSteps(selected);
            UpdateToolbarState();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PanelUi.AuditGeometry(this, "Playbooks");
        }

        public void ApplyTheme(Palette palette)
        {
            PanelUi.ApplyTheme(this, palette);
        }
        internal void RefreshLanguage()
        {
            // Was Invalidate-only: every caption stayed in the old
            // language. Re-text toolbar/header/columns, reload the
            // grouped catalog in the new language (selection and any
            // active run are preserved by LoadCatalog), re-render steps.
            try
            {
                if (_header != null)
                    foreach (Control c in _header.Controls)
                    {
                        Label sub = c as Label;
                        if (sub != null)
                            sub.Text = L3(
                                "Read-only checks first, confirm before any change, then verify and collect evidence.",
                                "Kiểm tra chỉ đọc trước, xác nhận trước mọi thay đổi, rồi kiểm chứng và thu thập bằng chứng.",
                                "先只读检查，任何更改前先确认，然后验证并收集证据。");
                    }
                Retext(_startBtn, I18n.T("Start Playbook (read-only checks first)"), 340);
                Retext(_openToolBtn, I18n.T("Open Linked Tool"), 170);
                Retext(_doneBtn, I18n.T("Mark Step Done"), 150);
                Retext(_skipBtn, I18n.T("Skip Step"), 110);
                Retext(_verifyBtn, I18n.T("Verify Result"), 140);
                Retext(_rollbackBtn, I18n.T("Rollback Guidance"), 180);
                Retext(_finishBtn, I18n.T("Finish Playbook"), 160);
                Retext(_evidenceBtn, I18n.T("Evidence / Report"), 170);
                Retext(_printerBtn, I18n.T("Printer Troubleshooter"), 220);
                Retext(_updateBtn, I18n.T("Windows Update Troubleshooter"), 280);
                Retext(_bsodBtn, I18n.T("Crash Dumps (BSOD)"), 200);
                if (_quickLbl != null) _quickLbl.Text = L3("Quick:", "Nhanh:", "快捷：");
                if (_searchBox != null)
                    _searchBox.AccessibleName = L3("Search playbooks", "Tìm playbook", "搜索操作手册");
                if (_groupFilter != null)
                {
                    int idx = _groupFilter.SelectedIndex;
                    _loadingCatalog = true;
                    _groupFilter.Items.Clear();
                    _groupFilter.Items.AddRange(GroupFilterItems());
                    _groupFilter.SelectedIndex = Math.Max(0, Math.Min(idx, _groupFilter.Items.Count - 1));
                    _loadingCatalog = false;
                }
                if (_playbookList.Columns.Count >= 3)
                {
                    _playbookList.Columns[0].Text = I18n.T("Playbook");
                    _playbookList.Columns[1].Text = I18n.T("Symptom");
                    _playbookList.Columns[2].Text = I18n.T("Steps");
                }
                if (_stepList.Columns.Count >= 5)
                {
                    _stepList.Columns[1].Text = I18n.T("Step");
                    _stepList.Columns[2].Text = I18n.T("Type");
                    _stepList.Columns[3].Text = I18n.T("Linked tool");
                    _stepList.Columns[4].Text = I18n.T("State");
                }
                LoadCatalog();
                Playbook shown = _active ?? SelectedPlaybook();
                if (shown != null) { RenderSteps(shown); UpdateStepDetail(); }
                _status.Text = _active == null
                    ? L3("Ready.", "Sẵn sàng.", "就绪。")
                    : L3("Playbook started: ", "Đã bắt đầu playbook: ", "已开始操作手册：") +
                      L3(_active.TitleEn, _active.TitleVn, _active.TitleZh);
                UpdateToolbarState();
            }
            catch (Exception ex)
            {
                Logger.LogError("PlaybooksPanel.RefreshLanguage", ex.Message, ex.StackTrace);
            }
            Invalidate();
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
