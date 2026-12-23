using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Hardware &gt; Processes &amp; Performance: Task-Manager-style
    /// process list (grouped Apps / Background / Windows, CPU %,
    /// memory, total I/O rate, threads, handles) plus a live totals
    /// strip (CPU / RAM / Disk / Network / GPU / Power) reusing
    /// SystemDashboardHelper.LiveMonitor - the same sampler as
    /// Overview, so numbers cannot disagree between tabs.
    ///
    /// Safety: sampling is read-only and runs only while visible;
    /// End task always confirms first (default = No), refuses
    /// critical/own processes, and re-verifies PID identity in
    /// ProcessPerformanceHelper.TryEndProcess. Per-process GPU,
    /// power and network bandwidth are not exposed without ETW and
    /// stay N/A (network sockets live in Network Monitor).
    /// </summary>
    public sealed class ProcessPerformancePanel : UserControl, IThemeable {
        readonly ProcessPerformanceHelper.Sampler _sampler =
            new ProcessPerformanceHelper.Sampler();
        readonly Timer _timer = new Timer { Interval = 2000 };
        readonly Label _title = new Label();
        readonly Label _summary = new Label();
        readonly Label _status = new Label();
        readonly Label _searchLabel = new Label();
        readonly TextBox _search = new TextBox();
        readonly CheckBox _group = new CheckBox();
        readonly Button _refresh = new Button();
        readonly Button _pause = new Button();
        readonly Button _endTask = new Button();
        readonly Button _openLocation = new Button();
        readonly Button _copy = new Button();
        readonly ToolTip _tips = new ToolTip();
        PanelUi.BufferedListView _list;
        bool _sampling;
        bool _paused;
        int _sortColumn = 3; // CPU %
        bool _sortDescending = true;
        List<Row> _rows = new List<Row>();

        sealed class Row {
            public string Key;
            public string Name;
            public ProcessPerformanceHelper.ProcessGroup Group;
            public List<ProcessPerformanceHelper.Entry> Entries =
                new List<ProcessPerformanceHelper.Entry>();
            public double? Cpu;
            public long Memory;
            public long Private;
            public double? Io;
            public int Threads;
            public int Handles;
            public bool? Responding;
        }

        static string L(string en, string vi, string zh)
        { return AboutContent.Pick(en, vi, zh); }

        public ProcessPerformancePanel()
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(Draw.SI(16));
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _title.AutoSize = true;
            _title.Font = Typography.Get(14f, Typography.Weight.Display);
            _summary.AutoSize = true;
            _summary.MaximumSize = new System.Drawing.Size(Draw.SI(1200), 0);
            _summary.Font = Typography.Get(10f, Typography.Weight.Semibold);
            _status.AutoSize = true;
            _status.MaximumSize = new System.Drawing.Size(Draw.SI(1200), 0);
            _searchLabel.AutoSize = true;
            _search.Width = Draw.SI(220);
            _search.TextChanged += (s, e) => RenderRows();
            _group.AutoSize = true;
            _group.Checked = true;
            _group.CheckedChanged += (s, e) => RenderRows();
            foreach (Button b in new[] { _refresh, _pause, _endTask, _openLocation, _copy })
                b.AutoSize = true;
            _refresh.Click += (s, e) => RefreshNow();
            _pause.Click += (s, e) =>
            {
                _paused = !_paused;
                RefreshLanguage();
                if (!_paused) RefreshNow();
            };
            _endTask.Click += (s, e) => EndSelected();
            _openLocation.Click += (s, e) => OpenSelectedLocation();
            _copy.Click += (s, e) => CopySelected();

            var toolbar = new FlowLayoutPanel {
                Dock = DockStyle.Fill, AutoSize = true, WrapContents = true
            };
            toolbar.Controls.AddRange(new Control[] {
                _searchLabel, _search, _group, _refresh, _pause,
                _endTask, _openLocation, _copy
            });

            _list = PanelUi.ListView(
                new[] { "Name", "PID", "Status", "CPU %", "Memory", "I/O /s", "Threads", "Handles" },
                new[] { 260, 110, 130, 90, 130, 120, 90, 90 });
            _list.MultiSelect = false;
            _list.ColumnClick += (s, e) =>
            {
                if (_sortColumn == e.Column) _sortDescending = !_sortDescending;
                else { _sortColumn = e.Column; _sortDescending = e.Column != 0; }
                RenderRows();
            };
            _list.DoubleClick += (s, e) => CopySelected();

            root.Controls.Add(_title, 0, 0);
            root.Controls.Add(_summary, 0, 1);
            root.Controls.Add(toolbar, 0, 2);
            root.Controls.Add(_list, 0, 3);
            root.Controls.Add(_status, 0, 4);
            Controls.Add(root);

            _timer.Tick += (s, e) => { if (!_paused) RefreshNow(); };
            VisibleChanged += (s, e) =>
            {
                if (Visible) { _timer.Start(); RefreshNow(); }
                else _timer.Stop();
            };
            Disposed += (s, e) => { _timer.Dispose(); _sampler.Dispose(); _tips.Dispose(); };
            RefreshLanguage();
        }

        public void ApplyTheme(Palette palette) { PanelUi.ApplyTheme(this, palette); }

        internal void RefreshLanguage()
        {
            _title.Text = L("Processes & Performance", "Tiến trình & Hiệu năng", "进程与性能");
            _searchLabel.Text = L("Search:", "Tìm:", "搜索：");
            _group.Text = L("Group by app", "Gộp theo ứng dụng", "按应用分组");
            _refresh.Text = L("Refresh now", "Làm mới ngay", "立即刷新");
            _pause.Text = _paused
                ? L("Resume", "Tiếp tục", "继续")
                : L("Pause", "Tạm dừng", "暂停");
            _endTask.Text = L("End task…", "Kết thúc tác vụ…", "结束任务…");
            _openLocation.Text = L("Open file location", "Mở vị trí tệp", "打开文件位置");
            _copy.Text = L("Copy details", "Sao chép chi tiết", "复制详情");
            string[] headers = {
                L("Name", "Tên", "名称"), "PID",
                L("Status", "Trạng thái", "状态"), "CPU %",
                L("Memory", "Bộ nhớ", "内存"), "I/O /s",
                L("Threads", "Luồng", "线程"), L("Handles", "Handle", "句柄")
            };
            for (int i = 0; i < headers.Length && i < _list.Columns.Count; i++)
                _list.Columns[i].Text = headers[i];
            _tips.SetToolTip(_endTask, L(
                "Ends the selected process(es) only after a confirmation dialog. Critical Windows processes are refused.",
                "Chỉ kết thúc tiến trình đã chọn sau hộp thoại xác nhận. Tiến trình Windows quan trọng bị từ chối.",
                "仅在确认对话框后结束所选进程。关键 Windows 进程会被拒绝。"));
            _tips.SetToolTip(_group, L(
                "Group same-name processes into one row (like Task Manager). Turn off to see every PID.",
                "Gộp tiến trình cùng tên thành một hàng (như Task Manager). Tắt để thấy từng PID.",
                "将同名进程合并为一行（如任务管理器）。关闭可查看每个 PID。"));
            _tips.SetToolTip(_summary, L(
                "Totals reuse the Overview sampler. Per-process GPU/power/network bandwidth needs ETW and stays N/A; network sockets are in Network Monitor.",
                "Tổng dùng chung bộ lấy mẫu của Tổng quan. GPU/nguồn/băng thông mạng theo tiến trình cần ETW nên là N/A; socket mạng ở Giám sát mạng.",
                "总计复用总览采样器。单进程 GPU/电源/网络带宽需要 ETW，保持 N/A；网络套接字在网络监视器中。"));
            if (_rows.Count == 0)
                _status.Text = L(
                    "Open this tab to start sampling. Grouping is a heuristic (window + session + known Windows names).",
                    "Mở tab này để bắt đầu lấy mẫu. Phân nhóm là ước lượng (cửa sổ + session + tên Windows đã biết).",
                    "打开此标签开始采样。分组是启发式（窗口 + 会话 + 已知 Windows 名称）。");
            RenderRows();
            Invalidate();
        }

        void RefreshNow()
        {
            if (_sampling || IsDisposed) return;
            _sampling = true;
            Task.Run(() =>
            {
                ProcessPerformanceHelper.Snapshot snap = null;
                string error = null;
                try { snap = _sampler.Sample(); }
                catch (Exception ex) { error = ex.Message; }
                PanelUi.Ui(this, () =>
                {
                    _sampling = false;
                    if (IsDisposed) return;
                    if (snap == null)
                    {
                        _status.Text = L("Sampling failed: ", "Lấy mẫu lỗi: ", "采样失败：") + error;
                        return;
                    }
                    _rows = BuildRows(snap.Entries);
                    _summary.Text = SummaryText(snap);
                    _status.Text = StatusText(snap);
                    RenderRows();
                });
            });
        }

        List<Row> BuildRows(List<ProcessPerformanceHelper.Entry> entries)
        {
            var rows = new List<Row>();
            if (!_group.Checked)
            {
                foreach (var e in entries) rows.Add(ToRow(e.Name, e.Group, new List<ProcessPerformanceHelper.Entry> { e }));
                return rows;
            }
            var byKey = new Dictionary<string, List<ProcessPerformanceHelper.Entry>>(
                StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (var e in entries)
            {
                string key = e.Group + "|" + e.Name;
                List<ProcessPerformanceHelper.Entry> list;
                if (!byKey.TryGetValue(key, out list))
                {
                    list = new List<ProcessPerformanceHelper.Entry>();
                    byKey[key] = list;
                    order.Add(key);
                }
                list.Add(e);
            }
            foreach (string key in order)
            {
                var list = byKey[key];
                rows.Add(ToRow(list[0].Name, list[0].Group, list));
            }
            return rows;
        }

        static Row ToRow(string name, ProcessPerformanceHelper.ProcessGroup group,
            List<ProcessPerformanceHelper.Entry> entries)
        {
            var row = new Row {
                Key = group + "|" + name + "|" +
                    (entries.Count == 1 ? entries[0].Pid.ToString(CultureInfo.InvariantCulture) : "group"),
                Name = name, Group = group, Entries = entries
            };
            foreach (var e in entries)
            {
                if (e.CpuPercent.HasValue) row.Cpu = (row.Cpu ?? 0) + e.CpuPercent.Value;
                if (e.IoBytesPerSecond.HasValue) row.Io = (row.Io ?? 0) + e.IoBytesPerSecond.Value;
                row.Memory += e.WorkingSetBytes;
                row.Private += e.PrivateBytes;
                row.Threads += e.Threads;
                row.Handles += e.Handles;
                if (e.Responding.HasValue)
                    row.Responding = (row.Responding ?? true) && e.Responding.Value;
            }
            if (row.Cpu.HasValue) row.Cpu = Math.Min(100, row.Cpu.Value);
            return row;
        }

        string SummaryText(ProcessPerformanceHelper.Snapshot snap)
        {
            var live = snap.Live;
            string cpu = live != null && live.CpuPercent.HasValue
                ? live.CpuPercent.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "N/A";
            string ram = live != null && live.MemoryUsedPercent.HasValue
                ? live.MemoryUsedPercent.Value.ToString("0", CultureInfo.InvariantCulture) + "% (" +
                  PanelUi.FormatBytes(live.MemoryUsedBytes) + " / " +
                  PanelUi.FormatBytes(live.MemoryTotalBytes) + ")"
                : "N/A";
            string disk = live != null && live.DiskBusyPercent.HasValue
                ? Math.Min(100, live.DiskBusyPercent.Value).ToString("0", CultureInfo.InvariantCulture) +
                  "% · " + PanelUi.FormatRate(live.DiskBytesPerSecond)
                : "N/A";
            string net = live != null && live.NetworkReceivedPerSecond >= 0
                ? "↓ " + PanelUi.FormatRate(live.NetworkReceivedPerSecond) +
                  " ↑ " + PanelUi.FormatRate(live.NetworkSentPerSecond)
                : "N/A";
            string gpu = snap.GpuPercent.HasValue
                ? snap.GpuPercent.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "N/A";
            return "CPU " + cpu + "   ·   RAM " + ram + "   ·   " +
                L("Disk ", "Ổ đĩa ", "磁盘 ") + disk + "   ·   " +
                L("Network ", "Mạng ", "网络 ") + net + "   ·   GPU " + gpu +
                "   ·   " + PowerText();
        }

        static string PowerText()
        {
            try
            {
                PowerStatus power = SystemInformation.PowerStatus;
                if (power.BatteryChargeStatus == BatteryChargeStatus.NoSystemBattery)
                    return L("Power: AC (no battery)", "Nguồn: AC (không pin)", "电源：交流电（无电池）");
                string pct = power.BatteryLifePercent >= 0 && power.BatteryLifePercent <= 1
                    ? (power.BatteryLifePercent * 100).ToString("0", CultureInfo.InvariantCulture) + "%"
                    : "N/A";
                string source = power.PowerLineStatus == PowerLineStatus.Online
                    ? L("AC", "AC", "交流电") : L("battery", "pin", "电池");
                return L("Power: ", "Nguồn: ", "电源：") + pct + " (" + source + ")";
            }
            catch (Exception) { return L("Power: N/A", "Nguồn: N/A", "电源：N/A"); }
        }

        string StatusText(ProcessPerformanceHelper.Snapshot snap)
        {
            string text = L("Processes: ", "Tiến trình: ", "进程：") +
                snap.Entries.Count.ToString(CultureInfo.InvariantCulture) +
                L(" · Updated ", " · Cập nhật ", " · 更新 ") +
                snap.TimestampLocal.ToString("HH:mm:ss", CultureInfo.InvariantCulture) +
                L(" · I/O is total process I/O, not disk alone · per-process GPU/power/network: N/A (see Network Monitor)",
                  " · I/O là tổng I/O tiến trình, không chỉ ổ đĩa · GPU/nguồn/mạng theo tiến trình: N/A (xem Giám sát mạng)",
                  " · I/O 为进程总 I/O，不只是磁盘 · 单进程 GPU/电源/网络：N/A（见网络监视器）");
            if (snap.Warnings.Count > 0)
                text += " · " + string.Join(" ", snap.Warnings.ToArray());
            return text;
        }

        void RenderRows()
        {
            if (_list == null || _list.IsDisposed) return;
            string filter = (_search.Text ?? string.Empty).Trim();
            var visible = new List<Row>();
            foreach (Row row in _rows)
            {
                if (filter.Length > 0 &&
                    row.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    !PidsText(row).Contains(filter))
                    continue;
                visible.Add(row);
            }
            visible.Sort(CompareRows);

            string selectedKey = SelectedRow() != null ? SelectedRow().Key : null;
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                _list.Groups.Clear();
                var groups = new Dictionary<ProcessPerformanceHelper.ProcessGroup, ListViewGroup>();
                foreach (ProcessPerformanceHelper.ProcessGroup g in new[] {
                    ProcessPerformanceHelper.ProcessGroup.Apps,
                    ProcessPerformanceHelper.ProcessGroup.Background,
                    ProcessPerformanceHelper.ProcessGroup.Windows })
                {
                    int count = 0;
                    foreach (Row r in visible) if (r.Group == g) count++;
                    var group = new ListViewGroup(GroupLabel(g) + " (" + count + ")");
                    groups[g] = group;
                    _list.Groups.Add(group);
                }
                foreach (Row row in visible)
                {
                    var item = new ListViewItem(new[] {
                        row.Name + (row.Entries.Count > 1 ? " (" + row.Entries.Count + ")" : string.Empty),
                        PidsText(row),
                        row.Responding.HasValue
                            ? row.Responding.Value
                                ? L("Running", "Đang chạy", "正在运行")
                                : L("Not responding", "Không phản hồi", "无响应")
                            : "—",
                        row.Cpu.HasValue
                            ? row.Cpu.Value.ToString("0.0", CultureInfo.InvariantCulture) : "—",
                        PanelUi.FormatBytes(row.Memory),
                        row.Io.HasValue ? PanelUi.FormatRate(row.Io.Value) : "—",
                        row.Threads.ToString(CultureInfo.InvariantCulture),
                        row.Handles.ToString(CultureInfo.InvariantCulture)
                    }) { Tag = row, Group = groups[row.Group] };
                    if (selectedKey != null && row.Key == selectedKey) item.Selected = true;
                    _list.Items.Add(item);
                }
            }
            finally { _list.EndUpdate(); }
        }

        int CompareRows(Row a, Row b)
        {
            int cmp;
            switch (_sortColumn)
            {
                case 0: cmp = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); break;
                case 1: cmp = a.Entries[0].Pid.CompareTo(b.Entries[0].Pid); break;
                case 4: cmp = a.Memory.CompareTo(b.Memory); break;
                case 5: cmp = (a.Io ?? -1).CompareTo(b.Io ?? -1); break;
                case 6: cmp = a.Threads.CompareTo(b.Threads); break;
                case 7: cmp = a.Handles.CompareTo(b.Handles); break;
                default: cmp = (a.Cpu ?? -1).CompareTo(b.Cpu ?? -1); break;
            }
            if (cmp == 0) cmp = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return _sortDescending ? -cmp : cmp;
        }

        static string GroupLabel(ProcessPerformanceHelper.ProcessGroup group)
        {
            if (group == ProcessPerformanceHelper.ProcessGroup.Apps)
                return L("Apps", "Ứng dụng", "应用");
            if (group == ProcessPerformanceHelper.ProcessGroup.Windows)
                return L("Windows processes", "Tiến trình Windows", "Windows 进程");
            return L("Background processes", "Tiến trình nền", "后台进程");
        }

        static string PidsText(Row row)
        {
            var pids = new List<string>();
            foreach (var e in row.Entries)
                pids.Add(e.Pid.ToString(CultureInfo.InvariantCulture));
            return string.Join(", ", pids.ToArray());
        }

        Row SelectedRow()
        {
            if (_list == null || _list.SelectedItems.Count != 1) return null;
            return _list.SelectedItems[0].Tag as Row;
        }

        void EndSelected()
        {
            Row row = SelectedRow();
            if (row == null)
            {
                _status.Text = L("Select a process first.", "Chọn một tiến trình trước.", "请先选择一个进程。");
                return;
            }
            foreach (var e in row.Entries)
            {
                if (ProcessPerformanceHelper.IsCritical(e.Name, e.Pid))
                {
                    MessageBox.Show(this,
                        L("Refused: ", "Từ chối: ", "已拒绝：") + e.Name +
                        L(" is a critical Windows process (or this app) and will not be ended here.",
                          " là tiến trình Windows quan trọng (hoặc chính ứng dụng này) và sẽ không bị kết thúc tại đây.",
                          " 是关键 Windows 进程（或本应用），不会在此结束。"),
                        L("End task", "Kết thúc tác vụ", "结束任务"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            string message = L("End ", "Kết thúc ", "结束 ") + row.Name +
                " (PID " + PidsText(row) + ")?\n\n" +
                L("Unsaved data in that app will be lost. This cannot be undone.",
                  "Dữ liệu chưa lưu trong ứng dụng đó sẽ mất. Không thể hoàn tác.",
                  "该应用中未保存的数据将丢失。此操作无法撤销。");
            DialogResult answer = MessageBox.Show(this, message,
                L("End task", "Kết thúc tác vụ", "结束任务"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            var failures = new List<string>();
            foreach (var e in row.Entries)
            {
                string error = ProcessPerformanceHelper.TryEndProcess(e.Pid, e.Name, e.StartTime);
                if (error != null) failures.Add(e.Pid + ": " + error);
            }
            _status.Text = failures.Count == 0
                ? L("End task sent: ", "Đã gửi kết thúc: ", "已发送结束：") + row.Name
                : L("Some processes were not ended: ", "Một số tiến trình chưa kết thúc: ", "部分进程未结束：") +
                  string.Join("; ", failures.ToArray());
            RefreshNow();
        }

        void OpenSelectedLocation()
        {
            Row row = SelectedRow();
            string path = row != null && row.Entries.Count > 0 ? row.Entries[0].Path : null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _status.Text = L("File location is not exposed for this process.",
                    "Không đọc được vị trí tệp của tiến trình này.",
                    "此进程未公开文件位置。");
                return;
            }
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { _status.Text = ex.Message; }
        }

        void CopySelected()
        {
            Row row = SelectedRow();
            if (row == null) return;
            try
            {
                Clipboard.SetText(
                    row.Name + " · PID " + PidsText(row) +
                    " · CPU " + (row.Cpu.HasValue
                        ? row.Cpu.Value.ToString("0.0", CultureInfo.InvariantCulture) + "%" : "N/A") +
                    " · " + L("Memory ", "Bộ nhớ ", "内存 ") + PanelUi.FormatBytes(row.Memory) +
                    " · Private " + PanelUi.FormatBytes(row.Private) +
                    " · I/O " + (row.Io.HasValue ? PanelUi.FormatRate(row.Io.Value) : "N/A") +
                    " · " + (row.Entries.Count > 0 ? row.Entries[0].Path ?? string.Empty : string.Empty));
                _status.Text = L("Copied: ", "Đã sao chép: ", "已复制：") + row.Name;
            }
            catch (Exception ex) { _status.Text = ex.Message; }
        }
    }
}
