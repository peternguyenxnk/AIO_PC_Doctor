using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    /// <summary>
    /// Shared plumbing for the card-based Cleaner, Network and Hosts
    /// tabs, plus the combined navigation workspaces that group
    /// existing pages under one sidebar entry each.
    /// </summary>
    public sealed partial class MainForm
    {
        ToolTip _modernTips;

        // ---- small shared helpers ------------------------------------

        // Translation lookup with a built-in fallback; any failure in
        // the translation table degrades to the fallback text.
        static string T(string key, string fallback)
        {
            try
            {
                JObject list = (object)OptionsHelper.TranslationList as JObject;
                string value = list == null ? null : (string)list[key];
                return string.IsNullOrEmpty(value) ? fallback : value;
            }
            catch
            {
                return fallback;
            }
        }

        static void Place(Control c, int x, int y, int w, int h)
        {
            Rectangle bounds = new Rectangle(x, y, Math.Max(0, w), Math.Max(0, h));
            // Auto-sized controls must go through Bounds so the default
            // layout's cached anchor position is updated too.
            if (c.AutoSize)
            {
                if (c.Location != bounds.Location || c.Size != bounds.Size)
                    c.Bounds = bounds;
            }
            else
            {
                LayoutUtil.Arrange(c, bounds);
            }
        }

        static void Reparent(Control c, Control parent)
        {
            if (c.Parent == parent) return;
            if (c.Parent != null) c.Parent.Controls.Remove(c);
            c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            c.Dock = DockStyle.None;
            parent.Controls.Add(c);
        }

        static int TextWidth(Control c)
        {
            return TextRenderer.MeasureText(c.Text, c.Font, Size.Empty,
                TextFormatFlags.NoPrefix).Width;
        }

        // Runs work on the UI thread, quietly dropping it when the
        // form is already gone or not yet created.
        void UI(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); }
            catch (InvalidOperationException) { }
        }

        static CardPanel NewCard(Control parent)
        {
            CardPanel card = new CardPanel();
            parent.Controls.Add(card);
            return card;
        }

        static FluentLabel NewLabel(Control parent, float pt,
            Typography.Weight weight, LabelTone tone)
        {
            FluentLabel label = new FluentLabel(Typography.Get(pt, weight), tone)
            {
                AutoSize = false
            };
            parent.Controls.Add(label);
            return label;
        }

        // Cue banner (placeholder) text for a text box, applied now if
        // the handle exists and otherwise as soon as it is created.
        static void SetCue(TextBox box, string text)
        {
            box.Tag = text;
            if (box.IsHandleCreated)
            {
                StartupNative.SendMessage(box.Handle,
                    StartupNative.EM_SETCUEBANNER, (IntPtr)1, text);
                return;
            }
            EventHandler onCreated = null;
            onCreated = (s, e) =>
            {
                box.HandleCreated -= onCreated;
                StartupNative.SendMessage(box.Handle,
                    StartupNative.EM_SETCUEBANNER, (IntPtr)1,
                    box.Tag as string ?? text);
            };
            box.HandleCreated += onCreated;
        }

        // Flattens designer caption text for display on a modern
        // label: mnemonic escapes undone, line breaks become spaces,
        // runs of spaces collapse, a leading bullet is dropped.
        static string CleanText(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            string flat = s.Replace("&&", "&")
                           .Replace("\r", string.Empty)
                           .Replace("\n", " ");
            StringBuilder collapsed = new StringBuilder(flat.Length);
            bool previousWasSpace = false;
            foreach (char ch in flat)
            {
                if (ch == ' ' && previousWasSpace) continue;
                collapsed.Append(ch);
                previousWasSpace = ch == ' ';
            }
            return collapsed.ToString().Trim().TrimStart('•').Trim();
        }

        /// <summary>
        /// Modern label that follows a (hidden) designer control's
        /// translated text.
        /// </summary>
        static FluentLabel Mirror(Control source, Control parent, float pt,
            Typography.Weight weight, LabelTone tone, Action changed = null)
        {
            FluentLabel label = NewLabel(parent, pt, weight, tone);
            label.Text = CleanText(source.Text);
            source.TextChanged += (s, e) =>
            {
                label.Text = CleanText(source.Text);
                if (changed != null) changed();
            };
            return label;
        }

        static LinkLabel NewLink(Control parent)
        {
            LinkLabel link = new LinkLabel
            {
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = Typography.Get(9.5f, Typography.Weight.Regular),
                UseMnemonic = false
            };
            parent.Controls.Add(link);
            return link;
        }

        static int WrapHeight(Control c, string text, int width)
        {
            return TextRenderer.MeasureText(text, c.Font,
                new Size(Math.Max(1, width), 0),
                TextFormatFlags.WordBreak).Height;
        }

        // ---- initialisation ------------------------------------------
        // Every tab initialises in isolation (SafeInit), in this
        // order; combined workspaces are built after the individual
        // tabs and strings are refreshed last.
        void InitModernTabs()
        {
            _modernTips = new ToolTip
            {
                InitialDelay = 400,
                ReshowDelay = 100,
                AutoPopDelay = 10000
            };

            SafeInit("InitCleanerUi", InitCleanerUi);
            SafeInit("InitFileHandlesUi", InitFileHandlesUi);
            SafeInit("InitDiskActivityUi", InitDiskActivityUi);
            SafeInit("InitDnsUi", InitDnsUi);
            SafeInit("InitPingerUi", InitPingerUi);
            SafeInit("InitNetworkToolsUi", InitNetworkToolsUi);
            SafeInit("InitHostsUi", InitHostsUi);
            SafeInit("InitAppsUi", InitAppsUi);
            SafeInit("InitIntegratorUi", InitIntegratorUi);
            SafeInit("InitRegistryUi", InitRegistryUi);
            SafeInit("InitOptionsUi", InitOptionsUi);
            SafeInit("CombineNavigationWorkspaces", CombineNavigationWorkspaces);
            SafeInit("RefreshModernTabStrings", RefreshModernTabStrings);
        }

        // ---- combined navigation hosts -------------------------------
        // Navigation wrapper only: existing TabPages (and all code
        // behind them) move unchanged into an inner tab strip of one
        // host page, so the sidebar shows one entry per group. Pages
        // are found by designer Name (plus the known software /
        // portable fields); a group with fewer than two pages found
        // is left exactly as it was.
        TabPage _cleanupFilesHostTab;
        TabPage _recoveryTab;
        TabPage _appsHostTab;
        Label _secureEraseWarning;

        static string NavL3(string en, string vi, string zh)
        {
            if (OptionsHelper.CurrentOptions != null &&
                OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.CN) return zh;
            if (OptionsHelper.CurrentOptions != null &&
                OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN) return vi;
            return en;
        }

        static string SecureEraseWarningText()
        {
            return NavL3(
                "!  SECURE ERASE: this section permanently destroys data. It is separate from Cleanup - check every target twice before confirming.",
                "!  XÓA AN TOÀN: mục này hủy dữ liệu vĩnh viễn. Nó tách riêng khỏi Dọn dẹp - kiểm tra kỹ từng mục tiêu hai lần trước khi xác nhận.",
                "!  安全擦除：此部分会永久销毁数据。它与清理分开 - 确认前请仔细核对每个目标两次。");
        }

        TabControl MainTabControl()
        {
            TabPage[] known = { softwareLicenseTab, portableAppsTab, utilitiesTab };
            foreach (TabPage page in known)
            {
                TabControl tabs = page == null ? null : page.Parent as TabControl;
                if (tabs != null) return tabs;
            }
            return null;
        }

        // Exact designer-name match first; otherwise a page whose name
        // contains every given fragment. Already-claimed pages are
        // never handed out twice.
        static TabPage FindMainPage(TabControl main, string[] names,
            string[] nameContains, List<TabPage> exclude)
        {
            foreach (TabPage page in main.TabPages)
            {
                if (exclude.Contains(page)) continue;
                foreach (string name in names)
                    if (string.Equals(page.Name, name, StringComparison.OrdinalIgnoreCase))
                        return page;
            }
            if (nameContains == null) return null;
            foreach (TabPage page in main.TabPages)
            {
                if (exclude.Contains(page)) continue;
                string lowered = (page.Name ?? string.Empty).ToLowerInvariant();
                bool containsAll = true;
                foreach (string part in nameContains)
                    if (!lowered.Contains(part)) { containsAll = false; break; }
                if (containsAll) return page;
            }
            return null;
        }

        static void ClaimNavPage(List<TabPage> group, TabPage page)
        {
            if (page != null) group.Add(page);
        }

        void CombineNavigationWorkspaces()
        {
            if (_cleanupFilesHostTab != null || _appsHostTab != null) return;
            TabControl main = MainTabControl();
            if (main == null) return;

            // Cleanup + File handling + Secure Erase + File Recovery.
            List<TabPage> cleanup = new List<TabPage>();
            ClaimNavPage(cleanup, FindMainPage(main,
                new[] { "cleanerTab", "cleanupTab", "cleanTab" },
                new[] { "clean" }, cleanup));
            ClaimNavPage(cleanup, FindMainPage(main,
                new[] { "fileHandlesTab", "fileHandlingTab", "fileHandlerTab", "filesTab" },
                new[] { "file", "handl" }, cleanup));
            TabPage secure = FindMainPage(main,
                new[] { "secureEraseTab", "secureErasePage", "eraserTab" },
                new[] { "secure", "erase" }, cleanup);
            ClaimNavPage(cleanup, secure);
            // File Recovery (Recycle Bin + Shadow Copy) belongs to
            // Cleanup & Files, beside Cleanup / File handling /
            // Secure Erase - never an orphan top-level tab. Its About
            // sections merge into this host's single global About.
            _recoveryTab = new TabPage(NavL3("File Recovery",
                "Khôi phục file", "文件恢复")) { Name = "recoveryTab" };
            _recoveryTab.Controls.Add(new FileRecoveryPanel());
            cleanup.Add(_recoveryTab);
            _cleanupFilesHostTab = CombineGroup(main, "cleanupFilesHostTab",
                NavL3("Cleanup & Files", "Dọn dẹp & Tệp", "清理与文件"),
                cleanup, secure);

            // Apps + Software/License + Portable Apps.
            List<TabPage> apps = new List<TabPage>();
            ClaimNavPage(apps, FindMainPage(main,
                new[] { "appsTab", "applicationsTab", "appTab" }, null, apps));
            if (softwareLicenseTab != null && softwareLicenseTab.Parent == main &&
                !apps.Contains(softwareLicenseTab)) apps.Add(softwareLicenseTab);
            if (portableAppsTab != null && portableAppsTab.Parent == main &&
                !apps.Contains(portableAppsTab)) apps.Add(portableAppsTab);
            _appsHostTab = CombineGroup(main, "appsHostTab",
                NavL3("Apps", "Ứng dụng", "应用"), apps, null);
        }

        TabPage CombineGroup(TabControl main, string hostName, string hostText,
            List<TabPage> pages, TabPage warningPage)
        {
            if (pages == null || pages.Count < 2) return null;

            int insertAt = int.MaxValue;
            foreach (TabPage page in pages)
                insertAt = Math.Min(insertAt, main.TabPages.IndexOf(page));
            TabPage wasSelected = main.SelectedTab;

            TabPage host = new TabPage(hostText) { Name = hostName };
            MoonTabs inner = PanelUi.Tabs(pages.ToArray());
            inner.Dock = DockStyle.Fill;

            if (warningPage != null)
            {
                // Secure Erase keeps a distinct, always-visible warning
                // strip above the inner tabs whenever it is selected;
                // its own page/code is untouched. The strip auto-sizes
                // and wraps, growing past its minimum height instead
                // of clipping long text at narrow widths.
                Palette palette = ThemeManager.Current;
                _secureEraseWarning = new Label
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    MinimumSize = new Size(0, Draw.SI(40)),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(Draw.SI(12), Draw.SI(6), Draw.SI(12), Draw.SI(6)),
                    Font = Typography.Get(9.5f, Typography.Weight.Semibold),
                    ForeColor = palette.Danger,
                    BackColor = palette.Layer2,
                    Text = SecureEraseWarningText(),
                    Visible = false
                };
                inner.SelectedIndexChanged += (s, e) =>
                    _secureEraseWarning.Visible = inner.SelectedTab == warningPage;
                host.Controls.Add(inner);
                host.Controls.Add(_secureEraseWarning);
            }
            else
            {
                host.Controls.Add(inner);
            }

            // Moving a TabPage into the inner strip removes it from
            // the main strip (and therefore from the sidebar, which
            // mirrors the main strip). Inner controls, handlers and
            // state move with the page object unchanged.
            main.TabPages.Insert(Math.Min(insertAt, main.TabPages.Count), host);
            if (wasSelected != null && pages.Contains(wasSelected))
            {
                inner.SelectedTab = wasSelected;
                main.SelectedTab = host;
            }
            else if (wasSelected != null && main.TabPages.Contains(wasSelected))
            {
                main.SelectedTab = wasSelected;
            }

            RegisterGroupDeepLinks(main, host, inner, pages);
            return host;
        }

        // Ctrl+K deep links: old entries may still name an inner
        // page; route them to host + inner page instead.
        static void RegisterGroupDeepLinks(TabControl main, TabPage host,
            MoonTabs inner, List<TabPage> pages)
        {
            foreach (TabPage page in pages)
            {
                TabPage captured = page;
                Action go = () =>
                {
                    inner.SelectedTab = captured;
                    main.SelectedTab = host;
                };
                CommandPaletteForm.RegisterDeepLink(captured.Name, go);
                CommandPaletteForm.RegisterDeepLink(captured.Text, go);

                string lowered = (captured.Name ?? string.Empty).ToLowerInvariant();
                string alias = null;
                if (lowered.Contains("secure")) alias = "secure erase";
                else if (lowered.Contains("portable")) alias = "portable apps";
                else if (lowered.Contains("software") || lowered.Contains("license"))
                    alias = "software license";
                else if (lowered.Contains("clean")) alias = "cleanup";
                else if (lowered.Contains("file") && lowered.Contains("handl"))
                    alias = "file handling";
                else if (lowered.Contains("recovery")) alias = "file recovery";
                if (alias != null)
                    CommandPaletteForm.RegisterDeepLink(alias, go);
            }
        }

        // Selects a workspace page whether it is top-level or nested
        // inside a combined host. Returns false only when the page is
        // not hosted anywhere.
        bool SelectWorkspacePage(TabPage page)
        {
            if (page == null) return false;
            TabControl parent = page.Parent as TabControl;
            if (parent == null || !parent.TabPages.Contains(page)) return false;
            parent.SelectedTab = page;
            if (!ReferenceEquals(parent, tabCollection))
            {
                TabPage host = parent.Parent as TabPage;
                if (host != null) return SelectWorkspacePage(host);
            }
            return parent.SelectedTab == page;
        }

        void RemoveWorkspacePage(TabPage page)
        {
            TabControl parent = page == null ? null : page.Parent as TabControl;
            if (parent != null && parent.TabPages.Contains(page))
                parent.TabPages.Remove(page);
        }

        // ---- network tools (lazy) ------------------------------------
        TabPage _networkToolsPage;

        void InitNetworkToolsUi()
        {
            // Inner page of the Toolbox subtab; labelled "Tools" so it
            // is not confused with the outer Toolbox subtab. Built on
            // first selection: constructing the toolbox during the
            // MainForm constructor hung startup at high DPI.
            _networkToolsPage = new TabPage(I18n.T("Tools"));
            _networkToolsPage.Name = "networkToolsPage";

            Label placeholder = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = I18n.T("Loading...")
            };
            _networkToolsPage.Controls.Add(placeholder);

            bool built = false;
            netTools.SelectedIndexChanged += (sender, e) =>
            {
                if (built || netTools.SelectedTab != _networkToolsPage) return;
                built = true;
                AppLog.Trace("NetworkToolsPanel lazy build start");
                try
                {
                    NetworkToolsPanel panel = new NetworkToolsPanel();
                    panel.NavigateRequested += target => ShowNetworkMonitorSubTab(target);
                    _networkToolsPage.Controls.Clear();
                    _networkToolsPage.Controls.Add(panel);
                    AppLog.Trace("NetworkToolsPanel lazy build ok");
                }
                catch (Exception ex)
                {
                    AppLog.Error("NetworkToolsPanel.LazyBuild", ex);
                    placeholder.Text = I18n.T("Could not load this tab. See logs.");
                }
            };
            netTools.TabPages.Add(_networkToolsPage);
            AppLog.Trace("InitNetworkToolsUi ok (lazy placeholder)");
        }

        // ---- Ctrl+K supplementary entries ----------------------------
        // Each entry jumps to its real host + sub-tab (File Recovery
        // -> Cleanup & Files; Disk Benchmark + Partitions -> Hardware
        // / Disk Health; RAM guidance -> Hardware / Diagnostics;
        // official link catalog -> Apps / Portable Apps).
        void AddSuppPaletteEntries(List<CommandPaletteEntry> entries)
        {
            if (_cleanupFilesHostTab != null && _recoveryTab != null)
                entries.Add(new CommandPaletteEntry
                {
                    Title = NavL3("File Recovery", "Khôi phục file", "文件恢复"),
                    Detail = NavL3("Cleanup & Files", "Dọn dẹp & Tệp", "清理与文件"),
                    Keywords = "file recovery recycle bin shadow copy previous versions restore deleted khoi phuc tep thung rac ban sao bong phien ban truoc",
                    Go = () => SelectWorkspacePage(_recoveryTab)
                });

            if (_diskHealthSubTab != null && _diskHealthPanel != null)
            {
                entries.Add(new CommandPaletteEntry
                {
                    Title = NavL3("Disk Benchmark", "Đo tốc độ ổ cứng", "磁盘基准测试"),
                    Detail = NavL3("Hardware / Disk Health", "Phần cứng / Sức khỏe ổ cứng", "硬件 / 磁盘健康"),
                    Keywords = "disk benchmark speed test sequential random 4k iops latency do toc do o cung hieu nang",
                    Go = () => { _diskHealthPanel.SelectSubTab(1); SelectWorkspacePage(_diskHealthSubTab); }
                });
                entries.Add(new CommandPaletteEntry
                {
                    Title = NavL3("Partition Viewer", "Xem phân vùng", "分区查看器"),
                    Detail = NavL3("Hardware / Disk Health", "Phần cứng / Sức khỏe ổ cứng", "硬件 / 磁盘健康"),
                    Keywords = "partition viewer gpt mbr efi msr recovery bitlocker phan vung xem phan vung",
                    Go = () => { _diskHealthPanel.SelectSubTab(2); SelectWorkspacePage(_diskHealthSubTab); }
                });
            }

            if (diagnosticsTab != null && _diagnosticsPanel != null)
                entries.Add(new CommandPaletteEntry
                {
                    Title = NavL3("RAM Test Guidance", "Hướng dẫn test RAM", "内存测试指南"),
                    Detail = NavL3("Hardware / Diagnostics", "Phần cứng / Chẩn đoán", "硬件 / 诊断"),
                    Keywords = "ram test memory diagnostic memtest86 memtest kiem tra ram bo nho",
                    Go = () => { _diagnosticsPanel.SelectRamGuidance(); SelectWorkspacePage(diagnosticsTab); }
                });

            if (_appsHostTab != null && portableAppsTab != null)
                entries.Add(new CommandPaletteEntry
                {
                    Title = NavL3("Official Link Catalog", "Danh mục link chính thức", "官方链接目录"),
                    Detail = NavL3("Apps / Portable Apps", "Ứng dụng / Portable Apps", "应用 / 便携应用"),
                    Keywords = "official links catalog rufus sumatrapdf notepad++ vlc everything cpu-z hwinfo malwarebytes eset macrium danh muc link chinh thuc tai phan mem",
                    Go = () => SelectWorkspacePage(portableAppsTab)
                });
        }

        // ---- string refresh ------------------------------------------
        void RefreshModernTabStrings()
        {
            // Each tab isolated: one refresh failure must never skip
            // the tabs after it.
            SafeInit("RefreshCleanerStrings", RefreshCleanerStrings);
            SafeInit("RefreshFileHandlesStrings", RefreshFileHandlesStrings);
            SafeInit("RefreshDiskActivityStrings", RefreshDiskActivityStrings);
            SafeInit("RefreshDnsStrings", RefreshDnsStrings);
            SafeInit("RefreshPingerStrings", RefreshPingerStrings);
            SafeInit("RefreshHostsStrings", RefreshHostsStrings);
            SafeInit("RefreshAppsStrings", RefreshAppsStrings);
            SafeInit("RefreshIntegratorStrings", RefreshIntegratorStrings);
            SafeInit("RefreshRegistryStrings", RefreshRegistryStrings);
            SafeInit("RefreshOptionsStrings", RefreshOptionsStrings);
            SafeInit("RefreshExecutionControlStrings", RefreshExecutionControlStrings);
        }

        void RetitleModernTab(TabPage page, string key)
        {
            if (page != null) SafeSetTabText(page, Translate(key));
        }

        void RetitleModernTabL3(TabPage page, string en, string vi, string zh)
        {
            if (page != null) SafeSetTabText(page, NavL3(en, vi, zh));
        }

        void RefreshExecutionControlStrings()
        {
            RetitleModernTab(overviewTab, "overviewTab");
            if (_overviewPanel != null) _overviewPanel.RefreshLanguage();
            RetitleModernTab(executionControlTab, "executionControlTab");
            RetitleModernTab(cisBenchmarkTab, "cisBenchmarkTab");
            RetitleModernTab(deviceDriverTab, "deviceDriverTab");
            // Monitor / History / Diagnostics / Alerts are subtabs of
            // combined hosts now; their host refreshers own the host
            // and subtab titles (guarded until the host is built).
            RefreshNetworkLanguage();
            RefreshHistoryRecoveryLanguage();
            RetitleModernTab(yaraScannerTab, "yaraScannerTab");
            RefreshHardwareLanguage();
            RefreshReportsAlertsLanguage();
            RetitleModernTabL3(_cleanupFilesHostTab, "Cleanup & Files", "Dọn dẹp & Tệp", "清理与文件");
            RetitleModernTabL3(_appsHostTab, "Apps", "Ứng dụng", "应用");
            if (_secureEraseWarning != null)
                _secureEraseWarning.Text = SecureEraseWarningText();
            RetitleModernTabL3(_recoveryTab, "File Recovery", "Khôi phục file", "文件恢复");
            RetitleModernTab(softwareLicenseTab, "softwareLicenseTab");
            RetitleModernTab(playbooksTab, "playbooksTab");
            RetitleModernTab(utilitiesTab, "utilitiesTab");
            RetitleModernTab(portableAppsTab, "portableAppsTab");
            if (_portableAppsPanel != null) _portableAppsPanel.RefreshLanguage();
        }
    }
}
