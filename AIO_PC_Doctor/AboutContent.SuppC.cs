namespace AIO_PC_Doctor {
    /// <summary>About sections for supplementary batch C. These are
    /// appended to the existing workspace About content by
    /// AboutContent.For (modernAppsTab -> Apps & Startup, pingerTab -> Network
    /// host, cleanerTab -> Cleanup &amp; Files host), so each
    /// workspace still has exactly one global About tab.</summary>
    internal static partial class AboutContent {
        internal static AboutSection[] SuppCSectionsFor(string workspaceName)
        {
            if (workspaceName == "ipBlockTab") return new[] {
                S("IP Blacklist Blocking - detailed guide",
                  "Chặn IP danh sách đen - hướng dẫn chi tiết",
                  "IP 黑名单阻止 - 详细指南",
                  "What it does: downloads IP/CIDR blocklists from the sources shown in the tab (FireHOL level1, Spamhaus DROP and Emerging Threats by default, plus any source URL you add) and, when you apply, creates Windows Firewall inbound block rules named AIO_PC_Doctor IP Blacklist for the cached addresses.\n\n" +
                  "How to use, step by step:\n" +
                  "1. Review the source list first: those URLs are exactly what gets downloaded; lines starting with # are comments. Edit, delete or add your own http(s) source URL.\n" +
                  "2. Press Update lists online. The lists are cached on this PC; updating alone blocks nothing.\n" +
                  "3. Turn Enable IP blacklist ON and press Apply / Remove. Administrator rights are required for firewall rules.\n" +
                  "4. To stop, turn the toggle OFF and press Apply / Remove again: only the AIO rules are removed.\n\n" +
                  "How to read the status: Cached IPs is how many addresses are in the local cache, not how many connections were blocked. Blocked IPs applied is how many cached addresses were written into firewall rules.\n\n" +
                  "Honest limits: this blocks inbound traffic from listed IPs/CIDRs; it does not inspect content, does not replace antivirus or a company firewall, and a stale list can block a reassigned address. Update lists regularly and remove the rules if a needed service breaks.\n\n" +
                  "Safety: nothing is blocked until you toggle ON and apply. Sources stay visible so you can audit exactly what is trusted.",
                  "Làm gì: tải danh sách chặn IP/CIDR từ các nguồn hiện trong tab (mặc định FireHOL level1, Spamhaus DROP và Emerging Threats, cộng URL nguồn bạn thêm) và khi áp dụng, tạo rule chặn chiều vào Windows Firewall tên AIO_PC_Doctor IP Blacklist cho các địa chỉ trong cache.\n\n" +
                  "Cách dùng từng bước:\n" +
                  "1. Xem danh sách nguồn trước: các URL đó là đúng những gì sẽ tải; dòng bắt đầu bằng # là ghi chú. Sửa, xóa hoặc thêm URL nguồn http(s) của bạn.\n" +
                  "2. Bấm Cập nhật danh sách online. Danh sách lưu cache trên máy này; chỉ cập nhật thì chưa chặn gì.\n" +
                  "3. Bật Bật chặn IP và bấm Áp dụng / Gỡ. Cần quyền quản trị cho rule firewall.\n" +
                  "4. Để dừng, tắt công tắc và bấm Áp dụng / Gỡ lần nữa: chỉ rule AIO bị gỡ.\n\n" +
                  "Cách đọc trạng thái: IP trong cache là số địa chỉ trong cache cục bộ, không phải số kết nối đã chặn. Đã áp dụng chặn IP là số địa chỉ cache đã ghi vào rule firewall.\n\n" +
                  "Giới hạn trung thực: chặn lưu lượng chiều vào từ IP/CIDR trong danh sách; không kiểm tra nội dung, không thay antivirus hay firewall công ty, và danh sách cũ có thể chặn địa chỉ đã cấp lại. Cập nhật thường xuyên và gỡ rule nếu dịch vụ cần dùng bị hỏng.\n\n" +
                  "An toàn: chưa chặn gì đến khi bạn bật và áp dụng. Nguồn luôn hiện rõ để bạn kiểm tra đúng những gì được tin cậy.",
                  "功能：从标签中显示的来源下载 IP/CIDR 阻止列表（默认 FireHOL level1、Spamhaus DROP 和 Emerging Threats，加上你添加的来源 URL），应用时为缓存地址创建名为 AIO_PC_Doctor IP Blacklist 的 Windows 防火墙入站阻止规则。\n\n" +
                  "分步使用：\n" +
                  "1. 先查看来源列表：这些 URL 正是将要下载的内容；# 开头为注释。编辑、删除或添加自己的 http(s) 来源 URL。\n" +
                  "2. 点击在线更新列表。列表缓存到本机；仅更新不会阻止任何内容。\n" +
                  "3. 打开启用 IP 黑名单并点击应用 / 移除。防火墙规则需要管理员权限。\n" +
                  "4. 停止时关闭开关并再次点击应用 / 移除：只移除 AIO 规则。\n\n" +
                  "如何理解状态：缓存 IP 是本地缓存中的地址数，不是被阻止的连接数。已应用阻止的 IP 是写入防火墙规则的缓存地址数。\n\n" +
                  "诚实限制：阻止来自列表 IP/CIDR 的入站流量；不检查内容，不替代杀毒软件或公司防火墙，过期列表可能阻止已重新分配的地址。定期更新列表，若需要的服务被破坏请移除规则。\n\n" +
                  "安全：在你开启并应用之前不会阻止任何内容。来源始终可见，便于审计所信任的内容。")
            };
            if (workspaceName == "urlFilterTab") return new[] {
                S("URL Filtering - detailed guide",
                  "Lọc URL - hướng dẫn chi tiết",
                  "URL 过滤 - 详细指南",
                  "What it does: blocks whole websites by hostname for every app on this PC, using the Windows hosts file. When a blocked name is looked up, Windows answers 0.0.0.0 (nowhere), so browsers and apps cannot connect. It is simple, reversible, and needs no extra software.\n\n" +
                  "How to use, step by step:\n" +
                  "1. Press Update lists online first. Category lists download from reputable sources (StevenBlack/hosts for gambling, adult, social, ads/tracking and fake news; URLhaus by abuse.ch for malware; NoCoin for crypto mining) and are cached on this PC, so later use works offline. The number beside each category is how many domains are cached.\n" +
                  "2. Tick the categories you want blocked, for example Gambling and Adult.\n" +
                  "3. Optionally type your own domains in the box, one per line, for example facebook.com. Subdomains need their own line: www.facebook.com is different from facebook.com.\n" +
                  "4. Turn the main toggle ON and press Save list. Administrator rights are required because the hosts file is protected; if saving fails, run AIO_PC_Doctor as administrator.\n" +
                  "5. Test in a browser. If a site still loads, close the browser or run ipconfig /flushdns to clear cached answers.\n" +
                  "6. To stop filtering, turn the toggle OFF and Save. Only the marked AIO section is removed from hosts; your other hosts entries are never touched.\n\n" +
                  "How to read the status: ON means the marked AIO section exists in hosts with your selected domains. The category count is list size, not blocked visits; this tool does not count or log what you browse.\n\n" +
                  "Honest limits: it blocks hostnames, not URL paths, so youtube.com/shorts cannot be blocked separately. Apps using hardcoded IP addresses or DNS-over-HTTPS in the browser can bypass hosts blocking. It is not a firewall, does not inspect traffic, and cannot bypass or replace company proxy filtering. Very large lists make the hosts file big; start with the categories you actually need.\n\n" +
                  "Safety: nothing is blocked until you toggle ON and save. Updating lists only downloads and caches them; it changes nothing by itself. If a needed site breaks, untick its category or remove the custom domain, save again, and flush DNS.",
                  "Làm gì: chặn toàn bộ website theo hostname cho mọi ứng dụng trên máy này, dùng file hosts của Windows. Khi tên bị chặn được tra cứu, Windows trả lời 0.0.0.0 (không đâu cả), nên trình duyệt và ứng dụng không kết nối được. Đơn giản, hoàn tác được, không cần phần mềm thêm.\n\n" +
                  "Cách dùng từng bước:\n" +
                  "1. Bấm Cập nhật danh sách online trước. Danh sách theo loại tải từ nguồn uy tín (StevenBlack/hosts cho cờ bạc, web sex, mạng xã hội, quảng cáo/theo dõi và tin giả; URLhaus của abuse.ch cho mã độc; NoCoin cho đào coin) và lưu cache trên máy này, nên sau đó dùng ngoại tuyến được. Số bên cạnh mỗi loại là số domain trong cache.\n" +
                  "2. Tích các loại muốn chặn, ví dụ Cờ bạc và Web sex.\n" +
                  "3. Có thể nhập domain riêng trong ô, mỗi dòng một domain, ví dụ facebook.com. Subdomain cần dòng riêng: www.facebook.com khác facebook.com.\n" +
                  "4. Bật công tắc chính ON và bấm Lưu danh sách. Cần quyền quản trị vì file hosts được bảo vệ; nếu lưu lỗi, chạy AIO_PC_Doctor với quyền administrator.\n" +
                  "5. Kiểm tra trong trình duyệt. Nếu trang vẫn tải, đóng trình duyệt hoặc chạy ipconfig /flushdns để xóa cache.\n" +
                  "6. Để ngừng lọc, tắt công tắc OFF và Lưu. Chỉ phần AIO được đánh dấu bị xóa khỏi hosts; các dòng hosts khác không bao giờ bị đụng.\n\n" +
                  "Cách đọc trạng thái: BẬT nghĩa là phần AIO được đánh dấu đang có trong hosts với các domain đã chọn. Số của loại là kích thước danh sách, không phải số lượt bị chặn; công cụ này không đếm hay ghi lại bạn duyệt gì.\n\n" +
                  "Giới hạn trung thực: chặn hostname, không chặn đường dẫn URL, nên không chặn riêng youtube.com/shorts được. Ứng dụng dùng IP cứng hoặc DNS-over-HTTPS trong trình duyệt có thể vượt qua. Đây không phải firewall, không kiểm tra lưu lượng, không vượt hay thay thế lọc proxy công ty. Danh sách rất lớn làm file hosts to; hãy bắt đầu với loại thật sự cần.\n\n" +
                  "An toàn: chưa chặn gì cho đến khi bạn bật ON và lưu. Cập nhật danh sách chỉ tải và lưu cache; tự nó không thay đổi gì. Nếu trang cần dùng bị hỏng, bỏ tích loại của nó hoặc xóa domain tự nhập, lưu lại và flush DNS.",
                  "功能：使用 Windows hosts 文件，按主机名阻止本机所有应用访问整个网站。当被阻止的名称被查询时，Windows 返回 0.0.0.0（无处可去），因此浏览器和应用无法连接。简单、可撤销、无需额外软件。\n\n" +
                  "分步使用：\n" +
                  "1. 先点击在线更新列表。分类列表从信誉来源下载（StevenBlack/hosts 提供赌博、成人、社交、广告/跟踪和假新闻；abuse.ch 的 URLhaus 提供恶意软件；NoCoin 提供挖矿），并缓存到本机，之后可离线使用。每个分类旁的数字是缓存的域名数。\n" +
                  "2. 勾选要阻止的分类，例如赌博和成人。\n" +
                  "3. 可在框中输入自己的域名，每行一个，例如 facebook.com。子域名需要单独一行：www.facebook.com 与 facebook.com 不同。\n" +
                  "4. 打开主开关并点击保存列表。hosts 文件受保护，需要管理员权限；保存失败时以管理员身份运行 AIO_PC_Doctor。\n" +
                  "5. 在浏览器中测试。若站点仍能加载，关闭浏览器或运行 ipconfig /flushdns 清除缓存。\n" +
                  "6. 停止过滤时关闭开关并保存。只删除 hosts 中标记的 AIO 部分；其他 hosts 条目永不触碰。\n\n" +
                  "如何理解状态：开启表示 hosts 中存在带有所选域名的 AIO 标记部分。分类数字是列表大小，不是被阻止的访问次数；本工具不统计或记录你的浏览。\n\n" +
                  "诚实限制：阻止主机名而非 URL 路径，因此不能单独阻止 youtube.com/shorts。使用硬编码 IP 或浏览器 DNS-over-HTTPS 的应用可绕过。它不是防火墙，不检查流量，也不能绕过或替代公司代理过滤。列表过大会使 hosts 文件变大；从真正需要的分类开始。\n\n" +
                  "安全：在你打开开关并保存之前不会阻止任何内容。更新列表只是下载和缓存，本身不改变任何设置。若需要的站点被破坏，取消勾选其分类或删除自定义域名，再次保存并刷新 DNS。")
            };
            if (workspaceName == "playbooksTab") return new[] {
                S("How to use each playbook and every button",
                  "Cách dùng từng playbook và từng nút",
                  "每个剧本与每个按钮的使用方法",
                  "Pick a playbook by symptom in the list (18 playbooks: lost internet, printer, Outlook, Teams, slow PC, full disk, Windows Update, Wi-Fi, domain, BSOD, suspected malware, VPN/RDP, high CPU/RAM, drivers and more). Read its symptom and step count first; one playbook at a time.\n\n" +
                  "Buttons, in order of use:\n" +
                  "- Start Playbook (read-only checks first): begins the guided flow. Read-only checks run first; nothing changes yet.\n" +
                  "- Open Linked Tool: opens the real workspace for the current step (no duplicated tools). Do the work there, then return.\n" +
                  "- Mark Step Done: records the current step as completed and moves to the next. Before the first CHANGE step you must explicitly confirm, and a System Restore Point is created and verified.\n" +
                  "- Skip Step: skips a step that does not apply; the skip is audit-logged with its reason.\n" +
                  "- Verify Result: shows the verification checklist; reproduce the original symptom with the user before closing.\n" +
                  "- Rollback Guidance: per-step undo text plus History & Recovery > Restore & Undo and the restore point. A restore point is not a backup of user files.\n" +
                  "- Evidence / Report: collects checks, changes and verification for the ticket.\n" +
                  "- Finish Playbook: closes the flow with its outcome; unfinished steps stay visible, never silently marked done.\n" +
                  "- Printer Troubleshooter / Windows Update Troubleshooter / Crash Dumps (BSOD): direct entry to those three guided tools, described in their own sections above.\n\n" +
                  "Step types: READ-ONLY never changes anything and never demands a restore point. CHANGE needs explicit confirmation. EVIDENCE records proof. If a step fails, stop, read Rollback Guidance, and verify before trying the next change: one change at a time is the lesson.",
                  "Chọn playbook theo triệu chứng trong danh sách (18 playbook: mất mạng, máy in, Outlook, Teams, máy chậm, đầy đĩa, Windows Update, Wi-Fi, domain, BSOD, nghi mã độc, VPN/RDP, CPU/RAM cao, driver và hơn nữa). Đọc triệu chứng và số bước trước; mỗi lần một playbook.\n\n" +
                  "Các nút, theo thứ tự dùng:\n" +
                  "- Start Playbook (read-only checks first): bắt đầu luồng hướng dẫn. Kiểm tra chỉ đọc chạy trước; chưa thay đổi gì.\n" +
                  "- Open Linked Tool: mở workspace thật của bước hiện tại (không nhân bản công cụ). Làm việc ở đó rồi quay lại.\n" +
                  "- Mark Step Done: ghi bước hiện tại hoàn thành và sang bước tiếp. Trước bước CHANGE đầu tiên bạn phải xác nhận rõ, và System Restore Point được tạo và kiểm chứng.\n" +
                  "- Skip Step: bỏ qua bước không áp dụng; việc bỏ qua được ghi audit kèm lý do.\n" +
                  "- Verify Result: hiện checklist kiểm chứng; tái hiện triệu chứng gốc cùng người dùng trước khi đóng.\n" +
                  "- Rollback Guidance: hướng dẫn hoàn tác từng bước cộng History & Recovery > Restore & Undo và điểm khôi phục. Điểm khôi phục không phải bản sao lưu file người dùng.\n" +
                  "- Evidence / Report: thu thập kiểm tra, thay đổi và kiểm chứng cho ticket.\n" +
                  "- Finish Playbook: đóng luồng với kết quả; bước chưa xong vẫn hiện rõ, không bao giờ tự đánh dấu xong.\n" +
                  "- Printer Troubleshooter / Windows Update Troubleshooter / Crash Dumps (BSOD): vào thẳng ba công cụ hướng dẫn đó, mô tả ở mục riêng phía trên.\n\n" +
                  "Loại bước: READ-ONLY không thay đổi gì và không đòi điểm khôi phục. CHANGE cần xác nhận rõ. EVIDENCE ghi bằng chứng. Nếu một bước lỗi, dừng lại, đọc Rollback Guidance và kiểm chứng trước khi thử thay đổi tiếp: mỗi lần một thay đổi là bài học.",
                  "在列表中按症状选择剧本（18 个剧本：断网、打印机、Outlook、Teams、电脑慢、磁盘满、Windows Update、Wi-Fi、域、BSOD、疑似恶意软件、VPN/RDP、CPU/RAM 高、驱动等）。先阅读症状与步骤数；一次只运行一个剧本。\n\n" +
                  "按钮，按使用顺序：\n" +
                  "- Start Playbook (read-only checks first)：开始引导流程。先运行只读检查；尚不更改任何内容。\n" +
                  "- Open Linked Tool：打开当前步骤的真实工作区（不重复工具）。在那里完成工作后返回。\n" +
                  "- Mark Step Done：将当前步骤记为完成并进入下一步。第一个 CHANGE 步骤前必须明确确认，并创建和验证系统还原点。\n" +
                  "- Skip Step：跳过不适用的步骤；跳过会连同原因写入审计日志。\n" +
                  "- Verify Result：显示验证清单；关闭前与用户一起复现原始症状。\n" +
                  "- Rollback Guidance：每步撤销说明，以及 History & Recovery > Restore & Undo 与还原点。还原点不是用户文件备份。\n" +
                  "- Evidence / Report：收集检查、更改与验证结果用于工单。\n" +
                  "- Finish Playbook：以结果关闭流程；未完成步骤保持可见，绝不静默标记完成。\n" +
                  "- Printer Troubleshooter / Windows Update Troubleshooter / Crash Dumps (BSOD)：直接进入这三个引导工具，详见上方各自章节。\n\n" +
                  "步骤类型：READ-ONLY 不更改任何内容，也不要求还原点。CHANGE 需要明确确认。EVIDENCE 记录证据。若某步失败，停下来，阅读 Rollback Guidance 并验证后再尝试下一步更改：一次只做一个更改是核心经验。")
            };
            if (workspaceName == "modernAppsTab") return new[] {
                S("Autoruns-lite (Apps & Startup)",
                  "Tự khởi động — Autoruns-lite (Ứng dụng & Khởi động)",
                  "自启动项 Autoruns-lite（应用与启动）",
                  "What it shows: every common place Windows starts something by itself - Run/RunOnce registry keys (per-user, machine-wide and 32-bit), the Startup folders, the Winlogon Shell/Userinit values, automatic services, scheduled tasks that trigger at logon or boot, boot/system/auto drivers, and browser extensions (Chrome, Edge, Firefox).\n\n" +
                  "What you can change: entries that are not protected can be disabled and re-enabled here. Nothing is deleted: Run keys and Startup-folder items use the same StartupApproved switch as Windows Settings, services switch between Automatic and Manual, and tasks use the official enable/disable switch. A backup line (time, entry, previous state) is written to autoruns-backup.log before every change.\n\n" +
                  "Safety gates: system, security, driver and browser-managed entries are read-only here, because disabling them can break sign-in, networking or protection. Machine-wide changes may need administrator rights; the page says so instead of failing silently. Each source is read separately with its own timeout, so one slow query never blocks the rest.\n\n" +
                  "Theory: these locations are called autostart extensibility points. The same list is what support checks first for slow sign-in and for suspicious persistence, which is why an unknown, unsigned entry deserves a closer look before it is disabled. Disabling autostart is not uninstalling: the program stays installed and can still be opened manually.",
                  "Hiển thị gì: mọi vị trí phổ biến Windows tự chạy chương trình - khóa registry Run/RunOnce (người dùng, toàn máy và 32-bit), thư mục Startup, giá trị Winlogon Shell/Userinit, dịch vụ tự động, tác vụ hẹn giờ chạy khi đăng nhập/khởi động, driver boot/system/auto, và tiện ích trình duyệt (Chrome, Edge, Firefox).\n\n" +
                  "Đổi được gì: mục không được bảo vệ có thể tắt và bật lại tại đây. Không xóa gì cả: khóa Run và mục thư mục Startup dùng cùng công tắc StartupApproved như Windows Settings, dịch vụ chuyển Tự động <-> Thủ công, tác vụ dùng công tắc bật/tắt chính thức. Trước mỗi thay đổi, một dòng sao lưu (thời gian, mục, trạng thái cũ) được ghi vào autoruns-backup.log.\n\n" +
                  "Cổng an toàn: mục hệ thống, bảo mật, driver và mục do trình duyệt quản lý chỉ đọc ở đây, vì tắt chúng có thể hỏng đăng nhập, mạng hoặc bảo vệ. Thay đổi toàn máy có thể cần quyền quản trị; trang sẽ báo rõ thay vì lỗi im lặng. Mỗi nguồn đọc riêng với thời gian chờ riêng, một truy vấn chậm không chặn các nguồn khác.\n\n" +
                  "Lý thuyết: các vị trí này gọi là điểm mở rộng tự khởi động (autostart extensibility points). Đây là danh sách hỗ trợ kiểm tra đầu tiên khi đăng nhập chậm và khi nghi ngờ phần mềm bám trụ, nên mục lạ không chữ ký cần xem kỹ trước khi tắt. Tắt tự khởi động khác gỡ cài đặt: chương trình vẫn còn và mở tay được.",
                  "显示什么：Windows 自动启动程序的所有常见位置 - Run/RunOnce 注册表项（当前用户、全机和 32 位）、启动文件夹、Winlogon Shell/Userinit 值、自动服务、登录/启动时触发的计划任务、boot/system/auto 驱动，以及浏览器扩展（Chrome、Edge、Firefox）。\n\n" +
                  "可更改什么：未受保护的条目可在此禁用并重新启用。不会删除任何内容：Run 项和启动文件夹条目使用与 Windows 设置相同的 StartupApproved 开关，服务在“自动/手动”间切换，任务使用官方启用/禁用开关。每次更改前都会向 autoruns-backup.log 写入备份记录（时间、条目、原状态）。\n\n" +
                  "安全门：系统、安全、驱动和浏览器管理的条目在此为只读，因为禁用它们可能破坏登录、网络或防护。全机更改可能需要管理员权限；页面会明确提示而非静默失败。每个来源单独读取并有各自超时，一个慢查询不会阻塞其余来源。\n\n" +
                  "原理：这些位置称为自启动扩展点。支持人员排查登录缓慢和可疑驻留时首先检查此列表，因此未知、无签名的条目应在禁用前仔细核查。禁用自启动不等于卸载：程序仍保留，可手动打开。"),
                S("Task Manager — Details, Users, Services, App History (Apps & Startup)",
                  "Task Manager — Chi tiết, Người dùng, Dịch vụ, Lịch sử ứng dụng (Ứng dụng & Khởi động)",
                  "任务管理器 — 详细信息、用户、服务、应用历史记录（应用与启动）",
                  "What it shows: Details lists every process with PID, session ID, token user, status (running / not responding / background), CPU % between refreshes, CPU time, memory, threads and start time. Users groups those processes by session (session 0 is system/services) with per-session memory and CPU time. Services lists ALL Windows services with status, start type, PID and log-on account — Autoruns-lite only covers automatic ones. App history aggregates each app's instances, CPU time and memory since process start. Startup impact and enable/disable stay on Startup Apps; per-process network sockets stay in Network Monitor > Processes; nothing is duplicated.\n\n" +
                  "Honest limit: Windows' own App History (CPU/network/metered since a date) lives in the SRUM database with no supported read API for this app, so those numbers are never invented here — the tab is labelled 'since process start' and can open the real Windows Task Manager. A user shown as N/A means the process token could not be opened (protected/system), not a guess from the session. CPU % needs two refreshes; the first shows —.\n\n" +
                  "Safety gates: End task and service start/stop/restart always confirm with name/PID/session or service/status/start type first. Critical system processes (csrss, winlogon, lsass, svchost, this app, PID 0/4) and critical services (RPC, DCOM, LSM, Defender, firewall, …) are refused with an explanation, never offered a confirm. End task re-verifies name + start time before killing (PID-reuse guard). Stopping a service with running dependents is refused and names them. Other users' processes and most services need administrator rights; failure is reported, never faked as success. No sign-out/disconnect, no service start-type change, and no priority/affinity change is offered here.",
                  "Hiển thị gì: Chi tiết liệt kê mọi tiến trình với PID, ID phiên, người dùng token, trạng thái (đang chạy / không phản hồi / chạy nền), CPU % giữa các lần làm mới, thời gian CPU, bộ nhớ, luồng và giờ bắt đầu. Người dùng nhóm tiến trình theo phiên (phiên 0 là hệ thống/dịch vụ) với bộ nhớ và thời gian CPU từng phiên. Dịch vụ liệt kê MỌI dịch vụ Windows với trạng thái, kiểu khởi động, PID và tài khoản đăng nhập — Autoruns-lite chỉ gồm dịch vụ tự động. Lịch sử ứng dụng cộng số bản sao, thời gian CPU và bộ nhớ của từng ứng dụng từ lúc tiến trình bắt đầu. Mức ảnh hưởng khởi động và bật/tắt ở tab Startup Apps; socket mạng theo tiến trình ở Network Monitor > Processes; không trùng lặp.\n\n" +
                  "Giới hạn trung thực: App History của Windows (CPU/mạng/metered từ một ngày) nằm trong cơ sở dữ liệu SRUM, không có API đọc được hỗ trợ cho ứng dụng này, nên số liệu đó không bao giờ bị bịa ở đây — tab ghi rõ 'từ lúc tiến trình bắt đầu' và mở được Task Manager thật của Windows. Người dùng hiện N/A nghĩa là không mở được token tiến trình (được bảo vệ/hệ thống), không suy đoán từ phiên. CPU % cần hai lần làm mới; lần đầu hiện —.\n\n" +
                  "Cổng an toàn: Kết thúc tác vụ và khởi động/dừng/khởi động lại dịch vụ luôn xác nhận với tên/PID/phiên hoặc dịch vụ/trạng thái/kiểu khởi động trước. Tiến trình hệ thống quan trọng (csrss, winlogon, lsass, svchost, chính ứng dụng này, PID 0/4) và dịch vụ quan trọng (RPC, DCOM, LSM, Defender, firewall, …) bị từ chối kèm giải thích, không hề hiện hộp xác nhận. Kết thúc tác vụ kiểm tra lại tên + giờ bắt đầu trước khi kill (chống tái sử dụng PID). Dừng dịch vụ có dịch vụ phụ thuộc đang chạy sẽ bị từ chối và nêu tên chúng. Tiến trình của người dùng khác và hầu hết dịch vụ cần quyền quản trị; thất bại được báo rõ, không giả thành công. Không có đăng xuất/ngắt phiên, không đổi kiểu khởi động dịch vụ, không đổi priority/affinity tại đây.",
                  "显示什么：详细信息列出每个进程的 PID、会话 ID、令牌用户、状态（正在运行 / 无响应 / 后台）、两次刷新间的 CPU %、CPU 时间、内存、线程和启动时间。用户按会话分组进程（会话 0 为系统/服务），显示每会话内存与 CPU 时间。服务列出全部 Windows 服务的状态、启动类型、PID 和登录身份 — Autoruns-lite 只覆盖自动服务。应用历史记录汇总每个应用自进程启动以来的实例数、CPU 时间和内存。启动影响与启用/禁用在 Startup Apps 页；每进程网络套接字在 Network Monitor > Processes；不重复。\n\n" +
                  "诚实限制：Windows 自带应用历史（自某日起的 CPU/网络/按流量计费）存于 SRUM 数据库，本应用没有受支持的读取 API，因此绝不编造这些数字 — 该页标注“自进程启动起”，并可打开真正的 Windows 任务管理器。用户显示 N/A 表示无法打开进程令牌（受保护/系统），不是按会话猜测。CPU % 需要两次刷新；第一次显示 —。\n\n" +
                  "安全门：结束任务和服务启动/停止/重启总是先以名称/PID/会话或服务/状态/启动类型确认。关键系统进程（csrss、winlogon、lsass、svchost、本应用、PID 0/4）和关键服务（RPC、DCOM、LSM、Defender、防火墙等）会被拒绝并说明原因，绝不提供确认框。结束任务前重新核对名称 + 启动时间（防 PID 复用）。停止有正在运行的依赖服务的服务会被拒绝并列出名称。其他用户的进程和大多数服务需要管理员权限；失败会如实报告，绝不假装成功。此处不提供注销/断开连接、不更改服务启动类型、不更改优先级/亲和性。")
            };
            if (workspaceName == "pingerTab") return new[] {
                S("Wi-Fi Optimizer & Analyzer (Network)",
                  "Tối ưu & Phân tích Wi-Fi (Mạng)",
                  "Wi-Fi 优化与分析（网络）",
                  "What it shows: read-only Wi-Fi health score (0-100), visible access points (per BSSID), connected network metrics (signal %, estimated dBm, band, channel, width when exposed, Rx/Tx link speed, security, gateway latency), channel overlap charts for 2.4/5/6 GHz, signal distribution/local coverage estimate, and live signal history marking weak/disconnected moments. Export HTML/CSV respects existing privacy redaction settings.\n\n" +
                  "Fundamentals: dBm is a logarithmic power scale (-30 strong to -90 unusable; every 3 dB doubles/halves power). Windows exposes driver-estimated signal %, so dBm is labeled as an estimate. On 2.4 GHz only channels 1, 6, and 11 do not overlap at 20 MHz; 5/6 GHz offer more non-overlapping channels with higher wall loss. Wider channels (40/80/160 MHz) raise peak speed but increase interference risk. Co-channel and overlapping APs contend for airtime. EIRP equals Tx Power + antenna gain minus loss. Roaming is the client shifting between APs.\n\n" +
                  "Honest limits: results depend on the Windows Wi-Fi adapter/driver; unsupported fields show N/A with a reason. Without a connected Wi-Fi controller (e.g., UniFi Controller), per-AP client count, per-client signal, real Tx Power, load balancing, roaming events, and airtime utilization cannot be read from Windows and are never guessed. This tool never changes Wi-Fi, AP, or router settings.",
                  "Hiển thị gì: điểm sức khỏe Wi-Fi chỉ đọc (0-100), danh sách điểm phát theo từng BSSID, chỉ số kết nối hiện tại (tín hiệu %, dBm ước tính, băng tần, kênh, độ rộng kênh nếu đọc được, tốc độ Rx/Tx, bảo mật, độ trễ cổng mạng), biểu đồ chồng kênh 2.4/5/6 GHz, phân bố tín hiệu/ước tính phủ sóng tại chỗ, và theo dõi tín hiệu theo thời gian đánh dấu lúc yếu/mất kết nối. Xuất HTML/CSV tự động che thông tin nhạy cảm theo cài đặt riêng tư hiện có.\n\n" +
                  "Lý thuyết cơ bản: dBm là thang công suất logarit (-30 rất mạnh tới -90 rất yếu; mỗi 3 dB tương ứng gấp đôi/một nửa công suất). Windows trả % tín hiệu do driver ước lượng nên dBm chỉ là ước tính. Ở 2.4 GHz chỉ kênh 1, 6, 11 không chồng lấn tại 20 MHz; băng 5/6 GHz có nhiều kênh hơn nhưng suy hao qua tường mạnh hơn. Độ rộng 40/80/160 MHz tăng tốc độ tối đa nhưng dễ nhiễu hơn. AP cùng kênh/chồng lấn phải chia sẻ airtime. EIRP là công suất bức xạ thực (Tx Power + độ lợi ăng-ten - suy hao). Chuyển vùng (roaming) là việc thiết bị chuyển sang AP khác.\n\n" +
                  "Giới hạn trung thực: kết quả phụ thuộc card Wi-Fi và driver; mục không đọc được sẽ ghi N/A kèm lý do. Khi chưa kết nối bộ điều khiển Wi-Fi (như UniFi Controller), số thiết bị/AP, tín hiệu từng thiết bị, công suất phát thật, cân bằng tải, roaming và airtime không thể đọc từ Windows và không bao giờ suy đoán. Công cụ không tự thay đổi cấu hình Wi-Fi, AP hay router.",
                  "显示什么：只读 Wi-Fi 健康评分（0-100）、按 BSSID 列出的可见接入点、当前连接指标（信号 %、估计 dBm、频段、信道、频宽[若驱动提供]、Rx/Tx 链路速率、安全性、网关延迟）、2.4/5/6 GHz 信道重叠图、信号分布与本地覆盖估计，以及标记弱信号/断开的实时趋势。导出 HTML/CSV 遵循现有隐私脱敏设置。\n\n" +
                  "基础原理：dBm 为对数功率单位（-30 极强至 -90 极弱；每 3 dB 功率约倍增/减半）。Windows 返回驱动估算的百分比，因此 dBm 标注为估算值。2.4 GHz 在 20 MHz 下仅 1、6、11 信道不重叠；5/6 GHz 非重叠信道更多但穿墙衰减更大。宽信道（40/80/160 MHz）速率更高但抗干扰更差。同频与重叠 AP 争用空口时间。EIRP 为等效全向辐射功率（发射功率 + 天线增益 - 损耗）。漫游指客户端在 AP 间切换。\n\n" +
                  "诚实限制：结果取决于 Windows 网卡与驱动；无法读取的项显示 N/A 并注明原因。未连接 Wi-Fi 控制器（如 UniFi Controller）时，每个 AP 的终端数、终端信号、真实发射功率、负载均衡、漫游事件与空口占用无法从 Windows 获取且绝不猜测。本工具从不修改 Wi-Fi、AP 或路由器配置。")
            };
            if (workspaceName == "cleanerTab") return new[] {
                S("Fast file search (Cleanup & Files)",
                  "Tìm file nhanh (Dọn dẹp & Tệp)",
                  "快速文件搜索（清理与文件）",
                  "What it does: searches file names inside a folder you choose. Matching ignores accents and case, so 'bao cao' finds 'Báo cáo'. Filters: extension, size range and modified date. Double-click a result (or Open location) to show it in Explorer; Copy path puts the full path on the clipboard.\n\n" +
                  "Honest limits: this is a limited live scan, not an index. No background indexing service is installed, searching a whole drive can take a while, results stop at 500 (narrow the filters), folders without permission are skipped and counted, and links/junctions are never followed so the scan cannot loop. Cancel works at any time. Content inside files is not searched - only names and metadata.\n\n" +
                  "Theory: an indexed search (like Windows Search) pre-builds a catalog and answers instantly but costs disk, CPU and freshness; a direct scan is always current and needs no service, at the price of walking the folder tree each time. For helpdesk work - find that log, installer or document - the direct scan is the safer trade-off.",
                  "Làm gì: tìm tên file trong thư mục bạn chọn. So khớp bỏ qua dấu và hoa/thường, nên 'bao cao' tìm thấy 'Báo cáo'. Lọc theo phần mở rộng, khoảng dung lượng và ngày sửa. Nhấp đúp kết quả (hoặc Mở vị trí) để hiện trong Explorer; Sao chép đường dẫn đưa đường dẫn đầy đủ vào clipboard.\n\n" +
                  "Giới hạn trung thực: đây là quét trực tiếp có giới hạn, không phải chỉ mục. Không cài dịch vụ lập chỉ mục nền, tìm cả ổ có thể lâu, kết quả dừng ở 500 (hãy lọc hẹp hơn), thư mục không có quyền bị bỏ qua và được đếm, liên kết/junction không bao giờ bị đi theo nên không lặp vòng. Hủy được bất cứ lúc nào. Không tìm nội dung trong file - chỉ tên và siêu dữ liệu.\n\n" +
                  "Lý thuyết: tìm kiếm có chỉ mục (như Windows Search) dựng sẵn danh mục và trả lời tức thì nhưng tốn đĩa, CPU và độ tươi dữ liệu; quét trực tiếp luôn mới nhất và không cần dịch vụ, đổi lại phải đi qua cây thư mục mỗi lần. Với việc helpdesk - tìm file log, bộ cài hay tài liệu - quét trực tiếp là lựa chọn an toàn hơn.",
                  "功能：在所选文件夹中搜索文件名。匹配忽略声调和大小写，因此“bao cao”可找到“Báo cáo”。可按扩展名、大小范围和修改日期过滤。双击结果（或“打开位置”）在资源管理器中显示；“复制路径”将完整路径放入剪贴板。\n\n" +
                  "诚实限制：这是有限的实时扫描，不是索引。不安装后台索引服务，搜索整个驱动器可能较慢，结果上限 500 条（请缩小过滤条件），无权限文件夹会被跳过并计数，永不跟随链接/联接点因此不会循环。随时可取消。不搜索文件内容 - 仅名称和元数据。\n\n" +
                  "原理：索引搜索（如 Windows 搜索）预先建立目录、响应即时，但消耗磁盘、CPU 且数据可能过期；直接扫描始终最新且无需服务，代价是每次遍历文件夹树。对于 helpdesk 工作 - 找日志、安装包或文档 - 直接扫描是更安全的取舍。")
            };
            return null;
        }
    }
}
