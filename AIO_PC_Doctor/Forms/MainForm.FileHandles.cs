using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        TabPage fileHandlesTab;
        CardPanel _fhPickCard, _fhListCard;
        FluentLabel _fhPickCap, _fhHint, _fhListCap, _fhCount, _fhStatus;
        TextBox _fhPath;
        FluentButton _fhBrowse, _fhFind, _fhKill;
        MoonCheck _fhSelectAll;
        LockerList _fhList;
        bool _fhLayingOut, _fhBusy, _fhSyncAll;
        string _fhLastPath;

        void InitFileHandlesUi()
        {
            // This page is built in code rather than the designer, borrowing
            // its surface colours and padding from the cleaner page.
            fileHandlesTab = new TabPage
            {
                Name = "fileHandlesTab",
                BackColor = cleanerTab.BackColor,
                ForeColor = cleanerTab.ForeColor,
                Padding = cleanerTab.Padding,
                UseVisualStyleBackColor = false,
                AutoScroll = true,
                AllowDrop = true,
                Text = T("trayUnlocker", "File Handles")
            };
            fileHandlesTab.SuspendLayout();

            FluentLabel Caption(CardPanel card)
            {
                return NewLabel(card, 11f, Typography.Weight.Semibold, LabelTone.Primary);
            }
            FluentButton Action(CardPanel card, ButtonKind kind)
            {
                FluentButton button = new FluentButton
                {
                    Kind = kind,
                    Font = Typography.Get(10f, Typography.Weight.Regular)
                };
                card.Controls.Add(button);
                return button;
            }

            _fhPickCard = NewCard(fileHandlesTab);
            _fhPickCap = Caption(_fhPickCard);
            _fhHint = NewLabel(_fhPickCard, 9.5f, Typography.Weight.Regular, LabelTone.Secondary);
            _fhPath = new TextBox { Font = Typography.Get(10.5f, Typography.Weight.Regular) };
            _fhPickCard.Controls.Add(_fhPath);
            _fhBrowse = Action(_fhPickCard, ButtonKind.Standard);
            _fhFind = Action(_fhPickCard, ButtonKind.Primary);

            _fhListCard = NewCard(fileHandlesTab);
            _fhListCap = Caption(_fhListCard);
            _fhCount = NewLabel(_fhListCard, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _fhCount.TextAlign = ContentAlignment.MiddleRight;
            _fhSelectAll = new MoonCheck
            {
                AutoSize = true,
                Font = Typography.Get(10f, Typography.Weight.Regular)
            };
            _fhListCard.Controls.Add(_fhSelectAll);
            _fhList = new LockerList();
            _fhListCard.Controls.Add(_fhList);
            _fhStatus = NewLabel(_fhListCard, 9f, Typography.Weight.Regular, LabelTone.Secondary);
            _fhStatus.AutoEllipsis = true;
            _fhStatus.TextAlign = ContentAlignment.MiddleLeft;
            _fhKill = Action(_fhListCard, ButtonKind.Primary);
            _fhKill.Enabled = false;

            _fhBrowse.Click += (s, e) => BrowseLockedFile();
            _fhFind.Click += (s, e) => FindFileLockers(_fhPath.Text);
            _fhKill.Click += (s, e) => KillFileLockers();
            _fhPath.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = e.SuppressKeyPress = true;
                FindFileLockers(_fhPath.Text);
            };
            _fhPath.TextChanged += (s, e) => UpdateFileHandlesState();
            _fhSelectAll.CheckedChanged += (s, e) =>
            {
                if (!_fhSyncAll) _fhList.SetAll(_fhSelectAll.Checked);
            };
            _fhList.CheckedChanged += (s, e) => UpdateFileHandlesState();
            _fhList.RowActivated += (s, row) => RevealInExplorer(row.Path);

            // A file may be dropped anywhere on the page, including over
            // the cards and the path box, so every surface accepts it.
            foreach (Control target in new Control[]
                { fileHandlesTab, _fhPickCard, _fhListCard, _fhPath, _fhList })
            {
                target.AllowDrop = true;
                target.DragEnter += FileHandles_DragEnter;
                target.DragDrop += FileHandles_DragDrop;
            }

            // Append only (see DiskActivity): Insert/RemoveAt pre-handle
            // desyncs TabPages from Controls. Final nav position comes
            // from ReorderTabsForNavigation.
            tabCollection.TabPages.Add(fileHandlesTab);

            fileHandlesTab.ResumeLayout(false);
            fileHandlesTab.Layout += (s, e) => LayoutFileHandlesTab();
        }

        void RefreshFileHandlesStrings()
        {
            SafeSetTabText(fileHandlesTab, T("trayUnlocker", "File Handles"));
            _fhPickCap.Text = T("fhPickCaption", "Find what's locking a file");
            _fhHint.Text = T("fhHint", "Choose a file or drop it here to see which processes keep it open. End them to release the file.");
            SetCue(_fhPath, T("fhPathCue", "Path to a file"));
            _fhBrowse.Text = T("fhBrowse", "Browse…");
            _fhFind.Text = T("fhFind", "Find");
            _fhListCap.Text = T("fhListCaption", "Processes using the file");
            _fhSelectAll.Text = T("chkSelectAllModernApps", "Select all");
            _fhKill.Text = T("btnKill", "Kill");
            _fhList.SetColumns(
                T("fhColProcess", "Process"), T("fhColPid", "PID"), T("fhColPath", "Path"));
            UpdateFileHandlesState();
            LayoutFileHandlesTab();
        }

        void FileHandles_DragEnter(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? e.Data.GetData(DataFormats.FileDrop) as string[]
                : null;
            bool droppable = files != null && files.Length > 0 && File.Exists(files[0]);
            e.Effect = droppable ? DragDropEffects.Link : DragDropEffects.None;
        }

        void FileHandles_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            _fhPath.Text = files[0];
            FindFileLockers(files[0]);
        }

        void BrowseLockedFile()
        {
            using (OpenFileDialog dlg = new OpenFileDialog { CheckFileExists = true, Multiselect = false })
            {
                // Start where the typed path points, when that folder is real.
                try
                {
                    string dir = Path.GetDirectoryName(_fhPath.Text.Trim().Trim('"'));
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                        dlg.InitialDirectory = dir;
                }
                catch (ArgumentException) { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _fhPath.Text = dlg.FileName;
                FindFileLockers(dlg.FileName);
            }
        }

        void FindFileLockers(string path)
        {
            if (_fhBusy) return;
            path = (path ?? string.Empty).Trim().Trim('"');
            if (path.Length == 0) return;

            if (!File.Exists(path))
            {
                _fhLastPath = null;
                _fhList.SetRows(null);
                SetFileHandlesStatus(T("fhNotFound", "The file doesn't exist."), LabelTone.Danger);
                return;
            }

            _fhBusy = true;
            _fhLastPath = path;
            SetFileHandlesStatus(string.Empty, LabelTone.Secondary);
            UpdateFileHandlesState();

            // The handle scan runs off the UI thread; its rows (and the
            // icons they own) are handed back, or disposed if this page
            // went away while the scan was running.
            Task.Run(() => ReadFileLockers(path)).ContinueWith(t =>
            {
                if (t.IsFaulted && t.Exception != null)
                {
                    Exception ex = t.Exception.GetBaseException();
                    Logger.LogError("MainForm.FindFileLockers", ex.Message, ex.StackTrace);
                }

                List<LockerRow> rows = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                if (IsDisposed || Disposing || !IsHandleCreated)
                {
                    DisposeFileHandleRows(rows);
                    return;
                }

                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (IsDisposed || Disposing || _fhList.IsDisposed)
                        {
                            DisposeFileHandleRows(rows);
                            return;
                        }

                        _fhBusy = false;
                        if (rows == null)
                        {
                            _fhList.SetRows(null);
                            SetFileHandlesStatus(
                                T("fhError", "The file couldn't be inspected."),
                                LabelTone.Danger);
                        }
                        else
                        {
                            _fhList.SetRows(rows);
                        }
                        UpdateFileHandlesState();
                    }));
                }
                catch (InvalidOperationException)
                {
                    DisposeFileHandleRows(rows);
                }
            }, TaskScheduler.Default);
        }

        static List<LockerRow> ReadFileLockers(string path)
        {
            List<Process> lockers = FileHandleHelper.GetProcessesLockingFile(path);
            if (lockers == null) return null;

            // Snapshot each locker while its Process object is alive; a
            // process that exits mid-scan simply drops out of the list.
            LockerRow Describe(Process process)
            {
                LockerRow row = new LockerRow { Pid = process.Id };
                try { row.StartTime = process.StartTime; }
                catch { row.StartTime = DateTime.MinValue; }
                try { row.Name = process.ProcessName; }
                catch (InvalidOperationException) { return null; }
                row.Path = ProcessImagePath(process.Id);
                if (!string.IsNullOrEmpty(row.Path))
                {
                    try { row.Icon = StartupIcons.LoadCopy(row.Path); }
                    catch (Exception ex) when (ex is ArgumentException || ex is IOException
                        || ex is UnauthorizedAccessException || ex is ExternalException)
                    {
                    }
                }
                return row;
            }

            List<LockerRow> rows = new List<LockerRow>(lockers.Count);
            try
            {
                foreach (Process process in lockers)
                {
                    using (process)
                    {
                        LockerRow row = Describe(process);
                        if (row != null) rows.Add(row);
                    }
                }
                rows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                return rows;
            }
            catch
            {
                DisposeFileHandleRows(rows);
                throw;
            }
        }

        static void DisposeFileHandleRows(IEnumerable<LockerRow> rows)
        {
            if (rows == null) return;
            foreach (LockerRow row in rows.Where(row => row.Icon != null))
            {
                row.Icon.Dispose();
                row.Icon = null;
            }
        }

        void KillFileLockers()
        {
            List<LockerRow> targets = _fhList.Rows.Where(row => row.Checked).ToList();
            if (targets.Count == 0) return;

            // Ending a process discards unsaved work - confirm with names/PIDs.
            string listing = string.Join("\n", targets.Select(row =>
                "• " + row.Name + " (PID " + row.Pid + ")"
                + (string.IsNullOrEmpty(row.Path) ? string.Empty : " - " + row.Path)).ToArray());
            string confirm = string.Format(T("fhKillConfirm",
                "End these {0} process(es)? Unsaved work in them will be lost.\n\n{1}"),
                targets.Count, listing);
            if (FluentMessageBox.Show(this, confirm, _fhKill.Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            // Outcome codes keep the per-process guard in one place:
            // 0 ended, 1 could not end, 2 identity changed, 3 already gone.
            int EndOne(LockerRow target)
            {
                try
                {
                    using (Process process = Process.GetProcessById(target.Pid))
                    {
                        // PID reuse guard: name AND start time must still
                        // match the process seen during the scan. An unknown
                        // scan-time start (MinValue) cannot be compared.
                        bool sameName = string.Equals(process.ProcessName, target.Name,
                            StringComparison.OrdinalIgnoreCase);
                        bool sameStart = target.StartTime == DateTime.MinValue;
                        if (!sameStart)
                        {
                            try { sameStart = process.StartTime == target.StartTime; }
                            catch { sameStart = false; }
                        }
                        if (!sameName || !sameStart) return 2;
                        process.Kill();
                        return process.WaitForExit(3000) ? 0 : 1;
                    }
                }
                catch (ArgumentException) { return 3; }
                catch (Exception ex) when (ex is Win32Exception
                    || ex is InvalidOperationException || ex is NotSupportedException)
                {
                    return 1;
                }
            }

            int[] outcomes = new int[4];
            foreach (LockerRow target in targets) outcomes[EndOne(target)]++;
            int killed = outcomes[0], failed = outcomes[1], skippedIdentity = outcomes[2];

            // Rescan first so the list reflects reality, then report; the
            // report deliberately overwrites the rescan's cleared status.
            string again = _fhLastPath;
            if (!string.IsNullOrEmpty(again)) FindFileLockers(again);
            if (failed > 0 || skippedIdentity > 0)
                SetFileHandlesStatus(string.Format(T("fhKillReport",
                    "Ended {0}. Couldn't end {1}. Skipped {2} (process identity changed since the scan - rescan)."),
                    killed, failed, skippedIdentity), LabelTone.Danger);
            else
                SetFileHandlesStatus(string.Format(T("fhKillDone", "Ended {0} process(es)."), killed),
                    LabelTone.Success);
        }

        static void RevealInExplorer(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Win32Exception) { }
        }

        void SetFileHandlesStatus(string text, LabelTone tone)
        {
            _fhStatus.Tone = tone;
            _fhStatus.Text = text;
            // A fixed-size label snaps back to its requested size when its
            // text changes, so re-place the footer after every update.
            if (_fhListCard != null && !_fhLayingOut)
                LayoutFileHandlesList(_fhListCard.Width, _fhListCard.Height);
        }

        void UpdateFileHandlesState()
        {
            if (_fhList == null) return;
            int total = _fhList.Rows.Count, picked = _fhList.CheckedCount;
            bool idle = !_fhBusy;

            _fhFind.Enabled = idle && _fhPath.Text.Trim().Length > 0;
            _fhKill.Enabled = idle && picked > 0;
            _fhSelectAll.Enabled = idle && total > 0;

            // Reflect "all picked" without re-entering the checkbox handler.
            _fhSyncAll = true;
            _fhSelectAll.Checked = total > 0 && picked == total;
            _fhSyncAll = false;

            if (_fhBusy)
                _fhCount.Text = T("fhSearching", "Searching…");
            else if (_fhLastPath == null)
                _fhCount.Text = string.Empty;
            else
                _fhCount.Text = string.Format(T("fhCount", "{0} found · {1} selected"), total, picked);

            if (_fhBusy)
                _fhList.EmptyText = string.Empty;
            else if (_fhLastPath == null)
                _fhList.EmptyText = T("fhIdle", "Choose a file above to list the processes that are using it.");
            else
                _fhList.EmptyText = T("fhNone", "No process is using this file. It's free to move, rename or delete.");

            if (_fhListCard != null && !_fhLayingOut)
                LayoutFileHandlesList(_fhListCard.Width, _fhListCard.Height);
        }

        void LayoutFileHandlesTab()
        {
            if (_fhLayingOut || _fhListCard == null) return;
            Size area = fileHandlesTab.ClientSize;
            if (area.Width <= 0 || area.Height <= 0) return;

            _fhLayingOut = true;
            fileHandlesTab.SuspendLayout();
            try
            {
                int margin = Draw.SI(16), gap = Draw.SI(12), minList = Draw.SI(240);
                int innerW = area.Width - margin * 2;
                int y = margin;

                int pickH = LayoutFileHandlesPick(innerW);
                Place(_fhPickCard, margin, y + AutoScrollOffsetY(), innerW, pickH);
                y += pickH + gap;

                int listH = Math.Max(minList, area.Height - y - margin);
                Place(_fhListCard, margin, y + AutoScrollOffsetY(), innerW, listH);
                LayoutFileHandlesList(innerW, listH);
                fileHandlesTab.AutoScrollMinSize = new Size(0, y + minList + margin);
            }
            finally
            {
                fileHandlesTab.ResumeLayout(false);
                _fhLayingOut = false;
            }
        }

        int AutoScrollOffsetY()
        {
            return fileHandlesTab.AutoScrollPosition.Y;
        }

        int LayoutFileHandlesPick(int w)
        {
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad, btnH = Draw.SI(32);

            Place(_fhPickCap, pad, y, inner, Draw.SI(24));
            y += Draw.SI(26);
            int hintH = WrapHeight(_fhHint, _fhHint.Text, inner);
            Place(_fhHint, pad, y, inner, hintH);
            y += hintH + Draw.SI(12);

            int findW = ButtonWidth(_fhFind, Draw.SI(96));
            int browseW = ButtonWidth(_fhBrowse, Draw.SI(96));
            int boxW = inner - findW - browseW - Draw.SI(16);
            if (boxW >= Draw.SI(200))
            {
                // Path box and both buttons share one row.
                Place(_fhPath, pad, y + (btnH - _fhPath.Height) / 2, boxW, _fhPath.Height);
                Place(_fhBrowse, pad + boxW + Draw.SI(8), y, browseW, btnH);
                Place(_fhFind, pad + inner - findW, y, findW, btnH);
                y += btnH;
            }
            else
            {
                // Too narrow: box on its own row, buttons right-aligned below.
                Place(_fhPath, pad, y, inner, _fhPath.Height);
                y += _fhPath.Height + Draw.SI(10);
                Place(_fhFind, pad + inner - findW, y, findW, btnH);
                Place(_fhBrowse, pad + inner - findW - Draw.SI(8) - browseW, y, browseW, btnH);
                y += btnH;
            }
            return y + pad;
        }

        void LayoutFileHandlesList(int w, int h)
        {
            if (w <= 0 || h <= 0) return;
            int pad = Draw.SI(16), inner = w - pad * 2, y = pad, btnH = Draw.SI(32);

            int countW = Math.Min(TextWidth(_fhCount) + Draw.SI(4), inner / 2);
            Place(_fhListCap, pad, y, inner - countW - Draw.SI(8), Draw.SI(24));
            Place(_fhCount, pad + inner - countW, y, countW, Draw.SI(24));
            y += Draw.SI(30);

            Size selectSize = _fhSelectAll.GetPreferredSize(Size.Empty);
            Place(_fhSelectAll, pad, y, selectSize.Width, selectSize.Height);
            y += selectSize.Height + Draw.SI(6);

            // Rows fill the middle; status and Kill share the footer row.
            int bottom = h - pad - btnH;
            Place(_fhList, pad - Draw.SI(4), y, inner + Draw.SI(8),
                Math.Max(0, bottom - Draw.SI(12) - y));

            int killW = ButtonWidth(_fhKill, Draw.SI(96));
            Place(_fhKill, pad + inner - killW, bottom, killW, btnH);
            Place(_fhStatus, pad, bottom, Math.Max(0, inner - killW - Draw.SI(12)), btnH);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);

        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr handle);

        // Works across bitness and for most elevated processes, unlike
        // Process.MainModule, which fails for both of those cases.
        static string ProcessImagePath(int pid)
        {
            const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
            IntPtr handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (handle == IntPtr.Zero) return null;
            try
            {
                StringBuilder buffer = new StringBuilder(1024);
                int size = buffer.Capacity;
                return QueryFullProcessImageName(handle, 0, buffer, ref size)
                    ? buffer.ToString(0, size)
                    : null;
            }
            finally
            {
                CloseHandle(handle);
            }
        }
    }
}
