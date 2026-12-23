using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>IP blacklist blocking (owner 2026-12-22): download
    /// IP/CIDR lists from shown sources, user can add own source
    /// URLs, apply as Windows Firewall block rules (admin needed),
    /// remove cleanly. Sources are always visible in the UI.</summary>
    public sealed class IpBlockPanel : UserControl, IThemeable {
        readonly TextBox _sources = new TextBox();
        readonly TextBox _customSource = new TextBox();
        readonly Label _status = new Label();
        readonly CheckBox _toggle = new CheckBox();
        readonly Label _title = new Label();
        readonly Label _hint = new Label();
        readonly Button _update = new Button();
        readonly Button _apply = new Button();
        readonly Button _addSource = new Button();
        readonly ToolTip _tips = new ToolTip();
        const string RuleName = "AIO_PC_Doctor IP Blacklist";
        // EN/VI/zh-Hans at display/refresh time, never frozen.
        static string L(string en, string vi, string zh)
        { return AboutContent.Pick(en, vi, zh); }
        static string CacheFile {
            get {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AIO_PC_Doctor", "ipblock");
                Directory.CreateDirectory(d);
                return Path.Combine(d, "ips.txt");
            }
        }
        static string SourcesFile {
            get { return Path.Combine(Path.GetDirectoryName(CacheFile), "sources.txt"); }
        }
        static readonly string[] DefaultSources = {
            "# FireHOL level1 (aggregated known-bad IPs)",
            "https://raw.githubusercontent.com/firehol/blocklist-ipsets/master/firehol_level1.netset",
            "# Spamhaus DROP (hijacked/criminal netblocks)",
            "https://www.spamhaus.org/drop/drop.txt",
            "# Emerging Threats compromised IPs",
            "https://rules.emergingthreats.net/blockrules/compromised-ips.txt",
        };

        public IpBlockPanel()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(Draw.SI(20));
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _title.AutoSize = true;
            _title.Font = Typography.Get(14f, Typography.Weight.Display);
            _toggle.AutoSize = true;
            _update.AutoSize = true;
            _update.Click += async (s, e) => await UpdateAsync();
            _apply.AutoSize = true;
            _apply.Click += (s, e) => Apply();
            var title = _title;
            var update = _update;
            var apply = _apply;
            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            top.Controls.AddRange(new Control[] { _toggle, update, apply });
            _sources.Multiline = true; _sources.Dock = DockStyle.Fill;
            _sources.ScrollBars = ScrollBars.Vertical;
            _sources.Font = Typography.Get(10f, Typography.Weight.Regular);
            _sources.Text = File.Exists(SourcesFile)
                ? File.ReadAllText(SourcesFile)
                : string.Join("\r\n", DefaultSources);
            _customSource.Dock = DockStyle.Fill;
            _addSource.AutoSize = true;
            var addSource = _addSource;
            addSource.Click += (s, e) =>
            {
                string u = _customSource.Text.Trim();
                if (u.StartsWith("http://") || u.StartsWith("https://"))
                {
                    _sources.AppendText("\r\n# " + L("Custom source", "Nguồn tùy chỉnh", "自定义来源") + "\r\n" + u);
                    _customSource.Clear();
                    SaveSources();
                }
                else _status.Text = L("Enter a valid http(s) URL.", "Nhập URL http(s) hợp lệ.", "请输入有效的 http(s) URL。");
            };
            var addRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            addRow.Controls.Add(_customSource, 0, 0);
            addRow.Controls.Add(addSource, 1, 0);
            _status.AutoSize = true;
            _hint.AutoSize = true;
            _hint.MaximumSize = new System.Drawing.Size(Draw.SI(960), 0);
            var hint = _hint;
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            bottom.Controls.AddRange(new Control[] { hint, _status });
            root.Controls.Add(title, 0, 0);
            root.Controls.Add(top, 0, 1);
            root.Controls.Add(_sources, 0, 2);
            root.Controls.Add(addRow, 0, 3);
            root.Controls.Add(bottom, 0, 4);
            Controls.Add(root);
            RefreshLanguage();
            _status.Text = CachedStatus();
        }

        void SaveSources() { File.WriteAllText(SourcesFile, _sources.Text); }

        async Task UpdateAsync()
        {
            SaveSources();
            var ips = new HashSet<string>();
            foreach (string raw in _sources.Lines)
            {
                string url = raw.Trim();
                if (!url.StartsWith("http")) continue;
                try
                {
                    using (var wc = new WebClient())
                    {
                        string text = await wc.DownloadStringTaskAsync(url);
                        foreach (string line in text.Split('\n'))
                        {
                            string t = line.Trim().Split(';')[0].Trim();
                            IPAddress ip;
                            string addr = t.Split('/')[0];
                            if (IPAddress.TryParse(addr, out ip) && t.Contains("."))
                                ips.Add(t);
                        }
                    }
                }
                catch (Exception ex) { _status.Text = url + ": " + ex.Message; }
            }
            File.WriteAllLines(CacheFile, new List<string>(ips).ToArray());
            _status.Text = L("Updated. Cached IPs: ", "Đã cập nhật. IP trong cache: ", "已更新。缓存 IP：") + ips.Count.ToString("N0");
        }

        static string RunNetsh(string args)
        {
            var psi = new ProcessStartInfo("netsh", args) {
                CreateNoWindow = true, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true };
            using (var p = Process.Start(psi))
            {
                string outText = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit(60000);
                return outText.Trim();
            }
        }

        void Apply()
        {
            try
            {
                RunNetsh("advfirewall firewall delete rule name=\"" + RuleName + "\"");
                if (!_toggle.Checked)
                {
                    _status.Text = L("IP blacklist removed.", "Đã gỡ chặn IP.", "已移除 IP 黑名单。");
                    return;
                }
                if (!File.Exists(CacheFile))
                {
                    _status.Text = L("Update lists online first.", "Cập nhật danh sách online trước.", "请先在线更新列表。");
                    return;
                }
                string[] ips = File.ReadAllLines(CacheFile);
                // netsh accepts comma lists; chunk to stay within limits.
                int chunk = 400, added = 0;
                for (int i = 0; i < ips.Length; i += chunk)
                {
                    int n = Math.Min(chunk, ips.Length - i);
                    string list = string.Join(",", ips, i, n);
                    string r = RunNetsh("advfirewall firewall add rule name=\"" + RuleName +
                        "\" dir=in action=block remoteip=" + list);
                    if (r.IndexOf("Ok", StringComparison.OrdinalIgnoreCase) >= 0) added += n;
                    else { _status.Text = r; return; }
                }
                _status.Text = L("Blocked IPs applied: ", "Đã áp dụng chặn IP: ", "已应用阻止的 IP：") + added.ToString("N0");
            }
            catch (Exception ex) { _status.Text = ex.Message; }
        }

        string CachedStatus()
        {
            return L("Cached IPs: ", "IP trong cache: ", "缓存 IP：") +
                (File.Exists(CacheFile) ? File.ReadAllLines(CacheFile).Length.ToString("N0") : "0");
        }

        public void ApplyTheme(Palette palette) { PanelUi.ApplyTheme(this, palette); }

        // Re-set every static label + tooltip in the current
        // EN/VI/zh-Hans; Invalidate alone left construction language.
        internal void RefreshLanguage()
        {
            _title.Text = L("IP Blacklist Blocking", "Chặn IP danh sách đen", "IP 黑名单阻止");
            _toggle.Text = L("Enable IP blacklist (Windows Firewall)",
                "Bật chặn IP (Windows Firewall)", "启用 IP 黑名单（Windows 防火墙）");
            _update.Text = L("Update lists online", "Cập nhật danh sách online", "在线更新列表");
            _apply.Text = L("Apply / Remove", "Áp dụng / Gỡ", "应用 / 移除");
            _addSource.Text = L("Add my source URL", "Thêm nguồn của tôi", "添加我的来源 URL");
            _hint.Text = L(
                "Sources above are exactly what gets downloaded (lines starting with # are comments). Add your own source URL, edit or delete lines, then Update. Applying creates Windows Firewall block rules and needs administrator rights. Toggle off + Apply removes only AIO rules.",
                "Các nguồn trên là đúng những gì sẽ tải (dòng # là ghi chú). Thêm URL nguồn riêng, sửa/xóa dòng, rồi Cập nhật. Áp dụng tạo rule chặn Windows Firewall, cần quyền quản trị. Tắt + Áp dụng chỉ gỡ rule AIO.",
                "上方来源正是将要下载的内容（# 开头为注释）。添加自己的来源 URL，编辑或删除行，然后更新。应用会创建 Windows 防火墙阻止规则，需要管理员权限。关闭开关 + 应用只移除 AIO 规则。");
            _tips.SetToolTip(_toggle, L(
                "When ON and applied, cached IPs are blocked inbound by Windows Firewall.",
                "Khi BẬT và áp dụng, IP trong cache bị Windows Firewall chặn chiều vào.",
                "开启并应用后，缓存 IP 将被 Windows 防火墙阻止入站。"));
            _tips.SetToolTip(_update, L(
                "Downloads every source URL above and caches the IP/CIDR list. Changes nothing by itself.",
                "Tải mọi URL nguồn phía trên và lưu cache danh sách IP/CIDR. Tự nó không thay đổi gì.",
                "下载上方每个来源 URL 并缓存 IP/CIDR 列表。本身不改变任何设置。"));
            _tips.SetToolTip(_apply, L(
                "Creates or removes only the AIO_PC_Doctor IP Blacklist firewall rules. Needs administrator rights.",
                "Chỉ tạo hoặc gỡ rule firewall AIO_PC_Doctor IP Blacklist. Cần quyền quản trị.",
                "仅创建或移除 AIO_PC_Doctor IP 黑名单防火墙规则。需要管理员权限。"));
            _tips.SetToolTip(_addSource, L(
                "Appends your http(s) source URL to the list above.",
                "Thêm URL nguồn http(s) của bạn vào danh sách phía trên.",
                "将你的 http(s) 来源 URL 添加到上方列表。"));
            Invalidate();
        }
    }
}