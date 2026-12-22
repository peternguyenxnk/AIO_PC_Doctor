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
        const string RuleName = "AIO_PC_Doctor IP Blacklist";
        static string L(string en, string vi) { return I18n.Pick(en, vi); }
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
            var title = new Label { AutoSize = true,
                Font = Typography.Get(14f, Typography.Weight.Display),
                Text = L("IP Blacklist Blocking", "Chặn IP danh sách đen") };
            _toggle.AutoSize = true;
            _toggle.Text = L("Enable IP blacklist (Windows Firewall)", "Bật chặn IP (Windows Firewall)");
            var update = new Button { AutoSize = true,
                Text = L("Update lists online", "Cập nhật danh sách online") };
            update.Click += async (s, e) => await UpdateAsync();
            var apply = new Button { AutoSize = true,
                Text = L("Apply / Remove", "Áp dụng / Gỡ") };
            apply.Click += (s, e) => Apply();
            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            top.Controls.AddRange(new Control[] { _toggle, update, apply });
            _sources.Multiline = true; _sources.Dock = DockStyle.Fill;
            _sources.ScrollBars = ScrollBars.Vertical;
            _sources.Font = Typography.Get(10f, Typography.Weight.Regular);
            _sources.Text = File.Exists(SourcesFile)
                ? File.ReadAllText(SourcesFile)
                : string.Join("\r\n", DefaultSources);
            _customSource.Dock = DockStyle.Fill;
            var addSource = new Button { AutoSize = true,
                Text = L("Add my source URL", "Thêm nguồn của tôi") };
            addSource.Click += (s, e) =>
            {
                string u = _customSource.Text.Trim();
                if (u.StartsWith("http://") || u.StartsWith("https://"))
                {
                    _sources.AppendText("\r\n# Custom source\r\n" + u);
                    _customSource.Clear();
                    SaveSources();
                }
                else _status.Text = L("Enter a valid http(s) URL.", "Nhập URL http(s) hợp lệ.");
            };
            var addRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            addRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            addRow.Controls.Add(_customSource, 0, 0);
            addRow.Controls.Add(addSource, 1, 0);
            _status.AutoSize = true;
            var hint = new Label { AutoSize = true, MaximumSize = new System.Drawing.Size(Draw.SI(960), 0),
                Text = L("Sources above are exactly what gets downloaded (lines starting with # are comments). Add your own source URL, edit or delete lines, then Update. Applying creates Windows Firewall block rules and needs administrator rights. Toggle off + Apply removes only AIO rules.",
                         "Các nguồn trên là đúng những gì sẽ tải (dòng # là ghi chú). Thêm URL nguồn riêng, sửa/xóa dòng, rồi Cập nhật. Áp dụng tạo rule chặn Windows Firewall, cần quyền quản trị. Tắt + Áp dụng chỉ gỡ rule AIO.") };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            bottom.Controls.AddRange(new Control[] { hint, _status });
            root.Controls.Add(title, 0, 0);
            root.Controls.Add(top, 0, 1);
            root.Controls.Add(_sources, 0, 2);
            root.Controls.Add(addRow, 0, 3);
            root.Controls.Add(bottom, 0, 4);
            Controls.Add(root);
            _status.Text = L("Cached IPs: ", "IP trong cache: ") +
                (File.Exists(CacheFile) ? File.ReadAllLines(CacheFile).Length.ToString("N0") : "0");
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
            _status.Text = L("Updated. Cached IPs: ", "Đã cập nhật. IP trong cache: ") + ips.Count.ToString("N0");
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
                    _status.Text = L("IP blacklist removed.", "Đã gỡ chặn IP.");
                    return;
                }
                if (!File.Exists(CacheFile))
                {
                    _status.Text = L("Update lists online first.", "Cập nhật danh sách online trước.");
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
                _status.Text = L("Blocked IPs applied: ", "Đã áp dụng chặn IP: ") + added.ToString("N0");
            }
            catch (Exception ex) { _status.Text = ex.Message; }
        }

        public void ApplyTheme(Palette palette) { PanelUi.ApplyTheme(this, palette); }
internal void RefreshLanguage() { Invalidate(); }
    }
}