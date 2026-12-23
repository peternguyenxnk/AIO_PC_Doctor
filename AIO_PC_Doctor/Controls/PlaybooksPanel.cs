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
        bool _inResize;
        Size _lastResizeSize;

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
        FluentButton _aboutBtn;
        FluentButton _clearSearchBtn;
        Label _guide;
        bool _verified;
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
            // No ToolTip.Popup handler: calling SetToolTip from
            // inside Popup recreates the tooltip window and
            // re-enters Popup (hover crash, build b20261223.0552:
            // log ends at panel open, no managed stack). Language
            // re-text is already done by RefreshTooltips() on
            // RefreshLanguage, so the Popup hook was redundant.
            _toolTip.InitialDelay = 450;
            _toolTip.AutoPopDelay = 12000;
            BuildUi();
            ApplyTheme(ThemeManager.Current);
            Guard("LoadCatalog", LoadCatalog);
        }

        void BuildUi()
        {
            Padding = new Padding(Draw.SI(14), Draw.SI(10), Draw.SI(14), Draw.SI(10));
            TableLayoutPanel root = PanelUi.Rows(74, 42, 42, 0, 0, 118, 30);
            _header = PanelUi.Header(
                L3("GUIDED REMEDIATION", "KHẮC PHỤC CÓ HƯỚNG DẪN", "指导修复"),
                L3("Remediation Playbooks", "Playbook khắc phục", "修复操作手册"),
                HeaderSubtitle());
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
            _searchBox.TextChanged += (s2, e2) =>
            { if (!_loadingCatalog) Guard("SearchPlaybooks", LoadCatalog); };
            _groupFilter = PanelUi.Combo(GroupFilterItems(), 0, 190);
            _groupFilter.AccessibleName = L3("Playbook group filter",
                "Bộ lọc nhóm playbook", "操作手册组筛选");
            _groupFilter.SelectedIndexChanged += (s2, e2) =>
            { if (!_loadingCatalog) Guard("FilterPlaybooks", LoadCatalog); };
            _quickLbl = PanelUi.Label(L3("Quick (separate window):", "Nhanh (cửa sổ riêng):", "快捷（单独窗口）："),
                9.5f, Typography.Weight.Semibold, true);
            // Numbered, verb-first labels: a Playbook is a MANUAL
            // checklist. Nothing here auto-fixes the PC; buttons
            // open a tool / show instructions / record your result.
            _startBtn = PanelUi.Button(StartLabel(), 340,
                ButtonKind.Primary, () => Guard("StartPlaybook", StartPlaybook));
            _openToolBtn = PanelUi.Button(OpenToolLabel(), 240, ButtonKind.Standard,
                () => Guard("OpenLinkedTool", OpenLinkedTool));
            _doneBtn = PanelUi.Button(DoneLabel(), 220, ButtonKind.Standard,
                () => Guard("MarkStepDone", () => MarkStep(true)));
            _skipBtn = PanelUi.Button(SkipLabel(), 190, ButtonKind.Subtle,
                () => Guard("SkipStep", () => MarkStep(false)));
            _verifyBtn = PanelUi.Button(VerifyLabel(), 240, ButtonKind.Standard,
                () => Guard("VerifyResult", VerifyResult));
            _rollbackBtn = PanelUi.Button(RollbackLabel(), 240, ButtonKind.Subtle,
                () => Guard("RollbackGuidance", RollbackGuidance));
            _finishBtn = PanelUi.Button(FinishLabel(), 240, ButtonKind.Standard,
                () => Guard("FinishPlaybook", FinishPlaybook));
            _evidenceBtn = PanelUi.Button(EvidenceLabel(), 240, ButtonKind.Standard,
                () => Guard("EvidenceReport", OpenEvidenceReport));
            _aboutBtn = PanelUi.Button(AboutLabel(), 220,
                ButtonKind.Subtle, () => Guard("AboutPlaybooks", ShowAbout));
            _clearSearchBtn = PanelUi.Button(ClearSearchLabel(), 150,
                ButtonKind.Subtle, () => Guard("ClearSearch", ClearSearch));
            _printerBtn = PanelUi.Button(PrinterLabel(), 260,
                ButtonKind.Standard, () => Guard("PrinterTroubleshooter",
                    () => OpenTroubleshooters(0)));
            _updateBtn = PanelUi.Button(UpdateLabel(), 320,
                ButtonKind.Standard, () => Guard("UpdateTroubleshooter",
                    () => OpenTroubleshooters(1)));
            _bsodBtn = PanelUi.Button(BsodLabel(), 260,
                ButtonKind.Standard, () => Guard("BsodViewer",
                    () => OpenTroubleshooters(2)));
            RefreshTooltips();
            // One consistent toolbar style (rule 4): measured buttons,
            // primary first, workflow left-to-right, quick
            // troubleshooters last behind a label; wraps as a whole
            // because PanelUi.Toolbar is AutoSize in an AutoSize row.
            bar.Controls.AddRange(new Control[]
            {
                _searchBox, _clearSearchBtn, _groupFilter, _aboutBtn,
                _startBtn, _openToolBtn, _doneBtn, _skipBtn,
                _verifyBtn, _evidenceBtn, _rollbackBtn, _finishBtn,
                _quickLbl, _printerBtn, _updateBtn, _bsodBtn
            });
            root.Controls.Add(bar, 0, 1);

            // Always-visible next-action / disabled-reason line.
            // A disabled WinForms button shows no tooltip and eats
            // the click, so the reason must live here, not only in
            // a hover tip (owner: "buttons unclear, click nothing").
            _guide = PanelUi.Label(string.Empty, 9.5f,
                Typography.Weight.Semibold, false);
            // Wrap, never single-line overflow: width cap is kept
            // current in OnResize (same pattern as PanelUi.Header).
            _guide.MaximumSize = new Size(Draw.SI(900), 0);
            _guide.AccessibleName = L3("What to do next",
                "Việc cần làm tiếp theo", "下一步做什么");
            root.Controls.Add(_guide, 0, 2);

            _playbookList = PanelUi.ListView(
                new[] { I18n.T("Playbook"), I18n.T("Symptom"), I18n.T("Steps") },
                new[] { 320, 640, 80 });
            _playbookList.SelectedIndexChanged += (s, e) =>
                Guard("SelectPlaybook", OnPlaybookSelected);
            _playbookList.DoubleClick += (s, e) =>
                Guard("DoubleClickPlaybook", () =>
                {
                    if (_active == null) StartPlaybook();
                    else SetStatus(ActiveLockedText());
                });
            _playbookList.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = true;
                Guard("EnterPlaybook", () =>
                {
                    if (_active == null) StartPlaybook();
                    else SetStatus(ActiveLockedText());
                });
            };
            root.Controls.Add(_playbookList, 0, 3);

            _stepList = PanelUi.ListView(
                new[] { "#", I18n.T("Step"), I18n.T("Type"), I18n.T("Linked tool"), I18n.T("State") },
                new[] { 50, 520, 130, 220, 140 });
            _stepList.SelectedIndexChanged += (s, e) =>
                Guard("SelectStep", () => { UpdateStepDetail(); UpdateToolbarState(); });
            _stepList.DoubleClick += (s, e) =>
                Guard("DoubleClickStep", OpenLinkedTool);
            _stepList.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = true;
                Guard("EnterStep", OpenLinkedTool);
            };
            root.Controls.Add(_stepList, 0, 4);

            _detail = PanelUi.LogBox(AboutText());
            root.Controls.Add(_detail, 0, 5);

            _status = PanelUi.Label(L3("Ready - pick a playbook, then press 1) Start checklist.", "Sẵn sàng - chọn playbook, rồi bấm 1) Bắt đầu danh sách.", "就绪——选择操作手册，然后按 1) 开始清单。"), 9f, Typography.Weight.Regular, true);
            root.Controls.Add(_status, 0, 6);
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


        // ---- clear labels (EN/VI/zh, panel-owned; not I18n keys) ----
        static string HeaderSubtitle()
        {
            return L3("Manual checklist - this page does NOT auto-fix your PC. Pick a playbook, press 1) Start, do each step yourself in the linked tool, then mark it done.",
                "Danh sách kiểm tra thủ công - trang này KHÔNG tự sửa máy. Chọn playbook, bấm 1) Bắt đầu, tự làm từng bước trong công cụ liên kết, rồi đánh dấu xong.",
                "手动清单——此页面不会自动修复电脑。选择操作手册，按 1) 开始，在链接工具中亲自完成每一步，然后标记完成。");
        }
        static string StartLabel() { return L3("1) Start checklist (no auto-fix)", "1) Bắt đầu danh sách (không tự sửa)", "1) 开始清单（不自动修复）"); }
        static string OpenToolLabel() { return L3("2) Open tool for selected step", "2) Mở công cụ của bước đã chọn", "2) 打开所选步骤的工具"); }
        static string ManualLabel() { return L3("2) Show manual instructions", "2) Xem hướng dẫn thủ công", "2) 显示手动说明"); }
        static string DoneLabel() { return L3("3) Mark selected step done", "3) Đánh dấu bước đã chọn là xong", "3) 标记所选步骤完成"); }
        static string SkipLabel() { return L3("Skip selected step", "Bỏ qua bước đã chọn", "跳过所选步骤"); }
        static string VerifyLabel() { return L3("4) Check: is it fixed?", "4) Kiểm tra: đã sửa chưa?", "4) 检查：修复了吗？"); }
        static string EvidenceLabel() { return L3("Open evidence / report", "Mở bằng chứng / báo cáo", "打开证据 / 报告"); }
        static string RollbackLabel() { return L3("Undo / rollback help (view only)", "Trợ giúp hoàn tác (chỉ xem)", "撤销 / 回滚帮助（仅查看）"); }
        static string FinishLabel() { return L3("5) Finish & record result", "5) Hoàn thành & ghi kết quả", "5) 完成并记录结果"); }
        static string AboutLabel() { return L3("About: how Playbooks work", "Giới thiệu: Playbook hoạt động ra sao", "关于：操作手册如何工作"); }
        static string ClearSearchLabel() { return L3("Clear search", "Xóa tìm kiếm", "清除搜索"); }
        static string PrinterLabel() { return L3("Open Printer Troubleshooter", "Mở Khắc phục máy in", "打开打印机故障排除"); }
        static string UpdateLabel() { return L3("Open Windows Update Troubleshooter", "Mở Khắc phục Windows Update", "打开 Windows 更新故障排除"); }
        static string BsodLabel() { return L3("Open Crash Dumps (BSOD) viewer", "Mở trình xem Crash Dump (BSOD)", "打开崩溃转储 (BSOD) 查看器"); }
        string ActiveLockedText()
        {
            return L3("A checklist is already running. Finish it (5) before picking/searching another playbook - the catalog is locked so your progress is not lost.",
                "Một danh sách đang chạy. Hoàn thành nó (5) trước khi chọn/tìm playbook khác - danh mục bị khóa để không mất tiến độ.",
                "清单正在运行。先完成它（5）再选择/搜索其他操作手册——目录已锁定，以免丢失进度。");
        }

        static string AboutText()
        {
            return L3(
                "ABOUT PLAYBOOKS - READ THIS FIRST\r\n\r\n" +
                "A Playbook is a MANUAL checklist. This page does NOT auto-fix anything and does not run repairs by itself.\r\n\r\n" +
                "How to use it:\r\n" +
                "1) Pick a playbook above, then press '1) Start checklist'. Starting only unlocks the steps - it changes nothing.\r\n" +
                "2) Select a step, read it below, press '2) Open tool...' (or 'Show manual instructions'). Do the work yourself in that tool / in Windows Settings.\r\n" +
                "3) Come back here and press '3) Mark selected step done' - that only RECORDS that you did it. Or Skip the step.\r\n" +
                "4) Press '4) Check: is it fixed?' and test the original symptom yourself. The app cannot know if your printer/network/app works now.\r\n" +
                "5) Press '5) Finish & record result'.\r\n\r\n" +
                "Step types: READ-ONLY = look only, changes nothing. CHANGE = changes this PC; before the first change step the app asks you to confirm and creates a verified System Restore Point. EVIDENCE = collect/export proof for the ticket.\r\n" +
                "Undo / rollback help only SHOWS undo instructions - it does not undo anything by itself. Evidence / report only opens the report page.\r\n" +
                "Quick troubleshooters (Printer / Windows Update / BSOD) open a separate window; any fix inside there still asks for confirmation first.\r\n" +
                "Greyed-out buttons: the bold line under the toolbar always says what to do next and why a button is disabled. Double-click a playbook to start it; double-click a step to open its tool/instructions.",
                "GIỚI THIỆU PLAYBOOK - ĐỌC TRƯỚC\r\n\r\n" +
                "Playbook là danh sách kiểm tra THỦ CÔNG. Trang này KHÔNG tự sửa gì và không tự chạy sửa chữa.\r\n\r\n" +
                "Cách dùng:\r\n" +
                "1) Chọn playbook ở trên, rồi bấm '1) Bắt đầu danh sách'. Bắt đầu chỉ mở khóa các bước - không thay đổi gì.\r\n" +
                "2) Chọn một bước, đọc ở dưới, bấm '2) Mở công cụ...' (hoặc 'Xem hướng dẫn thủ công'). Tự làm trong công cụ đó / Cài đặt Windows.\r\n" +
                "3) Quay lại đây bấm '3) Đánh dấu bước đã chọn là xong' - nút này chỉ GHI LẠI là bạn đã làm. Hoặc Bỏ qua bước.\r\n" +
                "4) Bấm '4) Kiểm tra: đã sửa chưa?' và tự thử lại triệu chứng ban đầu. Ứng dụng không thể biết máy in/mạng/ứng dụng của bạn đã hoạt động chưa.\r\n" +
                "5) Bấm '5) Hoàn thành & ghi kết quả'.\r\n\r\n" +
                "Loại bước: CHỈ ĐỌC = chỉ xem, không thay đổi. THAY ĐỔI = thay đổi máy này; trước bước thay đổi đầu tiên ứng dụng yêu cầu xác nhận và tạo điểm khôi phục hệ thống đã kiểm chứng. BẰNG CHỨNG = thu thập/xuất bằng chứng cho ticket.\r\n" +
                "Trợ giúp hoàn tác chỉ HIỂN THỊ hướng dẫn - không tự hoàn tác. Bằng chứng / báo cáo chỉ mở trang báo cáo.\r\n" +
                "Khắc phục nhanh (Máy in / Windows Update / BSOD) mở cửa sổ riêng; mọi sửa chữa trong đó vẫn hỏi xác nhận trước.\r\n" +
                "Nút bị mờ: dòng chữ đậm dưới thanh công cụ luôn cho biết việc tiếp theo và lý do nút bị tắt. Nhấp đúp playbook để bắt đầu; nhấp đúp bước để mở công cụ/hướng dẫn.",
                "关于操作手册——请先阅读\r\n\r\n" +
                "操作手册是手动清单。此页面不会自动修复任何问题，也不会自行运行修复。\r\n\r\n" +
                "使用方法：\r\n" +
                "1) 在上方选择操作手册，然后按“1) 开始清单”。开始仅解锁步骤——不更改任何内容。\r\n" +
                "2) 选择一步，阅读下方说明，按“2) 打开工具…”（或“显示手动说明”）。在该工具/Windows 设置中亲自操作。\r\n" +
                "3) 返回此处按“3) 标记所选步骤完成”——这仅记录您已完成。或跳过该步骤。\r\n" +
                "4) 按“4) 检查：修复了吗？”并亲自测试原始症状。应用无法知道您的打印机/网络/应用现在是否正常。\r\n" +
                "5) 按“5) 完成并记录结果”。\r\n\r\n" +
                "步骤类型：只读 = 仅查看，不更改。更改 = 更改此电脑；第一个更改步骤前应用会要求确认并创建已验证的系统还原点。证据 = 收集/导出工单证明。\r\n" +
                "撤销/回滚帮助仅显示说明——不会自行撤销。证据/报告仅打开报告页面。\r\n" +
                "快捷故障排除（打印机/Windows 更新/BSOD）打开单独窗口；其中的任何修复仍会先要求确认。\r\n" +
                "灰色按钮：工具栏下方的粗体行始终说明下一步做什么以及按钮为何禁用。双击操作手册可开始；双击步骤可打开其工具/说明。");
        }

        void ShowAbout()
        {
            _detail.Text = AboutText();
            SetStatus(L3("About shown below. Nothing was changed. Next: pick a playbook and press 1) Start checklist.",
                "Đã hiện giới thiệu ở dưới. Không thay đổi gì. Tiếp theo: chọn playbook và bấm 1) Bắt đầu danh sách.",
                "下方已显示说明。未更改任何内容。下一步：选择操作手册并按 1) 开始清单。"));
        }

        void ClearSearch()
        {
            if (_active != null) { SetStatus(ActiveLockedText()); return; }
            _loadingCatalog = true;
            try
            {
                if (_searchBox != null) _searchBox.Text = string.Empty;
                if (_groupFilter != null && _groupFilter.Items.Count > 0)
                    _groupFilter.SelectedIndex = 0;
            }
            finally { _loadingCatalog = false; }
            LoadCatalog();
            SetStatus(L3("Search cleared - showing all playbooks. Pick one, then press 1) Start checklist.",
                "Đã xóa tìm kiếm - hiện mọi playbook. Chọn một cái, rồi bấm 1) Bắt đầu danh sách.",
                "搜索已清除——显示全部操作手册。选择一个，然后按 1) 开始清单。"));
        }

        // Every button/selection handler goes through Guard: an
        // exception in audit/navigation/a linked form must never
        // crash the shell or look like a dead click. The failure is
        // logged and shown in status + detail with the next action.
        void Guard(string action, Action body)
        {
            // Breadcrumb BEFORE the action: build b20261223.0552
            // vanished after panel open with no stack, so the last
            // action must be in app.log even if the process dies
            // natively inside it.
            try { AppLog.Info("playbooks", "action " + action); } catch { }
            try { body(); }
            catch (Exception ex)
            {
                try { Logger.LogError("PlaybooksPanel." + action, ex.Message, ex.StackTrace); }
                catch { }
                string msg = L3("Something failed in '", "Có lỗi trong '", "操作失败 '") +
                    action + "': " + ex.Message +
                    L3("\r\nNothing was auto-fixed. Your checklist state is unchanged - try again, or use About / Rollback help. Details are in app.log.",
                        "\r\nKhông có gì được tự sửa. Trạng thái danh sách không đổi - thử lại, hoặc dùng Giới thiệu / Trợ giúp hoàn tác. Chi tiết trong app.log.",
                        "\r\n未自动修复任何内容。清单状态未变——请重试，或使用关于/回滚帮助。详情见 app.log。");
                try
                {
                    if (_detail != null) _detail.Text = msg;
                    SetStatus(L3("Failed: ", "Thất bại: ", "失败：") + action +
                        " - " + ex.Message);
                    UpdateToolbarState();
                }
                catch { }
            }
        }

        // Audit logging must never crash/block the checklist.
        static void SafeAudit(string evt, string detail)
        {
            try { AuditChainHelper.Append(evt, detail); }
            catch (Exception ex)
            {
                try { Logger.LogError("PlaybooksPanel.Audit." + evt, ex.Message, ex.StackTrace); }
                catch { }
            }
        }

        // Navigation targets: normalize legacy catalog keys the
        // MainForm map does not know ('apps' step = UWP & Startup)
        // instead of silently returning false on click.
        bool SafeNavigate(string target)
        {
            string key = target == "apps" ? "startup" : target;
            Func<string, bool> handler = NavigateRequested;
            if (handler == null || string.IsNullOrEmpty(key)) return false;
            try { return handler(key); }
            catch (Exception ex)
            {
                try { Logger.LogError("PlaybooksPanel.Navigate." + key, ex.Message, ex.StackTrace); }
                catch { }
                return false;
            }
        }

        void RefreshTooltips()
        {
            Hover(_startBtn,
                "Starts the manual checklist only. Changes nothing, fixes nothing. Read-only steps first; confirm + restore point before the first CHANGE step.",
                "Chỉ bắt đầu danh sách thủ công. Không thay đổi, không tự sửa. Bước chỉ đọc trước; xác nhận + điểm khôi phục trước bước THAY ĐỔI đầu tiên.",
                "仅开始手动清单。不更改、不自动修复。先只读步骤；第一个更改步骤前确认并创建还原点。");
            Hover(_openToolBtn,
                "Opens the app tab linked to the selected step, or shows manual instructions if the step has no linked tool. You do the work there, then return and mark it done.",
                "Mở tab ứng dụng liên kết với bước đã chọn, hoặc hiện hướng dẫn thủ công nếu không có công cụ. Bạn tự làm ở đó, rồi quay lại đánh dấu xong.",
                "打开与所选步骤链接的应用选项卡；若无链接工具则显示手动说明。您在那里操作，然后返回标记完成。");
            Hover(_doneBtn,
                "Only RECORDS that you finished the selected step. It does not do the step for you.",
                "Chỉ GHI LẠI là bạn đã làm xong bước đã chọn. Nút này không làm thay bạn.",
                "仅记录您已完成所选步骤。不会替您执行。");
            Hover(_skipBtn,
                "Records the selected step as skipped and moves to the next step. Nothing is changed on the PC.",
                "Ghi bước đã chọn là đã bỏ qua và chuyển bước tiếp theo. Không thay đổi máy.",
                "将所选步骤记录为已跳过并转到下一步。不更改电脑。");
            Hover(_verifyBtn,
                "Shows a manual checklist to test whether the original problem is gone. The app does not detect the fix automatically.",
                "Hiện danh sách thủ công để thử xem vấn đề ban đầu đã hết chưa. Ứng dụng không tự phát hiện đã sửa.",
                "显示手动清单，测试原始问题是否消失。应用不会自动检测修复。");
            Hover(_evidenceBtn,
                "Opens Reports & Dispatch so you can export an HTML report as ticket evidence. Exporting changes nothing.",
                "Mở Báo cáo & Gửi đi để xuất báo cáo HTML làm bằng chứng ticket. Xuất không thay đổi gì.",
                "打开报告与分发，导出 HTML 报告作为工单证据。导出不更改任何内容。");
            Hover(_rollbackBtn,
                "View only: shows per-step undo instructions and restore options. It does NOT undo or restore anything by itself.",
                "Chỉ xem: hiện hướng dẫn hoàn tác từng bước và lựa chọn khôi phục. KHÔNG tự hoàn tác/khôi phục.",
                "仅查看：显示每步撤销说明和恢复选项。不会自行撤销或恢复。");
            Hover(_finishBtn,
                "Asks whether the problem is fixed, records the result in the audit log, and unlocks the catalog. It does not fix or undo anything.",
                "Hỏi vấn đề đã sửa chưa, ghi kết quả vào nhật ký kiểm toán và mở khóa danh mục. Không sửa/hoàn tác gì.",
                "询问问题是否已修复，将结果记录到审计日志并解锁目录。不会修复或撤销任何内容。");
            Hover(_aboutBtn,
                "Explains that Playbooks are a manual checklist with no auto-fix, and what each numbered button does.",
                "Giải thích Playbook là danh sách thủ công, không tự sửa, và chức năng từng nút đánh số.",
                "说明操作手册是手动清单、不自动修复，以及每个编号按钮的作用。");
            Hover(_clearSearchBtn,
                "Clears the search text and group filter so all playbooks show again.",
                "Xóa chữ tìm kiếm và bộ lọc nhóm để hiện lại mọi playbook.",
                "清除搜索文本和组筛选，重新显示全部操作手册。");
            Hover(_printerBtn,
                "Opens a separate Printer Troubleshooter window: read-only checks first, confirmed fixes inside that window.",
                "Mở cửa sổ Khắc phục máy in riêng: kiểm tra chỉ đọc trước, sửa có xác nhận trong cửa sổ đó.",
                "打开单独的打印机故障排除窗口：先只读检查，修复在该窗口内确认。");
            Hover(_updateBtn,
                "Opens a separate Windows Update Troubleshooter window: read-only checks first, confirmed fixes inside that window.",
                "Mở cửa sổ Khắc phục Windows Update riêng: kiểm tra chỉ đọc trước, sửa có xác nhận trong cửa sổ đó.",
                "打开单独的 Windows 更新故障排除窗口：先只读检查，修复在该窗口内确认。");
            Hover(_bsodBtn,
                "Opens a separate read-only crash-dump (BSOD) viewer. It explains bugchecks; it does not claim a certain root cause or fix anything.",
                "Mở trình xem crash dump (BSOD) chỉ đọc riêng. Giải thích mã lỗi; không khẳng định chắc nguyên nhân, không sửa gì.",
                "打开单独的只读崩溃转储 (BSOD) 查看器。解释错误代码；不断言确切根本原因，也不修复任何内容。");
            Hover(_searchBox,
                "Type to filter playbooks by title/symptom. Clear search shows all again. Locked while a checklist is running.",
                "Gõ để lọc playbook theo tiêu đề/triệu chứng. Xóa tìm kiếm hiện lại tất cả. Bị khóa khi danh sách đang chạy.",
                "输入以按标题/症状筛选操作手册。清除搜索可重新显示全部。清单运行期间锁定。");
            Hover(_groupFilter,
                "Filter playbooks by group. Locked while a checklist is running so progress is not lost.",
                "Lọc playbook theo nhóm. Bị khóa khi danh sách đang chạy để không mất tiến độ.",
                "按组筛选操作手册。清单运行期间锁定，以免丢失进度。");
            foreach (FluentButton b in new[]
            {
                _startBtn, _openToolBtn, _doneBtn, _skipBtn, _verifyBtn,
                _evidenceBtn, _rollbackBtn, _finishBtn, _aboutBtn,
                _clearSearchBtn, _printerBtn, _updateBtn, _bsodBtn
            })
            {
                if (b == null) continue;
                b.AccessibleName = b.Text;
                string[] tip = b.Tag as string[];
                if (tip != null && tip.Length >= 3)
                    b.AccessibleDescription = L3(tip[0], tip[1], tip[2]);
            }
        }

        int RemainingSteps()
        {
            if (_active == null) return 0;
            return Math.Max(0, _active.Steps.Count -
                _doneSteps.Count - _skippedSteps.Count);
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
            // Keep all three languages in Tag and set the current
            // one now; RefreshTooltips() re-runs this on every
            // language switch. Never re-text from ToolTip.Popup
            // (SetToolTip there re-enters Popup - hover crash).
            control.Tag = new[] { english, vietnamese, chinese };
            _toolTip.SetToolTip(control, L3(english, vietnamese, chinese));
        }

        void SetStatus(string text)
        {
            PanelUi.Ui(this, () =>
            {
                if (_status != null) _status.Text = text ?? string.Empty;
            });
        }

        void LoadCatalog()
        {
            if (_loadingCatalog) return;
            if (_playbookList == null || _stepList == null) return;
            _loadingCatalog = true;
            bool updating = false;
            try
            {
                if (_catalog.Count == 0) _catalog = PlaybookHelper.Catalog();
                Playbook keep = _active ?? SelectedPlaybook();
                string keepId = keep != null ? keep.Id : null;
                string group = _groupFilter != null && _groupFilter.SelectedIndex > 0
                    ? GroupKeys[Math.Min(_groupFilter.SelectedIndex - 1,
                        GroupKeys.Length - 1)] : null;
                string q = _searchBox == null ? string.Empty
                    : (_searchBox.Text ?? string.Empty).Trim();
                _playbookList.ShowGroups = true;
                _playbookList.BeginUpdate();
                updating = true;
                _playbookList.Items.Clear();
                _playbookList.Groups.Clear();
                var groups = new Dictionary<string, ListViewGroup>();
                var counts = new Dictionary<string, int>();
                foreach (string key in GroupKeys) counts[key] = 0;
                foreach (Playbook book in _catalog)
                {
                    if (book == null) continue;
                    string key = GroupKeyFor(book.Id ?? string.Empty);
                    if (group != null && key != group) continue;
                    if (q.Length > 0 &&
                        (book.TitleEn ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (book.TitleVn ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (book.SymptomEn ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (book.SymptomVn ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (book.TitleZh ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (book.SymptomZh ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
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
                        L3(book.TitleEn, book.TitleVn, book.TitleZh),
                        L3(book.SymptomEn, book.SymptomVn, book.SymptomZh),
                        book.Steps.Count.ToString()
                    });
                    item.Tag = book;
                    item.Group = grp;
                    item.ToolTipText = L3(book.SymptomEn, book.SymptomVn, book.SymptomZh);
                    _playbookList.Items.Add(item);
                }
                foreach (KeyValuePair<string, ListViewGroup> kv in groups)
                    kv.Value.Header = GroupName(kv.Key) + " (" + counts[kv.Key] + ")";
                _playbookList.EndUpdate();
                updating = false;
                ListViewItem select = null;
                foreach (ListViewItem row in _playbookList.Items)
                {
                    Playbook book = row.Tag as Playbook;
                    if (book != null && book.Id == keepId) { select = row; break; }
                }
                if (select == null && _active == null &&
                    _playbookList.Items.Count > 0)
                    select = _playbookList.Items[0];
                if (select != null)
                {
                    select.Selected = true;
                    select.EnsureVisible();
                    // Selection event may not fire if the same row was
                    // already selected across a filter/language reload.
                    if (_active == null) OnPlaybookSelected();
                    else RenderSteps(_active);
                }
                else if (_active != null)
                {
                    RenderSteps(_active);
                    SetStatus(ActiveLockedText());
                }
                else
                {
                    _stepList.Items.Clear();
                    _detail.Text = L3(
                        "No playbook matches this search/group.\r\nPress 'Clear search' to show all playbooks again. Nothing is broken - the filter is just hiding everything.",
                        "Không có playbook nào khớp tìm kiếm/nhóm này.\r\nBấm 'Xóa tìm kiếm' để hiện lại mọi playbook. Không có gì hỏng - bộ lọc đang ẩn tất cả.",
                        "没有操作手册符合此搜索/组。\r\n按“清除搜索”重新显示全部操作手册。并非故障——只是筛选隐藏了全部。");
                    SetStatus(L3("No matches - press Clear search.",
                        "Không có kết quả - bấm Xóa tìm kiếm.",
                        "无匹配——请按清除搜索。"));
                }
            }
            finally
            {
                // Never leave the list frozen in BeginUpdate after an
                // exception (looked like a dead/blank panel).
                if (updating)
                {
                    try { _playbookList.EndUpdate(); } catch { }
                }
                _loadingCatalog = false;
            }
            UpdateToolbarState();
        }

        // Single state machine for every button + the guidance
        // line. Disabled always has a visible reason; enabled
        // always says the next action. Called after every state
        // change (selection, start, step, busy, finish, language).
        void UpdateToolbarState()
        {
            if (_startBtn == null) return;
            Playbook selected = SelectedPlaybook();
            bool hasSelection = selected != null;
            bool running = _active != null;
            int stepIndex = SelectedStepIndex();
            PlaybookStep step = running && stepIndex >= 0 &&
                stepIndex < _active.Steps.Count
                ? _active.Steps[stepIndex] : null;
            bool manual = step != null &&
                string.IsNullOrEmpty(step.NavigateTo);
            bool alreadyDone = step != null && _doneSteps.Contains(stepIndex);
            bool alreadySkipped = step != null && _skippedSteps.Contains(stepIndex);
            bool hasSearch = _searchBox != null &&
                !string.IsNullOrEmpty((_searchBox.Text ?? string.Empty).Trim());
            bool hasFilter = _groupFilter != null &&
                _groupFilter.SelectedIndex > 0;

            _startBtn.Enabled = hasSelection && !running && !_busy;
            _openToolBtn.Enabled = running && step != null && !_busy;
            _doneBtn.Enabled = running && step != null && !alreadyDone && !_busy;
            _skipBtn.Enabled = running && step != null && !alreadySkipped && !_busy;
            _verifyBtn.Enabled = running && !_busy;
            _finishBtn.Enabled = running && !_busy;
            _rollbackBtn.Enabled = (running || hasSelection) && !_busy;
            _evidenceBtn.Enabled = !_busy;
            _aboutBtn.Enabled = !_busy;
            _clearSearchBtn.Enabled = !running && !_busy && (hasSearch || hasFilter);
            _printerBtn.Enabled = !_busy;
            _updateBtn.Enabled = !_busy;
            _bsodBtn.Enabled = !_busy;
            // Lock catalog while running: switching/searching used
            // to silently keep the old steps (click looked dead).
            if (_searchBox != null) _searchBox.Enabled = !running && !_busy;
            if (_groupFilter != null) _groupFilter.Enabled = !running && !_busy;
            if (_playbookList != null) _playbookList.Enabled = !running && !_busy;
            if (_stepList != null) _stepList.Enabled = !_busy;

            // Dynamic label: manual steps have no tool to open.
            string openLabel = manual ? ManualLabel() : OpenToolLabel();
            if (_openToolBtn.Text != openLabel)
                Retext(_openToolBtn, openLabel, 240);
            _openToolBtn.AccessibleName = _openToolBtn.Text;

            if (_guide == null) return;
            string guide;
            if (_busy)
                guide = L3("WAIT: creating/verifying the System Restore Point. All buttons are disabled until it finishes - do not close the app.",
                    "CHỜ: đang tạo/kiểm chứng điểm khôi phục hệ thống. Mọi nút bị tắt tới khi xong - đừng đóng ứng dụng.",
                    "请等待：正在创建/验证系统还原点。完成前所有按钮禁用——请勿关闭应用。");
            else if (!running && !hasSelection)
                guide = L3("NEXT: no playbook matches. Press 'Clear search' to show all. Buttons 2)-5) stay disabled until you pick a playbook and press 1) Start.",
                    "TIẾP THEO: không có playbook khớp. Bấm 'Xóa tìm kiếm' để hiện tất cả. Nút 2)-5) bị tắt tới khi chọn playbook và bấm 1) Bắt đầu.",
                    "下一步：无匹配的操作手册。按“清除搜索”显示全部。在选择操作手册并按 1) 开始前，按钮 2)-5) 保持禁用。");
            else if (!running)
                guide = L3("NEXT: press '1) Start checklist' for '",
                        "TIẾP THEO: bấm '1) Bắt đầu danh sách' cho '",
                        "下一步：为“") +
                    L3(selected.TitleEn, selected.TitleVn, selected.TitleZh) +
                    L3("'. Buttons 2)-5) are disabled because the checklist has not started. About, Evidence, Undo help and Quick troubleshooters work now. Start changes/fixes nothing.",
                       "'. Nút 2)-5) bị tắt vì danh sách chưa bắt đầu. Giới thiệu, Bằng chứng, Trợ giúp hoàn tác và Khắc phục nhanh dùng được ngay. Bắt đầu không thay đổi/sửa gì.",
                       "”按“1) 开始清单”。按钮 2)-5) 禁用，因为清单尚未开始。关于、证据、撤销帮助和快捷故障排除现在可用。开始不更改/修复任何内容。");
            else if (step == null)
                guide = L3("NEXT: select a step in the lower list. Buttons 2)/3)/Skip are disabled until a step is selected. Catalog/search are locked while running - Finish (5) to unlock.",
                    "TIẾP THEO: chọn một bước trong danh sách dưới. Nút 2)/3)/Bỏ qua bị tắt tới khi chọn bước. Danh mục/tìm kiếm bị khóa khi đang chạy - Hoàn thành (5) để mở khóa.",
                    "下一步：在下方列表中选择一步。选择步骤前按钮 2)/3)/跳过禁用。运行期间目录/搜索锁定——完成（5）后解锁。");
            else if (RemainingSteps() == 0)
                guide = L3("NEXT: all steps are done/skipped. Press '4) Check: is it fixed?', test the symptom yourself, then '5) Finish & record result'.",
                    "TIẾP THEO: mọi bước đã xong/bỏ qua. Bấm '4) Kiểm tra: đã sửa chưa?', tự thử triệu chứng, rồi '5) Hoàn thành & ghi kết quả'.",
                    "下一步：所有步骤已完成/跳过。按“4) 检查：修复了吗？”，亲自测试症状，然后“5) 完成并记录结果”。");
            else
            {
                string kind = step.Kind == PlaybookStepKind.Change
                    ? L3("CHANGE step", "bước THAY ĐỔI", "更改步骤")
                    : step.Kind == PlaybookStepKind.Evidence
                        ? L3("EVIDENCE step", "bước BẰNG CHỨNG", "证据步骤")
                        : L3("READ-ONLY step", "bước CHỈ ĐỌC", "只读步骤");
                guide = L3("NEXT: step ", "TIẾP THEO: bước ", "下一步：步骤 ") +
                    (stepIndex + 1) + "/" + _active.Steps.Count + " (" + kind + ") - " +
                    (manual
                        ? L3("press '2) Show manual instructions', do it yourself, then '3) Mark selected step done'.",
                             "bấm '2) Xem hướng dẫn thủ công', tự làm, rồi '3) Đánh dấu bước đã chọn là xong'.",
                             "按“2) 显示手动说明”，亲自操作，然后“3) 标记所选步骤完成”。")
                        : L3("press '2) Open tool for selected step', do the work there, return here, then '3) Mark selected step done'.",
                             "bấm '2) Mở công cụ của bước đã chọn', làm ở đó, quay lại đây, rồi '3) Đánh dấu bước đã chọn là xong'.",
                             "按“2) 打开所选步骤的工具”，在那里操作，返回此处，然后“3) 标记所选步骤完成”。")) +
                    (alreadyDone
                        ? L3(" This step is already DONE, so button 3) is disabled; you can reopen its tool or Skip to change the record.",
                             " Bước này đã XONG nên nút 3) bị tắt; bạn có thể mở lại công cụ hoặc Bỏ qua để đổi ghi nhận.",
                             " 此步骤已完成，因此按钮 3) 禁用；您可以重新打开其工具或跳过以更改记录。")
                        : alreadySkipped
                            ? L3(" This step is SKIPPED, so Skip is disabled; Mark done to change the record.",
                                 " Bước này đã BỎ QUA nên nút Bỏ qua bị tắt; Đánh dấu xong để đổi ghi nhận.",
                                 " 此步骤已跳过，因此跳过禁用；标记完成可更改记录。")
                            : string.Empty) +
                    (step.Kind == PlaybookStepKind.Change && !_changeGatePassed
                        ? L3(" First CHANGE step: you will be asked to confirm and a verified restore point is created before it opens/is marked done.",
                             " Bước THAY ĐỔI đầu tiên: bạn sẽ được hỏi xác nhận và điểm khôi phục đã kiểm chứng được tạo trước khi mở/đánh dấu xong.",
                             " 第一个更改步骤：打开/标记完成前会要求确认并创建已验证的还原点。")
                        : string.Empty);
            }
            if (_guide.Text != guide) _guide.Text = guide;
        }

        internal void OpenUpdatePlaybook()
        {
            Guard("OpenUpdatePlaybook", () =>
            {
                if (_active != null) { SetStatus(ActiveLockedText()); return; }
                // The update playbook may be hidden by search/filter:
                // clear them first instead of silently doing nothing.
                _loadingCatalog = true;
                try
                {
                    if (_searchBox != null) _searchBox.Text = string.Empty;
                    if (_groupFilter != null && _groupFilter.Items.Count > 0)
                        _groupFilter.SelectedIndex = 0;
                }
                finally { _loadingCatalog = false; }
                LoadCatalog();
                foreach (ListViewItem row in _playbookList.Items)
                {
                    Playbook book = row.Tag as Playbook;
                    if (book != null && book.Id == "update-failed")
                    {
                        row.Selected = true;
                        row.EnsureVisible();
                        OnPlaybookSelected();
                        SetStatus(L3("Windows Update playbook selected. Press '1) Start checklist' - nothing has been changed yet.",
                            "Đã chọn playbook Windows Update. Bấm '1) Bắt đầu danh sách' - chưa thay đổi gì.",
                            "已选择 Windows 更新操作手册。按“1) 开始清单”——尚未更改任何内容。"));
                        return;
                    }
                }
                SetStatus(L3("Windows Update playbook was not found in the catalog.",
                    "Không tìm thấy playbook Windows Update trong danh mục.",
                    "目录中未找到 Windows 更新操作手册。"));
            });
        }

        Playbook SelectedPlaybook()
        {
            if (_playbookList == null || _playbookList.SelectedItems.Count != 1)
                return null;
            return _playbookList.SelectedItems[0].Tag as Playbook;
        }

        void OnPlaybookSelected()
        {
            Playbook p = SelectedPlaybook();
            if (p == null)
            {
                if (_active == null) UpdateToolbarState();
                return;
            }
            if (_active != null && !string.Equals(_active.Id, p.Id, StringComparison.Ordinal))
            {
                SetStatus(ActiveLockedText());
                RenderSteps(_active);
                UpdateToolbarState();
                return;
            }
            RenderSteps(p);
            // Preselect step 1 so the detail + next action are
            // visible before Start (buttons stay disabled with the
            // reason in the guidance line).
            if (_active == null && _stepList.Items.Count > 0 &&
                _stepList.SelectedItems.Count == 0)
                _stepList.Items[0].Selected = true;
            UpdateToolbarState();
            if (_active == null)
                _detail.Text = L3(p.TitleEn, p.TitleVn, p.TitleZh) + "\r\n" +
                    L3(p.SymptomEn, p.SymptomVn, p.SymptomZh) + "\r\n\r\n" +
                    L3("This is a MANUAL checklist - it does not auto-fix anything.\r\nPress '1) Start checklist' to unlock the steps (starting changes nothing). Then for each step: open its tool / read manual instructions, do the work yourself, return here and mark it done. Before the first CHANGE step you confirm and a verified restore point is created.",
                      "Đây là danh sách THỦ CÔNG - không tự sửa gì.\r\nBấm '1) Bắt đầu danh sách' để mở khóa các bước (bắt đầu không thay đổi gì). Sau đó mỗi bước: mở công cụ / đọc hướng dẫn thủ công, tự làm, quay lại đánh dấu xong. Trước bước THAY ĐỔI đầu tiên bạn xác nhận và điểm khôi phục đã kiểm chứng được tạo.",
                      "这是手动清单——不会自动修复任何内容。\r\n按“1) 开始清单”解锁步骤（开始不更改任何内容）。然后每一步：打开工具/阅读手动说明，亲自操作，返回标记完成。第一个更改步骤前确认并创建已验证的还原点。");
        }

        void RenderSteps(Playbook p)
        {
            if (p == null || _stepList == null) return;
            int keepIndex = SelectedStepIndex();
            PanelUi.Ui(this, () =>
            {
                bool updating = false;
                try
                {
                    int current = -1;
                    if (_active != null)
                        for (int i = 0; i < p.Steps.Count; i++)
                            if (!_doneSteps.Contains(i) &&
                                !_skippedSteps.Contains(i)) { current = i; break; }
                    _stepList.BeginUpdate();
                    updating = true;
                    _stepList.Items.Clear();
                    for (int i = 0; i < p.Steps.Count; i++)
                    {
                        PlaybookStep step = p.Steps[i];
                        string state = _active == null
                            ? L3("not started", "chưa bắt đầu", "未开始")
                            : _doneSteps.Contains(i) ? L3("DONE", "XONG", "完成")
                            : _skippedSteps.Contains(i) ? L3("SKIPPED", "ĐÃ BỎ QUA", "已跳过")
                            : i == current ? L3("▶ CURRENT - do this", "▶ HIỆN TẠI - làm bước này", "▶ 当前 - 做这一步")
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
                            !string.IsNullOrEmpty(step.NavigateTo)
                                ? L3(step.NavigateLabel, step.NavigateLabelVn, step.NavigateLabelZh)
                                : L3("(manual - no tool)", "(thủ công - không có công cụ)", "（手动 - 无工具）"),
                            state
                        });
                        item.Tag = i;
                        item.ToolTipText = L3(step.DetailEn, step.DetailVn, step.DetailZh);
                        _stepList.Items.Add(item);
                    }
                    _stepList.EndUpdate();
                    updating = false;
                    int selectIndex = keepIndex >= 0 &&
                        keepIndex < _stepList.Items.Count ? keepIndex
                        : current >= 0 ? current
                        : _stepList.Items.Count > 0 ? 0 : -1;
                    if (selectIndex >= 0)
                        _stepList.Items[selectIndex].Selected = true;
                }
                finally
                {
                    if (updating)
                    {
                        try { _stepList.EndUpdate(); } catch { }
                    }
                }
            });
        }

        int SelectedStepIndex()
        {
            if (_stepList == null || _stepList.SelectedItems.Count != 1) return -1;
            object tag = _stepList.SelectedItems[0].Tag;
            return tag is int ? (int)tag : -1;
        }

        void UpdateStepDetail()
        {
            Playbook p = _active ?? SelectedPlaybook();
            int index = SelectedStepIndex();
            if (p == null || index < 0 || index >= p.Steps.Count)
            {
                UpdateToolbarState();
                return;
            }
            PlaybookStep step = p.Steps[index];
            bool manual = string.IsNullOrEmpty(step.NavigateTo);
            string next = _active == null
                ? L3("\r\n\r\nNEXT: press '1) Start checklist' first. Buttons 2)/3) are disabled until then - reading this step changes nothing.",
                     "\r\n\r\nTIẾP THEO: bấm '1) Bắt đầu danh sách' trước. Nút 2)/3) bị tắt tới lúc đó - đọc bước này không thay đổi gì.",
                     "\r\n\r\n下一步：先按“1) 开始清单”。在此之前按钮 2)/3) 禁用——阅读此步骤不更改任何内容。")
                : manual
                    ? L3("\r\n\r\nNEXT: do this MANUAL step yourself (Windows Settings / physical check - there is no linked tool), then press '3) Mark selected step done'. Marking done only records it.",
                         "\r\n\r\nTIẾP THEO: tự làm bước THỦ CÔNG này (Cài đặt Windows / kiểm tra vật lý - không có công cụ liên kết), rồi bấm '3) Đánh dấu bước đã chọn là xong'. Đánh dấu chỉ ghi nhận.",
                         "\r\n\r\n下一步：亲自完成此手动步骤（Windows 设置/实物检查——无链接工具），然后按“3) 标记所选步骤完成”。标记仅作记录。")
                    : L3("\r\n\r\nNEXT: press '2) Open tool for selected step', do the work in that tool, return here, then press '3) Mark selected step done'.",
                         "\r\n\r\nTIẾP THEO: bấm '2) Mở công cụ của bước đã chọn', làm trong công cụ đó, quay lại đây, rồi bấm '3) Đánh dấu bước đã chọn là xong'.",
                         "\r\n\r\n下一步：按“2) 打开所选步骤的工具”，在该工具中操作，返回此处，然后按“3) 标记所选步骤完成”。");
            _detail.Text = L3("Step ", "Bước ", "步骤 ") +
                (index + 1) + "/" + p.Steps.Count + ": " +
                L3(step.TitleEn, step.TitleVn, step.TitleZh) + "\r\n\r\n" +
                L3(step.DetailEn, step.DetailVn, step.DetailZh) +
                (!string.IsNullOrEmpty(step.UndoEn)
                    ? L3("\r\n\r\nUndo for this step: ", "\r\n\r\nHoàn tác bước này: ",
                         "\r\n\r\n此步骤的撤销：") +
                      L3(step.UndoEn, step.UndoVn, step.UndoZh)
                    : L3("\r\n\r\nRead-only/evidence step: nothing to undo.",
                        "\r\n\r\nBước chỉ đọc/bằng chứng: không có gì để hoàn tác.",
                        "\r\n\r\n只读/证据步骤：无需撤销。")) +
                next;
        }

        void StartPlaybook()
        {
            if (_busy)
            {
                SetStatus(L3("Wait - a restore point is being created. Buttons unlock when it finishes.",
                    "Chờ - đang tạo điểm khôi phục. Nút sẽ mở khóa khi xong.",
                    "请等待——正在创建还原点。完成后按钮解锁。"));
                return;
            }
            Playbook p = SelectedPlaybook();
            if (p == null)
            {
                SetStatus(L3("No playbook selected. Pick one above (or Clear search), then press 1) Start checklist.",
                    "Chưa chọn playbook. Chọn một cái ở trên (hoặc Xóa tìm kiếm), rồi bấm 1) Bắt đầu danh sách.",
                    "未选择操作手册。在上方选择一个（或清除搜索），然后按 1) 开始清单。"));
                UpdateToolbarState();
                return;
            }
            if (_active != null) { SetStatus(ActiveLockedText()); return; }
            if (p.Steps.Count == 0)
            {
                SetStatus(L3("This playbook has no steps - nothing to start.",
                    "Playbook này không có bước - không có gì để bắt đầu.",
                    "此操作手册没有步骤——无可开始。"));
                return;
            }
            // Starting changes/fixes NOTHING: it only unlocks the
            // manual checklist. Confirmation + verified restore
            // point gate runs before the first Change step.
            _active = p;
            _restorePointCreated = false;
            _changeGatePassed = false;
            _verified = false;
            _doneSteps.Clear();
            _skippedSteps.Clear();
            SafeAudit("PlaybookStarted",
                p.Id + " (" + p.TitleEn + "), manual checklist, read-only checks first.");
            RenderSteps(p);
            if (_stepList.Items.Count > 0)
            {
                _stepList.Items[0].Selected = true;
                _stepList.Items[0].EnsureVisible();
            }
            UpdateStepDetail();
            UpdateToolbarState();
            SetStatus(L3("Checklist started: ", "Đã bắt đầu danh sách: ", "清单已开始：") +
                L3(p.TitleEn, p.TitleVn, p.TitleZh) +
                L3(". Nothing was changed or auto-fixed. Do step 1, then mark it done (3).",
                   ". Chưa thay đổi/tự sửa gì. Làm bước 1, rồi đánh dấu xong (3).",
                   "。未更改或自动修复任何内容。完成步骤 1，然后标记完成（3）。"));
        }

        // Gate before the first Change step: explicit confirmation,
        // then a verified restore point. Continuing without one is
        // a separate explicit choice. ReadOnly/Evidence steps, later
        // Change steps, and merely VIEWING manual instructions pass
        // straight through. Busy state disables every button (the
        // old code set _busy but never refreshed the toolbar, so
        // Finish/Mark stayed clickable during restore creation and
        // the completion callback could dereference a finished
        // _active - a crash path).
        void EnsureChangeGate(int index, Action proceed)
        {
            Playbook p = _active;
            if (p == null || index < 0 || index >= p.Steps.Count)
            {
                SetStatus(L3("Select a step in the running checklist first.",
                    "Chọn một bước trong danh sách đang chạy trước.",
                    "请先选择正在运行清单中的一步。"));
                UpdateToolbarState();
                return;
            }
            if (p.Steps[index].Kind != PlaybookStepKind.Change || _changeGatePassed)
            {
                proceed();
                return;
            }
            if (_busy)
            {
                SetStatus(L3("Wait - a restore point is being created. Buttons unlock when it finishes.",
                    "Chờ - đang tạo điểm khôi phục. Nút sẽ mở khóa khi xong.",
                    "请等待——正在创建还原点。完成后按钮解锁。"));
                return;
            }
            DialogResult confirm = FluentMessageBox.Show(this,
                L3("Step " + (index + 1) + " CHANGES this PC:\r\n" +
                  p.Steps[index].TitleEn + "\r\n\r\n" +
                  "Confirm to proceed. A System Restore Point will be " +
                  "created and verified first; read-only checks are done. " +
                  "The app still does not do the change for you - you do it in the linked tool / manually, then mark it done.",
                  "Bước " + (index + 1) + " THAY ĐỔI máy này:\r\n" +
                  p.Steps[index].TitleVn + "\r\n\r\n" +
                  "Xác nhận để tiếp tục. System Restore Point sẽ được tạo " +
                  "và kiểm chứng trước; kiểm tra chỉ đọc đã xong. " +
                  "Ứng dụng vẫn không làm thay bạn - bạn tự làm trong công cụ liên kết / thủ công, rồi đánh dấu xong.",
                  "步骤 " + (index + 1) + " 将更改此电脑：\r\n" +
                  p.Steps[index].TitleZh + "\r\n\r\n" +
                  "确认继续。将先创建并验证系统还原点；只读检查已完成。" +
                  "应用仍不会替您更改——您在链接工具中/手动操作，然后标记完成。"),
                L3("Confirm change step", "Xác nhận bước thay đổi", "确认更改步骤"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                SafeAudit("PlaybookChangeDeclined",
                    p.Id + " step " + (index + 1) + ": user declined change confirmation.");
                SetStatus(L3("Change step not confirmed - nothing was changed. You can Skip it or press 2)/3) again to retry.",
                    "Chưa xác nhận bước thay đổi - không có gì bị thay đổi. Bạn có thể Bỏ qua hoặc bấm 2)/3) lại để thử lại.",
                    "未确认更改步骤——未更改任何内容。您可以跳过它，或再次按 2)/3) 重试。"));
                UpdateToolbarState();
                return;
            }
            _busy = true;
            UpdateToolbarState();
            SetStatus(L3("Creating System Restore Point (verified)... wait, buttons are disabled until it finishes.",
                "Đang tạo điểm khôi phục hệ thống (kiểm chứng)... chờ, nút bị tắt tới khi xong.",
                "正在创建系统还原点（已验证）...请等待，完成前按钮禁用。"));
            string description = "AIO Playbook: " + p.TitleEn;
            string activeId = p.Id;
            Task.Run(() =>
            {
                string message = string.Empty;
                bool created = false;
                Exception failure = null;
                try
                {
                    created = TweakUndoHelper.CreateRestorePointVerified(
                        description, out message);
                }
                catch (Exception ex) { failure = ex; message = ex.Message; }
                PanelUi.Ui(this, () =>
                {
                    _busy = false;
                    try
                    {
                        if (IsDisposed) return;
                        if (_active == null || _active.Id != activeId)
                        {
                            SetStatus(L3("Restore-point step finished, but the checklist is no longer active - nothing was opened or marked done.",
                                "Bước điểm khôi phục đã xong, nhưng danh sách không còn chạy - không mở/đánh dấu gì.",
                                "还原点步骤已完成，但清单不再运行——未打开或标记任何内容。"));
                            return;
                        }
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
                                SafeAudit("PlaybookChangeAborted",
                                    p.Id + " step " + (index + 1) +
                                    ": aborted, restore point failed: " + message);
                                SetStatus(L3("Change step not started (no restore point). Nothing was changed; Skip it or retry 2)/3).",
                                    "Chưa bắt đầu bước thay đổi (không có điểm khôi phục). Không thay đổi gì; Bỏ qua hoặc thử lại 2)/3).",
                                    "未开始更改步骤（无还原点）。未更改任何内容；跳过或重试 2)/3)。"));
                                return;
                            }
                        }
                        _restorePointCreated = created;
                        _changeGatePassed = true;
                        SafeAudit("PlaybookChangeConfirmed",
                            p.Id + " step " + (index + 1) + ", restore point " +
                            (created ? "created+verified" : "NOT created, user continued") +
                            (failure != null ? ", error: " + failure.Message : string.Empty) + ".");
                        SetStatus(created
                            ? L3("Restore point created and verified. Continuing with step ",
                                 "Đã tạo và kiểm chứng điểm khôi phục. Tiếp tục bước ",
                                 "还原点已创建并验证。继续步骤 ") + (index + 1) + "."
                            : L3("Continuing WITHOUT a restore point, as you chose. Step ",
                                 "Tiếp tục KHÔNG có điểm khôi phục, theo lựa chọn của bạn. Bước ",
                                 "按您的选择在没有还原点的情况下继续。步骤 ") + (index + 1) + ".");
                        Guard("ChangeGateProceed", proceed);
                    }
                    finally { UpdateToolbarState(); }
                });
            });
        }

        void OpenTroubleshooters(int tab)
        {
            if (_busy)
            {
                SetStatus(L3("Wait - a restore point is being created first.",
                    "Chờ - đang tạo điểm khôi phục trước.",
                    "请等待——正在先创建还原点。"));
                return;
            }
            string name = tab == 0 ? PrinterLabel()
                : tab == 1 ? UpdateLabel() : BsodLabel();
            SetStatus(L3("Opening separate window: ", "Đang mở cửa sổ riêng: ",
                "正在打开单独窗口：") + name + "...");
            // Guard at the call site catches constructor/ShowDialog
            // failures; status below confirms the round trip so the
            // click never looks dead.
            using (TroubleshootersForm form = new TroubleshootersForm(tab))
                form.ShowDialog(this);
            SetStatus(L3("Closed: ", "Đã đóng: ", "已关闭：") + name +
                L3(". Back in Playbooks - your checklist state is unchanged.",
                   ". Đã về Playbook - trạng thái danh sách không đổi.",
                   "。已返回操作手册——清单状态未变。"));
            UpdateToolbarState();
        }

        void OpenEvidenceReport()
        {
            bool opened = SafeNavigate("reports");
            Playbook p = _active ?? SelectedPlaybook();
            SafeAudit(opened ? "PlaybookEvidenceOpened" : "PlaybookEvidenceOpenFailed",
                (p != null ? p.Id : "(none)") +
                ": Reports & Dispatch evidence/report link.");
            if (opened)
            {
                SetStatus(L3("Opened Reports & Dispatch - export the HTML report there as ticket evidence, then return to Playbooks.",
                     "Đã mở Báo cáo & Gửi đi - xuất báo cáo HTML ở đó làm bằng chứng ticket, rồi quay lại Playbook.",
                     "已打开报告与分发——在那里导出 HTML 报告作为工单证据，然后返回操作手册。"));
            }
            else
            {
                _detail.Text = L3(
                    "Could not open Reports & Dispatch automatically.\r\nManual path: open the Reports, Alerts & Audit workspace, then the Reports & Dispatch subtab, and export the HTML report there.\r\nNothing was changed or exported by this button.",
                    "Không tự mở được Báo cáo & Gửi đi.\r\nĐường thủ công: mở không gian Báo cáo, Cảnh báo & Kiểm toán, rồi tab con Báo cáo & Gửi đi, và xuất báo cáo HTML ở đó.\r\nNút này không thay đổi/xuất gì.",
                    "无法自动打开报告与分发。\r\n手动路径：打开报告、警报与审计工作区，然后打开报告与分发子选项卡，在那里导出 HTML 报告。\r\n此按钮未更改或导出任何内容。");
                SetStatus(L3("Could not open Reports & Dispatch - manual path shown below.",
                     "Không mở được Báo cáo & Gửi đi - đường thủ công ở dưới.",
                     "无法打开报告与分发——下方显示手动路径。"));
            }
        }

        void OpenLinkedTool()
        {
            if (_active == null)
            {
                SetStatus(L3("Checklist not started. Press '1) Start checklist' first - button 2) unlocks after that.",
                    "Danh sách chưa bắt đầu. Bấm '1) Bắt đầu danh sách' trước - nút 2) mở khóa sau đó.",
                    "清单尚未开始。先按“1) 开始清单”——之后按钮 2) 解锁。"));
                UpdateToolbarState();
                return;
            }
            int index = SelectedStepIndex();
            if (index < 0 || index >= _active.Steps.Count)
            {
                SetStatus(L3("Select a step in the lower list first, then press 2).",
                    "Chọn một bước trong danh sách dưới trước, rồi bấm 2).",
                    "先在下方列表中选择一步，然后按 2)。"));
                UpdateToolbarState();
                return;
            }
            PlaybookStep step = _active.Steps[index];
            // Viewing manual instructions is read-only: never demand
            // confirmation/restore point just to READ them (old code
            // gated first, so a manual CHANGE step popped a restore
            // dialog before telling the user it was manual).
            if (string.IsNullOrEmpty(step.NavigateTo))
            {
                UpdateStepDetail();
                SetStatus(L3("Manual step ", "Bước thủ công ", "手动步骤 ") +
                    (index + 1) +
                    L3(": instructions are shown below. Do it yourself, then press '3) Mark selected step done'.",
                       ": hướng dẫn ở dưới. Tự làm, rồi bấm '3) Đánh dấu bước đã chọn là xong'.",
                       "：说明见下方。亲自操作，然后按“3) 标记所选步骤完成”。"));
                return;
            }
            Playbook active = _active;
            EnsureChangeGate(index, () => OpenLinkedToolConfirmed(active, index));
        }

        void OpenLinkedToolConfirmed(Playbook p, int index)
        {
            if (p == null || index < 0 || index >= p.Steps.Count) return;
            PlaybookStep step = p.Steps[index];
            if (string.IsNullOrEmpty(step.NavigateTo))
            {
                UpdateStepDetail();
                SetStatus(L3("Manual step - instructions shown below.",
                    "Bước thủ công - hướng dẫn ở dưới.",
                    "手动步骤——说明见下方。"));
                return;
            }
            bool opened = SafeNavigate(step.NavigateTo);
            SafeAudit(opened ? "PlaybookStepToolOpened" : "PlaybookStepToolOpenFailed",
                p.Id + " step " + (index + 1) + " -> " + step.NavigateTo +
                (opened ? string.Empty : " (target tab not found/disabled)"));
            if (opened)
            {
                SetStatus(L3("Opened '", "Đã mở '", "已打开“") +
                    L3(step.NavigateLabel, step.NavigateLabelVn, step.NavigateLabelZh) +
                    L3("' for step ", "' cho bước ", "”用于步骤 ") + (index + 1) +
                    L3(". Do the work there, return to Playbooks, then press '3) Mark selected step done'.",
                       ". Làm ở đó, quay lại Playbook, rồi bấm '3) Đánh dấu bước đã chọn là xong'.",
                       "。在那里操作，返回操作手册，然后按“3) 标记所选步骤完成”。"));
            }
            else
            {
                UpdateStepDetail();
                _detail.Text += L3(
                    "\r\n\r\nLINK FAILED: could not open '" + step.NavigateTo +
                    "'. Open that workspace/tab manually from the sidebar, do the step there, return here and mark it done. Nothing was changed by this button.",
                    "\r\n\r\nLIÊN KẾT THẤT BẠI: không mở được '" + step.NavigateTo +
                    "'. Mở không gian/tab đó thủ công từ thanh bên, làm bước ở đó, quay lại đánh dấu xong. Nút này không thay đổi gì.",
                    "\r\n\r\n链接失败：无法打开“" + step.NavigateTo +
                    "”。从侧边栏手动打开该工作区/选项卡，在那里完成步骤，返回此处标记完成。此按钮未更改任何内容。");
                SetStatus(L3("Could not open the linked tool for step ",
                     "Không mở được công cụ liên kết cho bước ",
                     "无法打开步骤的链接工具 ") + (index + 1) +
                  L3(" - manual path shown below.", " - đường thủ công ở dưới.",
                     "——下方显示手动路径。"));
            }
        }

        void MarkStep(bool done)
        {
            if (_active == null)
            {
                SetStatus(L3("Checklist not started. Press '1) Start checklist' first.",
                    "Danh sách chưa bắt đầu. Bấm '1) Bắt đầu danh sách' trước.",
                    "清单尚未开始。先按“1) 开始清单”。"));
                UpdateToolbarState();
                return;
            }
            int index = SelectedStepIndex();
            if (index < 0 || index >= _active.Steps.Count)
            {
                SetStatus(L3("Select a step in the lower list first.",
                    "Chọn một bước trong danh sách dưới trước.",
                    "先在下方列表中选择一步。"));
                UpdateToolbarState();
                return;
            }
            if (done && _doneSteps.Contains(index))
            {
                SetStatus(L3("Step ", "Bước ", "步骤 ") + (index + 1) +
                    L3(" is already DONE - nothing changed. Pick the CURRENT step, or Skip to change the record.",
                       " đã XONG - không thay đổi gì. Chọn bước HIỆN TẠI, hoặc Bỏ qua để đổi ghi nhận.",
                       " 已完成——未更改任何内容。选择当前步骤，或跳过以更改记录。"));
                return;
            }
            if (!done && _skippedSteps.Contains(index))
            {
                SetStatus(L3("Step ", "Bước ", "步骤 ") + (index + 1) +
                    L3(" is already SKIPPED - nothing changed.",
                       " đã BỎ QUA - không thay đổi gì.",
                       " 已跳过——未更改任何内容。"));
                return;
            }
            if (done)
            {
                // Marking a CHANGE step done asserts the change was
                // made, so the confirm+restore gate applies here
                // even for manual steps.
                EnsureChangeGate(index, () => MarkStepConfirmed(true, index));
                return;
            }
            MarkStepConfirmed(false, index);
        }

        void MarkStepConfirmed(bool done, int index)
        {
            if (_active == null || index < 0 || index >= _active.Steps.Count)
            {
                SetStatus(L3("Checklist is no longer active - step was not recorded.",
                    "Danh sách không còn chạy - bước chưa được ghi nhận.",
                    "清单不再运行——步骤未记录。"));
                UpdateToolbarState();
                return;
            }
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
            _verified = false;
            SafeAudit(done ? "PlaybookStepDone" : "PlaybookStepSkipped",
                _active.Id + " step " + (index + 1) + ": " +
                _active.Steps[index].TitleEn);
            RenderSteps(_active);
            int next = -1;
            for (int i = 0; i < _active.Steps.Count; i++)
                if (!_doneSteps.Contains(i) && !_skippedSteps.Contains(i))
                { next = i; break; }
            if (next >= 0 && next < _stepList.Items.Count)
            {
                _stepList.Items[next].Selected = true;
                _stepList.Items[next].EnsureVisible();
                UpdateStepDetail();
            }
            UpdateToolbarState();
            SetStatus(L3("Recorded step ", "Đã ghi bước ", "已记录步骤 ") +
                (index + 1) +
                (done ? L3(" as DONE (record only - the button did not do the work).",
                           " là XONG (chỉ ghi nhận - nút không làm thay).",
                           " 为完成（仅记录——按钮未执行工作）。")
                      : L3(" as SKIPPED.", " là ĐÃ BỎ QUA.", " 为已跳过。")) +
                L3(" Progress: ", " Tiến độ: ", " 进度：") + _doneSteps.Count +
                L3(" done, ", " xong, ", " 完成，") + _skippedSteps.Count +
                L3(" skipped, ", " bỏ qua, ", " 跳过，") + RemainingSteps() +
                L3(" remaining of ", " còn lại trên ", " 剩余，共 ") +
                _active.Steps.Count + "." +
                (RemainingSteps() == 0
                    ? L3(" Next: '4) Check: is it fixed?' then '5) Finish'.",
                         " Tiếp theo: '4) Kiểm tra: đã sửa chưa?' rồi '5) Hoàn thành'.",
                         " 下一步：“4) 检查：修复了吗？”然后“5) 完成”。")
                    : string.Empty));
        }

        void VerifyResult()
        {
            if (_active == null)
            {
                SetStatus(L3("Checklist not started. Press '1) Start checklist', do the steps, then verify.",
                    "Danh sách chưa bắt đầu. Bấm '1) Bắt đầu danh sách', làm các bước, rồi kiểm chứng.",
                    "清单尚未开始。按“1) 开始清单”，完成步骤，然后验证。"));
                UpdateToolbarState();
                return;
            }
            int remaining = RemainingSteps();
            _verified = true;
            _detail.Text = L3("MANUAL verification checklist for '",
                    "Danh sách kiểm chứng THỦ CÔNG cho '",
                    "手动验证清单 '") +
                L3(_active.TitleEn, _active.TitleVn, _active.TitleZh) + "':\r\n" +
                L3("The app cannot detect the fix automatically - test it yourself:\r\n",
                   "Ứng dụng không tự phát hiện đã sửa - tự bạn thử:\r\n",
                   "应用无法自动检测修复——请亲自测试：\r\n") +
                L3("☐ Reproduce the original symptom: is it gone?\r\n",
                   "☐ Tái hiện triệu chứng ban đầu: đã hết chưa?\r\n",
                   "☐ 重现原始症状：是否已消失？\r\n") +
                L3("☐ Steps done: ", "☐ Bước đã xong: ", "☐ 已完成步骤：") +
                _doneSteps.Count + L3(", skipped: ", ", bỏ qua: ", "，跳过：") +
                _skippedSteps.Count + L3(", remaining: ", ", còn lại: ", "，剩余：") +
                remaining + ".\r\n" +
                (remaining > 0
                    ? L3("☐ WARNING: " + remaining + " step(s) are still pending - finishing now records an incomplete checklist.\r\n",
                         "☐ CẢNH BÁO: còn " + remaining + " bước đang chờ - hoàn thành bây giờ sẽ ghi danh sách chưa xong.\r\n",
                         "☐ 警告：仍有 " + remaining + " 个步骤待处理——现在完成将记录未完成的清单。\r\n")
                    : string.Empty) +
                L3("☐ If NOT fixed: open 'Undo / rollback help (view only)', then escalate with 'Open evidence / report' attached.\r\n",
                   "☐ Nếu CHƯA sửa được: mở 'Trợ giúp hoàn tác (chỉ xem)', rồi chuyển cấp kèm 'Mở bằng chứng / báo cáo'.\r\n",
                   "☐ 如未修复：打开“撤销/回滚帮助（仅查看）”，然后附上“打开证据/报告”升级。\r\n") +
                L3("☐ If fixed: press '5) Finish & record result'.",
                   "☐ Nếu đã sửa: bấm '5) Hoàn thành & ghi kết quả'.",
                   "☐ 如已修复：按“5) 完成并记录结果”。");
            SafeAudit("PlaybookVerify",
                _active.Id + ": manual verification checklist shown, " + remaining +
                " step(s) remaining.");
            SetStatus(remaining == 0
                ? L3("All steps handled - test the symptom yourself (checklist below), then press 5) Finish.",
                     "Đã xử lý mọi bước - tự thử triệu chứng (danh sách dưới), rồi bấm 5) Hoàn thành.",
                     "所有步骤已处理——亲自测试症状（下方清单），然后按 5) 完成。")
                : remaining + L3(" step(s) still pending - verification checklist shown below; finish only if you accept an incomplete record.",
                     " bước còn chờ - danh sách kiểm chứng ở dưới; chỉ hoàn thành nếu chấp nhận ghi nhận chưa xong.",
                     " 个步骤仍待处理——下方显示验证清单；仅在接受未完成记录时完成。"));
            UpdateToolbarState();
        }

        void RollbackGuidance()
        {
            Playbook p = _active ?? SelectedPlaybook();
            if (p == null)
            {
                SetStatus(L3("Select a playbook first to preview its undo help.",
                    "Chọn playbook trước để xem trước trợ giúp hoàn tác.",
                    "先选择操作手册以预览其撤销帮助。"));
                UpdateToolbarState();
                return;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine(L3("Undo / rollback help (VIEW ONLY - this button undoes nothing) - ", "Trợ giúp hoàn tác (CHỈ XEM - nút này không hoàn tác gì) - ", "撤销/回滚帮助（仅查看——此按钮不撤销任何内容）- ") +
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
            SafeAudit("PlaybookRollbackGuidance", p.Id +
                ": rollback guidance shown (view only).");
            SetStatus(_active == null
                ? L3("Undo help preview shown below (view only). Checklist not started - press 1) Start to work the steps.",
                     "Đã hiện xem trước trợ giúp hoàn tác ở dưới (chỉ xem). Danh sách chưa bắt đầu - bấm 1) Bắt đầu để làm các bước.",
                     "下方显示撤销帮助预览（仅查看）。清单尚未开始——按 1) 开始执行步骤。")
                : L3("Undo help shown below (view only). Nothing was undone or changed.",
                     "Đã hiện trợ giúp hoàn tác ở dưới (chỉ xem). Không hoàn tác/thay đổi gì.",
                     "下方显示撤销帮助（仅查看）。未撤销或更改任何内容。"));
        }

        void FinishPlaybook()
        {
            if (_active == null)
            {
                SetStatus(L3("No checklist is running. Press '1) Start checklist' first; Finish (5) unlocks after that.",
                    "Không có danh sách đang chạy. Bấm '1) Bắt đầu danh sách' trước; Hoàn thành (5) mở khóa sau đó.",
                    "没有清单正在运行。先按“1) 开始清单”；之后完成（5）解锁。"));
                UpdateToolbarState();
                return;
            }
            int remaining = RemainingSteps();
            string warn = remaining > 0
                ? L3("\r\n\r\nWARNING: " + remaining + " step(s) are still pending.",
                     "\r\n\r\nCẢNH BÁO: còn " + remaining + " bước đang chờ.",
                     "\r\n\r\n警告：仍有 " + remaining + " 个步骤待处理。")
                : string.Empty;
            if (!_verified)
                warn += L3("\r\nYou have not opened '4) Check: is it fixed?' yet.",
                           "\r\nBạn chưa mở '4) Kiểm tra: đã sửa chưa?'.",
                           "\r\n您尚未打开“4) 检查：修复了吗？”。");
            DialogResult fixedChoice = FluentMessageBox.Show(this,
                L3("Is the original problem fixed?\r\n\r\nYes = finish as resolved. " +
                "No = finish as NOT resolved (undo help/escalation still available). " +
                "Cancel = keep the checklist running." + warn,
                "Vấn đề ban đầu đã sửa chưa?\r\n\r\nCó = hoàn thành đã giải quyết. " +
                "Không = hoàn thành CHƯA giải quyết (vẫn xem trợ giúp hoàn tác/chuyển cấp được). " +
                "Hủy = giữ danh sách đang chạy." + warn,
                "原始问题已修复吗？\r\n\r\n是 = 以已解决完成。" +
                "否 = 以未解决完成（仍可查看撤销帮助/升级）。" +
                "取消 = 保持清单运行。" + warn),
                L3("Finish & record result", "Hoàn thành & ghi kết quả", "完成并记录结果"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (fixedChoice == DialogResult.Cancel)
            {
                SetStatus(L3("Finish cancelled - checklist is still running, nothing was recorded.",
                    "Đã hủy hoàn thành - danh sách vẫn chạy, chưa ghi gì.",
                    "已取消完成——清单仍在运行，未记录任何内容。"));
                UpdateToolbarState();
                return;
            }
            bool resolved = fixedChoice == DialogResult.Yes;
            Playbook finished = _active;
            SafeAudit("PlaybookFinished",
                finished.Id + ": " + (resolved ? "RESOLVED" : "NOT resolved") +
                ", " + _doneSteps.Count + " done, " + _skippedSteps.Count +
                " skipped, " + remaining + " remaining, verified=" + _verified +
                ", restore point " +
                (_restorePointCreated ? "created" : "not created") + ".");
            _detail.Text = L3("Playbook '", "Playbook '", "操作手册 '") +
                L3(finished.TitleEn, finished.TitleVn, finished.TitleZh) +
                L3("' finished: ", "' đã hoàn thành: ", "' 已完成：") +
                (resolved ? L3("RESOLVED.", "ĐÃ GIẢI QUYẾT.", "已解决。")
                          : L3("NOT resolved - see Undo / rollback help (view only) " +
                    "and consider Open evidence / report for escalation.",
                    "CHƯA giải quyết - xem Trợ giúp hoàn tác (chỉ xem) " +
                    "và cân nhắc Mở bằng chứng / báo cáo để chuyển cấp.",
                    "未解决——请查看撤销/回滚帮助（仅查看），并考虑打开证据/报告升级。")) +
                L3("\r\nAudit-logged. Catalog/search are unlocked again. The restore point (if created) remains available " +
                "in Restore & Undo until Windows ages it out. Pick a playbook and press 1) Start for another checklist.",
                "\r\nĐã ghi kiểm toán. Danh mục/tìm kiếm đã mở khóa. Điểm khôi phục (nếu đã tạo) vẫn có trong " +
                "Khôi phục & Hoàn tác cho tới khi Windows tự loại bỏ. Chọn playbook và bấm 1) Bắt đầu cho danh sách khác.",
                "\r\n已审计记录。目录/搜索已重新解锁。还原点（如已创建）保留在恢复与撤销中，直到 Windows 将其淘汰。选择操作手册并按 1) 开始另一个清单。");
            SetStatus(L3("Checklist finished and recorded (", "Danh sách đã hoàn thành và ghi nhận (", "清单已完成并记录（") +
                (resolved ? L3("resolved", "đã giải quyết", "已解决")
                          : L3("not resolved", "chưa giải quyết", "未解决")) +
                L3("). Catalog unlocked - pick a playbook, press 1) Start.",
                   "). Danh mục đã mở khóa - chọn playbook, bấm 1) Bắt đầu.",
                   "）。目录已解锁——选择操作手册，按 1) 开始。"));
            _active = null;
            _restorePointCreated = false;
            _changeGatePassed = false;
            _verified = false;
            _doneSteps.Clear();
            _skippedSteps.Clear();
            Playbook selected = SelectedPlaybook() ?? finished;
            RenderSteps(selected);
            if (_stepList.Items.Count > 0) _stepList.Items[0].Selected = true;
            UpdateToolbarState();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // Reentrancy + same-size guard: setting MaximumSize
            // below relayouts the AutoSize guide/status rows inside
            // the AutoScroll Main page, which can raise Resize
            // again at 200% DPI; unguarded, that is a layout loop
            // (stack overflow = app vanishes, no managed stack,
            // build b20261223.0552). Audit only on a real size
            // change while visible, never per resize tick.
            if (_inResize || ClientSize == _lastResizeSize) return;
            _lastResizeSize = ClientSize;
            _inResize = true;
            try
            {
                int cap = Math.Max(Draw.SI(200),
                    ClientSize.Width - Draw.SI(28));
                if (_guide != null && _guide.MaximumSize.Width != cap)
                    _guide.MaximumSize = new Size(cap, 0);
                if (_status != null && _status.MaximumSize.Width != cap)
                    _status.MaximumSize = new Size(cap, 0);
            }
            catch { }
            finally { _inResize = false; }
            if (Visible) PanelUi.AuditGeometry(this, "Playbooks");
        }

        public void ApplyTheme(Palette palette)
        {
            try { PanelUi.ApplyTheme(this, palette); }
            catch (Exception ex)
            {
                try { Logger.LogError("PlaybooksPanel.ApplyTheme", ex.Message, ex.StackTrace); }
                catch { }
            }
        }
        internal void RefreshLanguage()
        {
            // Re-text EVERY panel-owned string in the new language:
            // header, numbered buttons, tooltips/accessible names,
            // guidance line, columns, catalog and steps. Selection
            // and any active run/progress are preserved.
            try
            {
                if (_header != null)
                {
                    _header.AccessibleName =
                        L3("GUIDED REMEDIATION", "KHẮC PHỤC CÓ HƯỚNG DẪN", "指导修复") +
                        " - " +
                        L3("Remediation Playbooks", "Playbook khắc phục", "修复操作手册");
                    foreach (Control c in _header.Controls)
                    {
                        Label sub = c as Label;
                        if (sub != null) sub.Text = HeaderSubtitle();
                    }
                }
                Retext(_startBtn, StartLabel(), 340);
                Retext(_openToolBtn, OpenToolLabel(), 240);
                Retext(_doneBtn, DoneLabel(), 220);
                Retext(_skipBtn, SkipLabel(), 190);
                Retext(_verifyBtn, VerifyLabel(), 240);
                Retext(_rollbackBtn, RollbackLabel(), 240);
                Retext(_finishBtn, FinishLabel(), 240);
                Retext(_evidenceBtn, EvidenceLabel(), 240);
                Retext(_aboutBtn, AboutLabel(), 220);
                Retext(_clearSearchBtn, ClearSearchLabel(), 150);
                Retext(_printerBtn, PrinterLabel(), 260);
                Retext(_updateBtn, UpdateLabel(), 320);
                Retext(_bsodBtn, BsodLabel(), 260);
                RefreshTooltips();
                if (_quickLbl != null)
                    _quickLbl.Text = L3("Quick (separate window):",
                        "Nhanh (cửa sổ riêng):", "快捷（单独窗口）：");
                if (_guide != null)
                    _guide.AccessibleName = L3("What to do next",
                        "Việc cần làm tiếp theo", "下一步做什么");
                if (_searchBox != null)
                    _searchBox.AccessibleName = L3("Search playbooks",
                        "Tìm playbook", "搜索操作手册");
                if (_groupFilter != null)
                {
                    _groupFilter.AccessibleName = L3("Playbook group filter",
                        "Bộ lọc nhóm playbook", "操作手册组筛选");
                    int idx = _groupFilter.SelectedIndex;
                    _loadingCatalog = true;
                    try
                    {
                        _groupFilter.Items.Clear();
                        _groupFilter.Items.AddRange(GroupFilterItems());
                        _groupFilter.SelectedIndex = Math.Max(0,
                            Math.Min(idx, _groupFilter.Items.Count - 1));
                    }
                    finally { _loadingCatalog = false; }
                }
                if (_playbookList != null && _playbookList.Columns.Count >= 3)
                {
                    _playbookList.Columns[0].Text = I18n.T("Playbook");
                    _playbookList.Columns[1].Text = I18n.T("Symptom");
                    _playbookList.Columns[2].Text = I18n.T("Steps");
                }
                if (_stepList != null && _stepList.Columns.Count >= 5)
                {
                    _stepList.Columns[1].Text = I18n.T("Step");
                    _stepList.Columns[2].Text = I18n.T("Type");
                    _stepList.Columns[3].Text = I18n.T("Linked tool");
                    _stepList.Columns[4].Text = I18n.T("State");
                }
                LoadCatalog();
                Playbook shown = _active ?? SelectedPlaybook();
                if (shown != null) { RenderSteps(shown); UpdateStepDetail(); }
                if (_status != null)
                    _status.Text = _active == null
                        ? L3("Ready - pick a playbook, then press 1) Start checklist.",
                             "Sẵn sàng - chọn playbook, rồi bấm 1) Bắt đầu danh sách.",
                             "就绪——选择操作手册，然后按 1) 开始清单。")
                        : L3("Checklist running: ", "Danh sách đang chạy: ",
                             "清单运行中：") +
                          L3(_active.TitleEn, _active.TitleVn, _active.TitleZh) +
                          L3(". Progress kept across language switch.",
                             ". Tiến độ được giữ khi đổi ngôn ngữ.",
                             "。切换语言时进度保留。");
                UpdateToolbarState();
            }
            catch (Exception ex)
            {
                try { Logger.LogError("PlaybooksPanel.RefreshLanguage", ex.Message, ex.StackTrace); }
                catch { }
                try { UpdateToolbarState(); } catch { }
            }
            Invalidate();
        }

        static void Retext(FluentButton btn, string text, int minWidth)
        {
            if (btn == null) return;
            btn.Text = text;
            btn.AccessibleName = text;
            Size size = PanelUi.MeasuredButtonSize(text, btn.Font, minWidth, 34);
            btn.Width = size.Width;
            btn.Height = size.Height;
        }
    }
}
