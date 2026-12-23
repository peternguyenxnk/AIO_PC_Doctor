using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Supplementary batch C placement (no orphan top-level
    /// tabs; everything lives inside the regrouped UI11 hosts):
    /// - Autoruns-lite: Apps host, inside Apps &amp; Startup beside
    ///   Installed Apps | Startup Apps.
    /// - Wi-Fi analyzer: Network host, beside Toolbox | Monitor | Hosts.
    /// - Fast file search: Cleanup &amp; Files host, beside Cleanup |
    ///   File handling | Secure Erase.
    /// Runs after CombineNavigationWorkspaces and before
    /// InitAboutTabs, so the single global About tab per workspace
    /// is appended after these pages and covers them (see
    /// AboutContent.SuppC.cs). If a host was not built, that panel
    /// is skipped with a log line instead of becoming a stray
    /// top-level tab. Ctrl+K deep links route to host + subtab.</summary>
    public sealed partial class MainForm {
        TabPage _autorunsPage;
        TabPage _taskManagerPage;
        TaskManagerPanel _taskManagerPanel;
        TabPage _wifiAnalyzerPage;
        TabPage _fileSearchPage;
        AutorunsPanel _autorunsPanel;
        WifiAnalyzerPanel _wifiAnalyzerPanel;
        FastFileSearchPanel _fileSearchPanel;

        void InitSuppC()
        {
            // Autoruns-lite -> Apps & Startup subtabs.
            if (_appsStartupTabs != null) {
                _autorunsPanel = new AutorunsPanel();
                _autorunsPage = SuppCPage("autorunsLitePage", _autorunsPanel);
                _appsStartupTabs.TabPages.Add(_autorunsPage);
                RegisterSuppCLinks(_autorunsPage,
                    "autoruns", "autoruns-lite", "startup items",
                    "tự khởi động", "tu khoi dong", "自启动");
            } else AppLog.Warn("ui", "SuppC: Apps & Startup host missing; Autoruns-lite skipped");

            // Task Manager companion -> same Apps & Startup subtabs,
            // beside Installed Apps | Startup Apps | Autoruns-lite.
            // Details/Users/Services/App-history only; startup impact
            // and autostart locations stay on their existing pages.
            if (_appsStartupTabs != null) {
                _taskManagerPanel = new TaskManagerPanel();
                _taskManagerPage = SuppCPage("taskManagerPage", _taskManagerPanel);
                _appsStartupTabs.TabPages.Add(_taskManagerPage);
                RegisterSuppCLinks(_taskManagerPage,
                    "task manager", "processes", "details pid session",
                    "users sessions", "services", "app history",
                    "end task", "trình quản lý tác vụ", "tiến trình",
                    "dịch vụ", "lịch sử ứng dụng", "任务管理器",
                    "进程", "服务", "应用历史记录");
            } else AppLog.Warn("ui", "SuppC: Apps & Startup host missing; Task Manager skipped");

            // Wi-Fi analyzer -> Network host subtabs.
            if (_networkTabs != null) {
                _wifiAnalyzerPanel = new WifiAnalyzerPanel();
                _wifiAnalyzerPage = SuppCPage("wifiAnalyzerPage", _wifiAnalyzerPanel);
                _networkTabs.TabPages.Add(_wifiAnalyzerPage);
                RegisterSuppCLinks(_wifiAnalyzerPage,
                    "wifi analyzer", "wi-fi analyzer", "wifi optimizer", "wi-fi optimizer",
                    "wifi channels", "tối ưu wi-fi", "toi uu wifi",
                    "phân tích wi-fi", "phan tich wifi", "kênh wi-fi", "Wi-Fi 分析", "Wi-Fi 优化");
                CommandPaletteForm.RegisterDeepLink("wifi overview", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("overview"); });
                CommandPaletteForm.RegisterDeepLink("wifi metrics", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("metrics"); });
                CommandPaletteForm.RegisterDeepLink("wifi environment", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("environment"); });
                CommandPaletteForm.RegisterDeepLink("wifi coverage", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("coverage"); });
                CommandPaletteForm.RegisterDeepLink("wifi channels chart", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("channels"); });
                CommandPaletteForm.RegisterDeepLink("wifi about", () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("about"); });
            } else AppLog.Warn("ui", "SuppC: Network host missing; Wi-Fi analyzer skipped");

            InitFileSearch();

            RefreshSuppCLanguage();
        }


        internal void InitFileSearch()
        {
            // Fast file search -> Cleanup & Files host subtabs.
            TabControl cleanupInner = InnerTabsOf(_cleanupFilesHostTab);
            _fileSearchPanel = new FastFileSearchPanel();
            _fileSearchPage = SuppCPage("fastFileSearchPage", _fileSearchPanel);
            if (cleanupInner != null)
                cleanupInner.TabPages.Add(_fileSearchPage);
            else
                tabCollection.TabPages.Add(_fileSearchPage);
            RegisterSuppCLinks(_fileSearchPage,
                "file search", "fast file search", "find file",
                "tìm file", "tim file", "tìm tệp", "文件搜索");
        }

        // Explicit Ctrl+K entries: deep links alone only reroute an
        // existing entry, they do not make these pages findable.
        void AddSuppCPaletteEntries(List<CommandPaletteEntry> entries)
        {
            if (_autorunsPage != null)
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Autoruns-lite", "Tự khởi động", "自启动项"),
                    Detail = SuppCPanelBase.L3("Apps & Startup", "Ứng dụng & Khởi động", "应用与启动"),
                    Keywords = "autoruns autoruns-lite startup items autostart run keys services tasks tu khoi dong",
                    Go = () => SelectWorkspacePage(_autorunsPage)
                });
            if (_taskManagerPage != null)
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Task Manager — Details, Users, Services, App History", "Task Manager — Chi tiết, Người dùng, Dịch vụ, Lịch sử ứng dụng", "任务管理器 — 详细信息、用户、服务、应用历史记录"),
                    Detail = SuppCPanelBase.L3("Apps & Startup", "Ứng dụng & Khởi động", "应用与启动"),
                    Keywords = "task manager processes details pid session user end task services app history tien trinh dich vu lich su ung dung 任务管理器 进程 服务",
                    Go = () => SelectWorkspacePage(_taskManagerPage)
                });
            if (_wifiAnalyzerPage != null)
            {
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Wi-Fi Optimizer (Analyzer)", "Tối ưu Wi-Fi (Phân tích)", "Wi-Fi 优化（分析）"),
                    Detail = SuppCPanelBase.L3("Network", "Mạng", "网络"),
                    Keywords = "wifi analyzer optimizer wi-fi channels congestion signal security coverage toi uu phan tich kenh phu song",
                    Go = () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("overview"); }
                });
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Wi-Fi Optimizer › Metrics", "Tối ưu Wi-Fi › Chỉ số", "Wi-Fi 优化 › 指标"),
                    Detail = SuppCPanelBase.L3("Network", "Mạng", "网络"),
                    Keywords = "wifi metrics link speed band channel width latency chi so toc do do tre",
                    Go = () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("metrics"); }
                });
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Wi-Fi Optimizer › Environment", "Tối ưu Wi-Fi › Môi trường sóng", "Wi-Fi 优化 › 无线环境"),
                    Detail = SuppCPanelBase.L3("Network", "Mạng", "网络"),
                    Keywords = "wifi environment bssid surrounding networks moi truong song",
                    Go = () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("environment"); }
                });
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Wi-Fi Optimizer › Channels", "Tối ưu Wi-Fi › Kênh", "Wi-Fi 优化 › 信道"),
                    Detail = SuppCPanelBase.L3("Network", "Mạng", "网络"),
                    Keywords = "wifi channels 2.4 5 6 ghz overlap interference kenh chong lan nhieu",
                    Go = () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("channels"); }
                });
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("Wi-Fi Optimizer › Coverage", "Tối ưu Wi-Fi › Phủ sóng", "Wi-Fi 优化 › 覆盖"),
                    Detail = SuppCPanelBase.L3("Network", "Mạng", "网络"),
                    Keywords = "wifi coverage signal distribution tx power phu song phan bo",
                    Go = () => { SelectWorkspacePage(_wifiAnalyzerPage); _wifiAnalyzerPanel.SelectSubTab("coverage"); }
                });
            }
            if (_fileSearchPage != null)
                entries.Add(new CommandPaletteEntry {
                    Title = SuppCPanelBase.L3("File Search", "Tìm file", "文件搜索"),
                    Detail = SuppCPanelBase.L3("Cleanup & Files", "Dọn dẹp & Tệp", "清理与文件"),
                    Keywords = "file search fast file search find file tim file tim tep",
                    Go = () => SelectWorkspacePage(_fileSearchPage)
                });
        }

        TabPage SuppCPage(string name, Control panel)
        {
            var page = new TabPage {
                Name = name,
                AutoScroll = false,
                Padding = new Padding(0),
                BackColor = ThemeManager.Current.WindowBg
            };
            panel.Dock = DockStyle.Fill;
            page.Controls.Add(panel);
            return page;
        }

        static TabControl InnerTabsOf(TabPage host)
        {
            if (host == null) return null;
            foreach (Control child in host.Controls) {
                TabControl tabs = child as TabControl;
                if (tabs != null) return tabs;
            }
            return null;
        }

        void RegisterSuppCLinks(TabPage page, params string[] keys)
        {
            TabPage captured = page;
            Action go = () => SelectWorkspacePage(captured);
            foreach (string key in keys)
                CommandPaletteForm.RegisterDeepLink(key, go);
        }

        void RefreshSuppCLanguage()
        {
            if (_autorunsPage != null) {
                SafeSetTabText(_autorunsPage, SuppCPanelBase.L3(
                    "Autoruns-lite", "Tự khởi động", "自启动项"));
                _autorunsPanel.RefreshLanguage();
            }
            if (_taskManagerPage != null) {
                SafeSetTabText(_taskManagerPage, SuppCPanelBase.L3(
                    "Task Manager: Details · Users · Services · App History", "Task Manager: Chi tiết · Người dùng · Dịch vụ · Lịch sử ứng dụng", "任务管理器：详细信息 · 用户 · 服务 · 应用历史"));
                _taskManagerPanel.RefreshLanguage();
            }
            if (_wifiAnalyzerPage != null) {
                SafeSetTabText(_wifiAnalyzerPage, SuppCPanelBase.L3(
                    "Wi-Fi Analyzer", "Phân tích Wi-Fi", "Wi-Fi 分析"));
                _wifiAnalyzerPanel.RefreshLanguage();
            }
            if (_fileSearchPage != null) {
                SafeSetTabText(_fileSearchPage, SuppCPanelBase.L3(
                    "File Search", "Tìm file", "文件搜索"));
                _fileSearchPanel.RefreshLanguage();
            }
        }
    }
}
