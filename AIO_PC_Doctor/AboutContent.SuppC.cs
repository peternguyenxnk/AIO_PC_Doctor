namespace AIO_PC_Doctor {
    /// <summary>About sections for supplementary batch C. These are
    /// appended to the existing workspace About content by
    /// AboutContent.For (modernAppsTab -> Apps & Startup, pingerTab -> Network
    /// host, cleanerTab -> Cleanup &amp; Files host), so each
    /// workspace still has exactly one global About tab.</summary>
    internal static partial class AboutContent {
        internal static AboutSection[] SuppCSectionsFor(string workspaceName)
        {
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
                  "原理：这些位置称为自启动扩展点。支持人员排查登录缓慢和可疑驻留时首先检查此列表，因此未知、无签名的条目应在禁用前仔细核查。禁用自启动不等于卸载：程序仍保留，可手动打开。")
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
