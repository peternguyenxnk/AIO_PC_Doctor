using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>URL filtering (owner 2026-12-22): domain blocklist via
    /// a clearly marked section in the Windows hosts file. Toggle on
    /// writes the section, toggle off removes only that section.
    /// Hosts editing needs administrator rights; failures are shown,
    /// never silent. This blocks by hostname for all apps, it is not
    /// a firewall and cannot bypass company proxy filtering.</summary>
    public sealed class UrlFilterPanel : UserControl, IThemeable {
        const string StartMark = "# AIO_PC_Doctor URL Filter START";
        const string EndMark = "# AIO_PC_Doctor URL Filter END";
        readonly TextBox _domains = new TextBox();
        readonly Label _status = new Label();
        readonly CheckBox _toggle = new CheckBox();
        bool _loading;
        sealed class Category {
            internal string Id, En, Vi, Url;
            internal CheckBox Box;
            internal Label Count;
        }
        readonly Category[] _cats = {
            new Category { Id="gambling", En="Gambling", Vi="Cờ bạc",
                Url="https://raw.githubusercontent.com/StevenBlack/hosts/master/alternates/gambling/hosts" },
            new Category { Id="adult", En="Adult / Sex", Vi="Web sex",
                Url="https://raw.githubusercontent.com/StevenBlack/hosts/master/alternates/porn/hosts" },
            new Category { Id="malware", En="Malware & Phishing", Vi="Web đen / độc hại",
                Url="https://urlhaus.abuse.ch/downloads/hostfile/" },
            new Category { Id="social", En="Social Media", Vi="Mạng xã hội",
                Url="https://raw.githubusercontent.com/StevenBlack/hosts/master/alternates/social/hosts" },
            new Category { Id="ads", En="Ads & Tracking", Vi="Quảng cáo & theo dõi",
                Url="https://raw.githubusercontent.com/StevenBlack/hosts/master/hosts" },
            new Category { Id="mining", En="Crypto Mining", Vi="Đào coin",
                Url="https://raw.githubusercontent.com/hoshsadiq/adblock-nocoin-list/master/hosts.txt" },
            new Category { Id="fakenews", En="Fake News", Vi="Tin giả",
                Url="https://raw.githubusercontent.com/StevenBlack/hosts/master/alternates/fakenews/hosts" },
        };
        static string CacheDir {
            get {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AIO_PC_Doctor", "urlfilter");
                Directory.CreateDirectory(d);
                return d;
            }
        }
        string CacheFile(Category c) { return Path.Combine(CacheDir, c.Id + ".txt"); }
        int CachedCount(Category c) {
            try { return File.Exists(CacheFile(c)) ? File.ReadAllLines(CacheFile(c)).Length : 0; }
            catch { return 0; }
        }

        static string HostsPath {
            get {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "drivers\\etc\\hosts");
            }
        }

        static string L(string en, string vi) { return I18n.Pick(en, vi); }

        public UrlFilterPanel()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(Draw.SI(20));
            var root = new TableLayoutPanel {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var title = new Label {
                AutoSize = true,
                Font = Typography.Get(14f, Typography.Weight.Display),
                Text = L("URL Filtering", "Lọc URL")
            };
            _toggle.AutoSize = true;
            _toggle.Text = L("Enable URL filtering (hosts blocklist)",
                             "Bật lọc URL (danh sách chặn hosts)");
            _toggle.CheckedChanged += (s, e) => { if (!_loading) Apply(); };

            _domains.Multiline = true;
            _domains.Dock = DockStyle.Fill;
            _domains.ScrollBars = ScrollBars.Vertical;
            _domains.Font = Typography.Get(10f, Typography.Weight.Regular);

            _status.AutoSize = true;
            var hint = new Label {
                AutoSize = true,
                Text = L("One domain per line, e.g. example.com. Saving needs administrator rights. " +
                         "Toggle off removes only the AIO section from hosts.",
                         "Mỗi dòng một domain, vd example.com. Lưu cần quyền quản trị. " +
                         "Tắt sẽ chỉ xóa phần AIO khỏi hosts.")
            };
            var save = new Button {
                AutoSize = true,
                Text = L("Save list", "Lưu danh sách")
            };
            save.Click += (s, e) => Apply();

            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            top.Controls.AddRange(new Control[] { _toggle, save });
            var update = new Button { AutoSize = true,
                Text = L("Update lists online", "Cập nhật danh sách online") };
            update.Click += async (s2, e2) => await UpdateListsAsync();
            top.Controls.Add(update);
            foreach (Category c in _cats)
            {
                // Modern card toggle: large button-style checkbox,
                // red when blocking, clear state in text.
                c.Box = new CheckBox { AutoSize = false,
                    Appearance = Appearance.Button,
                    TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                    Width = Draw.SI(220), Height = Draw.SI(64),
                    Font = Typography.Get(11f, Typography.Weight.Display),
                    Text = L(c.En, c.Vi),
                    Margin = new Padding(Draw.SI(8)) };
                Category cat = c;
                c.Box.CheckedChanged += (s3, e3) => {
                    cat.Box.Text = L(cat.En, cat.Vi) + (cat.Box.Checked
                        ? L("\nBLOCKING", "\nĐANG CHẶN")
                        : L("\nNot blocking", "\nKhông chặn"));
                    cat.Box.BackColor = cat.Box.Checked
                        ? System.Drawing.Color.FromArgb(138, 51, 36)
                        : System.Drawing.Color.Transparent;
                    cat.Box.ForeColor = cat.Box.Checked
                        ? System.Drawing.Color.White
                        : System.Drawing.Color.Empty;
                };
                c.Count = new Label { AutoSize = true,
                    Font = Typography.Get(12f, Typography.Weight.Display),
                    Text = CachedCount(c).ToString("N0"),
                    Margin = new Padding(0, Draw.SI(24), Draw.SI(12), 0) };
                top.Controls.Add(c.Box);
                top.Controls.Add(c.Count);
            }
            root.Controls.Add(title, 0, 0);
            root.Controls.Add(top, 0, 1);
            root.Controls.Add(_domains, 0, 2);
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            bottom.Controls.AddRange(new Control[] { hint, _status });
            root.Controls.Add(bottom, 0, 3);
            Controls.Add(root);
            LoadState();
        }

        void LoadState()
        {
            _loading = true;
            try
            {
                string text = File.Exists(HostsPath) ? File.ReadAllText(HostsPath) : string.Empty;
                int a = text.IndexOf(StartMark, StringComparison.Ordinal);
                int b = text.IndexOf(EndMark, StringComparison.Ordinal);
                _toggle.Checked = a >= 0 && b > a;
                if (_toggle.Checked)
                {
                    var lines = new List<string>();
                    foreach (string line in text.Substring(a, b - a).Split('\n'))
                    {
                        string t = line.Trim();
                        if (t.StartsWith("0.0.0.0 "))
                            lines.Add(t.Substring(8).Trim());
                    }
                    _domains.Text = string.Join("\r\n", lines.ToArray());
                }
                _status.Text = _toggle.Checked
                    ? L("Status: ON", "Trạng thái: BẬT")
                    : L("Status: OFF", "Trạng thái: TẮT");
            }
            catch (Exception ex)
            {
                _status.Text = ex.Message;
            }
            finally { _loading = false; }
        }

        void Apply()
        {
            try
            {
                string text = File.Exists(HostsPath) ? File.ReadAllText(HostsPath) : string.Empty;
                int a = text.IndexOf(StartMark, StringComparison.Ordinal);
                int b = text.IndexOf(EndMark, StringComparison.Ordinal);
                if (a >= 0 && b > a)
                    text = text.Remove(a, b - a + EndMark.Length).TrimEnd() + "\r\n";
                if (_toggle.Checked)
                {
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine(StartMark);
                    foreach (string raw in _domains.Lines)
                    {
                        string d = raw.Trim().ToLowerInvariant()
                            .Replace("https://", "").Replace("http://", "")
                            .Split('/')[0];
                        if (d.Length > 3 && d.Contains(".") && !d.Contains(" "))
                            sb.AppendLine("0.0.0.0 " + d);
                    }
                    var seen = new HashSet<string>();
                    foreach (Category c in _cats)
                    {
                        if (c.Box == null || !c.Box.Checked) continue;
                        string f = CacheFile(c);
                        if (!File.Exists(f)) continue;
                        foreach (string d in File.ReadAllLines(f))
                            if (seen.Add(d)) sb.AppendLine("0.0.0.0 " + d);
                    }
                    sb.AppendLine(EndMark);
                    text = text.TrimEnd() + "\r\n" + sb.ToString();
                }
                File.WriteAllText(HostsPath, text);
                LoadState();
            }
            catch (UnauthorizedAccessException)
            {
                _status.Text = L("Administrator rights required: run AIO_PC_Doctor as administrator.",
                                 "Cần quyền quản trị: chạy AIO_PC_Doctor với quyền administrator.");
                LoadState();
            }
            catch (Exception ex)
            {
                _status.Text = ex.Message;
            }
        }

        async Task UpdateListsAsync()
        {
            _status.Text = L("Updating lists online...", "Đang cập nhật danh sách online...");
            foreach (Category c in _cats)
            {
                try
                {
                    using (var wc = new WebClient())
                    {
                        string raw = await wc.DownloadStringTaskAsync(c.Url);
                        var domains = new List<string>();
                        foreach (string line in raw.Split('\n'))
                        {
                            string t = line.Trim();
                            if (t.StartsWith("0.0.0.0 ") || t.StartsWith("127.0.0.1 "))
                            {
                                string d = t.Split(new[]{' ','\t'}, StringSplitOptions.RemoveEmptyEntries)[1];
                                if (d.Contains(".") && d != "localhost") domains.Add(d.ToLowerInvariant());
                            }
                            else if (t.Contains(".") && !t.Contains(" ") && !t.StartsWith("#"))
                                domains.Add(t.ToLowerInvariant());
                        }
                        File.WriteAllLines(CacheFile(c), domains.ToArray());
                        if (c.Count != null) c.Count.Text = domains.Count.ToString("N0");
                    }
                }
                catch (Exception ex)
                {
                    _status.Text = c.Id + ": " + ex.Message;
                }
            }
            _status.Text = L("Lists updated and cached locally. Toggle ON + Save to apply.",
                             "Đã cập nhật và lưu cache. Bật ON + Lưu để áp dụng.");
        }

        public void ApplyTheme(Palette palette)
        {
            PanelUi.ApplyTheme(this, palette);
            // Re-assert BLOCKING card state after the generic walk,
            // which would otherwise flatten checked cards to palette
            // checkbox colors until the next toggle.
            foreach (Category c in _cats)
            {
                if (c.Box == null) continue;
                c.Box.BackColor = c.Box.Checked
                    ? System.Drawing.Color.FromArgb(138, 51, 36)
                    : System.Drawing.Color.Transparent;
                c.Box.ForeColor = c.Box.Checked
                    ? System.Drawing.Color.White
                    : palette.TextPrimary;
            }
        }
internal void RefreshLanguage() { Invalidate(); }
    }
}