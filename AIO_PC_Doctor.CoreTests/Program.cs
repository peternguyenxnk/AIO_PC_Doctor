using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Win = System.Windows.Forms;

namespace AIO_PC_Doctor.CoreTests {
    /// <summary>
    /// Deterministic core tests for the pure-logic helpers:
    /// FileCompressorHelper, FileHashHelper hashing and duplicate
    /// detection, SnapshotDiffHelper diffing, and ReportRedactionHelper
    /// masking.
    ///
    /// No test framework and no extra packages: this console harness is
    /// part of the solution and runs as a post-build step of its own
    /// project (see the RunCoreTests target in the csproj), so the
    /// existing solution build in CI executes it and a failing test
    /// fails the build. Tests use only a fresh temp folder: no network,
    /// no admin rights, no user profile data. Exit code 0 = all pass.
    /// </summary>
    internal static class Program {
        static int passed;
        static int failed;
        static string root;

        [STAThread]
        static int Main()
        {
            root = Path.Combine(Path.GetTempPath(),
                "AIO_PC_DoctorCoreTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                Run("Catalog card initialization, resize and localization", TestCatalogCards);
                Run("File Search buttons, validation and filtered results", TestFileSearchButtons);
                Run("Late workspace backgrounds in both themes", TestWorkspaceBackgrounds);
                Run("Shell and Fonts production pages and Info shortcuts", TestShellRoutes);
                Run("MoonList populated before first activation no 1400", TestMoonListPopulatedCold); 
                Run("Display language and saved preferences", TestDisplayLanguages);
                Run("Partition type guards", TestPartitionTypes);
                Run("WinForms tab selection, theme and retained input", TestWorkspaceSwitch);
                Run("FileCompressorHelper folder ZIP, empty dir & self-recursion guard", TestCompressorFolderAndSelfRecursion);
                Run("FileCompressorHelper image compression & already-compressed skip", TestCompressorImageAndSkip);
                Run("FileCompressorHelper signed Office refusal & cancellation", TestCompressorOfficeSignedAndCancel);
                Run("WifiOptimizerHelper signal classification & dBm estimate", TestWifiClassifyAndDbm);
                Run("WifiOptimizerHelper netsh parsing & N/A fallback", TestWifiNetshParsing);
                Run("WifiOptimizerHelper channel overlap & recommendations", TestWifiChannels);
                Run("WifiOptimizerHelper health score, deductions & redaction export", TestWifiHealthAndExport);
                Run("FileHashHelper known hash vectors", TestHashVectors);
                Run("FileHashHelper empty file and large file streaming", TestHashStreaming);
                Run("FileHashHelper missing file and cancellation", TestHashErrors);
                Run("FileHashHelper duplicate detection", TestDuplicates);
                Run("SnapshotDiffHelper added/removed/changed", TestSnapshotDiff);
                Run("SnapshotDiffHelper identical and null snapshots", TestSnapshotDiffEmpty);
                Run("SnapshotDiffHelper text and HTML rendering", TestSnapshotDiffRender);
                Run("ReportRedactionHelper masks IPs", TestRedactIps);
                Run("ReportRedactionHelper masks Wi-Fi values", TestRedactWifi);
                Run("ReportRedactionHelper masks serials and MACs", TestRedactSerials);
                Run("ReportRedactionHelper masks usernames and paths", TestRedactUsernames);
                Run("ReportRedactionHelper toggles and defaults", TestRedactToggles);
                Run("ReportRedactionHelper leaves plain text alone", TestRedactPlainText);
                Run("TinyToolsHelper activation channel and masking", TestActivationParsing);
                Run("TinyToolsHelper hex page formatting", TestHexFormatting);
                Run("TinyToolsHelper offset and pattern parsing", TestHexParsing);
                Run("TinyToolsHelper streaming search", TestHexSearch);
                Run("PdfToolsHelper images merge split extract rotate reorder", TestPdfToolsImagesMergeSplit);
                Run("PdfToolsHelper metadata text encrypted refusal ranges", TestPdfToolsMetadataAndText);
                Run("SoftwareCatalogHelper diacritic search and filters", TestSoftwareSearch);
                Run("SoftwareCatalogHelper export formats and redaction", TestSoftwareExport);
                Run("SoftwareCatalogHelper notes round-trip", TestSoftwareNotes);
                Run("DriverBackupHelper INF preview parsing", TestDriverInfPreview);
                Run("DriverBackupHelper pnputil arguments and manifest", TestDriverBackupArgs);
                Run("SuppC autoruns protection rules", TestSuppCProtection);
                Run("SuppC wifi channel congestion", TestSuppCChannels);
                Run("SuppC file search folding and filters", TestSuppCSearch);
                Run("SuppC csv splitting", TestSuppCCsv);
                Run("RecoveryDiskHelper parses Recycle Bin $I v1/v2", TestRecycleInfoParse);
                Run("RecoveryDiskHelper rejects malformed $I", TestRecycleInfoInvalid);
                Run("RecoveryDiskHelper shadow path guard", TestShadowPathGuard);
                Run("RecoveryDiskHelper unique restore names", TestUniqueFileName);
                Run("RecoveryDiskHelper benchmark limits and math", TestBenchmarkLimits);
                Run("PortableAppsCatalog official link entries", TestOfficialLinkCatalog);
                Run("UI Variant A short tab names, no ellipsis", TestUiShortTabs);
                Run("UI compact banner description not red", TestUiBanner);
                Run("Startup MoonTabs resize no feedback loop", TestMoonTabsResizeStable);
                Run("AiSOC CIS adapter FAIL-only + severity + MITRE indicative", TestAiSocCisAdapter);
                Run("AiSOC YARA adapter match/incomplete/no-match honesty", TestAiSocYaraAdapter);
                Run("AiSOC correlation rules + explainable capped score", TestAiSocCorrelation);
                Run("AiSOC ledger approval gate + expiry decision", TestAiSocLedgerGate);
                Run("AiSOC redacted export + SHA-256 + disclaimer", TestAiSocExport); 
            }
            finally
            {
                try { Directory.Delete(root, true); }
                catch { /* best-effort temp cleanup */ }
            }

            Console.WriteLine("Core tests: " + passed + " passed, " +
                              failed + " failed.");
            return failed == 0 ? 0 : 1;
        }

        static void TestMoonListPopulatedCold()
        {
            foreach (int count in new[] { 0, 1, 25, 1000 })
            using (var form = new Win.Form())
            using (var tabs = new Win.TabControl { Dock = Win.DockStyle.Fill })
            {
                var first = new Win.TabPage("first");
                var second = new Win.TabPage("second");
                var list = new MoonList { Dock = Win.DockStyle.Fill };
                for (int i = 0; i < count; i++) list.Items.Add("item " + i);
                True(!list.IsHandleCreated, "cold handle absent " + count);
                second.Controls.Add(list);
                tabs.TabPages.Add(first); tabs.TabPages.Add(second);
                form.Controls.Add(tabs);
                form.Show();
                tabs.SelectedTab = second;
                form.PerformLayout(); list.Refresh();
                True(list.IsHandleCreated, "handle created " + count);
                True(list.DrawMode == Win.DrawMode.OwnerDrawFixed, "fixed draw " + count);
                True(list.ItemHeight >= list.Font.Height, "row height " + count);
                list.Font = new Font(list.Font.FontFamily, 14f);
                list.RefreshItemHeights();
                tabs.SelectedTab = first; tabs.SelectedTab = second;
                form.PerformLayout(); list.Refresh();
                form.Hide();
            }
        }

        static void TestCatalogCards()
        {
            foreach (string group in new[] { "General", "WindowsFeatures" })
            {
                var definitions = ToggleCatalog.ForTab(group);
                True(definitions.Count > 0, group);
                foreach (var definition in definitions)
                using (var card = new CatalogCard(definition))
                {
                    card.Width = 960;
                    card.RefreshLanguage();
                    card.Width = 320;
                    True(card.Controls.Count >= 4, definition.Id);
                }
            }
        }

        static void TestDisplayLanguages()
        {
            var english = OptionsHelper.DisplayStrings(LanguageCode.EN);
            foreach (LanguageCode code in Enum.GetValues(typeof(LanguageCode)))
            {
                var options = new Options { LanguageCode = code };
                var expected = code == LanguageCode.VN || code == LanguageCode.CN ? code : LanguageCode.EN;
                var saved = Newtonsoft.Json.JsonConvert.SerializeObject(options);
                var restored = Newtonsoft.Json.JsonConvert.DeserializeObject<Options>(saved);
                Equal(code, restored.PreferredLanguage, "saved preference " + code);
                Equal(expected, restored.LanguageCode, "effective language " + code);
                var strings = OptionsHelper.DisplayStrings(code);
                foreach (var key in english.Properties())
                    True(!string.IsNullOrWhiteSpace((string)strings[key.Name]), key.Name);
                if (expected == LanguageCode.EN)
                    True(Newtonsoft.Json.Linq.JToken.DeepEquals(english, strings), "English fallback " + code);
                else
                    True((string)strings["integratorStartAdd"] != (string)english["integratorStartAdd"], "localized Shell shortcut");
            }
            Equal(LanguageCode.EN, Options.EffectiveLanguage((LanguageCode)999), "unknown language");
            var invalid = Newtonsoft.Json.JsonConvert.DeserializeObject<Options>("{\"LanguageCode\":\"invalid\"}");
            Equal(LanguageCode.EN, invalid.LanguageCode, "invalid saved language");
        }

        static IEnumerable<Win.Control> Descendants(Win.Control parent)
        {
            foreach (Win.Control child in parent.Controls)
            {
                yield return child;
                foreach (var nested in Descendants(child)) yield return nested;
            }
        }

        static void TestFileSearchButtons()
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "button-search")).FullName;
            File.WriteAllText(Path.Combine(folder, "needle.txt"), "sample");
            File.WriteAllText(Path.Combine(folder, "needle.csv"), "excluded");
            using (var form = new Win.Form())
            using (var panel = new FastFileSearchPanel())
            {
                form.Controls.Add(panel);
                form.Show();
                var controls = Descendants(panel).ToArray();
                var buttons = controls.OfType<FluentButton>().ToDictionary(button => button.Text);
                var boxes = controls.OfType<Win.TextBox>().ToArray();
                var resultList = controls.OfType<Win.ListView>().Single();
                buttons["Copy path"].PerformClick();
                True(controls.Any(c => c.Text == "Select a result first."), "empty selection feedback");
                boxes[0].Text = Path.Combine(folder, "missing");
                buttons["Search"].PerformClick();
                True(controls.Any(c => c.Text == "That folder does not exist."), "missing folder feedback");
                boxes[0].Text = folder;
                boxes[1].Text = "needle";
                boxes[2].Text = "txt";
                buttons["Search"].PerformClick();
                var timer = System.Diagnostics.Stopwatch.StartNew();
                while (!buttons["Search"].Enabled && timer.ElapsedMilliseconds < 10000)
                {
                    Win.Application.DoEvents();
                    Thread.Sleep(5);
                }
                True(buttons["Search"].Enabled && !buttons["Cancel"].Enabled, "controls restored");
                Equal(1, resultList.Items.Count, "extension filter");
                Equal("needle.txt", resultList.Items[0].Text, "visible file");
            }
        }

        static void TestWorkspaceBackgrounds()
        {
            Palette original = ThemeManager.Current;
            Win.TabPage shell, registry;
            try
            {
                using (var owner = new MainForm(out shell, out registry, v => false, (v, enabled) => { }))
                using (shell)
                using (registry)
                {
                    var native = (Win.TabControl)owner.Controls.Find("tabCollection", true)[0];
                    owner.InitFileSearch();
                    var search = native.TabPages["fastFileSearchPage"];
                    True(search != null && search.Controls[0] is FastFileSearchPanel, "standalone File Search");
                    True(owner.SelectWorkspacePage(search), "File Search selection");
                    owner.DoctorAction("h3");
                    Equal("appsTab", native.SelectedTab.Name, "Dashboard Apps fallback");
                    owner.DoctorAction("h9");
                    Equal("cleanerTab", native.SelectedTab.Name, "Dashboard Maintenance fallback");
                    using (var container = new Win.Panel())
                    using (var nested = new MoonTabs())
                    {
                        search.Controls.Add(container);
                        container.Controls.Add(nested);
                        var target = new Win.TabPage("Audit");
                        nested.TabPages.Add(target);
                        True(owner.SelectWorkspacePage(target), "nested route through panel");
                        True(native.SelectedTab == search && nested.SelectedTab == target, "visible ancestor path");
                    }
                    foreach (var name in new[] { "overviewTab", "playbooksTab", "universalTab", "registryFixerTab",
                        "appsTab", "restoreUndoTab", "cisBenchmarkTab", "yaraScannerTab", "pingerTab",
                        "indiciumTab", "cleanerTab", "applicationConfigTab", "optionsTab" })
                    foreach (var initial in new[] { ThemeMode.Dark, ThemeMode.Light })
                    using (var host = new Win.Form { ShowInTaskbar = false, Opacity = 0, Size = new Size(920, 560) })
                    using (var outer = new MoonTabs { Dock = Win.DockStyle.Fill })
                    {
                        var workspace = new Win.TabPage { Name = name };
                        var input = new Win.TextBox { Text = "retained", Left = 40, Top = 40 };
                        workspace.Controls.Add(input);
                        outer.TabPages.Add(workspace);
                        host.Controls.Add(outer);
                        ThemeManager.SetTheme(initial, original.Accent);
                        ThemeManager.Apply(host);
                        owner.AddAboutTab(workspace);
                        host.Show();
                        var tabs = (MoonTabs)workspace.Controls[0];
                        var main = tabs.TabPages["workspaceMainPage"];
                        True(main != null && main.AutoScroll && tabs.SelectedTab == main, name + " landing page");
                        var other = initial == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark;
                        foreach (var mode in new[] { initial, other, initial })
                        {
                            if (ThemeManager.Current.Mode != mode)
                            {
                                ThemeManager.SetTheme(mode, original.Accent);
                                ThemeManager.Apply(host, outer);
                            }
                            foreach (Win.TabPage page in tabs.TabPages)
                            {
                                True(!page.UseVisualStyleBackColor, name + " custom background");
                                Equal(ThemeManager.Current.WindowBg.ToArgb(), page.BackColor.ToArgb(),
                                    name + " " + page.Name + " " + mode);
                            }
                            tabs.SelectedIndex = 0;
                            tabs.SelectedTab = main;
                            True(main.Visible && input.Parent == main && input.Text == "retained", name + " state");
                            using (var image = new Bitmap(main.Width, main.Height))
                            {
                                main.DrawToBitmap(image, main.ClientRectangle);
                                Equal(ThemeManager.Current.WindowBg.ToArgb(), image.GetPixel(8, 8).ToArgb(),
                                    name + " painted margin " + mode);
                            }
                        }
                    }
                }
            }
            finally { ThemeManager.SetTheme(original.Mode, original.Accent); }
        }

        static void TestShellRoutes()
        {
            var original = OptionsHelper.CurrentOptions;
            object originalStrings = OptionsHelper.TranslationList;
            try
            {
                OptionsHelper.CurrentOptions = new Options();
                OptionsHelper.LoadTranslation();
                CheckTweakPages();
            }
            finally
            {
                OptionsHelper.CurrentOptions = original;
                OptionsHelper.TranslationList = originalStrings;
            }
        }

        static void CheckTweakPages()
        {
            Win.TabPage shell, registry;
            var states = new HashSet<string>();
            int writes = 0;
            using (var owner = new MainForm(out shell, out registry, v => states.Contains(v.Id),
                (v, enabled) => { writes++; if (enabled) states.Add(v.Id); else states.Remove(v.Id); }))
            using (var host = new Win.Form { ShowInTaskbar = false, Opacity = 0, Size = new Size(1120, 760) })
            using (var outer = new MoonTabs { Dock = Win.DockStyle.Fill })
            {
                outer.TabPages.Add(shell);
                outer.TabPages.Add(registry);
                host.Controls.Add(outer);
                host.Show();
                var tabs = (MoonTabs)shell.Controls.Find("synapse", true)[0];
                Equal(8, tabs.TabCount, "About and seven Shell pages");
                tabs.SelectedTab = tabs.TabPages["integratorInfoTab"];
                ((Win.Button)shell.Controls.Find("integratorStartAdd", true)[0]).PerformClick();
                Equal("tabPage8", tabs.SelectedTab.Name, "Add shortcut");
                var input = (Win.TextBox)shell.Controls.Find("txtItemName", true)[0];
                True(input.Visible && input.Enabled && !input.ReadOnly, "editable Add form");
                foreach (string radio in new[] { "radioFolder", "radioLink", "radioFile", "radioProgram", "radioCommand" })
                {
                    ((Win.RadioButton)shell.Controls.Find(radio, true)[0]).Checked = true;
                    Equal(radio == "radioCommand" || radio == "radioLink",
                        !((Win.TextBox)shell.Controls.Find("txtItem", true)[0]).ReadOnly, radio);
                }
                input.Text = "retained";
                foreach (LanguageCode code in new[] { LanguageCode.VN, LanguageCode.CN, LanguageCode.TW, LanguageCode.EN })
                {
                    OptionsHelper.CurrentOptions.LanguageCode = code;
                    OptionsHelper.LoadTranslation();
                    owner.RefreshShellCaptions();
                    foreach (var verb in ContextMenuHelper.Verbs)
                    {
                        var box = (Win.CheckBox)shell.Controls.Find(verb.Id, true)[0];
                        Equal(code == LanguageCode.VN ? verb.Vi : code == LanguageCode.CN ? verb.Zh : verb.En,
                            box.Text, "shell caption " + verb.Id);
                        True(box.Parent.Top >= tabs.Bottom, "footer clear of page");
                    }
                }
                Equal(0, writes, "language did not write shell state");
                foreach (var verb in ContextMenuHelper.Verbs)
                {
                    var box = (Win.CheckBox)shell.Controls.Find(verb.Id, true)[0];
                    box.Checked = true;
                    True(states.Contains(verb.Id), "register " + verb.Id);
                    box.Checked = false;
                    True(!states.Contains(verb.Id), "remove " + verb.Id);
                }
                Equal(14, writes, "one callback per simulated change");
                tabs.SelectedTab = tabs.TabPages["integratorInfoTab"];
                ((Win.Button)shell.Controls.Find("integratorStartRun", true)[0]).PerformClick();
                Equal("tabPage11", tabs.SelectedTab.Name, "Run shortcut");
                var pivot = System.Linq.Enumerable.Single(System.Linq.Enumerable.OfType<PivotStrip>(shell.Controls));
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var mouseDown = typeof(PivotStrip).GetMethod("OnMouseDown", flags);
                var rects = (List<Rectangle>)typeof(PivotStrip).GetField("_items", flags).GetValue(pivot);
                string[] expectedControls = { null, "integratorStartRun", "txtItemName", "listDesktopItems", "PMB",
                    "txtRunKeyword", "txtSysVar", "listFonts" };
                for (int i = 0; i < 64; ++i)
                {
                    if (i % 8 == 0) host.Width = i % 16 == 0 ? 800 : 1120;
                    int index = i % tabs.TabCount;
                    Rectangle r = rects[index];
                    mouseDown.Invoke(pivot, new object[] { new Win.MouseEventArgs(Win.MouseButtons.Left, 1,
                        r.Left + r.Width / 2, r.Top + r.Height / 2, 0) });
                    if (index > 0)
                        True(tabs.SelectedTab.Controls.Find(expectedControls[index], true)[0].Visible, expectedControls[index]);
                    Equal(i % tabs.TabCount, tabs.SelectedIndex, "nested selected index");
                    foreach (Win.TabPage page in tabs.TabPages)
                        Equal(page == tabs.SelectedTab, page.Visible, "page visibility " + page.Name);
                }
                Equal("retained", input.Text, "Shell input survived navigation");
                outer.SelectedTab = registry;
                var fix = registry.Controls.Find("regFixB", true)[0];
                string[] checks = { "checkTaskManager", "checkCommandPrompt", "checkControlPanel", "checkFolderOptions",
                    "checkRunDialog", "checkContextMenu", "checkRegistryEditor", "checkFirewall" };
                foreach (string name in checks) ((Win.CheckBox)registry.Controls.Find(name, true)[0]).Checked = false;
                True(fix.Visible && !fix.Enabled, "empty Registry selection");
                foreach (string name in checks)
                {
                    var check = (Win.CheckBox)registry.Controls.Find(name, true)[0];
                    check.Checked = true;
                    True(check.Visible && fix.Enabled, name);
                    check.Checked = false;
                    True(!fix.Enabled, "cleared " + name);
                }
            }
        }

        static void TestWorkspaceSwitch()
        {
            Palette original = ThemeManager.Current;
            var language = OptionsHelper.CurrentOptions.LanguageCode;
            using (var form = new System.Windows.Forms.Form { ShowInTaskbar = false, Opacity = 0 })
            using (var tabs = new MoonTabs { Dock = System.Windows.Forms.DockStyle.Fill })
            {
                var first = new System.Windows.Forms.TabPage("A");
                var second = new System.Windows.Forms.TabPage("B");
                var input = new System.Windows.Forms.TextBox { Text = "preserve me" };
                second.Controls.Add(input);
                tabs.TabPages.Add(first);
                tabs.TabPages.Add(second);
                form.Controls.Add(tabs);
                try
                {
                    form.Show();
                    for (int i = 0; i < 60; ++i)
                    {
                        tabs.SelectedTab = i % 2 == 0 ? second : first;
                        if (i % 5 == 0)
                        {
                            ThemeManager.SetTheme(i % 10 == 0 ? ThemeMode.Dark : ThemeMode.Light, original.Accent);
                            ThemeManager.Apply(form, tabs);
                        }
                        OptionsHelper.CurrentOptions.LanguageCode = i % 2 == 0 ? LanguageCode.VN : LanguageCode.EN;
                        I18n.Apply(tabs.SelectedTab);
                        Equal(i % 2 == 0 ? 1 : 0, tabs.SelectedIndex, "active tab");
                        Equal("preserve me", input.Text, "retained input");
                    }
                    True(input.IsHandleCreated, "second page created");
                }
                finally
                {
                    OptionsHelper.CurrentOptions.LanguageCode = language;
                    ThemeManager.SetTheme(original.Mode, original.Accent);
                }
            }
        }

        static void TestPartitionTypes()
        {
            True(PurgeHelper.IsLdmPartition(0x42, null), "MBR dynamic");
            True(PurgeHelper.IsLdmPartition(0, "{5808C8AA-7E8F-42E0-85D2-E1E90434CFB3}"), "LDM metadata");
            True(PurgeHelper.IsLdmPartition(0, "af9b60a0-1431-4f62-bc68-3311714a69ad"), "LDM data");
            True(!PurgeHelper.IsLdmPartition(7, ""), "ordinary partition");
        }

        static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[FAIL] " + name + ": " +
                                  ex.GetType().Name + ": " + ex.Message);
            }
        }

        // ------------------------------------------------------ assertions

        static void True(bool condition, string what)
        {
            if (!condition) throw new Exception("Expected true: " + what);
        }

        static void Equal<T>(T expected, T actual, string what)
        {
            if (!object.Equals(expected, actual))
                throw new Exception(what + ": expected <" + expected +
                                    "> but got <" + actual + ">");
        }

        static void SeqEqual(int[] expected, IList<int> actual, string what)
        {
            Equal(expected.Length, actual.Count, what + " count");
            for (int i = 0; i < expected.Length; i++)
                Equal(expected[i], actual[i], what + "[" + i + "]");
        }

        static void Contains(string text, string needle, string what)
        {
            True(text != null && text.IndexOf(needle, StringComparison.Ordinal) >= 0,
                what + " contains <" + needle + "> (actual: " + text + ")");
        }

        static void NotContains(string text, string needle, string what)
        {
            True(text == null || text.IndexOf(needle, StringComparison.Ordinal) < 0,
                what + " must not contain <" + needle + "> (actual: " + text + ")");
        }

        static void Throws<T>(Action action, string what) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception(what + ": expected " + typeof(T).Name);
        }

        // ------------------------------------------------------ PDF helpers

        static string Sub(string name)
        {
            string dir = Path.Combine(root, name);
            Directory.CreateDirectory(dir);
            return dir;
        }

        // ------------------------------------------------------ FileCompressorHelper

        static void TestCompressorFolderAndSelfRecursion()
        {
            string dir = Sub("compressor-folder");
            string src = Path.Combine(dir, "src");
            string sub = Path.Combine(src, "logs");
            string emptyDir = Path.Combine(src, "empty_sub");
            string outDir = Path.Combine(src, "out_inside");
            Directory.CreateDirectory(sub);
            Directory.CreateDirectory(emptyDir);
            Directory.CreateDirectory(outDir);

            string logPath = Path.Combine(sub, "app.log");
            File.WriteAllText(logPath, new string('A', 4096));
            File.WriteAllText(Path.Combine(src, "Thumbs.db"), "junk");
            File.WriteAllText(Path.Combine(src, "~$temp.docx"), "lock");

            List<FileCompressorHelper.ItemResult> results =
                FileCompressorHelper.CompressBatch(
                    new List<string> { src }, outDir,
                    new FileCompressorHelper.Options(),
                    CancellationToken.None, null, null);

            Equal(1, results.Count, "folder result count");
            Equal("OK", results[0].Status, "folder status");
            True(File.Exists(results[0].OutputPath), "zip exists");
            True(FileCompressorHelper.VerifyOutput(results[0].OutputPath) == null,
                "zip verifies cleanly");

            using (ZipArchive zip = ZipFile.OpenRead(results[0].OutputPath))
            {
                bool hasLog = false;
                bool hasEmpty = false;
                bool hasThumbs = false;
                bool hasLock = false;
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (entry.FullName == "logs/app.log") hasLog = true;
                    if (entry.FullName == "empty_sub/") hasEmpty = true;
                    if (entry.FullName.IndexOf("Thumbs.db", StringComparison.OrdinalIgnoreCase) >= 0)
                        hasThumbs = true;
                    if (entry.FullName.IndexOf("~$temp.docx", StringComparison.OrdinalIgnoreCase) >= 0)
                        hasLock = true;
                }
                True(hasLog, "log file packed");
                True(hasEmpty, "empty dir preserved");
                True(!hasThumbs, "Thumbs.db skipped");
                True(!hasLock, "Office lock file skipped");
            }
        }

        static void TestCompressorImageAndSkip()
        {
            string dir = Sub("compressor-img");
            string outDir = Path.Combine(dir, "out");
            string bmpPath = Path.Combine(dir, "sample.bmp");
            using (Bitmap bmp = new Bitmap(240, 180, PixelFormat.Format24bppRgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.SteelBlue);
                bmp.Save(bmpPath, ImageFormat.Bmp);
            }

            string zipPath = Path.Combine(dir, "already.zip");
            File.WriteAllBytes(zipPath, new byte[] { 80, 75, 5, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });

            List<FileCompressorHelper.ItemResult> results =
                FileCompressorHelper.CompressBatch(
                    new List<string> { bmpPath, zipPath }, outDir,
                    new FileCompressorHelper.Options
                    {
                        Preset = FileCompressorHelper.Preset.Web,
                        StripMetadata = true
                    },
                    CancellationToken.None, null, null);

            Equal(2, results.Count, "two items processed");
            Equal("OK", results[0].Status, "bmp compressed");
            True(results[0].AfterBytes < results[0].BeforeBytes, "bmp shrunk");
            Equal("SKIPPED", results[1].Status, "zip skipped honestly");
        }

        static void TestCompressorOfficeSignedAndCancel()
        {
            string dir = Sub("compressor-office");
            string outDir = Path.Combine(dir, "out");
            string signedDocx = Path.Combine(dir, "signed.docx");
            using (FileStream fs = new FileStream(signedDocx, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                ZipArchiveEntry ct = zip.CreateEntry("[Content_Types].xml");
                using (StreamWriter w = new StreamWriter(ct.Open()))
                    w.Write("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");
                ZipArchiveEntry sig = zip.CreateEntry("_xmlsignatures/sig1.xml");
                using (StreamWriter w = new StreamWriter(sig.Open()))
                    w.Write("<Signature/>");
            }

            List<FileCompressorHelper.ItemResult> results =
                FileCompressorHelper.CompressBatch(
                    new List<string> { signedDocx }, outDir,
                    new FileCompressorHelper.Options(),
                    CancellationToken.None, null, null);

            Equal(1, results.Count, "signed docx count");
            Equal("SKIPPED", results[0].Status, "signed docx skipped");
            True(results[0].Detail.IndexOf("signature", StringComparison.OrdinalIgnoreCase) >= 0,
                "signed docx detail mentions signature");

            CancellationTokenSource cts = new CancellationTokenSource();
            cts.Cancel();
            bool cancelled = false;
            try
            {
                FileCompressorHelper.CompressBatch(
                    new List<string> { signedDocx }, outDir,
                    new FileCompressorHelper.Options(),
                    cts.Token, null, null);
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }
            True(cancelled, "cancelled token throws OperationCanceledException");
        }

        // ------------------------------------------------------ WifiOptimizerHelper

        static void TestWifiClassifyAndDbm()
        {
            Equal(WifiOptimizerHelper.SignalTier.Weak, WifiOptimizerHelper.ClassifySignal(20), "20% weak");
            Equal(WifiOptimizerHelper.SignalTier.Fair, WifiOptimizerHelper.ClassifySignal(50), "50% fair");
            Equal(WifiOptimizerHelper.SignalTier.Good, WifiOptimizerHelper.ClassifySignal(70), "70% good");
            Equal(WifiOptimizerHelper.SignalTier.Excellent, WifiOptimizerHelper.ClassifySignal(90), "90% excellent");
            Equal(-100, WifiOptimizerHelper.EstimateDbm(0), "0% -> -100 dBm");
            Equal(-50, WifiOptimizerHelper.EstimateDbm(100), "100% -> -50 dBm");
            Equal(-60, WifiOptimizerHelper.EstimateDbm(80), "80% -> -60 dBm");
        }

        static void TestWifiNetshParsing()
        {
            string ifaceSample =
                "Name                   : Wi-Fi\r\n" +
                "State                  : connected\r\n" +
                "SSID                   : Corp-WiFi\r\n" +
                "AP BSSID               : aa-bb-cc-11-22-33\r\n" +
                "Radio type             : 802.11ax\r\n" +
                "Band                   : 5 GHz\r\n" +
                "Channel                : 36\r\n" +
                "Receive rate (Mbps)    : 866.7\r\n" +
                "Transmit rate (Mbps)   : 650\r\n" +
                "Authentication         : WPA2-Personal\r\n" +
                "Cipher                 : CCMP\r\n" +
                "Signal                 : 76%\r\n";

            var iface = WifiOptimizerHelper.ParseInterfaceOutput(ifaceSample);
            True(iface.Connected, "interface connected");
            Equal("Corp-WiFi", iface.Ssid, "ssid parsed");
            Equal("AA:BB:CC:11:22:33", iface.Bssid, "bssid normalized");
            Equal(WifiOptimizerHelper.WifiBand.Band5GHz, iface.Band, "5 GHz band");
            Equal(36, iface.Channel, "channel 36");
            True(!iface.ChannelWidthMhz.HasValue, "missing width stays null/N/A");
            Equal(76, iface.SignalPercent, "signal 76%");
            Equal(866.7, iface.RxRateMbps.Value, "rx rate parsed");

            string netsSample =
                "SSID 1 : Corp-WiFi\r\n" +
                "    Authentication          : WPA2-Personal\r\n" +
                "    Encryption              : CCMP\r\n" +
                "    BSSID 1                 : aa:bb:cc:11:22:33\r\n" +
                "         Signal             : 76%\r\n" +
                "         Radio type         : 802.11ax\r\n" +
                "         Channel            : 36\r\n" +
                "    BSSID 2                 : aa:bb:cc:11:22:44\r\n" +
                "         Signal             : 32%\r\n" +
                "         Radio type         : 802.11n\r\n" +
                "         Channel            : 6\r\n";

            var bssids = WifiOptimizerHelper.ParseNetworksBssidOutput(netsSample, iface.Bssid);
            Equal(2, bssids.Count, "two distinct BSSIDs parsed");
            True(bssids[0].IsConnected, "strongest matching BSSID flagged connected");
            Equal(WifiOptimizerHelper.WifiBand.Band24GHz, bssids[1].Band, "second BSSID is 2.4 GHz");
        }

        static void TestWifiChannels()
        {
            var bssids = new List<WifiOptimizerHelper.WifiBssInfo>
            {
                new WifiOptimizerHelper.WifiBssInfo { Band = WifiOptimizerHelper.WifiBand.Band24GHz, Channel = 1, SignalPercent = 85 },
                new WifiOptimizerHelper.WifiBssInfo { Band = WifiOptimizerHelper.WifiBand.Band24GHz, Channel = 3, SignalPercent = 70 },
                new WifiOptimizerHelper.WifiBssInfo { Band = WifiOptimizerHelper.WifiBand.Band24GHz, Channel = 6, SignalPercent = 60 },
                new WifiOptimizerHelper.WifiBssInfo { Band = WifiOptimizerHelper.WifiBand.Band5GHz, Channel = 36, SignalPercent = 80 }
            };

            var c24 = WifiOptimizerHelper.AnalyzeChannels(bssids, WifiOptimizerHelper.WifiBand.Band24GHz);
            var ch1 = c24.Find(m => m.Channel == 1);
            var ch11 = c24.Find(m => m.Channel == 11);
            True(ch1.OverlapCount > 0, "channel 1 sees overlap from channel 3");
            True(ch11.IsRecommended, "channel 11 recommended on 2.4 GHz");

            var c5 = WifiOptimizerHelper.AnalyzeChannels(bssids, WifiOptimizerHelper.WifiBand.Band5GHz);
            var ch36 = c5.Find(m => m.Channel == 36);
            True(ch36.DirectCount == 1 && !ch36.IsRecommended, "busy 5 GHz channel 36 not recommended");
            True(c5.Exists(m => m.IsRecommended), "a clean 5 GHz channel is recommended");
        }

        static void TestWifiHealthAndExport()
        {
            var iface = new WifiOptimizerHelper.WifiInterfaceInfo
            {
                Connected = true,
                Ssid = "OfficeNet",
                Bssid = "AA:BB:CC:11:22:33",
                Band = WifiOptimizerHelper.WifiBand.Band24GHz,
                Channel = 6,
                SignalPercent = 35,
                EstimatedDbm = WifiOptimizerHelper.EstimateDbm(35),
                Authentication = "Open",
                GatewayLatencyMs = 80
            };
            var bssids = new List<WifiOptimizerHelper.WifiBssInfo>
            {
                new WifiOptimizerHelper.WifiBssInfo { Ssid = "OfficeNet", Bssid = "AA:BB:CC:11:22:33", Band = WifiOptimizerHelper.WifiBand.Band24GHz, Channel = 6, SignalPercent = 35, EstimatedDbm = -83, Authentication = "Open", IsConnected = true },
                new WifiOptimizerHelper.WifiBssInfo { Ssid = "OfficeNet", Bssid = "AA:BB:CC:11:22:55", Band = WifiOptimizerHelper.WifiBand.Band5GHz, Channel = 36, SignalPercent = 65, EstimatedDbm = -68, Authentication = "WPA2-Personal" }
            };
            var c24 = WifiOptimizerHelper.AnalyzeChannels(bssids, WifiOptimizerHelper.WifiBand.Band24GHz);
            var c5 = WifiOptimizerHelper.AnalyzeChannels(bssids, WifiOptimizerHelper.WifiBand.Band5GHz);
            var c6 = WifiOptimizerHelper.AnalyzeChannels(bssids, WifiOptimizerHelper.WifiBand.Band6GHz);
            var health = WifiOptimizerHelper.ComputeHealth(iface, bssids, c24, c5, c6);

            True(health.Score < 50, "weak signal + open security + 2.4GHz + high latency deducts strongly");
            Equal(1, health.WeakCount, "1 weak BSSID counted");
            Equal(1, health.DistWeak, "distribution weak = 1");
            Equal(1, health.DistGood, "distribution good = 1");

            var snap = new WifiOptimizerHelper.WifiScanSnapshot
            {
                Timestamp = DateTime.Now,
                Interface = iface,
                Bssids = bssids,
                Channels24 = c24,
                Channels5 = c5,
                Channels6 = c6,
                Health = health,
                Controller = new WifiOptimizerHelper.DisconnectedControllerProvider()
            };
            var opt = new ReportRedactionOptions { MaskWifi = true, MaskSerials = true, MaskIpAddresses = true };
            string csv = WifiOptimizerHelper.ExportCsv(snap, opt);
            string html = WifiOptimizerHelper.ExportHtml(snap, opt, 0);
            True(csv.Contains("[SSID-MASKED]") && !csv.Contains("OfficeNet"), "CSV masks SSID");
            True(csv.Contains("AA:BB:CC:XX:XX:XX") && !csv.Contains("11:22:33"), "CSV masks BSSID");
            True(html.Contains("[SSID-MASKED]") && html.Contains("No Wi-Fi controller connected"), "HTML masks SSID and states controller limit");
        }

        // ------------------------------------------------------ FileHashHelper

        static string WriteBytes(string dir, string name, byte[] bytes)
        {
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, bytes);
            return path;
        }

        static void TestHashVectors()
        {
            string dir = Sub("hash-vectors");
            string path = WriteBytes(dir, "abc.bin",
                Encoding.ASCII.GetBytes("abc"));
            FileHashHelper.HashResult result = FileHashHelper.ComputeHashes(
                path, CancellationToken.None, null);
            Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
                result.Sha256, "SHA-256 of abc");
            Equal("a9993e364706816aba3e25717850c26c9cd0d89d",
                result.Sha1, "SHA-1 of abc");
            Equal("900150983cd24fb0d6963f7d28e17f72",
                result.Md5, "MD5 of abc");
            Equal(3L, result.Size, "size of abc");
            Equal(result.Sha256,
                FileHashHelper.ComputeSha256(path, CancellationToken.None),
                "ComputeSha256 agrees with ComputeHashes");
        }

        static void TestHashStreaming()
        {
            string dir = Sub("hash-streaming");
            string empty = WriteBytes(dir, "empty.bin", new byte[0]);
            FileHashHelper.HashResult emptyResult = FileHashHelper.ComputeHashes(
                empty, CancellationToken.None, null);
            Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                emptyResult.Sha256, "SHA-256 of empty file");
            Equal(0L, emptyResult.Size, "empty file size");

            // Larger than the 1 MB streaming buffer, deterministic bytes.
            byte[] data = new byte[2500000];
            for (int i = 0; i < data.Length; i++) data[i] = (byte)(i % 251);
            string big = WriteBytes(dir, "big.bin", data);
            string expected;
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder sb = new StringBuilder();
                foreach (byte b in sha.ComputeHash(data))
                    sb.Append(b.ToString("x2"));
                expected = sb.ToString();
            }
            FileHashHelper.HashResult bigResult = FileHashHelper.ComputeHashes(
                big, CancellationToken.None, null);
            Equal(expected, bigResult.Sha256, "streamed SHA-256 matches one-shot");
            Equal(2500000L, bigResult.Size, "streamed size");
        }

        static void TestHashErrors()
        {
            string dir = Sub("hash-errors");
            Throws<FileNotFoundException>(
                delegate
                {
                    FileHashHelper.ComputeHashes(
                        Path.Combine(dir, "nope.bin"),
                        CancellationToken.None, null);
                },
                "missing file throws");

            string path = WriteBytes(dir, "data.bin",
                Encoding.ASCII.GetBytes("some data"));
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                cts.Cancel();
                Throws<OperationCanceledException>(
                    delegate
                    {
                        FileHashHelper.ComputeHashes(path, cts.Token, null);
                    },
                    "cancelled token throws");
            }
        }

        static void TestDuplicates()
        {
            string dir = Sub("duplicates");
            string sub = Path.Combine(dir, "sub");
            Directory.CreateDirectory(sub);
            byte[] dupContent = new byte[1000];
            byte[] otherContent = new byte[1000];
            for (int i = 0; i < dupContent.Length; i++)
            {
                dupContent[i] = (byte)(i % 97);
                otherContent[i] = (byte)(255 - (i % 97));
            }
            WriteBytes(dir, "dup1.bin", dupContent);
            WriteBytes(sub, "dup2.bin", dupContent);
            WriteBytes(dir, "unique-same-size.bin", otherContent);
            WriteBytes(dir, "empty1.bin", new byte[0]);
            WriteBytes(dir, "empty2.bin", new byte[0]);
            WriteBytes(dir, "small.txt", Encoding.ASCII.GetBytes("small"));

            FileHashHelper.DuplicateScanResult result =
                FileHashHelper.FindDuplicates(dir, CancellationToken.None, null);
            Equal(6, result.FilesSeen, "files seen");
            Equal(3, result.FilesHashed, "only same-size candidates hashed");
            Equal(0, result.Errors, "scan errors");
            Equal(1, result.Groups.Count, "one duplicate group");
            Equal(2, result.Groups[0].Files.Count, "group file count");
            Equal(1000L, result.Groups[0].Size, "group size");
            Equal(1000L, result.ReclaimableBytes, "reclaimable bytes");
        }

        // ------------------------------------------------------ SnapshotDiffHelper

        static SnapshotDiffHelper.Snapshot MakeSnapshot(string name,
            Dictionary<string, Dictionary<string, string>> groups)
        {
            return new SnapshotDiffHelper.Snapshot
            {
                Name = name,
                CreatedLocal = "2026-01-01 00:00:00",
                Groups = groups
            };
        }

        static Dictionary<string, string> Group(params string[] keyValues)
        {
            Dictionary<string, string> group = new Dictionary<string, string>();
            for (int i = 0; i < keyValues.Length; i += 2)
                group[keyValues[i]] = keyValues[i + 1];
            return group;
        }

        static SnapshotDiffHelper.DiffLine FindLine(
            List<SnapshotDiffHelper.DiffLine> lines, string category, string key)
        {
            foreach (SnapshotDiffHelper.DiffLine line in lines)
            {
                if (line.Category == category && line.Key == key)
                    return line;
            }
            throw new Exception("Diff line not found: " + category + "/" + key);
        }

        static void TestSnapshotDiff()
        {
            SnapshotDiffHelper.Snapshot before = MakeSnapshot("Before",
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Services", Group("wuauserv", "Running", "BITS", "Stopped") },
                    { "Health", Group("Score", "90") }
                });
            SnapshotDiffHelper.Snapshot after = MakeSnapshot("After",
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Services", Group("wuauserv", "Stopped", "Spooler", "Running") },
                    { "Health", Group("Score", "90") },
                    { "Network", Group("Ethernet", "up") }
                });

            List<SnapshotDiffHelper.DiffLine> lines =
                SnapshotDiffHelper.Diff(before, after);
            Equal(4, lines.Count, "diff line count");
            Equal("Network", lines[0].Category,
                "categories sorted alphabetically");

            SnapshotDiffHelper.DiffLine changed =
                FindLine(lines, "Services", "wuauserv");
            Equal("Changed", changed.Kind, "changed kind");
            Equal("Running", changed.Before, "changed before value");
            Equal("Stopped", changed.After, "changed after value");

            SnapshotDiffHelper.DiffLine removed =
                FindLine(lines, "Services", "BITS");
            Equal("Removed", removed.Kind, "removed kind");
            Equal("Stopped", removed.Before, "removed before value");
            Equal("-", removed.After, "removed after placeholder");

            SnapshotDiffHelper.DiffLine added =
                FindLine(lines, "Services", "Spooler");
            Equal("Added", added.Kind, "added kind");
            Equal("-", added.Before, "added before placeholder");
            Equal("Running", added.After, "added after value");

            SnapshotDiffHelper.DiffLine newCategory =
                FindLine(lines, "Network", "Ethernet");
            Equal("Added", newCategory.Kind, "new category entries are added");
        }

        static void TestSnapshotDiffEmpty()
        {
            Dictionary<string, Dictionary<string, string>> groups =
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Health", Group("Score", "90") }
                };
            SnapshotDiffHelper.Snapshot a = MakeSnapshot("A", groups);
            SnapshotDiffHelper.Snapshot b = MakeSnapshot("B",
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Health", Group("Score", "90") }
                });
            Equal(0, SnapshotDiffHelper.Diff(a, b).Count,
                "identical snapshots have no diff");
            Equal(0, SnapshotDiffHelper.Diff(null, b).Count,
                "null before snapshot");
            Equal(0, SnapshotDiffHelper.Diff(a, null).Count,
                "null after snapshot");
        }

        static void TestSnapshotDiffRender()
        {
            SnapshotDiffHelper.Snapshot before = MakeSnapshot("Before",
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Services", Group("wuauserv", "Running") }
                });
            SnapshotDiffHelper.Snapshot after = MakeSnapshot("After",
                new Dictionary<string, Dictionary<string, string>>
                {
                    { "Services", Group("wuauserv", "<b>Stopped</b> & gone") }
                });
            List<SnapshotDiffHelper.DiffLine> lines =
                SnapshotDiffHelper.Diff(before, after);

            string text = SnapshotDiffHelper.DiffText(before, after, lines);
            Contains(text, "Differences: 1", "diff text count");
            Contains(text, "[Changed] wuauserv: Running  ->  <b>Stopped</b> & gone",
                "diff text line");

            string noDiff = SnapshotDiffHelper.DiffText(before, before,
                SnapshotDiffHelper.Diff(before, before));
            Contains(noDiff, "No differences", "diff text empty state");

            string html = SnapshotDiffHelper.DiffHtml(before, after, lines);
            Contains(html, "&lt;b&gt;Stopped&lt;/b&gt; &amp; gone",
                "diff HTML escapes values");
            NotContains(html, "<b>Stopped</b>", "diff HTML has no raw markup");
        }

        // ------------------------------------------------------ ReportRedactionHelper

        static string RedactAll(string text)
        {
            return ReportRedactionHelper.Redact(text,
                new ReportRedactionOptions());
        }

        static void TestRedactIps()
        {
            string result = RedactAll(
                "Server 192.168.10.25, DNS 8.8.8.8, " +
                "v6 2001:0db8:85a3:0000:0000:8a2e:0370:7334, link fe80::1ff:fe23:4567");
            NotContains(result, "192.168.10.25", "IPv4 masked");
            NotContains(result, "8.8.8.8", "DNS IPv4 masked");
            NotContains(result, "2001:0db8", "IPv6 masked");
            NotContains(result, "fe80", "compressed IPv6 masked");
            Contains(result, "[IP redacted]", "IP placeholder present");
        }

        static void TestRedactWifi()
        {
            string result = RedactAll(
                "SSID: HomeNet5G\nWi-Fi password: secret123\npassword: hunter2");
            NotContains(result, "HomeNet5G", "SSID masked");
            NotContains(result, "secret123", "Wi-Fi password masked");
            NotContains(result, "hunter2", "generic password masked");
            Contains(result, "[Wi-Fi redacted]", "Wi-Fi placeholder present");
            Contains(result, "[redacted]", "password placeholder present");
        }

        static void TestRedactSerials()
        {
            string result = RedactAll(
                "Serial Number: ABC12345\nMAC 00:1A:2B:3C:4D:5E");
            NotContains(result, "ABC12345", "serial masked");
            NotContains(result, "00:1A:2B:3C:4D:5E", "MAC masked");
            Contains(result, "[serial redacted]", "serial placeholder present");
            Contains(result, "[MAC redacted]", "MAC placeholder present");
        }

        static void TestRedactUsernames()
        {
            string path = RedactAll(@"Profile C:\Users\alice\Documents\report.txt");
            NotContains(path, "alice", "profile path username masked");
            Contains(path, @"C:\Users\[user redacted]\Documents",
                "profile path placeholder");

            string domain = RedactAll("Operator CONTOSO\\jdoe signed in");
            NotContains(domain, "jdoe", "domain user masked");
            NotContains(domain, "CONTOSO", "domain name masked");
            Contains(domain, "[user redacted]", "user placeholder present");
        }

        static void TestRedactToggles()
        {
            ReportRedactionOptions defaults = new ReportRedactionOptions();
            True(defaults.MaskIpAddresses, "IP masking on by default");
            True(defaults.MaskUsernames, "username masking on by default");
            True(defaults.MaskWifi, "Wi-Fi masking on by default");
            True(defaults.MaskSerials, "serial masking on by default");
            Contains(defaults.Describe(), "IPs masked", "describe defaults");

            ReportRedactionOptions ipShown = new ReportRedactionOptions
            {
                MaskIpAddresses = false
            };
            Contains(ReportRedactionHelper.Redact("Server 192.168.10.25", ipShown),
                "192.168.10.25", "IP shown when toggle off");
            Contains(ipShown.Describe(), "IPs shown", "describe toggle off");

            ReportRedactionOptions allOff = new ReportRedactionOptions
            {
                MaskIpAddresses = false,
                MaskUsernames = false,
                MaskWifi = false,
                MaskSerials = false
            };
            string original = "Server 192.168.10.25 SSID: HomeNet5G";
            Equal(original, ReportRedactionHelper.Redact(original, allOff),
                "all toggles off leaves text unchanged");

            Equal(string.Empty,
                ReportRedactionHelper.Redact(null, defaults), "null text");
            Equal("plain",
                ReportRedactionHelper.Redact("plain", null), "null options");
        }


        // ------------------------------------------------ tiny tools

        static void TestActivationParsing()
        {
            Equal("Retail", TinyToolsHelper.ParseChannel(
                "Windows(R) Operating System, RETAIL channel"), "retail channel");
            Equal("OEM", TinyToolsHelper.ParseChannel(
                "Windows(R) Operating System, OEM_DM channel"), "oem channel");
            Equal("Volume (KMS client)", TinyToolsHelper.ParseChannel(
                "Windows(R) Operating System, VOLUME_KMSCLIENT channel"),
                "kms client channel");
            Equal("Volume (MAK)", TinyToolsHelper.ParseChannel(
                "Windows(R) Operating System, VOLUME_MAK channel"), "mak channel");
            Equal("Unknown", TinyToolsHelper.ParseChannel(""), "empty channel");
            Equal("Unknown", TinyToolsHelper.ParseChannel(null), "null channel");
            Equal("XXXXX-XXXXX-XXXXX-XXXXX-ABCDE",
                TinyToolsHelper.MaskPartialKey("abcde"), "partial key masked");
            Equal(string.Empty, TinyToolsHelper.MaskPartialKey(""),
                "empty partial key");
            Equal(string.Empty, TinyToolsHelper.MaskPartialKey(null),
                "null partial key");
            // A full key passed by mistake is still only shown masked.
            Equal("XXXXX-XXXXX-XXXXX-XXXXX-VWXYZ",
                TinyToolsHelper.MaskPartialKey("ABCDE-FGHIJ-KLMNO-PQRST-VWXYZ"),
                "full key never shown");
            True(TinyToolsHelper.IsIsoPath(@"C:\Images\win.iso"), "iso path");
            True(TinyToolsHelper.IsIsoPath("WIN.ISO"), "iso path uppercase");
            True(!TinyToolsHelper.IsIsoPath("win.img"), "img is not iso");
            True(!TinyToolsHelper.IsIsoPath(""), "empty path is not iso");
            Equal("'a''b.iso'", TinyToolsHelper.QuotePowerShell("a'b.iso"),
                "powershell quote escaping");
        }

        static void TestHexFormatting()
        {
            byte[] data = new byte[]
            {
                0x4D, 0x5A, 0x90, 0x00, 0x41, 0x42, 0x7E, 0x7F,
                0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0xFF
            };
            string text = TinyToolsHelper.FormatHexPage(data, 0x100);
            string[] lines = text.Split(new[] { "\r\n" },
                StringSplitOptions.None);
            Equal(2, lines.Length, "17 bytes = 2 lines");
            True(lines[0].StartsWith("00000100  4D 5A 90 00"),
                "offset and first bytes");
            Contains(lines[0], "|MZ..AB~.........|", "ascii gutter printable only");
            True(lines[1].StartsWith("00000110  FF"), "second line offset");
            Equal(string.Empty, TinyToolsHelper.FormatHexPage(new byte[0], 0),
                "empty page");
            Equal(string.Empty, TinyToolsHelper.FormatHexPage(null, 0),
                "null page");
        }

        static void TestHexParsing()
        {
            long offset;
            True(TinyToolsHelper.TryParseOffset("4096", 100000, out offset),
                "decimal offset parses");
            Equal(4096L, offset, "decimal offset value");
            True(TinyToolsHelper.TryParseOffset("0x1000", 100000, out offset),
                "hex offset parses");
            Equal(4096L, offset, "hex offset value");
            True(TinyToolsHelper.TryParseOffset("1000h", 100000, out offset),
                "h-suffix offset parses");
            Equal(4096L, offset, "h-suffix offset value");
            True(TinyToolsHelper.TryParseOffset("999999", 1000, out offset),
                "offset past end parses");
            Equal(1000L, offset, "offset clamped to file length");
            True(!TinyToolsHelper.TryParseOffset("-5", 1000, out offset),
                "negative offset rejected");
            True(!TinyToolsHelper.TryParseOffset("xyz", 1000, out offset),
                "garbage offset rejected");
            True(!TinyToolsHelper.TryParseOffset("", 1000, out offset),
                "empty offset rejected");

            byte[] pattern = TinyToolsHelper.ParseHexPattern("4D 5A 90");
            Equal(3, pattern.Length, "pattern length");
            Equal((byte)0x4D, pattern[0], "pattern byte 0");
            Equal((byte)0x90, pattern[2], "pattern byte 2");
            Equal(2, TinyToolsHelper.ParseHexPattern("4d5a").Length,
                "compact lowercase pattern");
            True(TinyToolsHelper.ParseHexPattern("4D5") == null,
                "odd nibble count rejected");
            True(TinyToolsHelper.ParseHexPattern("ZZ") == null,
                "non-hex pattern rejected");
            True(TinyToolsHelper.ParseHexPattern("") == null,
                "empty pattern rejected");
        }

        static void TestHexSearch()
        {
            string path = Path.Combine(root, "hex-search.bin");
            byte[] data = new byte[3000];
            for (int i = 0; i < data.Length; i++) data[i] = 0x2E;
            byte[] needle = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF };
            Array.Copy(needle, 0, data, 1234, needle.Length);
            Array.Copy(needle, 0, data, 2996, needle.Length);
            File.WriteAllBytes(path, data);
            Equal(1234L, TinyToolsHelper.SearchFile(path, needle, 0,
                CancellationToken.None), "first match offset");
            Equal(2996L, TinyToolsHelper.SearchFile(path, needle, 1235,
                CancellationToken.None), "match at end of file");
            Equal(-1L, TinyToolsHelper.SearchFile(path,
                new byte[] { 0x01, 0x02 }, 0, CancellationToken.None),
                "absent pattern");
            Equal(-1L, TinyToolsHelper.SearchFile(path, needle, 3000,
                CancellationToken.None), "start past end");
            byte[] page = TinyToolsHelper.ReadHexPage(path, 2990, 4096);
            Equal(10, page.Length, "last page is short, not padded");
            Equal(0, TinyToolsHelper.ReadHexPage(path, 99999, 16).Length,
                "page past end is empty");
        }

        static void TestPdfToolsImagesMergeSplit()
        {
            string dir = Path.Combine(root, "pdf");
            Directory.CreateDirectory(dir);
            string png1 = Path.Combine(dir, "a.png");
            string png2 = Path.Combine(dir, "b.png");
            using (var bmp = new Bitmap(120, 80))
            {
                using (Graphics g = Graphics.FromImage(bmp)) g.Clear(Color.Red);
                bmp.Save(png1, ImageFormat.Png);
            }
            using (var bmp = new Bitmap(80, 120))
            {
                using (Graphics g = Graphics.FromImage(bmp)) g.Clear(Color.Blue);
                bmp.Save(png2, ImageFormat.Png);
            }
            string one = Path.Combine(dir, "one.pdf");
            Equal(1, PdfToolsHelper.ImagesToPdf(new[] { png1 }, one),
                "images to pdf one page");
            Equal(1, PdfToolsHelper.Inspect(one).PageCount, "inspect one page");
            string two = Path.Combine(dir, "two.pdf");
            Equal(2, PdfToolsHelper.ImagesToPdf(new[] { png1, png2 }, two),
                "images to pdf two pages");
            string merged = Path.Combine(dir, "merged.pdf");
            Equal(3, PdfToolsHelper.Merge(new[] { one, two }, merged),
                "merge page count");
            Equal(3, PdfToolsHelper.Inspect(merged).PageCount, "merged inspect");
            string extracted = Path.Combine(dir, "extracted.pdf");
            Equal(2, PdfToolsHelper.ExtractPages(merged,
                PdfToolsHelper.ParsePageRange("3,1", 3, false), extracted),
                "extract pages");
            string deleted = Path.Combine(dir, "deleted.pdf");
            Equal(2, PdfToolsHelper.DeletePages(merged,
                PdfToolsHelper.ParsePageRange("2", 3, false), deleted),
                "delete page");
            string rotated = Path.Combine(dir, "rotated.pdf");
            Equal(3, PdfToolsHelper.RotatePages(merged,
                PdfToolsHelper.ParsePageRange("all", 3, false), 90, rotated),
                "rotate pages");
            string reordered = Path.Combine(dir, "reordered.pdf");
            Equal(3, PdfToolsHelper.ReorderPages(merged,
                PdfToolsHelper.ParsePageRange("3,2,1", 3, true), reordered),
                "reorder pages");
            List<string> split = PdfToolsHelper.Split(two, dir);
            Equal(2, split.Count, "split file count");
            foreach (string part in split)
                Equal(1, PdfToolsHelper.Inspect(part).PageCount, "split one page");
            List<string> jpegs = PdfToolsHelper.ExtractJpegImages(two, dir);
            Equal(2, jpegs.Count, "embedded jpeg count");
            byte[] head = File.ReadAllBytes(jpegs[0]);
            True(head.Length > 2 && head[0] == 0xFF && head[1] == 0xD8,
                "jpeg magic bytes");
            bool refused = false;
            try { PdfToolsHelper.Merge(new[] { one, two }, one); }
            catch (InvalidDataException) { refused = true; }
            True(refused, "merge onto source refused");
        }

        static void TestPdfToolsMetadataAndText()
        {
            string dir = Path.Combine(root, "pdf-meta");
            Directory.CreateDirectory(dir);
            string source = Path.Combine(dir, "text.pdf");
            File.WriteAllBytes(source, BuildTextPdf("Hello PDF Tools"));
            PdfToolsHelper.PdfInfo info = PdfToolsHelper.Inspect(source);
            Equal(1, info.PageCount, "text pdf pages");
            Equal("Sample Title", info.Title, "metadata title read");
            bool truncated;
            string text = PdfToolsHelper.ExtractText(source, 10000, out truncated);
            True(text.Contains("Hello PDF Tools"), "text extracted: " + text);
            True(!truncated, "text not truncated");
            string copy = Path.Combine(dir, "copy.pdf");
            PdfToolsHelper.SetMetadata(source, copy,
                "Tiêu đề mới", "Peter Nguyen", null, null);
            PdfToolsHelper.PdfInfo updated = PdfToolsHelper.Inspect(copy);
            Equal("Tiêu đề mới", updated.Title, "metadata title written");
            Equal("Peter Nguyen", updated.Author, "metadata author written");
            Equal(1, updated.PageCount, "metadata copy pages");
            string encrypted = Path.Combine(dir, "encrypted.pdf");
            byte[] bytes = BuildTextPdf("Secret");
            string latin = Encoding.GetEncoding(28591).GetString(bytes);
            latin = latin.Replace("/Root 1 0 R", "/Root 1 0 R /Encrypt 9 0 R");
            File.WriteAllBytes(encrypted,
                Encoding.GetEncoding(28591).GetBytes(latin));
            True(PdfToolsHelper.Inspect(encrypted).Encrypted,
                "encrypted detected");
            bool refused = false;
            try
            {
                PdfToolsHelper.ExtractPages(encrypted, new[] { 1 },
                    Path.Combine(dir, "out.pdf"));
            }
            catch (InvalidDataException) { refused = true; }
            True(refused, "encrypted extract refused");
            SeqEqual(new[] { 1, 3, 4, 5 },
                PdfToolsHelper.ParsePageRange("1,3-5", 6, false), "range");
            SeqEqual(new[] { 3, 2, 1 },
                PdfToolsHelper.ParsePageRange("3-1", 6, false), "reverse range");
            bool badRange = false;
            try { PdfToolsHelper.ParsePageRange("9", 6, false); }
            catch (InvalidDataException) { badRange = true; }
            True(badRange, "out of range refused");
        }

        // Minimal one-page PDF with a text stream and Info dict,
        // built with correct xref offsets for the parser tests.
        static byte[] BuildTextPdf(string line)
        {
            string content = "BT /F1 24 Tf 72 720 Td (" + line + ") Tj ET";
            string[] objects = {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] " +
                    "/Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
                "<< /Length " + content.Length + " >>\nstream\n" + content +
                    "\nendstream",
                "<< /Title (Sample Title) /Author (Tester) >>"
            };
            var sb = new StringBuilder();
            sb.Append("%PDF-1.7\n");
            var offsets = new List<int>();
            for (int i = 0; i < objects.Length; i++)
            {
                offsets.Add(sb.Length);
                sb.Append(i + 1).Append(" 0 obj\n").Append(objects[i])
                  .Append("\nendobj\n");
            }
            int xref = sb.Length;
            sb.Append("xref\n0 ").Append(objects.Length + 1).Append('\n');
            sb.Append("0000000000 65535 f \n");
            foreach (int offset in offsets)
                sb.Append(offset.ToString("D10")).Append(" 00000 n \n");
            sb.Append("trailer\n<< /Size ").Append(objects.Length + 1)
              .Append(" /Root 1 0 R /Info 6 0 R >>\nstartxref\n")
              .Append(xref).Append("\n%%EOF\n");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        static void TestRedactPlainText()
        {
            string original = "Build finished with 3 warnings in 12 seconds.";
            Equal(original, RedactAll(original),
                "non-sensitive text unchanged");
        }

        static InstalledSoftware SampleSoftware()
        {
            return new InstalledSoftware
            {
                Name = "Phần mềm Kế toán, \"Pro\"",
                Publisher = "Contoso <Ltd>",
                Version = "1.2",
                InstalledOn = new DateTime(2026, 1, 2),
                SizeBytes = 1048576,
                Purpose = "Accounting",
                Source = SoftwareSource.Desktop,
                Architecture = "64-bit",
                Scope = "Machine",
                InstallLocation = @"C:\Users\alice\Apps\KeToan",
                Website = "https://example.invalid/",
                RegistryKeyPath = @"LocalMachine\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\KeToan"
            };
        }

        static void TestSoftwareSearch()
        {
            InstalledSoftware entry = SampleSoftware();
            var notes = new Dictionary<string, SoftwareNote>
            {
                { SoftwareCatalogHelper.StableKey(entry),
                  new SoftwareNote { Group = "Keep", Note = "Máy kế toán" } }
            };
            Equal("phan mem ke toan", SoftwareCatalogHelper.NormalizeForSearch("Phần mềm Kế toán"), "diacritics stripped");
            True(SoftwareCatalogHelper.Matches(entry, "phan mem", "All", "All", notes), "diacritic-free query matches");
            True(SoftwareCatalogHelper.Matches(entry, "ke toan", "Desktop", "Keep", notes), "source+group filter matches");
            True(!SoftwareCatalogHelper.Matches(entry, "ke toan", "UWP", "All", notes), "wrong source filtered out");
            True(!SoftwareCatalogHelper.Matches(entry, "khong co", "All", "All", notes), "non-matching query filtered out");
        }

        static void TestSoftwareExport()
        {
            InstalledSoftware entry = SampleSoftware();
            var rows = new List<InstalledSoftware> { entry };
            var notes = new Dictionary<string, SoftwareNote>
            {
                { SoftwareCatalogHelper.StableKey(entry),
                  new SoftwareNote { Group = "Keep", Note = "alice note" } }
            };
            DateTime stamp = new DateTime(2026, 12, 20, 3, 0, 0, DateTimeKind.Utc);
            string csv = SoftwareCatalogHelper.BuildExport(SoftwareExportFormat.Csv,
                rows, notes, stamp, "PC-ALICE", true, "alice");
            Contains(csv, "\"Phần mềm Kế toán, \"\"Pro\"\"\"", "csv quoting");
            NotContains(csv, "alice", "csv redacts user");
            string xml = SoftwareCatalogHelper.BuildExport(SoftwareExportFormat.Xml,
                rows, notes, stamp, "PC-ALICE", true, "alice");
            Contains(xml, "Contoso &lt;Ltd&gt;", "xml escaping");
            Contains(xml, "count=\"1\"", "xml count");
            string html = SoftwareCatalogHelper.BuildExport(SoftwareExportFormat.Html,
                rows, notes, stamp, "PC-ALICE", false, "alice");
            Contains(html, "<table>", "html table");
            Contains(html, "PC-ALICE", "html machine shown when not redacted");
            string excel = SoftwareCatalogHelper.BuildExport(SoftwareExportFormat.Excel,
                rows, notes, stamp, "PC-ALICE", true, "alice");
            Contains(excel, "ExcelWorkbook", "excel-compatible workbook marker");
            Equal(".xls", SoftwareCatalogHelper.ExtensionFor(SoftwareExportFormat.Excel), "excel extension");
            string txt = SoftwareCatalogHelper.BuildExport(SoftwareExportFormat.Txt,
                rows, notes, stamp, "PC-ALICE", true, "alice");
            Contains(txt, "Group: Keep", "txt group");
            NotContains(txt, "PC-ALICE", "txt redacts machine");
        }

        static void TestSoftwareNotes()
        {
            var notes = new Dictionary<string, SoftwareNote>
            {
                { "reg|a\tb", new SoftwareNote { Group = "Nhóm\t1", Note = "dòng 1\ndòng 2" } },
                { "reg|empty", new SoftwareNote() }
            };
            Dictionary<string, SoftwareNote> parsed =
                SoftwareCatalogHelper.ParseNotes(SoftwareCatalogHelper.SerializeNotes(notes));
            Equal(1, parsed.Count, "empty note dropped");
            Equal("Nhóm\t1", parsed["reg|a\tb"].Group, "group round-trip");
            Equal("dòng 1\ndòng 2", parsed["reg|a\tb"].Note, "note round-trip");
            Equal(0, SoftwareCatalogHelper.ParseNotes("not-a-note").Count, "garbage ignored");
        }

        static void TestDriverInfPreview()
        {
            var preview = new InfPackagePreview();
            DriverBackupHelper.ParseInfVersion(
                "; comment\r\n[Version]\r\nProvider = Contoso ; trailing\r\n" +
                "Class = Net\r\nDriverVer = 01/02/2026,1.2.3.4\r\n" +
                "CatalogFile = contoso.cat\r\n[Manufacturer]\r\nProvider = Wrong\r\n",
                preview);
            Equal("Contoso", preview.Provider, "inf provider");
            Equal("Net", preview.ClassName, "inf class");
            Equal("01/02/2026,1.2.3.4", preview.DriverVer, "inf driverver");
            Equal("contoso.cat", preview.CatalogFile, "inf catalog");

            string dir = Path.Combine(root, "drivers");
            Directory.CreateDirectory(Path.Combine(dir, "net"));
            File.WriteAllText(Path.Combine(dir, "net", "a.inf"),
                "[Version]\nProvider=Contoso\nClass=Net\nCatalogFile=a.cat\n");
            File.WriteAllText(Path.Combine(dir, "net", "a.cat"), "x");
            File.WriteAllText(Path.Combine(dir, "readme.txt"), "x");
            List<InfPackagePreview> found = DriverBackupHelper.ScanInfPackages(dir);
            Equal(1, found.Count, "one inf package found");
            True(found[0].HasCatalog, "catalog present");
            Contains(DriverBackupHelper.PreviewText(found, 25), "Provider: Contoso", "preview text");
            Equal(0, DriverBackupHelper.ScanInfPackages(Path.Combine(root, "missing")).Count,
                "missing folder previews empty");
        }

        static void TestDriverBackupArgs()
        {
            Equal("/export-driver * \"C:\\Backup\"",
                DriverBackupHelper.ExportArguments(@"C:\Backup"), "export args");
            Equal("/add-driver \"C:\\Backup\\*.inf\" /subdirs /install",
                DriverBackupHelper.AddArguments(@"C:\Backup"), "add args");
            Equal(null, DriverBackupHelper.ExportArguments("C:\\Bad\"Path"), "quote refused");
            Equal(null, DriverBackupHelper.AddArguments(""), "empty refused");
            string manifest = DriverBackupHelper.BuildManifestText(
                new List<InfPackagePreview>(), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc),
                "PC1", 3, 2048);
            Contains(manifest, "pnputil /export-driver *", "manifest method");
            Contains(manifest, "2.0 KiB", "manifest size");
        }

        // ------------------------------------------------------ SuppC

        static void TestSuppCProtection()
        {
            True(SuppCHelpers.IsProtected("WinDefend",
                @"C:\Program Files\Windows Defender\MsMpEng.exe"), "defender protected");
            True(SuppCHelpers.IsProtected("Something",
                @"C:\Windows\System32\svchost.exe -k netsvcs"), "system32 protected");
            True(SuppCHelpers.IsProtected("MyDriver",
                @"system32\drivers\mydriver.sys"), "driver protected");
            True(!SuppCHelpers.IsProtected("ChatApp",
                @"C:\Users\me\AppData\Local\ChatApp\chat.exe"), "user app toggleable");
            True(!SuppCHelpers.IsProtected(null, null), "empty not protected");
        }

        static void TestSuppCChannels()
        {
            var busy = new List<KeyValuePair<int, int>> {
                new KeyValuePair<int, int>(1, 90),
                new KeyValuePair<int, int>(2, 80),
                new KeyValuePair<int, int>(6, 70)
            };
            var advice = SuppCHelpers.ScoreChannels(busy, true);
            Equal(11, advice[0].Channel, "empty channel 11 wins on 2.4 GHz");
            Equal(3, advice.Count, "2.4 GHz candidates are 1/6/11");
            var five = SuppCHelpers.ScoreChannels(new List<KeyValuePair<int, int>> {
                new KeyValuePair<int, int>(36, 90),
                new KeyValuePair<int, int>(149, 50)
            }, false);
            True(five[0].Score == 0, "empty 5 GHz channel scores zero");
            True(SuppCHelpers.IsWeakSecurity("Open"), "open is weak");
            True(SuppCHelpers.IsWeakSecurity("WEP"), "wep is weak");
            True(SuppCHelpers.IsWeakSecurity("WPA-Personal"), "wpa1 is weak");
            True(!SuppCHelpers.IsWeakSecurity("WPA2-Personal"), "wpa2 ok");
            True(!SuppCHelpers.IsWeakSecurity("WPA3-Personal"), "wpa3 ok");
        }

        static void TestSuppCSearch()
        {
            Equal("bao cao thang 12.pdf",
                SuppCHelpers.Fold("Báo cáo tháng 12.pdf"), "fold vietnamese");
            Equal("duong dan", SuppCHelpers.Fold("Đường dẫn"), "fold d-stroke");
            True(SuppCHelpers.NameMatches("Báo cáo.pdf", "bao cao"), "accent-free match");
            True(!SuppCHelpers.NameMatches("notes.txt", "bao"), "no false match");

            string dir = Sub("suppc-search");
            File.WriteAllText(Path.Combine(dir, "Báo cáo.pdf"), "x");
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "hello world");
            string nested = Path.Combine(dir, "sub");
            Directory.CreateDirectory(nested);
            File.WriteAllText(Path.Combine(nested, "bao-cao-2.pdf"), "y");

            var result = SuppCHelpers.Search(new SuppCHelpers.SearchOptions {
                Root = dir, Query = "bao cao", Extension = ".pdf", Limit = 500
            }, CancellationToken.None, null);
            Equal(1, result.Hits.Count, "accent query + extension filter");
            Equal(3, result.Scanned, "all files scanned");

            var limited = SuppCHelpers.Search(new SuppCHelpers.SearchOptions {
                Root = dir, Query = "", Limit = 2
            }, CancellationToken.None, null);
            Equal(2, limited.Hits.Count, "limit caps hits");
            True(limited.LimitReached, "limit flag set");

            var missing = SuppCHelpers.Search(new SuppCHelpers.SearchOptions {
                Root = Path.Combine(dir, "nope")
            }, CancellationToken.None, null);
            Equal(0, missing.Hits.Count, "missing root is empty, not a crash");
        }

        static void TestSuppCCsv()
        {
            string[] cols = SuppCHelpers.SplitCsv(
                "\"\\My Task\",\"Ready\",\"At logon time\",\"C:\\a,b.exe\"");
            Equal(4, cols.Length, "csv column count");
            Equal(@"\My Task", cols[0], "csv quoted name");
            Equal(@"C:\a,b.exe", cols[3], "csv comma inside quotes");
        }

        // ------------------------------------------------------ RecoveryDiskHelper

        static byte[] RecycleInfoBytes(long version, long size, string path)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(ms))
            {
                writer.Write(version);
                writer.Write(size);
                writer.Write(DateTime.UtcNow.ToFileTimeUtc());
                if (version == 2) writer.Write(path.Length + 1);
                writer.Write(Encoding.Unicode.GetBytes(path + "\0"));
                if (version == 1)
                {
                    int remaining = 260 - (path.Length + 1);
                    if (remaining > 0) writer.Write(new byte[remaining * 2]);
                }
                writer.Flush();
                return ms.ToArray();
            }
        }

        static void TestRecycleInfoParse()
        {
            RecoveryDiskHelper.RecycleItem v2 = RecoveryDiskHelper.ParseRecycleInfo(
                RecycleInfoBytes(2, 12345, @"C:\Users\alice\Documents\report.docx"));
            True(v2 != null, "v2 parses");
            Equal(@"C:\Users\alice\Documents\report.docx", v2.OriginalPath, "v2 path");
            Equal(12345L, v2.SizeBytes, "v2 size");
            Equal("report.docx", v2.Name, "v2 name");
            True(v2.HasDeletedTime, "v2 deletion time");

            RecoveryDiskHelper.RecycleItem v1 = RecoveryDiskHelper.ParseRecycleInfo(
                RecycleInfoBytes(1, 7, @"D:\old\photo.jpg"));
            True(v1 != null, "v1 parses");
            Equal(@"D:\old\photo.jpg", v1.OriginalPath, "v1 path");
            Equal(7L, v1.SizeBytes, "v1 size");
        }

        static void TestRecycleInfoInvalid()
        {
            True(RecoveryDiskHelper.ParseRecycleInfo(null) == null, "null rejected");
            True(RecoveryDiskHelper.ParseRecycleInfo(new byte[10]) == null, "short rejected");
            True(RecoveryDiskHelper.ParseRecycleInfo(
                RecycleInfoBytes(99, 1, @"C:\x.txt")) == null, "unknown version rejected");
            True(RecoveryDiskHelper.ParseRecycleInfo(
                RecycleInfoBytes(2, 1, "")) == null, "empty path rejected");
        }

        static void TestShadowPathGuard()
        {
            Equal("", RecoveryDiskHelper.NormalizeRelativePath(""), "root");
            Equal(@"Users\alice\Documents",
                RecoveryDiskHelper.NormalizeRelativePath("Users/alice/Documents"),
                "slashes normalized");
            Equal(@"Users\alice",
                RecoveryDiskHelper.NormalizeRelativePath(@"Users\.\alice\"),
                "dot segments dropped");
            True(RecoveryDiskHelper.NormalizeRelativePath(@"..\Windows") == null,
                "parent escape rejected");
            True(RecoveryDiskHelper.NormalizeRelativePath(@"Users\..\..\Windows") == null,
                "nested escape rejected");
            True(RecoveryDiskHelper.NormalizeRelativePath(@"C:\Windows") == null,
                "drive path rejected");
            True(RecoveryDiskHelper.NormalizeRelativePath(@"\server\share") == null,
                "UNC path rejected");
            True(RecoveryDiskHelper.NormalizeRelativePath(null) == null, "null rejected");
        }

        static void TestUniqueFileName()
        {
            Equal("a.txt", RecoveryDiskHelper.UniqueFileName("a.txt", new string[0]),
                "free name kept");
            Equal("a (2).txt", RecoveryDiskHelper.UniqueFileName("a.txt",
                new[] { "A.TXT" }), "case-insensitive clash numbered");
            Equal("a (3).txt", RecoveryDiskHelper.UniqueFileName("a.txt",
                new[] { "a.txt", "a (2).txt" }), "next free number");
            Equal("folder (2)", RecoveryDiskHelper.UniqueFileName("folder",
                new[] { "folder" }), "extensionless name numbered");
        }

        static void TestBenchmarkLimits()
        {
            Equal(RecoveryDiskHelper.BenchmarkMinMb,
                RecoveryDiskHelper.ClampBenchmarkSizeMb(1), "size floor");
            Equal(RecoveryDiskHelper.BenchmarkMaxMb,
                RecoveryDiskHelper.ClampBenchmarkSizeMb(100000), "size cap");
            Equal(256, RecoveryDiskHelper.ClampBenchmarkSizeMb(256), "size kept");
            Equal(100.0, RecoveryDiskHelper.MegabytesPerSecond(
                100L * 1048576, 1.0), "MiB/s math");
            Equal(0.0, RecoveryDiskHelper.MegabytesPerSecond(100, 0), "zero time safe");
        }

        static void TestOfficialLinkCatalog()
        {
            string[] ids = { "rufus-win", "sumatrapdf-win", "notepadpp-win",
                "vlc-win", "everything-win", "cpuz-win", "hwinfo-win",
                "malwarebytes-win", "eset-online-win", "macrium-win" };
            foreach (string id in ids)
            {
                PortableAppsCatalog.Entry found = null;
                foreach (PortableAppsCatalog.Entry entry in PortableAppsCatalog.Entries)
                    if (entry.Id == id) found = entry;
                True(found != null, "catalog has " + id);
                Equal(PortableAppsCatalog.Kind.Link, found.Kind, id + " is link-only");
                True(found.OfficialPage != null &&
                     found.OfficialPage.StartsWith("https://"), id + " official https page");
                True(!string.IsNullOrEmpty(found.DescriptionVi) &&
                     !string.IsNullOrEmpty(found.DescriptionZh) &&
                     !string.IsNullOrEmpty(found.NoteVi) &&
                     !string.IsNullOrEmpty(found.NoteZh), id + " trilingual text");
                True(!PortableAppsCatalog.IsCopyable(found), id + " never copied offline");
            }
            // No duplicate catalog ids anywhere.
            var seen = new HashSet<string>();
            foreach (PortableAppsCatalog.Entry entry in PortableAppsCatalog.Entries)
                True(seen.Add(entry.Id), "unique catalog id " + entry.Id);
        }
    
        static void TestUiShortTabs()
        {
            string[] samples = { "1 \u00b7 Browser & Extensions", "2 \u00b7 Trình duyệt & Tiện ích",
                "9 \u00b7 Lệnh xử lý sự cố", "10 \u00b7 Thông báo lỗi & Khắc phục", "Giới thiệu" };
            foreach (string sample in samples)
            {
                string shortText = MoonTabs.ShortTabText(sample);
                if (string.IsNullOrEmpty(shortText) || shortText.Contains("...") || shortText.Contains("\u2026"))
                    throw new Exception("ellipsis/empty tab: " + sample);
                if (shortText.Length > 22) throw new Exception("tab too long: " + shortText);
            }
        }

        static void TestMoonTabsResizeStable()
        {
            // Build 166 startup hang guard: repeated resize +
            // UpdateTabItemSize must settle, never feedback-loop.
            using (MoonTabs tabs = new MoonTabs())
            {
                for (int i = 1; i <= 9; i++)
                    tabs.TabPages.Add(new System.Windows.Forms.TabPage(i + " \u00b7 Tab " + i));
                tabs.Width = 800;
                tabs.UpdateTabItemSize();
                System.Drawing.Size first = tabs.ItemSize;
                for (int i = 0; i < 50; i++)
                {
                    tabs.Width = 800 + (i % 2);
                    tabs.UpdateTabItemSize();
                }
                tabs.Width = 800;
                tabs.UpdateTabItemSize();
                if (tabs.ItemSize != first)
                    throw new Exception("ItemSize not stable: " + first + " -> " + tabs.ItemSize);
                if (!tabs.Multiline) throw new Exception("tabs must stay multiline");
            }
        }

        // ---------------- AiSOC (Phase 0/1 core) ----------------

        static CisBenchmarkHelper.CisControl AiSocControl(
            string id, string title, string category, string level,
            string risk, bool compliant, bool notApplicable)
        {
            return new CisBenchmarkHelper.CisControl {
                CisId = id, Title = title, Category = category,
                Level = level, RiskLevel = risk,
                IsCompliant = compliant, IsNotApplicable = notApplicable,
                CurrentValueText = "0", CompliantValue = 1
            };
        }

        static void TestAiSocCisAdapter()
        {
            var controls = new List<CisBenchmarkHelper.CisControl> {
                AiSocControl("18.10.43.1", "Microsoft Defender Antivirus real-time protection",
                    "Defender", "L1", "High", false, false),
                AiSocControl("9.1.1", "Windows Firewall domain profile state",
                    "Firewall", "L2", "High", false, false),
                AiSocControl("1.1.1", "Password history",
                    "Password Policy", "L1", "Low", true, false),
                AiSocControl("2.3.1", "Guest account status",
                    "Accounts", "L1", "Medium", false, true)
            };
            List<AiSocFinding> findings = AiSocCore.FromCisControls(
                controls, DateTime.UtcNow);
            Equal(2, findings.Count, "only FAIL controls become findings");
            Equal(AiSocSeverity.High, findings[0].Severity, "L1 High risk");
            Equal("T1562.001", findings[0].MitreTechniqueId,
                "Defender impairment indicative mapping");
            Equal(AiSocSeverity.Critical, findings[1].Severity, "L2 High risk");
            Equal("T1562.004", findings[1].MitreTechniqueId,
                "firewall impairment indicative mapping");
            Equal("cis", findings[0].DeepLinkTarget, "deep link to CIS tab");
            Equal(0, AiSocCore.FromCisControls(null, DateTime.UtcNow).Count,
                "null controls safe");
            string id, name;
            AiSocCore.MitreForCis(AiSocControl("x", "Screen saver timeout",
                "Interactive Logon", "L1", "Low", false, false), out id, out name);
            Equal(string.Empty, id, "no invented MITRE mapping");
        }

        static void TestAiSocYaraAdapter()
        {
            Equal(0, AiSocCore.FromYaraResult(null).Count, "not scanned, no findings");
            var clean = new YaraScannerHelper.ScanResult {
                StartedUtc = DateTime.UtcNow, FinishedUtc = DateTime.UtcNow,
                Findings = new List<YaraScannerHelper.Finding>(),
                Errors = new List<string>()
            };
            Equal(0, AiSocCore.FromYaraResult(clean).Count,
                "completed no-match produces no finding");
            var hit = new YaraScannerHelper.ScanResult {
                StartedUtc = DateTime.UtcNow, FinishedUtc = DateTime.UtcNow,
                Findings = new List<YaraScannerHelper.Finding> {
                    new YaraScannerHelper.Finding {
                        RuleName = "Suspicious_Packer",
                        Target = @"C:\Users\alice\Downloads\a.exe",
                        Sha256 = "abc123", ProcessId = 0 }
                },
                Errors = new List<string> { "one file locked" }
            };
            List<AiSocFinding> findings = AiSocCore.FromYaraResult(hit);
            Equal(2, findings.Count, "match plus incomplete-scan finding");
            Equal(AiSocSeverity.High, findings[0].Severity,
                "rule hit is High, not a confirmed-malware Critical");
            Equal("T1204.002", findings[0].MitreTechniqueId,
                "indicative user-execution mapping");
            Equal("yara-incomplete", findings[1].GroupKey,
                "incomplete scan cannot read as clean");
        }

        static void TestAiSocCorrelation()
        {
            Equal(0, AiSocCore.Correlate(null).Count, "null findings safe");
            Equal(0, AiSocCore.Correlate(new List<AiSocFinding>()).Count,
                "no findings, no incidents (never a safe verdict)");
            var findings = new List<AiSocFinding> {
                new AiSocFinding { Id = "yara:r:s", Source = AiSocSource.Yara,
                    Severity = AiSocSeverity.High, TitleEn = "YARA match",
                    GroupKey = "yara-match", DeepLinkTarget = "yara" },
                new AiSocFinding { Id = "cis:1", Source = AiSocSource.Cis,
                    Severity = AiSocSeverity.Critical, TitleEn = "Defender off",
                    GroupKey = "cis:Defender", DeepLinkTarget = "cis" },
                new AiSocFinding { Id = "cis:2", Source = AiSocSource.Cis,
                    Severity = AiSocSeverity.Low, TitleEn = "Lock timeout",
                    GroupKey = "cis:Interactive Logon", DeepLinkTarget = "cis" }
            };
            List<AiSocIncident> incidents = AiSocCore.Correlate(findings);
            Equal(2, incidents.Count, "CORR-1 plus remaining CIS group");
            Equal("CORR-1", incidents[0].RuleId, "cross-source incident first");
            // High 25 + Critical 40 + 10 two sources + 5 YARA match.
            Equal(80, incidents[0].Score, "explainable score arithmetic");
            Equal(4, incidents[0].ScoreBreakdown.Count,
                "one breakdown line per contributor");
            Equal("CORR-4", incidents[1].RuleId, "CIS category group");
            Equal(5, incidents[1].Score, "single Low finding score");
            var many = new List<AiSocFinding>();
            for (int i = 0; i < 10; i++)
                many.Add(new AiSocFinding { Id = "cis:m" + i,
                    Source = AiSocSource.Cis, Severity = AiSocSeverity.Critical,
                    TitleEn = "Gap " + i, GroupKey = "cis:Same" });
            List<AiSocIncident> capped = AiSocCore.Correlate(many);
            Equal(100, capped[0].Score, "score capped at 100");
            Contains(string.Join("\n", capped[0].ScoreBreakdown.ToArray()),
                "capped at 100", "cap explained in breakdown");
        }

        static void TestAiSocLedgerGate()
        {
            // Refusal paths only: these must write nothing.
            True(!AiSocCore.AppendDecision("acknowledge", "cis:1", "",
                "  ", null), "acknowledge without reason refused");
            True(!AiSocCore.AppendDecision("suppress", "cis:1", "",
                "known issue", DateTime.UtcNow.AddDays(-1)),
                "suppress with past expiry refused");
            True(!AiSocCore.AppendDecision("delete", "cis:1", "",
                "reason", null), "unknown action refused");
            DateTime now = DateTime.UtcNow;
            var ledger = new List<AiSocLedgerEntry> {
                new AiSocLedgerEntry { Action = "suppress", FindingId = "cis:1",
                    CreatedUtc = now.AddDays(-8), ExpiresUtc = now.AddDays(-1),
                    Reason = "old" },
                new AiSocLedgerEntry { Action = "acknowledge", FindingId = "cis:2",
                    CreatedUtc = now, Reason = "seen" }
            };
            Equal(null, AiSocCore.DecisionFor("cis:1", ledger, now),
                "expired suppression stops applying");
            Equal("acknowledge", AiSocCore.DecisionFor("cis:2", ledger, now),
                "acknowledgement applies");
            Equal(null, AiSocCore.DecisionFor("cis:missing", ledger, now),
                "unknown finding has no decision");
        }

        static void TestAiSocExport()
        {
            var collect = new AiSocCore.CollectResult {
                CollectedUtc = DateTime.UtcNow
            };
            collect.Health.Add(new AiSocSignalHealth {
                Source = AiSocSource.Yara, State = AiSocSignalState.NotRun,
                DetailEn = "No YARA scan has run in this session yet."
            });
            var finding = new AiSocFinding {
                Id = "yara:r:s", Source = AiSocSource.Yara,
                Severity = AiSocSeverity.High, TitleEn = "YARA rule match: R",
                Evidence = @"target: C:\Users\alice\Downloads\a.exe | host 192.168.10.25",
                GroupKey = "yara-match", MitreTechniqueId = "T1204.002",
                MitreTechniqueName = "User Execution: Malicious File"
            };
            collect.Findings.Add(finding);
            collect.Incidents = AiSocCore.Correlate(collect.Findings);
            string text = AiSocCore.BuildRedactedExport(collect,
                new List<AiSocLedgerEntry>(), new ReportRedactionOptions());
            Contains(text, "No findings never means this PC is safe",
                "honesty disclaimer");
            Contains(text, "indicative", "MITRE labelled indicative");
            Contains(text, "SHA-256 (redacted body above):", "digest line");
            NotContains(text, "alice", "username redacted by default");
            NotContains(text, "192.168.10.25", "IP redacted by default");
            Contains(text, "NotRun", "signal health exported honestly");
        }

        static void TestUiBanner()
        {
            using (System.Windows.Forms.Panel header = PanelUi.Header("Cat", "Title", "Description text wraps"))
            {
                foreach (System.Windows.Forms.Control c in header.Controls)
                {
                    System.Windows.Forms.Label label = c as System.Windows.Forms.Label;
                    if (label != null && label.ForeColor == ThemeManager.Current.Danger)
                        throw new Exception("description must not be red");
                    if (label != null && label.AutoEllipsis)
                        throw new Exception("description must not ellipsis");
                }
            }
        }
}
}
