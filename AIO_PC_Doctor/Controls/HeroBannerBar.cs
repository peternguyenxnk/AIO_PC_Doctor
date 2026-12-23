using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Modern contextual Hero Banner with subtle accent gradient and interactive
    /// Sub-Tab pills for grouped SidebarNav.NavHub workspaces.
    /// Hidden automatically on Overview so OverviewPanel preserves its original 6-section layout.
    /// </summary>
    public sealed class HeroBannerBar : Control, IThemeable {
        TabControl _tabs;
        SidebarNav.NavHub _hub;
        TabPage _activePage;
        int _hoverPill = -1;
        readonly List<TabPage> _livePages = new List<TabPage>();
        readonly List<Rectangle> _pillRects = new List<Rectangle>();
        Control _rightAccessory;

        public event Action<TabPage> SubTabSelected;

        static bool IsVn
        {
            get { return OptionsHelper.CurrentOptions != null && OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN; }
        }

        public HeroBannerBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            Dock = DockStyle.Top;
            Height = Draw.SI(88);
        }

        public void Attach(TabControl tabs)
        {
            _tabs = tabs;
        }

        public void SetRightAccessory(Control control)
        {
            if (_rightAccessory != null && _rightAccessory != control)
                Controls.Remove(_rightAccessory);
            _rightAccessory = control;
            if (_rightAccessory != null && !Controls.Contains(_rightAccessory))
                Controls.Add(_rightAccessory);
            LayoutAccessory();
        }

        public void SetContext(SidebarNav.NavHub hub, TabPage activePage)
        {
            _hub = hub;
            _activePage = activePage;
            _hoverPill = -1;
            _livePages.Clear();
            if (_hub != null && _tabs != null)
            {
                foreach (TabPage p in _hub.Pages)
                {
                    if (p != null && _tabs.TabPages.Contains(p))
                        _livePages.Add(p);
                }
            }

            bool hasSubTabs = _livePages.Count > 1;
            // Single-page hubs (Overview) have their own header;
            // reserving hero height left a tall empty band pushing
            // main content down (owner screenshot 2026-12-22).
            int targetHeight = hasSubTabs ? Draw.SI(128) : 0;
            Visible = hasSubTabs;
            if (Height != targetHeight) Height = targetHeight;

            ComputePillRects();
            LayoutAccessory();
            Invalidate();
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = palette.WindowBg;
            ForeColor = palette.TextPrimary;
            Invalidate();
        }

        // Language switch: pill labels change length, so the rects
        // measured for the previous language must be recomputed
        // (Invalidate alone kept stale widths and clipped VI/zh).
        public void RefreshLanguage()
        {
            ComputePillRects();
            LayoutAccessory();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ComputePillRects();
            LayoutAccessory();
            Invalidate();
        }

        void LayoutAccessory()
        {
            if (_rightAccessory == null || _rightAccessory.IsDisposed) return;
            int marginX = Draw.SI(20);
            int marginTop = Draw.SI(12);
            int cardRight = Width - marginX;
            int w = Math.Min(Draw.SI(220), Math.Max(Draw.SI(120), Width / 4));
            _rightAccessory.Width = w;
            int x = Math.Max(marginX + Draw.SI(260), cardRight - w - Draw.SI(18));
            int y = marginTop + Draw.SI(20);
            _rightAccessory.Location = new Point(x, y);
        }

        void ComputePillRects()
        {
            _pillRects.Clear();
            if (_livePages.Count <= 1 || Width <= 0) return;

            int marginX = Draw.SI(20);
            int padX = Draw.SI(16);
            int x = marginX + padX;
            int y = Draw.SI(12) + Draw.SI(72);
            int pillH = Draw.SI(28);
            int gap = Draw.SI(8);
            int maxRight = Width - marginX - padX;
            Font pillFont = Typography.Get(9.5f, Typography.Weight.Semibold);

            foreach (TabPage p in _livePages)
            {
                string label = GetSubTabLabel(p);
                Size measured = TextRenderer.MeasureText(label, pillFont);
                int pillW = Math.Max(Draw.SI(72), measured.Width + Draw.SI(22));
                if (x + pillW > maxRight && x > marginX + padX)
                {
                    // Keep single clean row; clamp width if window is narrow
                    pillW = Math.Max(Draw.SI(56), maxRight - x);
                }
                _pillRects.Add(new Rectangle(x, y, pillW, pillH));
                x += pillW + gap;
            }
        }

        static string GetSubTabLabel(TabPage p)
        {
            if (p == null) return string.Empty;
            // EN / VI / zh-Hans (owner priority 2026-12-22).
            string en, vi, zh;
            switch (p.Name)
            {
                case "universalTab": en="General"; vi="Chung"; zh="通用"; break;
                case "advancedTab": en="Advanced"; vi="Nâng cao"; zh="高级"; break;
                case "integratorTab": en="Shell & Fonts"; vi="Shell & Phông chữ"; zh="Shell 与字体"; break;
                case "fileHandlesTab": en="File Unlocker"; vi="Mở khóa tệp"; zh="文件解锁"; break;
                case "appsTab": en="App Installer"; vi="Cài ứng dụng"; zh="应用安装"; break;
                case "appsHostTab": en="Apps, Portable & License"; vi="Cài đặt, Portable & Bản quyền"; zh="应用、便携与许可"; break;
                case "portableAppsTab": en="Portable Apps"; vi="Ứng dụng Portable"; zh="便携应用"; break;
                case "modernAppsTab": en="UWP, Startup & Autoruns"; vi="UWP, Startup & Autoruns"; zh="UWP、启动与自启"; break;
                case "cleanupFilesHostTab": en="Cleanup, Unlocker & Recovery"; vi="Dọn dẹp, Mở khóa & Khôi phục tệp"; zh="清理、解锁与恢复"; break;
                case "diagnosticsTab": en="Diagnostics & Useful Commands"; vi="Chẩn đoán & Lệnh sự cố"; zh="诊断与实用命令"; break;
                case "registryFixerTab": en="Registry Fixes"; vi="Sửa Registry"; zh="注册表修复"; break;
                case "urlFilterTab": en="URL Filtering"; vi="Lọc URL"; zh="URL 过滤"; break;
                case "ipBlockTab": en="IP Blacklist"; vi="Chặn IP"; zh="IP 黑名单"; break;
                case "softwareLicenseTab": en="Software & License"; vi="Phần mềm & Giấy phép"; zh="软件与许可证"; break;
                case "restoreUndoTab": en="History & Recovery"; vi="Khôi phục & Lịch sử"; zh="恢复与历史"; break;
                case "dashboardTab": en="System & Scan History"; vi="Lịch sử hệ thống & quét"; zh="系统与扫描历史"; break;
                case "cisBenchmarkTab": en="CIS Benchmark"; vi="CIS Benchmark"; zh="CIS 基准"; break;
                case "executionControlTab": en="Execution Control"; vi="Kiểm soát thực thi"; zh="执行控制"; break;
                case "browserAccountTab": en="Browser & Account Security"; vi="Bảo mật trình duyệt & tài khoản"; zh="浏览器与账户安全"; break;
                case "yaraScannerTab": en="YARA Scanner"; vi="Quét YARA"; zh="YARA 扫描"; break;
                case "secureEraseTab": en="Secure Erase"; vi="Xóa an toàn"; zh="安全擦除"; break;
                case "pingerTab": en="Network Toolbox"; vi="Hộp công cụ mạng"; zh="网络工具箱"; break;
                case "networkMonitorTab": en="Network Monitor"; vi="Giám sát mạng"; zh="网络监视器"; break;
                case "indiciumTab": en="Hardware"; vi="Phần cứng"; zh="硬件"; break;
                case "deviceDriverTab": en="Devices & Drivers"; vi="Thiết bị & Driver"; zh="设备与驱动程序"; break;
                case "diskActivityTab": en="Disk Activity"; vi="Hoạt động ổ đĩa"; zh="磁盘活动"; break;
                case "cleanerTab": en="Cleaner"; vi="Dọn dẹp"; zh="垃圾清理"; break;
                case "utilitiesTab": en="Utilities"; vi="Tiện ích"; zh="实用工具"; break;
                case "fastFileSearchPage": en="File Search"; vi="Tìm file"; zh="文件搜索"; break;
                case "applicationConfigTab": en="Reports & Dispatch"; vi="Báo cáo & Gửi đi"; zh="报告与分发"; break;
                case "alertsAuditTab": en="Alerts & Audit"; vi="Cảnh báo & Kiểm toán"; zh="警报与审计"; break;
                case "cloudTab": en="Cloud Readiness"; vi="Sẵn sàng Cloud"; zh="云就绪"; break;
                case "optionsTab": en="Settings"; vi="Cài đặt"; zh="设置"; break;
                case "overviewTab": en="Overview"; vi="Tổng quan"; zh="总览"; break;
                case "playbooksTab": en="Playbooks"; vi="Kịch bản IT"; zh="剧本"; break;
                default: return p.Text ?? p.Name;
            }
            LanguageCode lang = OptionsHelper.CurrentOptions != null
                ? OptionsHelper.CurrentOptions.LanguageCode : LanguageCode.EN;
            if (lang == LanguageCode.VN) return vi;
            if (lang == LanguageCode.CN) return zh;
            return en;
        }

        int HitTestPill(Point pt)
        {
            for (int i = 0; i < _pillRects.Count; i++)
                if (_pillRects[i].Contains(pt)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTestPill(e.Location);
            if (hit != _hoverPill)
            {
                _hoverPill = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverPill != -1)
            {
                _hoverPill = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTestPill(e.Location);
            if (hit >= 0 && hit < _livePages.Count)
            {
                TabPage target = _livePages[hit];
                if (_tabs != null && _tabs.TabPages.Contains(target))
                    PanelUi.TrySelectTab(_tabs, target, "hero-pill");
                SubTabSelected?.Invoke(target);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(p.WindowBg);

            if (_hub == null) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            int marginX = Draw.SI(20);
            int marginTop = Draw.SI(10);
            int marginBottom = Draw.SI(6);
            RectangleF card = new RectangleF(marginX, marginTop, Math.Max(40, Width - marginX * 2 - 1), Math.Max(36, Height - marginTop - marginBottom - 1));

            Color accentColor = p.IsDark ? p.ToggleOnText : p.ToggleOn;
            Color gradStart = p.IsDark ? Color.FromArgb(18, 35, 58) : p.Selection;
            Color gradEnd = p.Layer1;
            Color borderColor = ColorMath.Blend(accentColor, p.Stroke, p.IsDark ? 0.65 : 0.72);

            using (GraphicsPath path = Draw.RoundedRect(card, Draw.S(12)))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(card, gradStart, gradEnd, 15f))
                    g.FillPath(bg, path);
                using (Pen pen = new Pen(borderColor, 1f))
                    g.DrawPath(pen, path);
            }

            // Icon box
            int iconBoxSize = Draw.SI(42);
            int ix = (int)card.X + Draw.SI(16);
            int iy = (int)card.Y + Draw.SI(13);
            RectangleF iconBox = new RectangleF(ix, iy, iconBoxSize, iconBoxSize);
            using (GraphicsPath ip = Draw.RoundedRect(iconBox, Draw.S(10)))
            using (SolidBrush ib = new SolidBrush(p.ToggleOn))
                g.FillPath(ib, ip);

            int glyphSize = Draw.SI(20);
            Rectangle glyphRect = new Rectangle(
                ix + (iconBoxSize - glyphSize) / 2,
                iy + (iconBoxSize - glyphSize) / 2,
                glyphSize, glyphSize);
            SidebarNav.PaintGlyph(g, _hub.Icon, glyphRect, p.ToggleOnKnob);

            // Text block (Group kicker + Title + Description)
            int tx = ix + iconBoxSize + Draw.SI(14);
            int rightReserve = (_rightAccessory != null && _rightAccessory.Visible) ? (_rightAccessory.Width + Draw.SI(32)) : Draw.SI(18);
            int tw = Math.Max(80, (int)card.Right - tx - rightReserve);

            bool vn = IsVn;
            Font kickerFont = Typography.GetMono(8f, FontStyle.Bold);
            Font titleFont = Typography.Get(15f, Typography.Weight.Display);
            Font descFont = Typography.Get(9.5f, Typography.Weight.Regular);

            TextRenderer.DrawText(g, _hub.GroupLabel(vn).ToUpperInvariant(), kickerFont,
                new Rectangle(tx, iy - Draw.SI(2), tw, Draw.SI(14)), accentColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, _hub.TitleLabel(vn), titleFont,
                new Rectangle(tx, iy + Draw.SI(11), tw, Draw.SI(24)), p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string desc = _hub.DescLabel(vn);
            if (!string.IsNullOrEmpty(desc))
            {
                TextRenderer.DrawText(g, desc, descFont,
                    new Rectangle(tx, iy + Draw.SI(35), tw, Draw.SI(18)), p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // Sub-tab pill bar inside bottom of Hero Banner
            if (_livePages.Count > 1 && _pillRects.Count == _livePages.Count)
            {
                // Below the description rect (bottom = card.Y+66) and
                // above the pill row (top = 84): at +62 the line struck
                // through the description text (owner screenshot).
                int divY = (int)card.Y + Draw.SI(70);
                using (Pen sep = new Pen(borderColor, 1f))
                    g.DrawLine(sep, card.X + Draw.SI(16), divY, card.Right - Draw.SI(16), divY);

                Font pillFont = Typography.Get(9.5f, Typography.Weight.Semibold);
                for (int i = 0; i < _livePages.Count; i++)
                {
                    TabPage page = _livePages[i];
                    Rectangle pr = _pillRects[i];
                    bool active = page == _activePage;
                    bool hover = i == _hoverPill;

                    Color fill = active ? p.ToggleOn : (hover ? p.Layer1Hover : p.Layer1);
                    Color stroke = active ? accentColor : (hover ? p.StrokeStrong : p.Stroke);
                    Color fg = active ? p.ToggleOnKnob : (hover ? p.TextPrimary : p.TextSecondary);

                    using (GraphicsPath pp = Draw.RoundedRect(new RectangleF(pr.X, pr.Y, pr.Width - 1, pr.Height - 1), Draw.S(7)))
                    {
                        using (SolidBrush pb = new SolidBrush(fill)) g.FillPath(pb, pp);
                        using (Pen ppen = new Pen(stroke, 1f)) g.DrawPath(ppen, pp);
                    }

                    TextRenderer.DrawText(g, GetSubTabLabel(page), pillFont, pr, fg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
