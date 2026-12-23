using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Task Manager companion (Apps &amp; Startup host, beside
    /// Installed Apps | Startup Apps | Autoruns-lite). Fills the gaps
    /// the existing pages do not cover, without duplicating them:
    /// - Startup impact / enable-disable stays on Startup Apps
    ///   (StartupCard estimated impact + StartupApproved toggle).
    /// - Autostart locations stay in Autoruns-lite.
    /// - Per-process sockets stay in Network Monitor &gt; Processes.
    /// This panel adds: Details (every process: PID, session, user,
    /// status, CPU, memory, threads, start time), Users (processes
    /// grouped by session), Services (status/start type/PID/log-on
    /// account for ALL services, not only automatic ones) and an
    /// App-history-style aggregate (per app CPU time/memory since
    /// process start). Windows' own App History numbers live in the
    /// SRUM database and are not exposed through a supported API, so
    /// they are never invented here; the tab says so and can open the
    /// real Task Manager. Dangerous actions (End task, service
    /// start/stop/restart) always confirm first, refuse critical
    /// system targets, re-verify process identity (name + start
    /// time, PID-reuse guard) and report failure honestly.
    /// No scan runs at startup: first load on first open.</summary>
    internal sealed class TaskManagerPanel : SuppCPanelBase {
        sealed class ProcRow {
            internal string Name, User, Path, StatusKey;
            internal int Pid, Session, Threads;
            internal long MemoryBytes;
            internal TimeSpan CpuTime;
            internal DateTime StartTime;
            internal double CpuPercent; // -1 = no previous sample yet
        }

        sealed class SvcRow {
            internal string Name, Display, StatusKey, StartMode, LogOnAs, Path;
            internal int Pid;
            internal bool CanStop;
        }

        readonly List<ProcRow> _procs = new List<ProcRow>();
        readonly List<SvcRow> _svcs = new List<SvcRow>();
        readonly Dictionary<string, long> _prevCpu =
            new Dictionary<string, long>(StringComparer.Ordinal);
        DateTime _prevSampleUtc = DateTime.MinValue;
        string _bootText = string.Empty;
        bool _busy;

        TabPage _tabDetails, _tabUsers, _tabServices, _tabHistory;
        PanelUi.BufferedListView _lvDetails, _lvUsers, _lvServices, _lvHistory;
        TextBox _search;
        FluentButton _endBtn, _svcStartBtn, _svcStopBtn, _svcRestartBtn;

        // Ending/stopping these can crash or lock out the machine;
        // Task Manager itself blocks several of them. Refuse here
        // with an explanation instead of offering a confirm.
        static readonly HashSet<string> CriticalProcesses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "System", "Registry", "smss", "csrss", "wininit",
                "winlogon", "services", "lsass", "svchost", "dwm",
                "fontdrvhost", "Memory Compression", "Secure System"
            };
        static readonly HashSet<string> CriticalServices =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "RpcSs", "RpcEptMapper", "DcomLaunch", "LSM", "Power",
                "ProfSvc", "SamSs", "Winmgmt", "EventLog", "PlugPlay",
                "BrokerInfrastructure", "SystemEventsBroker", "gpsvc",
                "Schedule", "WinDefend", "mpssvc", "BFE", "CryptSvc"
            };

        internal TaskManagerPanel()
        {
            TableLayoutPanel root = Root(4);
            root.Controls.Add(HeaderBar(
                "APPS & STARTUP", "ỨNG DỤNG & KHỞI ĐỘNG", "应用与启动",
                "Task Manager — Details, Users, Services, App History",
                "Task Manager — Chi tiết, Người dùng, Dịch vụ, Lịch sử ứng dụng",
                "任务管理器 — 详细信息、用户、服务、应用历史记录",
                "Every process (PID, session, user, CPU, memory), sessions grouped by user, all Windows services, and per-app usage since process start. Startup impact stays on Startup Apps; per-process network sockets stay in Network Monitor; grouped live performance is in Hardware > Processes & Performance.",
                "Mọi tiến trình (PID, phiên, người dùng, CPU, bộ nhớ), phiên nhóm theo người dùng, mọi dịch vụ Windows, và mức dùng theo ứng dụng từ lúc tiến trình bắt đầu. Mức ảnh hưởng khởi động ở tab Startup Apps; socket mạng theo tiến trình ở Network Monitor; hiệu năng trực tiếp theo nhóm ở Hardware > Processes & Performance.",
                "所有进程（PID、会话、用户、CPU、内存）、按用户分组的会话、全部 Windows 服务，以及自进程启动以来的每应用用量。启动影响在 Startup Apps 页；每进程网络套接字在 Network Monitor 中；分组实时性能在 Hardware > Processes & Performance 中。",
                ModuleKind.Maintenance), 0, 0);

            FlowLayoutPanel bar = PanelUi.Toolbar();
            Btn(bar, "Refresh", "Làm mới", "刷新", 110,
                ButtonKind.Primary, RefreshAll);
            Caption(bar, "Filter:", "Lọc:", "筛选：");
            _search = Box(bar, 200);
            _search.TextChanged += (s, e) => RenderAll();
            _endBtn = Btn(bar, "End task", "Kết thúc tác vụ", "结束任务",
                120, ButtonKind.Standard, EndSelectedTask);
            Btn(bar, "Open file location", "Mở vị trí tệp", "打开文件位置",
                160, ButtonKind.Subtle, OpenSelectedLocation);
            _svcStartBtn = Btn(bar, "Start service", "Khởi động dịch vụ",
                "启动服务", 140, ButtonKind.Standard,
                () => ServiceAction("start"));
            _svcStopBtn = Btn(bar, "Stop service", "Dừng dịch vụ",
                "停止服务", 130, ButtonKind.Standard,
                () => ServiceAction("stop"));
            _svcRestartBtn = Btn(bar, "Restart service",
                "Khởi động lại dịch vụ", "重启服务", 170,
                ButtonKind.Standard, () => ServiceAction("restart"));
            Btn(bar, "Copy row", "Sao chép dòng", "复制行", 110,
                ButtonKind.Subtle, CopySelectedRow);
            Btn(bar, "Open Windows Task Manager",
                "Mở Task Manager của Windows", "打开 Windows 任务管理器",
                230, ButtonKind.Subtle, OpenWindowsTaskManager);
            root.Controls.Add(bar, 0, 1);

            _lvDetails = PanelUi.ListView(
                new[] { "Name", "PID", "Session", "User", "Status",
                    "CPU %", "CPU time", "Memory", "Threads", "Started" },
                new[] { 220, 70, 70, 170, 110, 70, 90, 100, 80, 150 });
            _lvUsers = PanelUi.ListView(
                new[] { "Session", "User", "Processes", "Memory",
                    "CPU time" },
                new[] { 90, 260, 110, 120, 120 });
            _lvServices = PanelUi.ListView(
                new[] { "Name", "Display name", "Status", "Start type",
                    "PID", "Log on as", "Path" },
                new[] { 200, 300, 110, 110, 70, 170, 340 });
            _lvHistory = PanelUi.ListView(
                new[] { "App", "Instances", "CPU time (since start)",
                    "Memory", "Earliest start" },
                new[] { 280, 100, 190, 120, 170 });
            foreach (PanelUi.BufferedListView lv in new[] {
                    _lvDetails, _lvUsers, _lvServices, _lvHistory }) {
                lv.FullRowSelect = true;
                lv.MultiSelect = false;
            }
            _lvDetails.DoubleClick += (s, e) => OpenSelectedLocation();

            _tabDetails = Page(_lvDetails);
            _tabUsers = Page(_lvUsers);
            _tabServices = Page(_lvServices);
            _tabHistory = Page(_lvHistory);
            MoonTabs tabs = PanelUi.Tabs(
                _tabDetails, _tabUsers, _tabServices, _tabHistory);
            tabs.SelectedIndexChanged += (s, e) => UpdateButtons();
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

        protected override void OnFirstOpen() { RefreshAll(); }

        internal override void RefreshLanguage()
        {
            base.RefreshLanguage();
            if (_tabDetails == null) return;
            _tabDetails.Text = L3("Details", "Chi tiết", "详细信息");
            _tabUsers.Text = L3("Users", "Người dùng", "用户");
            _tabServices.Text = L3("Services", "Dịch vụ", "服务");
            _tabHistory.Text = L3("App history", "Lịch sử ứng dụng",
                "应用历史记录");
            SetColumns(_lvDetails,
                L3("Name", "Tên", "名称"), "PID",
                L3("Session", "Phiên", "会话"),
                L3("User", "Người dùng", "用户"),
                L3("Status", "Trạng thái", "状态"), "CPU %",
                L3("CPU time", "Thời gian CPU", "CPU 时间"),
                L3("Memory", "Bộ nhớ", "内存"),
                L3("Threads", "Luồng", "线程"),
                L3("Started", "Bắt đầu lúc", "启动时间"));
            SetColumns(_lvUsers,
                L3("Session", "Phiên", "会话"),
                L3("User", "Người dùng", "用户"),
                L3("Processes", "Tiến trình", "进程数"),
                L3("Memory", "Bộ nhớ", "内存"),
                L3("CPU time", "Thời gian CPU", "CPU 时间"));
            SetColumns(_lvServices,
                L3("Name", "Tên", "名称"),
                L3("Display name", "Tên hiển thị", "显示名称"),
                L3("Status", "Trạng thái", "状态"),
                L3("Start type", "Kiểu khởi động", "启动类型"), "PID",
                L3("Log on as", "Đăng nhập bằng", "登录身份"),
                L3("Path", "Đường dẫn", "路径"));
            SetColumns(_lvHistory,
                L3("App", "Ứng dụng", "应用"),
                L3("Instances", "Số bản sao", "实例数"),
                L3("CPU time (since start)",
                    "Thời gian CPU (từ lúc bắt đầu)", "CPU 时间（自启动起）"),
                L3("Memory", "Bộ nhớ", "内存"),
                L3("Earliest start", "Bắt đầu sớm nhất", "最早启动"));
            RenderAll();
        }

        static void SetColumns(ListView lv, params string[] texts)
        {
            if (lv == null) return;
            for (int i = 0; i < texts.Length && i < lv.Columns.Count; i++)
                lv.Columns[i].Text = texts[i];
        }

        // ---------------- data collection (background) ----------------

        async void RefreshAll()
        {
            if (_busy) return;
            _busy = true;
            UpdateButtons();
            SetStatus(L3("Reading processes and services…",
                "Đang đọc tiến trình và dịch vụ…", "正在读取进程和服务…"));
            try {
                List<ProcRow> procs = await WithTimeout(
                    CollectProcesses, 30000);
                List<SvcRow> svcs = await WithTimeout(
                    CollectServices, 30000);
                string boot = await WithTimeout(ReadBootTime, 15000);
                ApplyCpuPercent(procs);
                _procs.Clear(); _procs.AddRange(procs);
                _svcs.Clear(); _svcs.AddRange(svcs);
                if (!string.IsNullOrEmpty(boot)) _bootText = boot;
                RenderAll();
                SetStatus(StatusSummary());
            } catch (System.TimeoutException) {
                // Fully qualified: this file also imports
                // System.ServiceProcess (ServiceController), which
                // has its own TimeoutException - the bare name is
                // ambiguous (CS0104). WithTimeout throws
                // System.TimeoutException.
                SetStatus(L3(
                    "Reading timed out - press Refresh to try again. Nothing was changed.",
                    "Đọc quá thời gian chờ - bấm Làm mới để thử lại. Chưa thay đổi gì.",
                    "读取超时 - 请点击刷新重试。未做任何更改。"));
            } catch (Exception ex) {
                AppLog.Error("TaskManager.Refresh", ex);
                SetStatus(L3("Could not read: ", "Không đọc được: ",
                    "无法读取：") + ex.Message);
            } finally {
                _busy = false;
                UpdateButtons();
            }
        }

        void ApplyCpuPercent(List<ProcRow> procs)
        {
            DateTime now = DateTime.UtcNow;
            double elapsed = _prevSampleUtc == DateTime.MinValue
                ? 0 : (now - _prevSampleUtc).TotalSeconds;
            var next = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (ProcRow p in procs) {
                string key = p.Pid + "|" +
                    p.StartTime.Ticks.ToString(CultureInfo.InvariantCulture);
                next[key] = p.CpuTime.Ticks;
                long prev;
                if (elapsed > 0.2 && _prevCpu.TryGetValue(key, out prev)) {
                    double used = (p.CpuTime.Ticks - prev) /
                        (double)TimeSpan.TicksPerSecond;
                    p.CpuPercent = Math.Max(0, Math.Min(100,
                        used / elapsed / Environment.ProcessorCount * 100));
                } else p.CpuPercent = -1;
            }
            _prevCpu.Clear();
            foreach (KeyValuePair<string, long> kv in next)
                _prevCpu[kv.Key] = kv.Value;
            _prevSampleUtc = now;
        }

        static List<ProcRow> CollectProcesses()
        {
            var rows = new List<ProcRow>();
            foreach (Process proc in Process.GetProcesses()) {
                using (proc) {
                    var row = new ProcRow {
                        Name = Safe(() => proc.ProcessName, "?"),
                        Pid = Safe(() => proc.Id, 0),
                        Session = Safe(() => proc.SessionId, -1),
                        Threads = Safe(() => proc.Threads.Count, 0),
                        MemoryBytes = Safe(() => proc.WorkingSet64, 0L),
                        CpuTime = Safe(() => proc.TotalProcessorTime,
                            TimeSpan.Zero),
                        StartTime = Safe(() => proc.StartTime,
                            DateTime.MinValue),
                        Path = Safe(() => proc.MainModule.FileName,
                            string.Empty),
                        User = TokenUser(proc),
                        CpuPercent = -1
                    };
                    bool hasWindow = Safe(
                        () => proc.MainWindowHandle != IntPtr.Zero, false);
                    bool responding = Safe(() => proc.Responding, true);
                    row.StatusKey = !hasWindow ? "background"
                        : responding ? "running" : "notresponding";
                    rows.Add(row);
                }
            }
            rows.Sort((a, b) => b.MemoryBytes.CompareTo(a.MemoryBytes));
            return rows;
        }

        static List<SvcRow> CollectServices()
        {
            var extra = new Dictionary<string, Dictionary<string, object>>(
                StringComparer.OrdinalIgnoreCase);
            foreach (Dictionary<string, object> row in WmiSafe.Query(null,
                    "SELECT Name, StartMode, ProcessId, StartName, " +
                    "PathName FROM Win32_Service", 15)) {
                object name;
                if (row.TryGetValue("Name", out name) && name != null)
                    extra[name.ToString()] = row;
            }
            var rows = new List<SvcRow>();
            foreach (ServiceController svc in ServiceController.GetServices()) {
                using (svc) {
                    var row = new SvcRow {
                        Name = Safe(() => svc.ServiceName, "?"),
                        Display = Safe(() => svc.DisplayName, string.Empty),
                        StatusKey = Safe(() => svc.Status.ToString(),
                            "Unknown"),
                        CanStop = Safe(() => svc.CanStop, false),
                        StartMode = string.Empty, LogOnAs = string.Empty,
                        Path = string.Empty, Pid = 0
                    };
                    Dictionary<string, object> wmi;
                    if (extra.TryGetValue(row.Name, out wmi)) {
                        row.StartMode = WmiText(wmi, "StartMode");
                        row.LogOnAs = WmiText(wmi, "StartName");
                        row.Path = WmiText(wmi, "PathName");
                        int pid;
                        if (int.TryParse(WmiText(wmi, "ProcessId"),
                                NumberStyles.Integer,
                                CultureInfo.InvariantCulture, out pid))
                            row.Pid = pid;
                    }
                    rows.Add(row);
                }
            }
            rows.Sort((a, b) => string.Compare(a.Name, b.Name,
                StringComparison.OrdinalIgnoreCase));
            return rows;
        }

        static string ReadBootTime()
        {
            foreach (Dictionary<string, object> row in WmiSafe.Query(null,
                    "SELECT LastBootUpTime FROM Win32_OperatingSystem",
                    10)) {
                string raw = WmiText(row, "LastBootUpTime");
                DateTime boot;
                // WMI CIM datetime: yyyyMMddHHmmss.ffffff+zzz
                if (raw.Length >= 14 && DateTime.TryParseExact(
                        raw.Substring(0, 14), "yyyyMMddHHmmss",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out boot))
                    return boot.ToString("yyyy-MM-dd HH:mm",
                        CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }

        // Named WmiText, not Text: a Text(...) method hides
        // Control.Text (CS0108), an error under
        // TreatWarningsAsErrors in Release CI.
        static string WmiText(Dictionary<string, object> row, string key)
        {
            object value;
            return row != null && row.TryGetValue(key, out value) &&
                value != null ? value.ToString() : string.Empty;
        }

        static T Safe<T>(Func<T> read, T fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        // Process owner from its token (Task Manager "User name").
        // Protected processes refuse the token open: honest "N/A",
        // never guessed from the session.
        static string TokenUser(Process proc)
        {
            IntPtr token = IntPtr.Zero;
            IntPtr buffer = IntPtr.Zero;
            try {
                if (!OpenProcessToken(proc.Handle, 0x0008, out token))
                    return "N/A";
                int length;
                GetTokenInformation(token, 1, IntPtr.Zero, 0, out length);
                if (length <= 0) return "N/A";
                buffer = Marshal.AllocHGlobal(length);
                if (!GetTokenInformation(token, 1, buffer, length,
                        out length))
                    return "N/A";
                IntPtr sid = Marshal.ReadIntPtr(buffer);
                var name = new StringBuilder(256);
                var domain = new StringBuilder(256);
                int nameLen = name.Capacity, domainLen = domain.Capacity;
                int use;
                if (!LookupAccountSid(null, sid, name, ref nameLen,
                        domain, ref domainLen, out use))
                    return "N/A";
                return domain.Length > 0
                    ? domain + "\\" + name.ToString() : name.ToString();
            } catch (Exception) {
                return "N/A";
            } finally {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
                if (token != IntPtr.Zero) CloseHandle(token);
            }
        }

        [DllImport("advapi32.dll", SetLastError = true,
            EntryPoint = "OpenProcessToken")]
        static extern bool OpenProcessToken(IntPtr processHandle,
            uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true,
            EntryPoint = "GetTokenInformation")]
        static extern bool GetTokenInformation(IntPtr tokenHandle,
            int tokenInformationClass, IntPtr tokenInformation,
            int tokenInformationLength, out int returnLength);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode,
            SetLastError = true, EntryPoint = "LookupAccountSidW")]
        static extern bool LookupAccountSid(string systemName, IntPtr sid,
            StringBuilder name, ref int nameLength,
            StringBuilder domain, ref int domainLength, out int sidUse);

        [DllImport("kernel32.dll", SetLastError = true,
            EntryPoint = "CloseHandle")]
        static extern bool CloseHandle(IntPtr handle);

        // ---------------- rendering ----------------

        string Filter
        {
            get {
                return _search == null ? string.Empty
                    : _search.Text.Trim().ToLowerInvariant();
            }
        }

        bool Matches(params string[] fields)
        {
            string filter = Filter;
            if (filter.Length == 0) return true;
            foreach (string field in fields)
                if (!string.IsNullOrEmpty(field) &&
                    field.ToLowerInvariant().Contains(filter))
                    return true;
            return false;
        }

        void RenderAll()
        {
            if (_lvDetails == null) return;
            RenderDetails();
            RenderUsers();
            RenderServices();
            RenderHistory();
            UpdateButtons();
        }

        static string Mb(long bytes)
        {
            return (bytes / 1048576.0).ToString("0.0",
                CultureInfo.InvariantCulture) + " MB";
        }

        static string Duration(TimeSpan span)
        {
            if (span.TotalHours >= 1)
                return ((int)span.TotalHours).ToString(
                    CultureInfo.InvariantCulture) + ":" +
                    span.Minutes.ToString("00", CultureInfo.InvariantCulture) +
                    ":" + span.Seconds.ToString("00",
                        CultureInfo.InvariantCulture);
            return span.Minutes.ToString(CultureInfo.InvariantCulture) +
                ":" + span.Seconds.ToString("00",
                    CultureInfo.InvariantCulture);
        }

        string StatusText(string key)
        {
            switch (key) {
                case "running":
                    return L3("Running", "Đang chạy", "正在运行");
                case "notresponding":
                    return L3("Not responding", "Không phản hồi", "无响应");
                case "background":
                    return L3("Background", "Chạy nền", "后台");
                default: return key;
            }
        }

        void RenderDetails()
        {
            _lvDetails.BeginUpdate();
            try {
                _lvDetails.Items.Clear();
                foreach (ProcRow p in _procs) {
                    if (!Matches(p.Name,
                            p.Pid.ToString(CultureInfo.InvariantCulture),
                            p.User, p.Path)) continue;
                    var item = new ListViewItem(p.Name);
                    item.SubItems.Add(p.Pid.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(p.Session < 0 ? "N/A"
                        : p.Session.ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(p.User);
                    item.SubItems.Add(StatusText(p.StatusKey));
                    item.SubItems.Add(p.CpuPercent < 0 ? "—"
                        : p.CpuPercent.ToString("0.0",
                            CultureInfo.InvariantCulture));
                    item.SubItems.Add(Duration(p.CpuTime));
                    item.SubItems.Add(Mb(p.MemoryBytes));
                    item.SubItems.Add(p.Threads.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(p.StartTime == DateTime.MinValue
                        ? "N/A" : p.StartTime.ToString("yyyy-MM-dd HH:mm:ss",
                            CultureInfo.InvariantCulture));
                    item.Tag = p;
                    _lvDetails.Items.Add(item);
                }
            } finally { _lvDetails.EndUpdate(); }
        }

        void RenderUsers()
        {
            var bySession = new SortedDictionary<int, List<ProcRow>>();
            foreach (ProcRow p in _procs) {
                List<ProcRow> list;
                if (!bySession.TryGetValue(p.Session, out list)) {
                    list = new List<ProcRow>();
                    bySession[p.Session] = list;
                }
                list.Add(p);
            }
            _lvUsers.BeginUpdate();
            try {
                _lvUsers.Items.Clear();
                foreach (KeyValuePair<int, List<ProcRow>> pair in bySession) {
                    // Session owner = most common real token user in
                    // the session; session 0 is services/system.
                    var counts = new Dictionary<string, int>(
                        StringComparer.OrdinalIgnoreCase);
                    long memory = 0;
                    TimeSpan cpu = TimeSpan.Zero;
                    foreach (ProcRow p in pair.Value) {
                        memory += p.MemoryBytes;
                        cpu += p.CpuTime;
                        if (p.User != "N/A") {
                            int n;
                            counts.TryGetValue(p.User, out n);
                            counts[p.User] = n + 1;
                        }
                    }
                    string user = "N/A";
                    int best = 0;
                    foreach (KeyValuePair<string, int> c in counts)
                        if (c.Value > best) { best = c.Value; user = c.Key; }
                    if (pair.Key == 0)
                        user = L3("System / services", "Hệ thống / dịch vụ",
                            "系统 / 服务") +
                            (user == "N/A" ? string.Empty : " (" + user + ")");
                    if (!Matches(user,
                            pair.Key.ToString(CultureInfo.InvariantCulture)))
                        continue;
                    var item = new ListViewItem(pair.Key < 0 ? "N/A"
                        : pair.Key.ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(user);
                    item.SubItems.Add(pair.Value.Count.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(Mb(memory));
                    item.SubItems.Add(Duration(cpu));
                    _lvUsers.Items.Add(item);
                }
            } finally { _lvUsers.EndUpdate(); }
        }

        string ServiceStatusText(string key)
        {
            switch (key) {
                case "Running":
                    return L3("Running", "Đang chạy", "正在运行");
                case "Stopped":
                    return L3("Stopped", "Đã dừng", "已停止");
                case "StartPending":
                    return L3("Starting…", "Đang khởi động…", "正在启动…");
                case "StopPending":
                    return L3("Stopping…", "Đang dừng…", "正在停止…");
                case "Paused":
                    return L3("Paused", "Tạm dừng", "已暂停");
                default: return key;
            }
        }

        string StartModeText(string mode)
        {
            switch (mode) {
                case "Auto":
                    return L3("Automatic", "Tự động", "自动");
                case "Manual":
                    return L3("Manual", "Thủ công", "手动");
                case "Disabled":
                    return L3("Disabled", "Đã tắt", "已禁用");
                case "Boot": return "Boot";
                case "System": return "System";
                default:
                    return string.IsNullOrEmpty(mode) ? "N/A" : mode;
            }
        }

        void RenderServices()
        {
            _lvServices.BeginUpdate();
            try {
                _lvServices.Items.Clear();
                foreach (SvcRow s in _svcs) {
                    if (!Matches(s.Name, s.Display, s.LogOnAs, s.Path))
                        continue;
                    var item = new ListViewItem(s.Name);
                    item.SubItems.Add(s.Display);
                    item.SubItems.Add(ServiceStatusText(s.StatusKey));
                    item.SubItems.Add(StartModeText(s.StartMode));
                    item.SubItems.Add(s.Pid > 0
                        ? s.Pid.ToString(CultureInfo.InvariantCulture)
                        : "—");
                    item.SubItems.Add(string.IsNullOrEmpty(s.LogOnAs)
                        ? "N/A" : s.LogOnAs);
                    item.SubItems.Add(s.Path);
                    item.Tag = s;
                    _lvServices.Items.Add(item);
                }
            } finally { _lvServices.EndUpdate(); }
        }

        void RenderHistory()
        {
            var byApp = new Dictionary<string, List<ProcRow>>(
                StringComparer.OrdinalIgnoreCase);
            foreach (ProcRow p in _procs) {
                List<ProcRow> list;
                if (!byApp.TryGetValue(p.Name, out list)) {
                    list = new List<ProcRow>();
                    byApp[p.Name] = list;
                }
                list.Add(p);
            }
            var rows = new List<KeyValuePair<string, List<ProcRow>>>(byApp);
            rows.Sort((a, b) => TotalCpu(b.Value).CompareTo(
                TotalCpu(a.Value)));
            _lvHistory.BeginUpdate();
            try {
                _lvHistory.Items.Clear();
                foreach (KeyValuePair<string, List<ProcRow>> pair in rows) {
                    if (!Matches(pair.Key)) continue;
                    long memory = 0;
                    DateTime earliest = DateTime.MaxValue;
                    foreach (ProcRow p in pair.Value) {
                        memory += p.MemoryBytes;
                        if (p.StartTime != DateTime.MinValue &&
                            p.StartTime < earliest)
                            earliest = p.StartTime;
                    }
                    var item = new ListViewItem(pair.Key);
                    item.SubItems.Add(pair.Value.Count.ToString(
                        CultureInfo.InvariantCulture));
                    item.SubItems.Add(Duration(TotalCpu(pair.Value)));
                    item.SubItems.Add(Mb(memory));
                    item.SubItems.Add(earliest == DateTime.MaxValue
                        ? "N/A" : earliest.ToString("yyyy-MM-dd HH:mm",
                            CultureInfo.InvariantCulture));
                    _lvHistory.Items.Add(item);
                }
            } finally { _lvHistory.EndUpdate(); }
        }

        static TimeSpan TotalCpu(List<ProcRow> rows)
        {
            TimeSpan total = TimeSpan.Zero;
            foreach (ProcRow p in rows) total += p.CpuTime;
            return total;
        }

        string StatusSummary()
        {
            int running = 0;
            foreach (SvcRow s in _svcs)
                if (s.StatusKey == "Running") running++;
            string text = string.Format(CultureInfo.InvariantCulture,
                L3("{0} processes · {1} services ({2} running)",
                    "{0} tiến trình · {1} dịch vụ ({2} đang chạy)",
                    "{0} 个进程 · {1} 个服务（{2} 个运行中）"),
                _procs.Count, _svcs.Count, running);
            if (_bootText.Length > 0)
                text += L3(" · last boot ", " · khởi động gần nhất ",
                    " · 上次启动 ") + _bootText;
            text += L3(
                " · App history here is since process start; Windows SRUM App History is not exposed to this app.",
                " · Lịch sử ứng dụng ở đây tính từ lúc tiến trình bắt đầu; App History (SRUM) của Windows không mở cho ứng dụng này.",
                " · 此处应用历史自进程启动起算；Windows SRUM 应用历史未向本应用开放。");
            return text;
        }

        // ---------------- selection + actions ----------------

        PanelUi.BufferedListView ActiveList
        {
            get {
                if (_tabServices != null && _tabServices.Parent is TabControl &&
                    ((TabControl)_tabServices.Parent).SelectedTab ==
                        _tabServices)
                    return _lvServices;
                if (_tabUsers != null && _tabUsers.Parent is TabControl &&
                    ((TabControl)_tabUsers.Parent).SelectedTab == _tabUsers)
                    return _lvUsers;
                if (_tabHistory != null &&
                    _tabHistory.Parent is TabControl &&
                    ((TabControl)_tabHistory.Parent).SelectedTab ==
                        _tabHistory)
                    return _lvHistory;
                return _lvDetails;
            }
        }

        ProcRow SelectedProc
        {
            get {
                return _lvDetails.SelectedItems.Count > 0
                    ? _lvDetails.SelectedItems[0].Tag as ProcRow : null;
            }
        }

        SvcRow SelectedSvc
        {
            get {
                return _lvServices.SelectedItems.Count > 0
                    ? _lvServices.SelectedItems[0].Tag as SvcRow : null;
            }
        }

        void UpdateButtons()
        {
            if (_endBtn == null) return;
            _endBtn.Enabled = !_busy;
            _svcStartBtn.Enabled = !_busy;
            _svcStopBtn.Enabled = !_busy;
            _svcRestartBtn.Enabled = !_busy;
        }

        void NeedSelection(bool service)
        {
            SetStatus(service
                ? L3("Select a service in the Services tab first.",
                    "Hãy chọn một dịch vụ ở tab Dịch vụ trước.",
                    "请先在“服务”页选择一个服务。")
                : L3("Select a process in the Details tab first.",
                    "Hãy chọn một tiến trình ở tab Chi tiết trước.",
                    "请先在“详细信息”页选择一个进程。"));
        }

        async void EndSelectedTask()
        {
            ProcRow target = SelectedProc;
            if (target == null) { NeedSelection(false); return; }
            if (target.Pid <= 4 ||
                target.Pid == Process.GetCurrentProcess().Id ||
                CriticalProcesses.Contains(target.Name)) {
                FluentMessageBox.Show(this, L3(
                    "This is a critical system process (or this app itself) and will not be ended here. Nothing was changed.",
                    "Đây là tiến trình hệ thống quan trọng (hoặc chính ứng dụng này) nên không kết thúc tại đây. Chưa thay đổi gì.",
                    "这是关键系统进程（或本应用本身），不会在此结束。未做任何更改。"),
                    L3("End task", "Kết thúc tác vụ", "结束任务"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string question = string.Format(CultureInfo.InvariantCulture,
                L3("End {0} (PID {1}, session {2}, user {3})?\nUnsaved work in it will be lost. This cannot be undone.\n\n{4}",
                    "Kết thúc {0} (PID {1}, phiên {2}, người dùng {3})?\nCông việc chưa lưu sẽ mất. Không hoàn tác được.\n\n{4}",
                    "结束 {0}（PID {1}，会话 {2}，用户 {3}）？\n未保存的工作将丢失。此操作无法撤销。\n\n{4}"),
                target.Name, target.Pid, target.Session, target.User,
                target.Path);
            if (FluentMessageBox.Show(this, question,
                    L3("End task", "Kết thúc tác vụ", "结束任务"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) !=
                    DialogResult.Yes)
                return;
            _busy = true; UpdateButtons();
            string error = await Task.Run(() => EndProcess(target));
            _busy = false; UpdateButtons();
            if (error == null) {
                SetStatus(L3("Ended ", "Đã kết thúc ", "已结束 ") +
                    target.Name + " (PID " + target.Pid + ").");
                RefreshAll();
            } else {
                SetStatus(L3("Could not end it: ", "Không kết thúc được: ",
                    "无法结束：") + error +
                    L3(" (another user's or a protected process may need administrator rights)",
                        " (tiến trình của người dùng khác hoặc được bảo vệ có thể cần quyền quản trị)",
                        "（其他用户或受保护的进程可能需要管理员权限）"));
            }
        }

        static string EndProcess(ProcRow target)
        {
            try {
                using (Process proc = Process.GetProcessById(target.Pid)) {
                    // PID-reuse guard: name AND start time must still
                    // match the row the user confirmed.
                    bool sameName = string.Equals(proc.ProcessName,
                        target.Name, StringComparison.OrdinalIgnoreCase);
                    bool sameStart = target.StartTime == DateTime.MinValue;
                    if (!sameStart) {
                        try { sameStart = proc.StartTime == target.StartTime; }
                        catch (Exception) { sameStart = false; }
                    }
                    if (!sameName || !sameStart)
                        return "identity changed since refresh - refresh and retry";
                    proc.Kill();
                    return proc.WaitForExit(5000) ? null
                        : "process did not exit within 5 seconds";
                }
            } catch (ArgumentException) {
                return null; // already exited
            } catch (Exception ex) {
                AppLog.Error("TaskManager.EndTask", ex);
                return ex.Message;
            }
        }

        async void ServiceAction(string action)
        {
            SvcRow target = SelectedSvc;
            if (target == null) { NeedSelection(true); return; }
            bool stopping = action != "start";
            if (stopping && CriticalServices.Contains(target.Name)) {
                FluentMessageBox.Show(this, L3(
                    "This is a critical Windows service and will not be stopped or restarted here. Nothing was changed. Use services.msc only if you are certain.",
                    "Đây là dịch vụ Windows quan trọng nên không dừng/khởi động lại tại đây. Chưa thay đổi gì. Chỉ dùng services.msc khi thật chắc chắn.",
                    "这是关键 Windows 服务，不会在此停止或重启。未做任何更改。如确有把握再使用 services.msc。"),
                    L3("Services", "Dịch vụ", "服务"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (stopping && target.StatusKey == "Running" && !target.CanStop) {
                SetStatus(L3("This service does not accept stop requests. Nothing was changed.", "Dịch vụ này không nhận yêu cầu dừng. Chưa thay đổi gì.", "此服务不接受停止请求。未做任何更改。"));
                return;
            }
            string verb = action == "start"
                ? L3("Start", "Khởi động", "启动")
                : action == "stop" ? L3("Stop", "Dừng", "停止")
                : L3("Restart", "Khởi động lại", "重启");
            string question = string.Format(CultureInfo.InvariantCulture,
                L3("{0} service {1} ({2})?\nCurrent status: {3}, start type: {4}, PID: {5}.",
                    "{0} dịch vụ {1} ({2})?\nTrạng thái hiện tại: {3}, kiểu khởi động: {4}, PID: {5}.",
                    "{0}服务 {1}（{2}）？\n当前状态：{3}，启动类型：{4}，PID：{5}。"),
                verb, target.Name, target.Display,
                ServiceStatusText(target.StatusKey),
                StartModeText(target.StartMode),
                target.Pid > 0 ? target.Pid.ToString(
                    CultureInfo.InvariantCulture) : "—");
            if (stopping)
                question += L3(
                    "\nStopping can disconnect users or break dependent services; the dependent list is checked before stopping.",
                    "\nDừng dịch vụ có thể ngắt người dùng hoặc làm hỏng dịch vụ phụ thuộc; danh sách phụ thuộc sẽ được kiểm tra trước khi dừng.",
                    "\n停止可能断开用户或破坏依赖服务；停止前会检查依赖列表。");
            if (FluentMessageBox.Show(this, question,
                    L3("Services", "Dịch vụ", "服务"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) !=
                    DialogResult.Yes)
                return;
            _busy = true; UpdateButtons();
            string error = await Task.Run(
                () => RunServiceAction(target.Name, action));
            _busy = false; UpdateButtons();
            if (error == null) {
                SetStatus(verb + " " + target.Name + ": " +
                    L3("done.", "xong.", "完成。"));
                RefreshAll();
            } else {
                SetStatus(L3("Service action failed: ",
                    "Thao tác dịch vụ thất bại: ", "服务操作失败：") +
                    error + L3(
                        " (administrator rights are usually required)",
                        " (thường cần quyền quản trị)",
                        "（通常需要管理员权限）"));
            }
        }

        static string RunServiceAction(string name, string action)
        {
            try {
                using (var svc = new ServiceController(name)) {
                    if (action == "start") {
                        if (svc.Status == ServiceControllerStatus.Running)
                            return null;
                        svc.Start();
                        svc.WaitForStatus(ServiceControllerStatus.Running,
                            TimeSpan.FromSeconds(20));
                        return null;
                    }
                    if (svc.Status != ServiceControllerStatus.Stopped) {
                        if (!svc.CanStop)
                            return "service does not accept stop requests";
                        string[] dependents = DependentNames(svc);
                        if (dependents.Length > 0)
                            return "dependent services are running: " +
                                string.Join(", ", dependents) +
                                " - stop those first in services.msc";
                        svc.Stop();
                        svc.WaitForStatus(ServiceControllerStatus.Stopped,
                            TimeSpan.FromSeconds(20));
                    }
                    if (action == "restart") {
                        svc.Start();
                        svc.WaitForStatus(ServiceControllerStatus.Running,
                            TimeSpan.FromSeconds(20));
                    }
                    return null;
                }
            } catch (Exception ex) {
                AppLog.Error("TaskManager.ServiceAction", ex);
                return ex.Message;
            }
        }

        static string[] DependentNames(ServiceController svc)
        {
            var names = new List<string>();
            try {
                foreach (ServiceController dep in svc.DependentServices) {
                    using (dep) {
                        if (dep.Status == ServiceControllerStatus.Running)
                            names.Add(dep.ServiceName);
                    }
                }
            } catch (Exception) { /* list unavailable: stop may still fail honestly */ }
            return names.ToArray();
        }

        void OpenSelectedLocation()
        {
            ProcRow target = SelectedProc;
            if (target == null) { NeedSelection(false); return; }
            if (string.IsNullOrEmpty(target.Path) ||
                !File.Exists(target.Path)) {
                SetStatus(L3(
                    "File path is not exposed for this process (protected or system).",
                    "Đường dẫn tệp không đọc được cho tiến trình này (được bảo vệ hoặc hệ thống).",
                    "此进程的文件路径未开放（受保护或系统进程）。"));
                return;
            }
            try {
                using (Process.Start("explorer.exe",
                        "/select,\"" + target.Path + "\"")) { }
            } catch (Exception ex) {
                SetStatus(ex.Message);
            }
        }

        void CopySelectedRow()
        {
            PanelUi.BufferedListView lv = ActiveList;
            if (lv == null || lv.SelectedItems.Count == 0) {
                SetStatus(L3("Select a row first.",
                    "Hãy chọn một dòng trước.", "请先选择一行。"));
                return;
            }
            var parts = new List<string>();
            foreach (ListViewItem.ListViewSubItem sub in
                    lv.SelectedItems[0].SubItems)
                parts.Add(sub.Text);
            try {
                Clipboard.SetText(string.Join("\t", parts.ToArray()));
                SetStatus(L3("Row copied.", "Đã sao chép dòng.",
                    "已复制该行。"));
            } catch (Exception ex) { SetStatus(ex.Message); }
        }

        void OpenWindowsTaskManager()
        {
            try {
                using (Process.Start("taskmgr.exe")) { }
            } catch (Win32Exception ex) {
                SetStatus(L3("Could not open Task Manager: ",
                    "Không mở được Task Manager: ",
                    "无法打开任务管理器：") + ex.Message);
            }
        }
    }
}
