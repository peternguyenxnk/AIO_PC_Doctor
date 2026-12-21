using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        // Breakdown tint per category index; the index space is shared by
        // CleanCategoryNames, ClassifyCleanPath and _cleanItemCat.
        static readonly Color[] CleanTints =
        {
            Color.FromArgb(0, 120, 212), Color.FromArgb(232, 17, 35), Color.FromArgb(255, 140, 0),
            Color.FromArgb(0, 153, 188), Color.FromArgb(16, 124, 16), Color.FromArgb(251, 84, 43),
            Color.FromArgb(136, 23, 152), Color.FromArgb(0, 99, 177), Color.FromArgb(122, 117, 116)
        };

        // Path fragment -> category. Order is precedence: browser profiles
        // first, then the IE cache, error reporting and crash dumps, so a
        // path matching several fragments lands in the most specific bucket.
        struct CleanerPathRule {
            internal readonly string Fragment;
            internal readonly int Category;

            internal CleanerPathRule(string fragment, int category)
            {
                Fragment = fragment;
                Category = category;
            }
        }

        static readonly CleanerPathRule[] CleanerPathRules =
        {
            new CleanerPathRule("\\Google\\Chrome\\", 3),
            new CleanerPathRule("\\Mozilla\\Firefox\\", 4),
            new CleanerPathRule("\\Microsoft\\Edge\\", 5),
            new CleanerPathRule("\\BraveSoftware\\", 6),
            new CleanerPathRule("\\INetCache\\", 7),
            new CleanerPathRule("\\WebCache", 7),
            new CleanerPathRule("\\WER\\", 2),
            new CleanerPathRule("\\Minidump", 1)
        };

        // Immutable snapshot of the ticked choices, captured on the UI
        // thread so the background preview never reads live controls.
        sealed class CleanerSelectionSnapshot {
            internal readonly bool Temp, Dumps, Wer, Ie;
            internal readonly bool[] Chrome, Fox, Edge, Brave;

            internal CleanerSelectionSnapshot(MainForm form)
            {
                Temp = form.checkTemp.Checked;
                Dumps = form.checkMiniDumps.Checked;
                Wer = form.checkErrorReports.Checked;
                Ie = form.IECache.Checked;
                Chrome = new[] { form.chromeCache.Checked, form.chromeCookies.Checked, form.chromeHistory.Checked, form.chromeSession.Checked, form.chromePws.Checked };
                Fox = new[] { form.firefoxCache.Checked, form.firefoxCookies.Checked, form.firefoxHistory.Checked };
                Edge = new[] { form.edgeCache.Checked, form.edgeCookies.Checked, form.edgeHistory.Checked, form.edgeSession.Checked };
                Brave = new[] { form.braveCache.Checked, form.braveCookies.Checked, form.braveHistory.Checked, form.braveSession.Checked, form.bravePasswords.Checked };
            }

            // Fills CleanHelper's preview list. Browsers are always asked
            // (their helpers no-op on all-false); the rest only when ticked.
            internal void RunPreview()
            {
                if (Temp) CleanHelper.PreviewTemp();
                if (Dumps) CleanHelper.PreviewMinidumps();
                if (Wer) CleanHelper.PreviewErrorReports();
                CleanHelper.PreviewChromeClean(Chrome[0], Chrome[1], Chrome[2], Chrome[3], Chrome[4]);
                CleanHelper.PreviewFireFoxClean(Fox[0], Fox[1], Fox[2]);
                CleanHelper.PreviewEdgeClean(Edge[0], Edge[1], Edge[2], Edge[3]);
                CleanHelper.PreviewBraveClean(Brave[0], Brave[1], Brave[2], Brave[3], Brave[4]);
                if (Ie) CleanHelper.PreviewInternetExplorerCache();
            }
        }

        // Parallel arrays describing one analysed preview: item i belongs
        // to category Cats[i] and occupies Sizes[i] bytes (0 for folders
        // and anything that vanished before it could be measured).
        sealed class CleanerPreviewData {
            internal readonly string[] Items;
            internal readonly int[] Cats;
            internal readonly long[] Sizes;

            internal CleanerPreviewData(string[] items, int[] cats, long[] sizes)
            {
                Items = items;
                Cats = cats;
                Sizes = sizes;
            }
        }

        // Mutable outcome of a clean run, filled in on the worker thread
        // and read back on the UI thread. Partial progress survives an
        // exception so the report can state what actually happened.
        sealed class CleanerCleanOutcome {
            internal long Freed;
            internal int Remaining;
            internal int BinResult;
        }

        System.Windows.Forms.Timer _cleanCheckTimer;
        int[] _cleanItemCat = new int[0];
        long[] _cleanItemSize = new long[0];
        string[] _cleanCatNames = new string[0];
        bool _cleanBusy, _cleanBulk;

        string[] CleanCategoryNames()
        {
            return new[]
            {
                checkTemp.Text, checkMiniDumps.Text, checkErrorReports.Text,
                label4.Text, label5.Text, label7.Text, label9.Text, label6.Text,
                T("cleanerOther", "Other")
            };
        }

        static int ClassifyCleanPath(string path)
        {
            string p = path.Replace('/', '\\');
            foreach (CleanerPathRule rule in CleanerPathRules)
                if (p.IndexOf(rule.Fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                    return rule.Category;
            if (p.StartsWith(CleanHelper.TempFolder, StringComparison.OrdinalIgnoreCase)) return 0;
            return 8;
        }

        void SetCleanBusy(bool busy, string status)
        {
            _cleanBusy = busy;
            _cleanBusyBar.Running = busy;
            Control[] gated =
            {
                _cleanCatHost, analyzeDriveB, cleanDriveB, btnWinClean,
                checkSelectAll, listCleanPreview, _cleanBreakdown
            };
            foreach (Control c in gated)
                c.Enabled = !busy;
            if (status != null)
            {
                _cleanStatus.Tone = LabelTone.Secondary;
                _cleanStatus.Text = status;
            }
        }

        void ResetCleanPreview()
        {
            CleanHelper.PreviewSizeToBeFreed = new ByteSize(0);
            CleanHelper.PreviewCleanList.Clear();
            listCleanPreview.Items.Clear();
            _cleanItemCat = new int[0];
            _cleanItemSize = new long[0];
            _cleanBreakdown.SetRows(null);
        }

        void AnalyzeCleanerAsync(Action then = null)
        {
            if (_cleanBusy) return;
            ResetCleanPreview();
            SetCleanBusy(true, T("cleanerAnalyzing", "Analyzing selected locations…"));
            UpdateCleanSelection();
            LayoutCleanerTab();

            CleanerSelectionSnapshot selection = new CleanerSelectionSnapshot(this);
            _cleanCatNames = CleanCategoryNames();

            Task.Run(() =>
            {
                try
                {
                    selection.RunPreview();
                }
                catch (Exception ex)
                {
                    Logger.LogError("MainForm.AnalyzeCleaner", ex.Message, ex.StackTrace);
                }

                CleanerPreviewData data = CollectCleanerPreview();
                UI(() => ApplyCleanerPreview(data, then));
            });
        }

        // De-duplicates and sorts whatever the preview helpers collected,
        // then classifies and measures each surviving path.
        static CleanerPreviewData CollectCleanerPreview()
        {
            string[] items = CleanHelper.PreviewCleanList
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            int[] cats = new int[items.Length];
            long[] sizes = new long[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                cats[i] = ClassifyCleanPath(items[i]);
                try { if (File.Exists(items[i])) sizes[i] = new FileInfo(items[i]).Length; } catch { }
            }
            return new CleanerPreviewData(items, cats, sizes);
        }

        void ApplyCleanerPreview(CleanerPreviewData data, Action then)
        {
            _cleanItemCat = data.Cats;
            _cleanItemSize = data.Sizes;

            // Bulk-fill with every item checked; _cleanBulk keeps the
            // per-item check handler from firing during the fill.
            _cleanBulk = true;
            listCleanPreview.BeginUpdate();
            listCleanPreview.Items.AddRange(data.Items);
            for (int i = 0; i < data.Items.Length; i++) listCleanPreview.SetItemChecked(i, true);
            listCleanPreview.EndUpdate();
            _cleanBulk = false;

            _cleanBreakdown.SetRows(BuildCleanerBreakdownRows(data));

            SetCleanBusy(false, data.Items.Length == 0
                ? T("cleanerNothing", "Nothing to clean in the selected locations.")
                : string.Format(T("cleanerFound", "{0} items found in {1} categories"), data.Items.Length, _cleanBreakdown.Rows.Count));
            UpdateCleanSelection();
            LayoutCleanerTab();
            then?.Invoke();
        }

        // One row per category that actually contributed items, in
        // category-index order, starting fully checked.
        List<BreakdownRow> BuildCleanerBreakdownRows(CleanerPreviewData data)
        {
            List<BreakdownRow> rows = new List<BreakdownRow>();
            for (int c = 0; c < _cleanCatNames.Length; c++)
            {
                int items = 0;
                long bytes = 0;
                for (int i = 0; i < data.Items.Length; i++)
                {
                    if (data.Cats[i] != c) continue;
                    items++;
                    bytes += data.Sizes[i];
                }
                if (items == 0) continue;
                rows.Add(new BreakdownRow
                {
                    Name = _cleanCatNames[c],
                    Items = items,
                    Bytes = bytes,
                    State = CheckState.Checked,
                    Tint = CleanTints[c]
                });
            }
            return rows;
        }

        void CleanSelectedAsync()
        {
            if (_cleanBusy) return;
            if (listCleanPreview.Items.Count == 0 && !checkBin.Checked)
            {
                // Nothing previewed yet: analyse first, then re-enter so
                // the user still confirms the concrete list before deletion.
                AnalyzeCleanerAsync(() => { if (listCleanPreview.Items.Count > 0) CleanSelectedAsync(); });
                return;
            }

            List<int> idx = listCleanPreview.CheckedIndices.Cast<int>().ToList();
            if (!ConfirmCleanerDeletion(idx)) return;

            string[] targets = OrderCleanerTargets(idx);
            Dictionary<string, long> sizeOf = CleanerTargetSizes(idx);
            bool bin = checkBin.Checked;

            SetCleanBusy(true, T("cleanerCleaning", "Cleaning…"));
            CleanerCleanOutcome outcome = new CleanerCleanOutcome();
            Thread worker = new Thread(() =>
            {
                RunCleanerDeletion(targets, sizeOf, bin, outcome);
                UI(() => ReportCleanerOutcome(bin, outcome));
            });
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        // Confirmation covers the Recycle Bin too, even when it is the
        // only thing selected (emptying it is permanent). With nothing
        // selected at all no prompt is shown and the caller proceeds,
        // exactly as before.
        bool ConfirmCleanerDeletion(List<int> idx)
        {
            if (idx.Count == 0 && !checkBin.Checked) return true;
            long total = 0;
            foreach (int i in idx)
                if (i < _cleanItemSize.Length) total += _cleanItemSize[i];
            string msg = string.Format(T("cleanerConfirm", "Permanently delete {0} selected items ({1})?"), idx.Count, ByteSize.FromBytes(total));
            if (checkBin.Checked)
                msg += "\n" + T("cleanerConfirmBin", "The Recycle Bin will also be emptied permanently.");
            return FluentMessageBox.Show(this, msg, cleanDriveB.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        // Files before folders, deepest paths first, so a folder is only
        // attempted after everything selected inside it.
        string[] OrderCleanerTargets(List<int> idx)
        {
            return idx.Select(i => listCleanPreview.Items[i].ToString())
                .OrderBy(x => Directory.Exists(x) ? 1 : 0)
                .ThenByDescending(x => x.Count(ch => ch == '\\'))
                .ToArray();
        }

        Dictionary<string, long> CleanerTargetSizes(List<int> idx)
        {
            Dictionary<string, long> sizeOf = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (int i in idx)
                sizeOf[listCleanPreview.Items[i].ToString()] = i < _cleanItemSize.Length ? _cleanItemSize[i] : 0;
            return sizeOf;
        }

        static void RunCleanerDeletion(string[] targets, Dictionary<string, long> sizeOf, bool bin, CleanerCleanOutcome outcome)
        {
            try
            {
                if (bin) outcome.BinResult = CleanHelper.EmptyRecycleBin();
                CleanHelper.PreviewCleanList.Clear();
                CleanHelper.PreviewCleanList.AddRange(targets);
                CleanHelper.Clean();
                foreach (string t in targets)
                {
                    if (!File.Exists(t) && !Directory.Exists(t)) outcome.Freed += sizeOf[t];
                    else outcome.Remaining++;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.CleanSelected", ex.Message, ex.StackTrace);
            }
        }

        void ReportCleanerOutcome(bool bin, CleanerCleanOutcome outcome)
        {
            ResetCleanPreview();
            SetCleanBusy(false, null);
            bool binFailed = bin && outcome.BinResult != 0;
            if (outcome.Remaining > 0 || binFailed)
            {
                _cleanStatus.Tone = LabelTone.Danger;
                _cleanStatus.Text = string.Format(T("cleanerFreedPartial",
                    "Freed {0}, but {1} item(s) could not be deleted (in use or access denied).{2}"),
                    ByteSize.FromBytes(outcome.Freed), outcome.Remaining,
                    binFailed ? " " + string.Format(T("cleanerBinFailed", "Recycle Bin emptying reported error 0x{0:X8}."), outcome.BinResult) : string.Empty);
            }
            else
            {
                _cleanStatus.Tone = LabelTone.Success;
                _cleanStatus.Text = string.Format(T("cleanerFreed", "Done. Freed {0}"), ByteSize.FromBytes(outcome.Freed));
            }
            UpdateCleanSelection();
            LayoutCleanerTab();
        }

        void listCleanPreview_ItemCheckModern(object sender, ItemCheckEventArgs e)
        {
            if (_cleanBulk) return;
            // Debounce: ItemCheck fires before the checked set settles, so
            // recount once the burst of toggles goes quiet.
            _cleanCheckTimer.Stop();
            _cleanCheckTimer.Start();
        }

        void UpdateCleanSelection()
        {
            if (_cleanSelected == null) return;
            int total = listCleanPreview.Items.Count;
            long bytes = 0;
            int sel = 0;
            int[] on = new int[CleanTints.Length], all = new int[CleanTints.Length];
            for (int i = 0; i < _cleanItemCat.Length && i < total; i++) all[_cleanItemCat[i]]++;
            foreach (int i in listCleanPreview.CheckedIndices)
            {
                sel++;
                if (i < _cleanItemSize.Length) bytes += _cleanItemSize[i];
                if (i < _cleanItemCat.Length) on[_cleanItemCat[i]]++;
            }

            lblFootprint.Text = bytes > 0 ? ByteSize.FromBytes(bytes).ToString() : "-";
            _cleanSelected.Text = total == 0 ? string.Empty
                : string.Format(T("cleanerSelected", "{0} of {1} selected · {2}"), sel, total, ByteSize.FromBytes(bytes));

            SyncCleanerBreakdownStates(on, all);
        }

        // Mirrors the list's per-category checked fraction into each
        // breakdown row's tri-state.
        void SyncCleanerBreakdownStates(int[] on, int[] all)
        {
            foreach (BreakdownRow row in _cleanBreakdown.Rows)
            {
                int c = Array.IndexOf(_cleanCatNames, row.Name);
                if (c < 0) continue;
                if (on[c] == 0) row.State = CheckState.Unchecked;
                else if (on[c] == all[c]) row.State = CheckState.Checked;
                else row.State = CheckState.Indeterminate;
            }
            _cleanBreakdown.Invalidate();
        }

        void CleanBreakdown_RowToggled(object sender, int row)
        {
            if (row < 0 || row >= _cleanBreakdown.Rows.Count) return;
            int c = Array.IndexOf(_cleanCatNames, _cleanBreakdown.Rows[row].Name);
            if (c < 0) return;
            bool on = _cleanBreakdown.Rows[row].State == CheckState.Checked;
            _cleanBulk = true;
            listCleanPreview.BeginUpdate();
            for (int i = 0; i < _cleanItemCat.Length && i < listCleanPreview.Items.Count; i++)
                if (_cleanItemCat[i] == c) listCleanPreview.SetItemChecked(i, on);
            listCleanPreview.EndUpdate();
            _cleanBulk = false;
            UpdateCleanSelection();
        }
    }
}
