using System;
using System.Collections.Generic;

namespace AIO_PC_Doctor {
    // Step classification (owner safety flow, 2026-12-19):
    // ReadOnly checks always come first; a Change step may only be
    // worked after the panel's explicit confirmation + verified
    // restore point gate; Evidence steps collect/report proof and
    // change nothing. No playbook step runs a fix by itself.
    internal enum PlaybookStepKind { ReadOnly, Change, Evidence }

    internal sealed class PlaybookStep {
        public PlaybookStepKind Kind { get; set; } = PlaybookStepKind.ReadOnly;
        public string TitleEn { get; set; } = string.Empty;
        public string TitleVn { get; set; } = string.Empty;
        public string TitleZh { get; set; } = string.Empty;
        public string DetailEn { get; set; } = string.Empty;
        public string DetailVn { get; set; } = string.Empty;
        public string DetailZh { get; set; } = string.Empty;

        // Existing app tab this step links to (MainForm navigation key),
        // or empty for a manual/Windows-Settings step. Playbooks never
        // run a second copy of a tool: they guide and link.
        public string NavigateTo { get; set; } = string.Empty;
        public string NavigateLabel { get; set; } = string.Empty;
        public string NavigateLabelVn { get; set; } = string.Empty;
        public string NavigateLabelZh { get; set; } = string.Empty;

        // How this step is undone, in plain language. Empty = read-only
        // step, nothing to undo.
        public string UndoEn { get; set; } = string.Empty;
        public string UndoVn { get; set; } = string.Empty;
        public string UndoZh { get; set; } = string.Empty;
    }

    internal sealed class Playbook {
        public string Id { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string TitleVn { get; set; } = string.Empty;
        public string TitleZh { get; set; } = string.Empty;
        public string SymptomEn { get; set; } = string.Empty;
        public string SymptomVn { get; set; } = string.Empty;
        public string SymptomZh { get; set; } = string.Empty;
        public List<PlaybookStep> Steps { get; } = new List<PlaybookStep>();
    }

    /// <summary>
    /// Guided remediation playbooks (WAITING_LIST 1.10, R2).
    ///
    /// Catalog only - no remediation logic lives here. Each playbook is
    /// an ordered, classified step list that links to the existing tool
    /// tabs (Cleaner, Network, Startup, Devices &amp; Drivers, Reports,
    /// Alerts &amp; Audit, Restore &amp; Undo) instead of duplicating
    /// their code. The panel enforces the safety flow: read-only
    /// checks first -> explicit confirmation before the first Change
    /// step, with a verified System Restore Point
    /// (TweakUndoHelper.CreateRestorePointVerified) -> one change at a
    /// time -> verify -> evidence/report -> rollback guidance.
    /// Evidence-only playbooks (BSOD, suspected malware triage) never
    /// demand a restore point because they change nothing.
    /// Every start/step/verify/rollback event is written to the
    /// hash-chained audit log (AuditChainHelper) by the panel.
    ///
    /// Rollback honesty: a restore point rolls back system files,
    /// registry and drivers - NOT personal files, and not every change
    /// (e.g. deleted files, secure erase). Steps that change settings
    /// name their specific undo (tweak undo history, CIS per-item
    /// restore, startup re-enable) where one exists.
    /// </summary>
    internal static class PlaybookHelper {
        internal static List<Playbook> Catalog()
        {
            List<Playbook> list = new List<Playbook>();
            // Owner catalog (2026-12-19): the 12 requested helpdesk
            // playbooks first, in request order; the pre-existing
            // Driver / device error playbook is kept last.
            list.Add(NetworkBroken());      // No Internet
            list.Add(PrinterOffline());
            list.Add(OutlookProfile());
            list.Add(TeamsCache());
            list.Add(SlowStartup());        // Slow PC
            list.Add(DiskFull());           // Disk Full
            list.Add(UpdateFailed());       // Windows Update Stuck
            list.Add(WifiCaptivePortal());
            list.Add(DomainTrust());
            list.Add(BsodEvidence());
            list.Add(SuspectedMalware());
            list.Add(NewEmployeeSetup());
            list.Add(VpnRemoteAccess());
            list.Add(HighCpuMemory());
            list.Add(DriverError());
            return list;
        }

        // EN/VI/zh catalog (2026-12-23): every title/step/detail/undo/
        // linked-tool label carries all three languages; the optional
        // tail keeps call sites readable and defaults to empty only
        // where the EN source itself is empty (manual step, no undo).
        static PlaybookStep Step(string titleEn, string titleVn, string detailEn,
            string detailVn, string navigateTo, string navigateLabel, string undoEn,
            string titleZh = "", string detailZh = "",
            string navigateLabelVn = "", string navigateLabelZh = "",
            string undoVn = "", string undoZh = "")
        {
            return new PlaybookStep
            {
                // A step that names an undo changes something; a step
                // without one is read-only guidance/checks.
                Kind = string.IsNullOrEmpty(undoEn)
                    ? PlaybookStepKind.ReadOnly : PlaybookStepKind.Change,
                TitleEn = titleEn,
                TitleVn = titleVn,
                TitleZh = titleZh ?? string.Empty,
                DetailEn = detailEn,
                DetailVn = detailVn,
                DetailZh = detailZh ?? string.Empty,
                NavigateTo = navigateTo ?? string.Empty,
                NavigateLabel = navigateLabel ?? string.Empty,
                NavigateLabelVn = navigateLabelVn ?? string.Empty,
                NavigateLabelZh = navigateLabelZh ?? string.Empty,
                UndoEn = undoEn ?? string.Empty,
                UndoVn = undoVn ?? string.Empty,
                UndoZh = undoZh ?? string.Empty
            };
        }

        // Every playbook ends with evidence: attach proof to the
        // ticket instead of closing on memory. Read-only link to
        // Reports, Alerts & Audit > Reports & Dispatch.
        static PlaybookStep EvidenceStep(string detailEn, string detailVn,
            string detailZh = "")
        {
            PlaybookStep step = Step("Collect evidence / report", "Thu thập bằng chứng / báo cáo",
                detailEn, detailVn,
                "reports", "Open Reports & Dispatch", string.Empty,
                "收集证据 / 报告", detailZh,
                "Mở Báo cáo & Gửi đi", "打开报告与分发");
            step.Kind = PlaybookStepKind.Evidence;
            return step;
        }

        static Playbook DiskFull()
        {
            Playbook p = new Playbook
            {
                Id = "disk-full",
                TitleEn = "Disk Full",
                TitleVn = "Ổ đĩa đầy / sắp hết dung lượng",
                SymptomEn = "Drive nearly full, updates failing, apps complaining about space.",
                SymptomVn = "Ổ đĩa gần đầy, cập nhật lỗi, ứng dụng báo thiếu dung lượng.",
                TitleZh = "磁盘已满",
                SymptomZh = "驱动器接近已满，更新失败，应用提示空间不足。"
            };
            p.Steps.Add(Step("Measure first", "Đo trước khi xóa",
                "Open Overview and note free space per drive. Do not delete anything yet.",
                "Mở Tổng quan, ghi lại dung lượng trống từng ổ. Chưa xóa gì vội.",
                "overview", "Open Overview", string.Empty,
                "先测量", "打开总览，记录每个驱动器的可用空间。先不要删除任何内容。", "Mở Tổng quan", "打开总览", "", ""));
            p.Steps.Add(Step("Clean safe junk", "Dọn rác an toàn",
                "Cleaner tab: Temp, Recycle Bin, browser caches. Review the selected count before cleaning.",
                "Tab Cleaner: Temp, Thùng rác, cache trình duyệt. Kiểm tra số mục đã chọn trước khi dọn.",
                "cleaner", "Open Cleaner",
                "Cleaned temp/cache files cannot be restored - that is why only safe categories are listed.",
                "清理安全垃圾", "清理选项卡：临时文件、回收站、浏览器缓存。清理前检查所选数量。", "Mở Dọn dẹp", "打开清理", "Tệp tạm/cache đã dọn không khôi phục được - vì vậy chỉ liệt kê các loại an toàn.", "已清理的临时/缓存文件无法恢复——因此仅列出安全类别。"));
            p.Steps.Add(Step("Find big personal files", "Tìm tệp cá nhân lớn",
                "Check Downloads, Videos and Desktop for large installers/ISOs. Move (do not delete) to another drive or external disk.",
                "Kiểm tra Downloads, Videos, Desktop. Di chuyển (không xóa) tệp lớn sang ổ khác.",
                string.Empty, string.Empty,
                "Moved files can be moved back; nothing was deleted.",
                "查找大型个人文件", "检查下载、视频和桌面中的大型安装程序/ISO。移动（不要删除）到其他驱动器或移动硬盘。", "", "", "Tệp đã di chuyển có thể chuyển lại; không có gì bị xóa.", "移动的文件可以移回；没有删除任何内容。"));
            p.Steps.Add(Step("Review old software", "Rà soát phần mềm cũ",
                "Software & License > Unused candidates lists apps installed >180 days ago. Uninstall only apps you recognize and no longer need, via Windows Settings.",
                "Software & License > Unused candidates liệt kê ứng dụng cài >180 ngày. Chỉ gỡ ứng dụng bạn nhận ra và không cần nữa.",
                "software", "Open Software & License",
                "Reinstall from the vendor if needed; keep license/account details first.",
                "审查旧软件", "软件与许可证 > 未使用候选列出安装超过 180 天的应用。仅通过 Windows 设置卸载您认识且不再需要的应用。", "Mở Phần mềm & Bản quyền", "打开软件与许可证", "Cài lại từ nhà cung cấp nếu cần; giữ thông tin bản quyền/tài khoản trước.", "如需可从供应商重新安装；请先保留许可证/账户信息。"));
            p.Steps.Add(Step("Verify", "Kiểm chứng",
                "Re-check free space in Overview. Aim for at least 10-15% free on the system drive, then retry the failed update/app.",
                "Kiểm tra lại dung lượng trống. Mục tiêu trống ít nhất 10-15% ổ hệ thống.",
                "overview", "Open Overview", string.Empty,
                "验证", "在总览中重新检查可用空间。系统驱动器至少保留 10-15% 可用空间，然后重试失败的更新/应用。", "Mở Tổng quan", "打开总览", "", ""));
            p.Steps.Add(EvidenceStep("Export the HTML report (free space before/after is in the health section) and attach it to the ticket.", "Xuất báo cáo HTML và đính kèm vào ticket.",
                "导出 HTML 报告（健康部分包含清理前后的可用空间）并附加到工单。"));
            return p;
        }

        static Playbook NetworkBroken()
        {
            Playbook p = new Playbook
            {
                Id = "network-broken",
                TitleEn = "No Internet",
                TitleVn = "Mất internet",
                SymptomEn = "No internet, DNS errors, or one app cannot connect.",
                SymptomVn = "Mất internet, lỗi DNS, hoặc một ứng dụng không kết nối được.",
                TitleZh = "无互联网",
                SymptomZh = "无互联网、DNS 错误，或某个应用无法连接。"
            };
            p.Steps.Add(Step("Check the basics", "Kiểm tra cơ bản",
                "Wi-Fi/cable connected? Try another device on the same network. Note whether only this PC is affected.",
                "Wi-Fi/cáp đã kết nối? Thử thiết bị khác cùng mạng. Ghi nhận chỉ máy này bị hay cả mạng.",
                string.Empty, string.Empty, string.Empty,
                "检查基础项", "Wi-Fi/网线已连接？在同一网络上尝试另一台设备。记录是否仅此电脑受影响。", "", "", "", ""));
            p.Steps.Add(Step("Run network diagnostics", "Chạy chẩn đoán mạng",
                "Network > Monitor: adapter state, gateway/DNS reachability, latency. Screenshot or note the failing hop.",
                "Mạng > Giám sát: trạng thái adapter, gateway/DNS, độ trễ. Ghi lại điểm lỗi.",
                "network", "Open Network > Monitor", string.Empty,
                "运行网络诊断", "网络 > 监视器：适配器状态、网关/DNS 可达性、延迟。截图或记录失败的跳点。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(Step("Flush DNS, then renew DHCP", "Xóa cache DNS, rồi xin lại IP",
                "Network > Toolbox > Tools > Quick Fix: Flush DNS first (safe), test, then DHCP renew if needed. One change at a time.",
                "Mạng > Hộp công cụ > Công cụ > Quick Fix: Flush DNS trước (an toàn), kiểm tra, rồi mới DHCP renew nếu cần.",
                "networkToolbox", "Open Network > Toolbox",
                "DNS cache rebuilds itself; DHCP renew can be repeated. No settings are permanently changed.",
                "刷新 DNS，然后续订 DHCP", "网络 > 工具箱 > 工具 > 快速修复：先刷新 DNS（安全），测试，然后如需再续订 DHCP。一次只做一项更改。", "Mở Mạng > Hộp công cụ", "打开网络 > 工具箱", "Cache DNS tự tạo lại; DHCP renew có thể lặp lại. Không cài đặt nào bị thay đổi vĩnh viễn.", "DNS 缓存会自行重建；DHCP 续订可重复。不会永久更改任何设置。"));
            p.Steps.Add(Step("Reset Winsock/TCP-IP (last resort)", "Reset Winsock/TCP-IP (cuối cùng)",
                "Only if the above fail: Winsock/TCP-IP reset from Network > Toolbox > Tools > Quick Fix, then RESTART. VPN/filter drivers may need reinstall.",
                "Chỉ khi các bước trên thất bại: reset Winsock/TCP-IP trong Mạng > Hộp công cụ > Công cụ > Quick Fix rồi KHỞI ĐỘNG LẠI. VPN có thể cần cài lại.",
                "networkToolbox", "Open Network > Toolbox",
                "Use the restore point created at playbook start, or reinstall the VPN/filter driver.",
                "重置 Winsock/TCP-IP（最后手段）", "仅当上述方法失败时：从网络 > 工具箱 > 工具 > 快速修复重置 Winsock/TCP-IP，然后重启。VPN/过滤驱动可能需要重新安装。", "Mở Mạng > Hộp công cụ", "打开网络 > 工具箱", "Dùng điểm khôi phục tạo khi bắt đầu playbook, hoặc cài lại driver VPN/bộ lọc.", "使用操作手册开始时创建的还原点，或重新安装 VPN/过滤驱动。"));
            p.Steps.Add(Step("Verify", "Kiểm chứng",
                "Browse two sites, run the latency/DNS check again in Network > Monitor, and confirm the originally failing app connects.",
                "Mở hai trang web, chạy lại kiểm tra DNS/độ trễ trong Mạng > Giám sát, xác nhận ứng dụng ban đầu kết nối được.",
                "network", "Open Network > Monitor", string.Empty,
                "验证", "浏览两个网站，在网络 > 监视器中再次运行延迟/DNS 检查，并确认最初失败的应用可以连接。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(EvidenceStep("Export the HTML report and note gateway/DNS results, so escalation does not repeat the same checks.", "Xuất báo cáo HTML, ghi kết quả gateway/DNS để chuyển cấp không phải kiểm tra lại.",
                "导出 HTML 报告并记录网关/DNS 结果，以免升级处理时重复相同检查。"));
            return p;
        }

        static Playbook SlowStartup()
        {
            Playbook p = new Playbook
            {
                Id = "slow-startup",
                TitleEn = "Slow PC",
                TitleVn = "Máy chậm",
                SymptomEn = "PC is slow to start, sign in, or respond during work.",
                SymptomVn = "Máy mất vài phút sau đăng nhập mới dùng được.",
                TitleZh = "电脑缓慢",
                SymptomZh = "电脑启动、登录或工作时响应缓慢。"
            };
            p.Steps.Add(Step("Measure and list startup items", "Đo và liệt kê mục khởi động",
                "Apps & Startup > Startup Apps: list every Run-key/folder item. Note unknown names - compare with Alerts baseline if enabled.",
                "Tab Startup: liệt kê mọi mục khởi động. Ghi lại tên lạ, đối chiếu baseline cảnh báo nếu đã bật.",
                "startup", "Open Startup", string.Empty,
                "测量并列出启动项", "应用与启动 > 启动应用：列出每个 Run 键/文件夹项目。记录未知名称——如已启用，与警报基线比较。", "Mở Khởi động", "打开启动项", "", ""));
            p.Steps.Add(Step("Disable, do not delete", "Tắt, đừng xóa",
                "Disable one or two heavy non-essential items at a time (chat updaters, launchers). Keep security/AV enabled.",
                "Tắt từng một-hai mục nặng không thiết yếu. Giữ nguyên bảo mật/antivirus.",
                "startup", "Open Startup",
                "Re-enable the same item in Apps & Startup > Startup Apps - disable is fully reversible.",
                "禁用，不要删除", "一次禁用一两个占用资源大的非必要项目（聊天更新程序、启动器）。保持安全/杀毒软件启用。", "Mở Khởi động", "打开启动项", "Bật lại cùng mục trong Ứng dụng & Khởi động > Ứng dụng khởi động - tắt là hoàn toàn đảo ngược được.", "在应用与启动 > 启动应用中重新启用同一项目——禁用完全可逆。"));
            p.Steps.Add(Step("Check disk and health", "Kiểm tra đĩa và sức khỏe máy",
                "Overview health score + Hardware > Diagnostics quick test. A failing/slow disk mimics slow startup.",
                "Điểm sức khỏe Tổng quan + kiểm tra nhanh ở Phần cứng > Chẩn đoán. Đĩa hỏng/chậm cũng gây khởi động chậm.",
                "diagnostics", "Open Hardware > Diagnostics", string.Empty,
                "检查磁盘和健康状况", "总览健康评分 + 硬件 > 诊断快速测试。故障/缓慢的磁盘也会表现为启动缓慢。", "Mở Phần cứng > Chẩn đoán", "打开硬件 > 诊断", "", ""));
            p.Steps.Add(Step("Verify with a restart", "Kiểm chứng bằng khởi động lại",
                "Restart once and time sign-in to usable desktop. If worse, re-enable the last disabled item.",
                "Khởi động lại một lần và đo thời gian. Nếu tệ hơn, bật lại mục vừa tắt.",
                string.Empty, string.Empty,
                "Re-enable items or use Restore & Undo / the playbook restore point.",
                "重启验证", "重启一次并计时从登录到桌面可用。如更糟，重新启用上次禁用的项目。", "", "", "Bật lại các mục hoặc dùng Khôi phục & Hoàn tác / điểm khôi phục của playbook.", "重新启用项目，或使用恢复与撤销/操作手册还原点。"));
            p.Steps.Add(EvidenceStep("Export the HTML report (health score, startup-related findings) and attach timings to the ticket.", "Xuất báo cáo HTML và đính kèm thời gian đo vào ticket.",
                "导出 HTML 报告（健康评分、启动相关发现）并将计时附加到工单。"));
            return p;
        }

        static Playbook UpdateFailed()
        {
            Playbook p = new Playbook
            {
                Id = "update-failed",
                TitleEn = "Windows Update Stuck",
                TitleVn = "Windows Update bị kẹt",
                SymptomEn = "Update install error, stuck pending restart, repeated failure.",
                SymptomVn = "Lỗi cài cập nhật, kẹt chờ khởi động lại, thất bại lặp lại.",
                TitleZh = "Windows 更新卡住",
                SymptomZh = "更新安装错误、卡在待重启、反复失败。"
            };
            p.Steps.Add(Step("Read the exact error", "Đọc đúng mã lỗi",
                "Settings > Windows Update > Update history: note KB number + error code. Reports, Alerts & Audit > Alerts & Audit shows recent Event 20 failures if enabled.",
                "Cài đặt > Windows Update > Lịch sử: ghi số KB + mã lỗi. Tab cảnh báo hiển thị lỗi Event 20 gần đây.",
                "alerts", "Open Alerts & Audit subtab", string.Empty,
                "读取确切错误", "设置 > Windows 更新 > 更新历史记录：记录 KB 编号 + 错误代码。如已启用，报告、警报与审计 > 警报与审计会显示最近的 Event 20 失败。", "Mở tab Cảnh báo & Kiểm toán", "打开警报与审计子选项卡", "", ""));
            p.Steps.Add(Step("Free space and restart once", "Giải phóng dung lượng, khởi động lại",
                "Ensure 10-15% free on C: (Disk full playbook), then a full Restart (not shutdown) to clear pending servicing.",
                "Đảm bảo C: trống 10-15%, rồi Restart đầy đủ để xóa trạng thái chờ.",
                "overview", "Open Overview", string.Empty,
                "释放空间并重启一次", "确保 C: 有 10-15% 可用空间（磁盘已满操作手册），然后完整重启（不是关机）以清除待处理的服务状态。", "Mở Tổng quan", "打开总览", "", ""));
            p.Steps.Add(Step("Run Windows Update troubleshooter", "Chạy trình khắc phục Windows Update",
                "Settings > System > Troubleshoot > Other troubleshooters > Windows Update. Let it finish, note what it fixed.",
                "Cài đặt > Hệ thống > Khắc phục sự cố > Windows Update. Ghi lại kết quả.",
                string.Empty, string.Empty,
                "Troubleshooter changes are covered by the playbook restore point.",
                "运行 Windows 更新疑难解答", "设置 > 系统 > 疑难解答 > 其他疑难解答 > Windows 更新。让其完成，记录修复了什么。", "", "", "Thay đổi của trình khắc phục được điểm khôi phục của playbook bao phủ.", "疑难解答所做的更改由操作手册还原点覆盖。"));
            p.Steps.Add(Step("System file check (guided)", "Kiểm tra tệp hệ thống",
                "Devices & Drivers > Admin Tools launches sfc/DISM guidance. Run only if the error code points to component-store corruption; it can take a while.",
                "Devices & Drivers > Admin Tools mở hướng dẫn sfc/DISM. Chỉ chạy khi mã lỗi gợi ý hỏng component store.",
                "drivers", "Open Devices & Drivers",
                "sfc/DISM repair system files; the restore point is the rollback if servicing gets worse.",
                "系统文件检查（引导式）", "设备与驱动程序 > 管理工具启动 sfc/DISM 引导。仅当错误代码指向组件存储损坏时运行；可能需要较长时间。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "sfc/DISM sửa tệp hệ thống; điểm khôi phục là đường quay lại nếu servicing tệ hơn.", "sfc/DISM 修复系统文件；如服务状态变差，还原点是回滚途径。"));
            p.Steps.Add(Step("Retry and verify", "Thử lại và kiểm chứng",
                "Check for updates again, install, restart if asked, then confirm Update history shows Success and no new Event 20 alert.",
                "Kiểm tra cập nhật lại, cài, khởi động lại nếu yêu cầu, xác nhận lịch sử báo thành công.",
                "alerts", "Open Alerts & Audit subtab", string.Empty,
                "重试并验证", "再次检查更新，安装，如要求则重启，然后确认更新历史记录显示成功且无新的 Event 20 警报。", "Mở tab Cảnh báo & Kiểm toán", "打开警报与审计子选项卡", "", ""));
            p.Steps.Add(EvidenceStep("Export the HTML report with the KB number and error code in the ticket, success or failure.", "Xuất báo cáo HTML kèm số KB và mã lỗi trong ticket.",
                "导出 HTML 报告，并在工单中注明 KB 编号和错误代码，无论成功或失败。"));
            return p;
        }

        static Playbook DriverError()
        {
            Playbook p = new Playbook
            {
                Id = "driver-error",
                TitleEn = "Driver / device error",
                TitleVn = "Lỗi driver / thiết bị",
                SymptomEn = "Yellow warning in Device Manager, device stopped working after update.",
                SymptomVn = "Cảnh báo vàng trong Device Manager, thiết bị ngừng hoạt động sau cập nhật.",
                TitleZh = "驱动程序/设备错误",
                SymptomZh = "设备管理器出现黄色警告，更新后设备停止工作。"
            };
            p.Steps.Add(Step("Identify the device", "Xác định thiết bị",
                "Devices & Drivers > Device Health: note device name, status and error code. Do not uninstall yet.",
                "Devices & Drivers > Device Health: ghi tên thiết bị, trạng thái, mã lỗi. Chưa gỡ vội.",
                "drivers", "Open Devices & Drivers", string.Empty,
                "识别设备", "设备与驱动程序 > 设备健康：记录设备名称、状态和错误代码。先不要卸载。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "", ""));
            p.Steps.Add(Step("Back up current drivers", "Sao lưu driver hiện tại",
                "Driver Backup in the same tab (pnputil export) before changing anything, so a bad new driver can be rolled back.",
                "Sao lưu driver (pnputil export) trước khi thay đổi để có đường quay lại.",
                "drivers", "Open Devices & Drivers",
                "The backup itself is the rollback source; keep the folder until verified.",
                "备份当前驱动程序", "更改任何内容前，在同一选项卡中备份驱动程序（pnputil 导出），以便不良的新驱动可以回滚。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "Bản sao lưu là nguồn quay lại; giữ thư mục cho tới khi kiểm chứng xong.", "备份本身就是回滚来源；验证完成前保留该文件夹。"));
            p.Steps.Add(Step("Install official driver only", "Chỉ cài driver chính thức",
                "Use the vendor links in the tab (audio/Wi-Fi/LAN/GPU) or Windows Update optional drivers. Never random driver-booster sites.",
                "Dùng liên kết hãng trong tab hoặc driver tùy chọn của Windows Update. Không dùng trang driver-booster lạ.",
                "drivers", "Open Devices & Drivers",
                "Device Manager > device > Driver > Roll Back Driver, or restore the pnputil backup.",
                "仅安装官方驱动程序", "使用选项卡中的供应商链接（音频/Wi-Fi/有线网卡/GPU）或 Windows 更新可选驱动。切勿使用随机的驱动加速网站。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "Device Manager > thiết bị > Driver > Roll Back Driver, hoặc khôi phục bản sao lưu pnputil.", "设备管理器 > 设备 > 驱动程序 > 回滚驱动程序，或恢复 pnputil 备份。"));
            p.Steps.Add(Step("Verify device health", "Kiểm chứng thiết bị",
                "Refresh Device Health: status OK, then functionally test (sound, Wi-Fi, display) before closing the playbook.",
                "Làm mới Device Health: trạng thái OK, rồi kiểm tra thực tế (âm thanh, Wi-Fi, hiển thị).",
                "drivers", "Open Devices & Drivers",
                "If still broken: roll back driver or use the playbook restore point.",
                "验证设备健康", "刷新设备健康：状态正常，然后在关闭操作手册前进行功能测试（声音、Wi-Fi、显示）。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "Nếu vẫn hỏng: quay lại driver cũ hoặc dùng điểm khôi phục của playbook.", "如仍故障：回滚驱动程序或使用操作手册还原点。"));
            p.Steps.Add(EvidenceStep("Export the HTML report (device status section) and attach the driver version used.", "Xuất báo cáo HTML và đính kèm phiên bản driver đã dùng.",
                "导出 HTML 报告（设备状态部分）并附加所用的驱动程序版本。"));
            return p;
        }
        static Playbook PrinterOffline()
        {
            Playbook p = new Playbook
            {
                Id = "printer-offline",
                TitleEn = "Printer Offline",
                TitleVn = "Máy in ngoại tuyến",
                SymptomEn = "Printer shows Offline / not responding, jobs stuck in queue.",
                SymptomVn = "Máy in báo Offline / không phản hồi, lệnh in kẹt trong hàng đợi.",
                TitleZh = "打印机脱机",
                SymptomZh = "打印机显示脱机/无响应，作业卡在队列中。"
            };
            p.Steps.Add(Step("Check printer and queue (read-only)", "Kiểm tra máy in và hàng đợi (chỉ đọc)",
                "Power, paper, error lights, cable/Wi-Fi. In Windows Settings > Bluetooth & devices > Printers, note the exact status and how many jobs are queued. Do not cancel anything yet.",
                "Nguồn, giấy, đèn lỗi, cáp/Wi-Fi. Trong Cài đặt > Máy in, ghi trạng thái và số lệnh đang chờ. Chưa hủy gì vội.",
                "drivers", "Open Devices & Drivers", string.Empty,
                "检查打印机和队列（只读）", "电源、纸张、错误指示灯、线缆/Wi-Fi。在 Windows 设置 > 蓝牙和设备 > 打印机中，记录确切状态和排队作业数。先不要取消任何作业。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "", ""));
            p.Steps.Add(Step("Check reachability (read-only)", "Kiểm tra kết nối (chỉ đọc)",
                "Network printer: note its IP from the printer panel and ping it in Network > Toolbox. USB printer: try another cable/port. Note whether other PCs can print.",
                "Máy in mạng: ghi IP và ping trong Mạng > Hộp công cụ. Máy in USB: thử cáp/cổng khác. Ghi nhận máy khác có in được không.",
                "networkToolbox", "Open Network > Toolbox", string.Empty,
                "检查可达性（只读）", "网络打印机：从打印机面板记录其 IP 并在网络 > 工具箱中 ping 它。USB 打印机：尝试其他线缆/端口。记录其他电脑是否可以打印。", "Mở Mạng > Hộp công cụ", "打开网络 > 工具箱", "", ""));
            p.Steps.Add(Step("Clear only the stuck job (confirm)", "Chỉ xóa lệnh in bị kẹt (xác nhận)",
                "After confirming with the user, cancel ONLY the stuck/error job in the queue, then send a Windows test page. Other queued jobs stay.",
                "Sau khi người dùng xác nhận, chỉ hủy lệnh in bị kẹt/lỗi, rồi in trang kiểm tra. Giữ các lệnh khác.",
                string.Empty, string.Empty,
                "A cancelled print job cannot be restored; the document must be printed again - that is why only the stuck job is cancelled.",
                "仅清除卡住的作业（确认）", "与用户确认后，仅取消队列中卡住/出错的作业，然后发送 Windows 测试页。其他排队作业保留。", "", "", "Lệnh in đã hủy không khôi phục được; tài liệu phải in lại - vì vậy chỉ hủy lệnh bị kẹt.", "已取消的打印作业无法恢复；文档必须重新打印——因此仅取消卡住的作业。"));
            p.Steps.Add(Step("Restart Print Spooler (confirm, last resort)", "Khởi động lại Print Spooler (xác nhận, cuối cùng)",
                "Only if the queue is wedged: Services > Print Spooler > Restart, after warning the user. This can drop queued jobs on this PC.",
                "Chỉ khi hàng đợi kẹt cứng: Services > Print Spooler > Restart, sau khi cảnh báo người dùng. Có thể mất các lệnh đang chờ trên máy này.",
                string.Empty, string.Empty,
                "The spooler restarts itself; dropped jobs must be reprinted. No printer settings are changed.",
                "重启 Print Spooler（确认，最后手段）", "仅当队列卡死时：警告用户后，服务 > Print Spooler > 重新启动。这可能丢弃此电脑上排队的作业。", "", "", "Spooler tự khởi động lại; lệnh đã mất phải in lại. Không cài đặt máy in nào bị thay đổi.", "后台处理程序会自行重启；丢失的作业必须重新打印。不会更改打印机设置。"));
            p.Steps.Add(Step("Verify", "Kiểm chứng",
                "Print a test page, then the user's real document. Confirm status is Ready and the queue drains.",
                "In trang kiểm tra, rồi tài liệu thật của người dùng. Xác nhận trạng thái Ready và hàng đợi trống dần.",
                "drivers", "Open Devices & Drivers", string.Empty,
                "验证", "打印测试页，然后打印用户的真实文档。确认状态为就绪且队列逐渐清空。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "", ""));
            p.Steps.Add(EvidenceStep("Note printer model, IP/USB, error status and what fixed it in the ticket; export the HTML report if escalating to the printer vendor.",
                "Ghi model máy in, IP/USB, trạng thái lỗi và cách khắc phục vào ticket; xuất báo cáo HTML nếu chuyển hãng.",
                "在工单中记录打印机型号、IP/USB、错误状态和修复方法；如升级给打印机供应商，导出 HTML 报告。"));
            return p;
        }

        static Playbook OutlookProfile()
        {
            Playbook p = new Playbook
            {
                Id = "outlook-profile",
                TitleEn = "Outlook Profile",
                TitleVn = "Hồ sơ Outlook",
                SymptomEn = "Outlook will not open, keeps asking for password, or mail stopped syncing.",
                SymptomVn = "Outlook không mở, hỏi mật khẩu liên tục, hoặc thư ngừng đồng bộ.",
                TitleZh = "Outlook 配置文件",
                SymptomZh = "Outlook 无法打开、反复要求密码，或邮件停止同步。"
            };
            p.Steps.Add(Step("Check account outside Outlook (read-only)", "Kiểm tra tài khoản ngoài Outlook (chỉ đọc)",
                "Sign in to webmail (Outlook on the web) with the user. If webmail fails too, it is an account/password/MFA issue, not a profile issue - stop and fix the account first.",
                "Đăng nhập webmail cùng người dùng. Nếu webmail cũng lỗi thì là tài khoản/mật khẩu/MFA, không phải hồ sơ - xử lý tài khoản trước.",
                string.Empty, string.Empty, string.Empty,
                "在 Outlook 外检查账户（只读）", "与用户一起登录网页邮箱（Outlook 网页版）。如网页邮箱也失败，则是账户/密码/MFA 问题，不是配置文件问题——停止并先修复账户。", "", "", "", ""));
            p.Steps.Add(Step("Record current profile (read-only)", "Ghi lại hồ sơ hiện tại (chỉ đọc)",
                "Note Outlook version, account address, data file locations (File > Account Settings > Data Files) and any .pst the user relies on. Never delete the old profile or its .ost/.pst in this playbook.",
                "Ghi phiên bản Outlook, địa chỉ tài khoản, vị trí tệp dữ liệu và .pst người dùng cần. Không xóa hồ sơ cũ hay .ost/.pst trong playbook này.",
                string.Empty, string.Empty, string.Empty,
                "记录当前配置文件（只读）", "记录 Outlook 版本、账户地址、数据文件位置（文件 > 账户设置 > 数据文件）以及用户依赖的任何 .pst。在此操作手册中切勿删除旧配置文件或其 .ost/.pst。", "", "", "", ""));
            p.Steps.Add(Step("Create a NEW profile (confirm)", "Tạo hồ sơ MỚI (xác nhận)",
                "Control Panel > Mail > Show Profiles > Add: create a new profile beside the old one and add the account (user enters password/MFA themselves). Keep the old profile untouched as fallback.",
                "Control Panel > Mail > Show Profiles > Add: tạo hồ sơ mới bên cạnh hồ sơ cũ, thêm tài khoản (người dùng tự nhập mật khẩu/MFA). Giữ nguyên hồ sơ cũ để dự phòng.",
                string.Empty, string.Empty,
                "Switch back to the old profile in Mail > Show Profiles; nothing was deleted.",
                "创建新配置文件（确认）", "控制面板 > 邮件 > 显示配置文件 > 添加：在旧配置文件旁创建新配置文件并添加账户（用户自行输入密码/MFA）。保持旧配置文件不变作为后备。", "", "", "Chuyển lại hồ sơ cũ trong Mail > Show Profiles; không có gì bị xóa.", "在邮件 > 显示配置文件中切回旧配置文件；没有删除任何内容。"));
            p.Steps.Add(Step("Verify send/receive", "Kiểm chứng gửi/nhận",
                "Open Outlook with the new profile, let it sync, send a test mail to yourself and confirm receipt, check calendar/contacts appear.",
                "Mở Outlook bằng hồ sơ mới, để đồng bộ, gửi thư kiểm tra và xác nhận nhận được, kiểm tra lịch/danh bạ.",
                string.Empty, string.Empty, string.Empty,
                "验证发送/接收", "使用新配置文件打开 Outlook，让其同步，向自己发送测试邮件并确认收到，检查日历/联系人是否出现。", "", "", "", ""));
            p.Steps.Add(EvidenceStep("Record profile names (old kept), account type and sync result in the ticket; export the HTML report if escalating to the mail admin.",
                "Ghi tên hồ sơ (hồ sơ cũ vẫn giữ), loại tài khoản và kết quả đồng bộ vào ticket.",
                "在工单中记录配置文件名称（旧的保留）、账户类型和同步结果；如升级给邮件管理员，导出 HTML 报告。"));
            return p;
        }

        static Playbook TeamsCache()
        {
            Playbook p = new Playbook
            {
                Id = "teams-cache",
                TitleEn = "Teams Cache",
                TitleVn = "Bộ nhớ đệm Teams",
                SymptomEn = "Teams blank/looping sign-in, stale presence, meetings failing to join.",
                SymptomVn = "Teams trắng màn hình/lặp đăng nhập, trạng thái cũ, không vào được cuộc họp.",
                TitleZh = "Teams 缓存",
                SymptomZh = "Teams 空白/登录循环、状态过期、会议无法加入。"
            };
            p.Steps.Add(Step("Check service and web Teams (read-only)", "Kiểm tra dịch vụ và Teams web (chỉ đọc)",
                "Open Teams on the web with the user. If web fails too, suspect account/service, not cache. Note the exact error and Teams version.",
                "Mở Teams trên web cùng người dùng. Nếu web cũng lỗi thì nghi tài khoản/dịch vụ, không phải cache. Ghi mã lỗi và phiên bản Teams.",
                "network", "Open Network > Monitor", string.Empty,
                "检查服务和网页版 Teams（只读）", "与用户一起打开网页版 Teams。如网页版也失败，怀疑账户/服务，而非缓存。记录确切错误和 Teams 版本。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(Step("Quit Teams fully (confirm)", "Thoát hẳn Teams (xác nhận)",
                "After confirming no meeting/call is active, right-click the Teams tray icon > Quit. Closing the window alone leaves it running.",
                "Sau khi xác nhận không có cuộc họp/cuộc gọi, chuột phải biểu tượng Teams ở khay > Quit. Đóng cửa sổ thôi chưa thoát hẳn.",
                string.Empty, string.Empty,
                "Reopen Teams from the Start menu; quitting changes no settings.",
                "完全退出 Teams（确认）", "确认没有正在进行的会议/通话后，右键单击 Teams 托盘图标 > 退出。仅关闭窗口它仍在运行。", "", "", "Mở lại Teams từ menu Start; thoát không thay đổi cài đặt nào.", "从开始菜单重新打开 Teams；退出不会更改任何设置。"));
            p.Steps.Add(Step("Rename cache folder, do not delete (confirm)", "Đổi tên thư mục cache, không xóa (xác nhận)",
                "Rename (not delete) the Teams cache folder so Teams rebuilds it: classic Teams %appdata%\\Microsoft\\Teams, new Teams %localappdata%\\Packages\\MSTeams_8wekyb3d8bbwe\\LocalCache. Only rename a folder that exists; if neither exists, stop - cache is not the cause. Unsent drafts in the old cache stay in the renamed folder.",
                "Đổi tên (không xóa) thư mục cache để Teams tạo lại: Teams cổ điển %appdata%\\Microsoft\\Teams, Teams mới %localappdata%\\Packages\\MSTeams_8wekyb3d8bbwe\\LocalCache. Chỉ đổi tên thư mục có tồn tại; nếu không có thì dừng - cache không phải nguyên nhân.",
                string.Empty, string.Empty,
                "Quit Teams, delete the newly created cache folder and rename the old folder back.",
                "重命名缓存文件夹，不要删除（确认）", "重命名（不要删除）Teams 缓存文件夹以便 Teams 重建它：经典版 Teams %appdata%\\Microsoft\\Teams，新版 Teams %localappdata%\\Packages\\MSTeams_8wekyb3d8bbwe\\LocalCache。仅重命名存在的文件夹；如两者都不存在，停止——缓存不是原因。旧缓存中未发送的草稿保留在重命名的文件夹中。", "", "", "Thoát Teams, xóa thư mục cache mới tạo và đổi tên thư mục cũ trở lại.", "退出 Teams，删除新建的缓存文件夹并将旧文件夹改回原名。"));
            p.Steps.Add(Step("Sign in and verify", "Đăng nhập và kiểm chứng",
                "Start Teams, user signs in (password/MFA themselves), confirm chats/presence load and join a test meeting.",
                "Mở Teams, người dùng tự đăng nhập, xác nhận trò chuyện/trạng thái tải được và vào thử cuộc họp.",
                string.Empty, string.Empty, string.Empty,
                "登录并验证", "启动 Teams，用户自行登录（密码/MFA），确认聊天/状态加载并加入测试会议。", "", "", "", ""));
            p.Steps.Add(EvidenceStep("Record Teams version (classic/new), which cache folder was renamed, and the result in the ticket.",
                "Ghi phiên bản Teams, thư mục cache đã đổi tên và kết quả vào ticket.",
                "在工单中记录 Teams 版本（经典版/新版）、重命名了哪个缓存文件夹以及结果。"));
            return p;
        }

        static Playbook WifiCaptivePortal()
        {
            Playbook p = new Playbook
            {
                Id = "wifi-captive-portal",
                TitleEn = "Wi-Fi Captive Portal",
                TitleVn = "Cổng đăng nhập Wi-Fi",
                SymptomEn = "Connected to Wi-Fi but no internet; hotel/guest portal page never appears.",
                SymptomVn = "Đã kết nối Wi-Fi nhưng không có internet; trang cổng khách không hiện.",
                TitleZh = "Wi-Fi 门户认证",
                SymptomZh = "已连接 Wi-Fi 但无互联网；酒店/访客门户页面从不出现。"
            };
            p.Steps.Add(Step("Verify the network (read-only)", "Xác minh mạng (chỉ đọc)",
                "Confirm the exact SSID with the venue/owner - never enter credentials into a portal for an unknown SSID. Note IP/gateway in Network > Monitor: a 169.254.x.x address means DHCP failed, not a portal.",
                "Xác nhận đúng SSID với địa điểm/chủ mạng - không nhập thông tin vào cổng của SSID lạ. Ghi IP/gateway trong Mạng > Giám sát: 169.254.x.x nghĩa là DHCP lỗi.",
                "network", "Open Network > Monitor", string.Empty,
                "验证网络（只读）", "与场所/所有者确认确切的 SSID——切勿向未知 SSID 的门户输入凭据。在网络 > 监视器中记录 IP/网关：169.254.x.x 地址表示 DHCP 失败，而非门户问题。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(Step("Trigger the portal (read-only)", "Kích hoạt trang cổng (chỉ đọc)",
                "Open a plain http site (not https) or the gateway address in the browser; most portals intercept that request. Complete the venue sign-in/accept page with the user present.",
                "Mở một trang http thường (không phải https) hoặc địa chỉ gateway; cổng thường chặn yêu cầu đó. Hoàn thành trang đăng nhập/chấp nhận cùng người dùng.",
                string.Empty, string.Empty, string.Empty,
                "触发门户（只读）", "在浏览器中打开普通 http 网站（不是 https）或网关地址；大多数门户会拦截该请求。在用户在场时完成场所登录/接受页面。", "", "", "", ""));
            p.Steps.Add(Step("Forget and rejoin (confirm)", "Quên mạng và kết nối lại (xác nhận)",
                "Only if the portal still does not appear: Settings > Wi-Fi > Forget this network, then rejoin and complete the portal. The user re-enters any Wi-Fi password themselves.",
                "Chỉ khi cổng vẫn không hiện: Cài đặt > Wi-Fi > Quên mạng này, rồi kết nối lại và hoàn thành cổng. Người dùng tự nhập lại mật khẩu Wi-Fi.",
                string.Empty, string.Empty,
                "Rejoin the same SSID; forgetting removes only this PC's saved profile for that network.",
                "忘记并重新加入（确认）", "仅当门户仍不出现时：设置 > Wi-Fi > 忘记此网络，然后重新加入并完成门户。用户自行重新输入 Wi-Fi 密码。", "", "", "Kết nối lại cùng SSID; quên mạng chỉ xóa hồ sơ đã lưu của máy này cho mạng đó.", "重新加入同一 SSID；忘记仅删除此电脑为该网络保存的配置文件。"));
            p.Steps.Add(Step("Verify", "Kiểm chứng",
                "Browse two https sites and confirm the originally failing app (VPN/mail) connects. Note portal time limit if the venue sets one.",
                "Mở hai trang https và xác nhận ứng dụng ban đầu (VPN/thư) kết nối được. Ghi thời hạn cổng nếu có.",
                "network", "Open Network > Monitor", string.Empty,
                "验证", "浏览两个 https 网站并确认最初失败的应用（VPN/邮件）可以连接。如场所设有门户时限，记录该时限。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(EvidenceStep("Record SSID, gateway, portal result and expiry in the ticket - never record portal/Wi-Fi passwords.",
                "Ghi SSID, gateway, kết quả cổng và thời hạn vào ticket - không ghi mật khẩu.",
                "在工单中记录 SSID、网关、门户结果和到期时间——切勿记录门户/Wi-Fi 密码。"));
            return p;
        }

        static Playbook DomainTrust()
        {
            Playbook p = new Playbook
            {
                Id = "domain-trust",
                TitleEn = "Domain Trust",
                TitleVn = "Tin cậy miền (Domain Trust)",
                SymptomEn = "\"Trust relationship between this workstation and the primary domain failed\" at sign-in.",
                SymptomVn = "\"Trust relationship... failed\" khi đăng nhập.",
                TitleZh = "域信任",
                SymptomZh = "登录时出现“此工作站与主域之间的信任关系失败”。"
            };
            p.Steps.Add(Step("Check basics first (read-only)", "Kiểm tra cơ bản trước (chỉ đọc)",
                "Cable/VPN to the office network up? PC clock within 5 minutes of domain time? Note domain name and whether a local admin account is available. Do NOT disjoin/rejoin the domain as a first step.",
                "Cáp/VPN tới mạng văn phòng đã thông? Đồng hồ máy lệch dưới 5 phút so với miền? Ghi tên miền và có tài khoản admin cục bộ không. KHÔNG rời/gia nhập lại miền ngay từ đầu.",
                "network", "Open Network > Monitor", string.Empty,
                "先检查基础项（只读）", "到办公网络的线缆/VPN 已连通？电脑时钟与域时间相差在 5 分钟内？记录域名以及是否有本地管理员账户。不要把退出/重新加入域作为第一步。", "Mở Mạng > Giám sát", "打开网络 > 监视器", "", ""));
            p.Steps.Add(Step("Read trust state (read-only)", "Đọc trạng thái tin cậy (chỉ đọc)",
                "In an elevated PowerShell (manual step, nothing is run for you): Test-ComputerSecureChannel -Verbose and dsregcmd /status. Record the exact result; False confirms the broken secure channel.",
                "Trong PowerShell quản trị (bước thủ công): Test-ComputerSecureChannel -Verbose và dsregcmd /status. Ghi kết quả chính xác; False xác nhận kênh bảo mật hỏng.",
                string.Empty, string.Empty, string.Empty,
                "读取信任状态（只读）", "在提升的 PowerShell 中（手动步骤，不会为您运行任何内容）：Test-ComputerSecureChannel -Verbose 和 dsregcmd /status。记录确切结果；False 确认安全通道已损坏。", "", "", "", ""));
            p.Steps.Add(Step("Repair secure channel (confirm, admin)", "Sửa kênh bảo mật (xác nhận, quản trị)",
                "With domain-admin approval and credentials entered by the admin only: Reset-ComputerMachinePassword -Server <DC> -Credential <domain admin>. This resets the machine account password without disjoining; user profiles/settings stay.",
                "Với phê duyệt và thông tin của quản trị miền (chỉ quản trị nhập): Reset-ComputerMachinePassword -Server <DC> -Credential <domain admin>. Cách này đặt lại mật khẩu tài khoản máy mà không rời miền.",
                string.Empty, string.Empty,
                "If repair fails, escalate to the domain admin before any disjoin/rejoin - rejoin can orphan profiles and certificates.",
                "修复安全通道（确认，管理员）", "经域管理员批准且仅由管理员输入凭据：Reset-ComputerMachinePassword -Server <DC> -Credential <domain admin>。这会重置计算机账户密码而不退出域；用户配置文件/设置保留。", "", "", "Nếu sửa thất bại, chuyển quản trị miền trước mọi rời/gia nhập lại - gia nhập lại có thể làm mất hồ sơ và chứng chỉ.", "如修复失败，在任何退出/重新加入前升级给域管理员——重新加入可能使配置文件和证书失效。"));
            p.Steps.Add(Step("Restart and verify sign-in", "Khởi động lại và kiểm chứng đăng nhập",
                "Restart, sign in with a domain account (not cached), confirm Group Policy applies (gpupdate /force result) and mapped resources work.",
                "Khởi động lại, đăng nhập bằng tài khoản miền (không dùng cache), xác nhận Group Policy áp dụng và tài nguyên mạng hoạt động.",
                string.Empty, string.Empty, string.Empty,
                "重启并验证登录", "重启，使用域账户登录（非缓存），确认组策略已应用（gpupdate /force 结果）且映射资源可用。", "", "", "", ""));
            p.Steps.Add(EvidenceStep("Attach Test-ComputerSecureChannel before/after output (no credentials) and the HTML report to the ticket.",
                "Đính kèm kết quả Test-ComputerSecureChannel trước/sau (không kèm thông tin đăng nhập) và báo cáo HTML vào ticket.",
                "将 Test-ComputerSecureChannel 前后输出（无凭据）和 HTML 报告附加到工单。"));
            return p;
        }

        static Playbook BsodEvidence()
        {
            Playbook p = new Playbook
            {
                Id = "bsod-evidence",
                TitleEn = "BSOD Evidence",
                TitleVn = "Bằng chứng màn hình xanh (BSOD)",
                SymptomEn = "Blue screen crash, possibly repeating. Evidence first - no fix is attempted here.",
                SymptomVn = "Màn hình xanh, có thể lặp lại. Thu thập bằng chứng trước - không sửa ở đây.",
                TitleZh = "蓝屏证据",
                SymptomZh = "蓝屏崩溃，可能重复出现。先收集证据——此处不尝试修复。"
            };
            p.Steps.Add(Step("Record the stop code (read-only)", "Ghi mã dừng (chỉ đọc)",
                "Note date/time, stop code (e.g. DRIVER_IRQL_NOT_LESS_OR_EQUAL), any file named on screen, and what the user was doing. Photograph the screen if it recurs.",
                "Ghi ngày/giờ, mã dừng, tệp được nêu trên màn hình và người dùng đang làm gì. Chụp màn hình nếu tái diễn.",
                string.Empty, string.Empty, string.Empty,
                "记录停止代码（只读）", "记录日期/时间、停止代码（例如 DRIVER_IRQL_NOT_LESS_OR_EQUAL）、屏幕上命名的任何文件，以及用户当时在做什么。如再次出现，拍摄屏幕照片。", "", "", "", ""));
            p.Steps.Add(Step("Check crash history (read-only)", "Kiểm tra lịch sử sự cố (chỉ đọc)",
                "History & Recovery > System & Scan History and Alerts & Audit: how many crashes, same code or varying? Varying codes point more to RAM/disk; one repeating driver file points to that driver.",
                "Lịch sử & Khôi phục và Cảnh báo & Kiểm toán: bao nhiêu lần sập, cùng mã hay khác nhau? Mã khác nhau nghi RAM/đĩa; một tệp driver lặp lại nghi driver đó.",
                "alerts", "Open Alerts & Audit subtab", string.Empty,
                "检查崩溃历史（只读）", "历史与恢复 > 系统与扫描历史和警报与审计：崩溃多少次，代码相同还是不同？代码不同更指向 RAM/磁盘；一个重复的驱动文件指向该驱动。", "Mở tab Cảnh báo & Kiểm toán", "打开警报与审计子选项卡", "", ""));
            p.Steps.Add(Step("Preserve minidumps (read-only)", "Bảo toàn minidump (chỉ đọc)",
                "Copy (do not move/delete) C:\\Windows\\Minidump\\*.dmp and C:\\Windows\\MEMORY.DMP if present to the ticket folder. Note file dates matching the crash times.",
                "Sao chép (không di chuyển/xóa) C:\\Windows\\Minidump\\*.dmp và MEMORY.DMP nếu có vào thư mục ticket. Ghi ngày tệp khớp giờ sập.",
                string.Empty, string.Empty, string.Empty,
                "保留小型转储（只读）", "将 C:\\Windows\\Minidump\\*.dmp 和 C:\\Windows\\MEMORY.DMP（如存在）复制（不要移动/删除）到工单文件夹。记录与崩溃时间匹配的文件日期。", "", "", "", ""));
            p.Steps.Add(Step("Note recent changes (read-only)", "Ghi thay đổi gần đây (chỉ đọc)",
                "Recent driver/Windows updates, new hardware/RAM, overclock/undervolt tools. Software & License and Devices & Drivers show install/driver dates.",
                "Cập nhật driver/Windows gần đây, phần cứng/RAM mới, công cụ ép xung. Phần mềm & Bản quyền và Thiết bị & Driver hiển thị ngày cài/driver.",
                "drivers", "Open Devices & Drivers", string.Empty,
                "记录最近更改（只读）", "最近的驱动/Windows 更新、新硬件/RAM、超频/降压工具。软件与许可证和设备与驱动程序显示安装/驱动日期。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "", ""));
            p.Steps.Add(EvidenceStep("Export the HTML report and attach minidump copies + stop codes. Escalate with evidence; driver rollback/RAM tests are a separate confirmed change, not part of evidence collection.",
                "Xuất báo cáo HTML, đính kèm minidump và mã dừng. Chuyển cấp kèm bằng chứng; hoàn tác driver/kiểm tra RAM là thay đổi riêng có xác nhận.",
                "导出 HTML 报告并附加小型转储副本 + 停止代码。携带证据升级；驱动回滚/RAM 测试是单独的确认更改，不属于证据收集。"));
            return p;
        }

        static Playbook SuspectedMalware()
        {
            Playbook p = new Playbook
            {
                Id = "suspected-malware",
                TitleEn = "Suspected Malware",
                TitleVn = "Nghi nhiễm mã độc",
                SymptomEn = "Suspicious popups, unknown processes, Defender alert, or user clicked a phishing attachment.",
                SymptomVn = "Cửa sổ lạ, tiến trình không rõ, cảnh báo Defender, hoặc người dùng đã mở tệp đính kèm lừa đảo.",
                TitleZh = "疑似恶意软件",
                SymptomZh = "可疑弹窗、未知进程、Defender 警报，或用户点击了钓鱼附件。"
            };
            p.Steps.Add(Step("Record symptoms, touch nothing (read-only)", "Ghi triệu chứng, không động vào (chỉ đọc)",
                "Note time, what was clicked/opened, exact alert text and file names. Do not delete files, empty quarantine, or run cleaners - evidence and detection names matter.",
                "Ghi thời gian, đã bấm/mở gì, nội dung cảnh báo và tên tệp. Không xóa tệp, không dọn cách ly, không chạy trình dọn - bằng chứng và tên phát hiện rất quan trọng.",
                "alerts", "Open Alerts & Audit subtab", string.Empty,
                "记录症状，不要触碰（只读）", "记录时间、点击/打开了什么、确切的警报文本和文件名。不要删除文件、清空隔离区或运行清理工具——证据和检测名称很重要。", "Mở tab Cảnh báo & Kiểm toán", "打开警报与审计子选项卡", "", ""));
            p.Steps.Add(Step("Isolate from network (confirm)", "Cách ly khỏi mạng (xác nhận)",
                "After confirming with the user/security contact: disconnect Wi-Fi/cable or enable airplane mode to stop spread/exfiltration. Keep the PC powered on unless security says otherwise.",
                "Sau khi xác nhận với người dùng/đầu mối bảo mật: ngắt Wi-Fi/cáp hoặc bật chế độ máy bay để chặn lây lan. Giữ máy bật trừ khi bảo mật yêu cầu khác.",
                string.Empty, string.Empty,
                "Reconnect only after security clears the machine; isolation itself changes no files.",
                "与网络隔离（确认）", "与用户/安全联系人确认后：断开 Wi-Fi/线缆或启用飞行模式以阻止扩散/外泄。除非安全部门另有指示，保持电脑开机。", "", "", "Chỉ kết nối lại sau khi bảo mật xác nhận máy an toàn; cách ly tự nó không thay đổi tệp nào.", "仅在安全部门确认机器安全后重新连接；隔离本身不更改任何文件。"));
            p.Steps.Add(Step("Scan with Defender and YARA (read-only scan)", "Quét bằng Defender và YARA (quét chỉ đọc)",
                "Windows Security > Virus & threat protection > Full scan (Offline scan if instructed). Then YARA Scanner on Downloads/Temp/Startup targets. A scan reports; it does not auto-delete - quarantine only on security instruction.",
                "Windows Security > Quét toàn bộ (quét Offline nếu được chỉ định). Sau đó quét YARA ở Downloads/Temp/Startup. Quét chỉ báo cáo; chỉ cách ly theo chỉ định bảo mật.",
                "yara", "Open YARA Scanner", string.Empty,
                "使用 Defender 和 YARA 扫描（只读扫描）", "Windows 安全中心 > 病毒和威胁防护 > 完全扫描（如指示则离线扫描）。然后对下载/临时/启动目标运行 YARA 扫描器。扫描只报告；不会自动删除——仅按安全指示隔离。", "Mở quét YARA", "打开 YARA 扫描器", "", ""));
            p.Steps.Add(Step("Check persistence points (read-only)", "Kiểm tra điểm duy trì (chỉ đọc)",
                "Apps & Startup > Startup Apps and Alerts & Audit baseline: unknown new entries since the incident time? Record names/paths, do not disable yet unless security instructs.",
                "Ứng dụng & Khởi động và baseline Cảnh báo & Kiểm toán: mục lạ mới từ thời điểm sự cố? Ghi tên/đường dẫn, chưa tắt trừ khi bảo mật chỉ định.",
                "startup", "Open Startup", string.Empty,
                "检查持久化点（只读）", "应用与启动 > 启动应用和警报与审计基线：事件时间以来有无未知的新项目？记录名称/路径，除非安全部门指示，否则先不要禁用。", "Mở Khởi động", "打开启动项", "", ""));
            p.Steps.Add(EvidenceStep("Export the HTML report (YARA section attaches findings), attach Defender detection names and timeline, and escalate to security before any cleanup/reimage decision.",
                "Xuất báo cáo HTML, đính kèm tên phát hiện Defender và dòng thời gian, chuyển bảo mật trước mọi quyết định dọn/cài lại.",
                "导出 HTML 报告（YARA 部分附加发现），附加 Defender 检测名称和时间线，并在任何清理/重装决定前升级给安全部门。"));
            return p;
        }

        static Playbook NewEmployeeSetup()
        {
            Playbook p = new Playbook
            {
                Id = "new-employee-setup",
                TitleEn = "New Employee Setup",
                TitleVn = "Thiết lập nhân viên mới",
                SymptomEn = "Prepare a PC for a new starter: account, updates, apps, security baseline, handover proof.",
                SymptomVn = "Chuẩn bị máy cho nhân viên mới: tài khoản, cập nhật, ứng dụng, chuẩn bảo mật, bằng chứng bàn giao.",
                TitleZh = "新员工设置",
                SymptomZh = "为新员工准备电脑：账户、更新、应用、安全基线、交接证明。"
            };
            p.Steps.Add(Step("Confirm identity and asset (read-only)", "Xác nhận danh tính và tài sản (chỉ đọc)",
                "Starter name, department, manager, asset tag/serial from Overview/Hardware. Confirm account and MFA enrollment are ready before touching the PC.",
                "Tên nhân viên, phòng ban, quản lý, mã tài sản/serial từ Tổng quan/Phần cứng. Xác nhận tài khoản và MFA đã sẵn sàng trước khi động vào máy.",
                "hardware", "Open Hardware", string.Empty,
                "确认身份和资产（只读）", "新员工姓名、部门、经理、来自总览/硬件的资产标签/序列号。触碰电脑前确认账户和 MFA 注册已准备就绪。", "Mở Phần cứng", "打开硬件", "", ""));
            p.Steps.Add(Step("Update Windows and drivers (confirm)", "Cập nhật Windows và driver (xác nhận)",
                "Install pending Windows updates and official drivers (Devices & Drivers vendor links), restarting as required. Confirm disk encryption (BitLocker) status with IT policy.",
                "Cài cập nhật Windows và driver chính thức, khởi động lại khi cần. Xác nhận trạng thái mã hóa đĩa (BitLocker) theo chính sách IT.",
                "drivers", "Open Devices & Drivers",
                "Updates can be uninstalled from Update history if one breaks the build; drivers via Roll Back Driver.",
                "更新 Windows 和驱动程序（确认）", "安装待处理的 Windows 更新和官方驱动程序（设备与驱动程序供应商链接），按要求重启。按 IT 策略确认磁盘加密（BitLocker）状态。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "Cập nhật có thể gỡ từ lịch sử cập nhật nếu một bản làm hỏng máy; driver qua Roll Back Driver.", "如某个更新破坏系统，可从更新历史记录卸载；驱动程序通过回滚驱动程序处理。"));
            p.Steps.Add(Step("Install standard apps (confirm)", "Cài ứng dụng tiêu chuẩn (xác nhận)",
                "Install only the approved standard set (Apps tab / company portal). No personal installers, no license keys from the user - Software & License records what is installed.",
                "Chỉ cài bộ tiêu chuẩn được phê duyệt. Không dùng bộ cài cá nhân hay khóa bản quyền của người dùng - Phần mềm & Bản quyền ghi lại những gì đã cài.",
                "software", "Open Software & License",
                "Uninstall via Apps & Startup > Installed Apps if the set changes.",
                "安装标准应用（确认）", "仅安装批准的标准集（应用选项卡/公司门户）。不使用个人安装程序，不使用用户的许可证密钥——软件与许可证记录已安装内容。", "Mở Phần mềm & Bản quyền", "打开软件与许可证", "Gỡ qua Ứng dụng & Khởi động > Ứng dụng đã cài nếu bộ tiêu chuẩn thay đổi.", "如标准集变更，通过应用与启动 > 已安装应用卸载。"));
            p.Steps.Add(Step("Security baseline check (read-only)", "Kiểm tra chuẩn bảo mật (chỉ đọc)",
                "CIS Benchmark profile for this Windows version: record score and any FAIL items for IT to accept/fix. Browser & Account Security: confirm MFA/account posture. Do not apply hardening silently during setup.",
                "Hồ sơ CIS Benchmark cho phiên bản Windows này: ghi điểm và mục FAIL để IT chấp nhận/sửa. Bảo mật trình duyệt & tài khoản: xác nhận MFA. Không áp dụng tăng cường âm thầm khi thiết lập.",
                "cis", "Open CIS Benchmark", string.Empty,
                "安全基线检查（只读）", "此 Windows 版本的 CIS 基准配置文件：记录分数和任何 FAIL 项目，供 IT 接受/修复。浏览器与账户安全：确认 MFA/账户状态。设置期间不要悄悄应用加固。", "Mở CIS Benchmark", "打开 CIS 基准", "", ""));
            p.Steps.Add(Step("User sign-in test (confirm)", "Kiểm tra đăng nhập của người dùng (xác nhận)",
                "Starter signs in themselves (password/MFA never shared with IT), opens Outlook/Teams, prints a test page, and confirms mapped drives/VPN per role.",
                "Nhân viên tự đăng nhập (không chia sẻ mật khẩu/MFA với IT), mở Outlook/Teams, in thử, xác nhận ổ mạng/VPN theo vai trò.",
                string.Empty, string.Empty,
                "Sign-out leaves the prepared profile intact for handover.",
                "用户登录测试（确认）", "新员工自行登录（密码/MFA 切勿与 IT 共享），打开 Outlook/Teams，打印测试页，并按角色确认映射驱动器/VPN。", "", "", "Đăng xuất giữ nguyên hồ sơ đã chuẩn bị để bàn giao.", "注销会保留已准备的配置文件以便交接。"));
            p.Steps.Add(EvidenceStep("Export the HTML report as handover proof (asset, health, security sections) and attach the signed checklist to the ticket.",
                "Xuất báo cáo HTML làm bằng chứng bàn giao và đính kèm danh sách đã ký vào ticket.",
                "导出 HTML 报告作为交接证明（资产、健康、安全部分）并将已签署的清单附加到工单。"));
            return p;
        }

        static Playbook VpnRemoteAccess()
        {
            Playbook p = new Playbook
            {
                Id = "vpn-remote-access",
                TitleEn = "VPN / Remote Desktop Failure",
                TitleVn = "Lỗi VPN / Remote Desktop (RDP)",
                SymptomEn = "VPN fails to connect, drops frequently, or Remote Desktop cannot reach internal hosts.",
                SymptomVn = "VPN không kết nối được, hay rớt mạng, hoặc Remote Desktop không truy cập được máy chủ nội bộ.",
                TitleZh = "VPN / 远程桌面故障",
                SymptomZh = "VPN 无法连接、频繁掉线，或远程桌面无法到达内部主机。"
            };
            p.Steps.Add(Step("Verify base internet & DNS first (read-only)", "Kiểm tra mạng nền & DNS trước (chỉ đọc)",
                "Open Network tab: confirm active adapter has valid IP, gateway, and can reach public DNS before troubleshooting the VPN tunnel.",
                "Mở tab Mạng: xác nhận adapter đang có IP/Gateway hợp lệ và kết nối được internet nền trước khi xử lý VPN.",
                "network", "Open Network", string.Empty,
                "先验证基础互联网和 DNS（只读）", "打开网络选项卡：确认活动适配器有有效 IP、网关，并能到达公共 DNS，然后再排查 VPN 隧道。", "Mở Mạng", "打开网络", "", ""));
            p.Steps.Add(Step("Check time sync & system clock (read-only)", "Kiểm tra đồng bộ giờ hệ thống (chỉ đọc)",
                "Clock skew (>5 minutes) breaks Kerberos/TLS/MFA tokens for VPN and RDP. Open Tools > IT Quick Tools > Domain / Time Check.",
                "Lệch giờ (>5 phút) làm lỗi xác thực Kerberos/TLS/MFA của VPN và RDP. Mở Công cụ > Tiện ích Nhanh IT > Kiểm tra Domain & Giờ.",
                string.Empty, string.Empty, string.Empty,
                "检查时间同步和系统时钟（只读）", "时钟偏差（>5 分钟）会破坏 VPN 和 RDP 的 Kerberos/TLS/MFA 令牌。打开工具 > IT 快速工具 > 域/时间检查。", "", "", "", ""));
            p.Steps.Add(Step("Flush DNS cache & test target port (confirm)", "Làm mới DNS & kiểm tra cổng đích (xác nhận)",
                "Run Flush & Register DNS, then use Network > Port Checker to test TCP 443 (SSL VPN) or 3389 (RDP) to the gateway/target.",
                "Chạy Flush & Register DNS, sau đó dùng Mạng > Kiểm tra cổng (TCP 443 cho SSL VPN hoặc 3389 cho RDP).",
                "network", "Open Network",
                "DNS cache rebuilds automatically on the next lookup.",
                "刷新 DNS 缓存并测试目标端口（确认）", "运行刷新并注册 DNS，然后使用网络 > 端口检查器测试到网关/目标的 TCP 443（SSL VPN）或 3389（RDP）。", "Mở Mạng", "打开网络", "Cache DNS tự tạo lại ở lần tra cứu tiếp theo.", "DNS 缓存会在下次查找时自动重建。"));
            p.Steps.Add(Step("Verify VPN adapter & Hosts overrides (read-only)", "Kiểm tra VPN adapter & tệp Hosts (chỉ đọc)",
                "Check Devices & Drivers for WAN Miniport / TAP-Windows errors, and Network > Hosts for stale internal IP entries.",
                "Kiểm tra Thiết bị & Driver xem WAN Miniport / TAP-Windows có lỗi không, và kiểm tra tệp Hosts xem có bản ghi IP cũ không.",
                "drivers", "Open Devices & Drivers", string.Empty,
                "验证 VPN 适配器和 Hosts 覆盖（只读）", "检查设备与驱动程序中的 WAN Miniport / TAP-Windows 错误，以及网络 > Hosts 中的过期内部 IP 条目。", "Mở Thiết bị & Driver", "打开设备与驱动程序", "", ""));
            p.Steps.Add(EvidenceStep("Export Support Ticket Bundle (.zip) via Tools > IT Quick Tools (includes ipconfig /all and 48h Event Logs) and attach to the ticket.",
                "Xuất Gói Hỗ trợ (.zip) qua Công cụ > Tiện ích Nhanh IT (gồm ipconfig /all và Event Log 48h) rồi đính kèm ticket.",
                "通过工具 > IT 快速工具导出支持工单包（.zip）（包含 ipconfig /all 和 48 小时事件日志）并附加到工单。"));
            return p;
        }

        static Playbook HighCpuMemory()
        {
            Playbook p = new Playbook
            {
                Id = "high-cpu-memory",
                TitleEn = "High CPU / RAM Usage (100%)",
                TitleVn = "CPU / RAM tăng cao bất thường (100%)",
                SymptomEn = "Fan spinning loudly, UI lagging, CPU or RAM pinned near 90-100%.",
                SymptomVn = "Quạt quay lớn, máy giật lag, CPU hoặc RAM luôn ở mức 90-100%.",
                TitleZh = "CPU / RAM 使用率过高 (100%)",
                SymptomZh = "风扇声音大、界面卡顿、CPU 或 RAM 接近 90-100%。"
            };
            p.Steps.Add(Step("Capture live baseline first (read-only)", "Ghi nhận thông số trực tiếp trước (chỉ đọc)",
                "Open Overview: observe the 60-second CPU/RAM dual chart and check if the spike is sustained or transient.",
                "Mở Tổng quan: quan sát biểu đồ kép CPU/RAM 60 giây để biết tải tăng liên tục hay chỉ thoáng qua.",
                "overview", "Open Overview", string.Empty,
                "先捕获实时基线（只读）", "打开总览：观察 60 秒 CPU/RAM 双图表，检查峰值是持续还是短暂。", "Mở Tổng quan", "打开总览", "", ""));
            p.Steps.Add(Step("Inspect disk & folder I/O hotspots (read-only)", "Kiểm tra tiến trình chiếm I/O ổ đĩa (chỉ đọc)",
                "Open Folder & Disk Activity to see if Windows Update, Defender scan, indexer, or a runaway app is saturating disk/CPU.",
                "Mở Hoạt động Ổ đĩa để xem Windows Update, quét Defender, Search Indexer hay ứng dụng nào đang chiếm tải.",
                "hardware", "Open Hardware & Disk", string.Empty,
                "检查磁盘和文件夹 I/O 热点（只读）", "打开文件夹与磁盘活动，查看 Windows 更新、Defender 扫描、索引器或失控应用是否占满磁盘/CPU。", "Mở Phần cứng & Đĩa", "打开硬件与磁盘", "", ""));
            p.Steps.Add(Step("Rule out suspicious processes (read-only)", "Loại trừ tiến trình đáng ngờ (chỉ đọc)",
                "If an unknown binary is pegging CPU, run a targeted YARA scan on its folder before killing or deleting anything.",
                "Nếu tiến trình lạ chiếm CPU, chạy quét YARA trực tiếp vào thư mục chứa file trước khi tắt hoặc xóa.",
                "yara", "Open YARA Scanner", string.Empty,
                "排除可疑进程（只读）", "如未知二进制文件占满 CPU，在终止或删除任何内容前，对其文件夹运行定向 YARA 扫描。", "Mở quét YARA", "打开 YARA 扫描器", "", ""));
            p.Steps.Add(Step("Trim unnecessary startup apps (confirm)", "Tắt ứng dụng khởi động thừa (xác nhận)",
                "Open Apps & Software > UWP & Startup to disable non-essential auto-start apps that consume background RAM.",
                "Mở Ứng dụng & Bản quyền > UWP & Startup để tắt các app tự khởi động không cần thiết đang ăn RAM nền.",
                "apps", "Open Apps & Software",
                "Disabled startup entries can be re-enabled in one click from the same list.",
                "精简不必要的启动应用（确认）", "打开应用与软件 > UWP 与启动，禁用消耗后台 RAM 的非必要自启动应用。", "Mở Ứng dụng & Phần mềm", "打开应用与软件", "Mục khởi động đã tắt có thể bật lại một lần bấm từ cùng danh sách.", "已禁用的启动项可从同一列表一键重新启用。"));
            p.Steps.Add(EvidenceStep("Export Health Report or Support Bundle (.zip) after recovery to document before/after resource usage.",
                "Xuất Báo cáo sức khỏe hoặc Gói Hỗ trợ (.zip) sau khi xử lý để lưu bằng chứng trước/sau.",
                "恢复后导出健康报告或支持包（.zip），记录处理前后的资源使用情况。"));
            return p;
        }

    }
}
