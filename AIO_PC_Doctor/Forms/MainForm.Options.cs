using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        // Options page (tab 31; General settings live on tab 3).
        //
        // Structure: a vertically scrolling two-column root (one
        // column when narrow) holding seven independently built
        // sections. Left column: Behavior, Appearance, Language.
        // Right column: Updates, Settings backup, Troubleshooting,
        // About. Each section is built in isolation, so a failure in
        // one shows an error placeholder there instead of blanking
        // the page, and EnsureOptionsReady() re-checks visibility,
        // theme, fonts, real setting state and layout every time
        // the tab is shown.
        //
        // Sizing contract: the page is built on first selection,
        // after form AutoScale, so every size set here is runtime
        // device pixels via Draw.SI and bounds move through
        // LayoutUtil.Arrange. Page padding/gap 20, section header
        // margin 8, card padding 20/12/16/12, toggle rows 52 with
        // gap 8, buttons 36 high with measured width, language
        // combo 220x36, flag 30x20, link chips 36 high, content
        // centred at a maximum logical width of 1280 with the
        // scrollbar width reserved. Labels wrap inside a maximum
        // width taken from their hosting card/section, and exact
        // standard font sizes are re-pinned on refresh/show/fit so
        // AutoScale or theme walks cannot inflate them.
        //
        // Behaviour contract: existing designer controls, handlers
        // and OptionsHelper persistence are reused as-is. The only
        // actions created here are manual/notify-only ones (open
        // GitHub Releases, copy diagnostics with no secrets, open
        // logs folder, settings export/import through the
        // allowlisted SettingsTransferHelper). Nothing downloads,
        // installs or applies anything by itself.

        sealed class OptionsAction {
            public Button Button;
            public FluentLabel Desc;
            public string DescKey, DescFallback;
        }

        // One row of the section table that drives InitOptionsUi:
        // which column hosts the section, its (untranslated) name,
        // how to build its body, and where to keep its header label
        // so RefreshOptionsStrings can re-translate it later.
        sealed class OptionsSectionSpec {
            public StackPanel Column;
            public string Name;
            public Func<Control> Build;
            public Action<FluentLabel> KeepHeader;
        }

        // One support link chip in About: glyph, lazy caption (so a
        // language change re-reads it) and target URL.
        sealed class SupportChipSpec {
            public SidebarNav.Glyph Glyph;
            public Func<string> Text;
            public string Url;
        }

        // One legacy designer link re-hosted as a chip in About.
        sealed class LegacyChipSpec {
            public LinkLabel Source;
            public SidebarNav.Glyph Glyph;
            public LinkLabelLinkClickedEventHandler Handler;
        }

        readonly List<OptionsAction> _optActions = new List<OptionsAction>();
        readonly List<LinkChip> _optChips = new List<LinkChip>();
        readonly List<CardPanel> _optCards = new List<CardPanel>();
        readonly List<TableLayoutPanel> _optCardTables = new List<TableLayoutPanel>();
        readonly List<StackPanel> _optSections = new List<StackPanel>();
        readonly List<StackPanel> _optBodies = new List<StackPanel>();
        readonly List<FluentLabel> _optWrapLabels = new List<FluentLabel>();
        readonly List<KeyValuePair<LinkChip, Func<string>>> _supportChips =
            new List<KeyValuePair<LinkChip, Func<string>>>();
        // Exact standard pt/weight per label, re-pinned on refresh:
        // AutoScale/theme walks must never leave an inflated font.
        readonly List<KeyValuePair<FluentLabel, KeyValuePair<float, Typography.Weight>>> _optLabelFonts =
            new List<KeyValuePair<FluentLabel, KeyValuePair<float, Typography.Weight>>>();

        ColumnsPanel _optRoot;
        StackPanel _optLeft, _optRight;
        FluentLabel _optContact;
        FluentLabel _optAppearanceHeader, _optLanguageHeader, _optBehaviorHeader;
        FluentLabel _optUpdatesHeader, _optTroubleHeader, _optAboutHeader;
        FluentLabel _optSetxHeader;
        FluentLabel _optAccentTitle, _optAccentHint, _optLangTitle, _optLangHint;
        FluentLabel _optAppName, _optVersion, _optUpdateHint;
        FluentLabel _optLogFolder, _optAboutText, _optAboutVersion, _optTrust;
        AccentSwatches _optSwatches;
        ToggleCard _dpiAwarenessToggle;
        FluentButton _btnOpenLogs, _btnOpenReleases, _btnCopyDiagnostics;
        FluentButton _btnSetxExport, _btnSetxImport;
        bool _optFitting, _updatingDpiAwarenessToggle, _optGeometrySimLogged;
        string _optGeometryKey;

        // ---- shared construction helpers -------------------------
        // Every helper below only packages property assignments or
        // control-tree moves that the section builders used to spell
        // out repeatedly; values and ordering are unchanged.

        static void DetachFromParent(Control control)
        {
            if (control.Parent != null) control.Parent.Controls.Remove(control);
        }

        static FlowLayoutPanel NewOptionsFlow(Padding margin)
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                Margin = margin,
                Padding = new Padding(0)
            };
        }

        static FluentButton NewOptionsFluentButton(string name, string text, Action onClick)
        {
            FluentButton button = new FluentButton
            {
                Name = name,
                Text = text,
                Cursor = Cursors.Hand
            };
            button.Click += delegate { onClick(); };
            return button;
        }

        // Null-safe label update with a lazy value, so translation
        // lookups still only run when the label actually exists
        // (a section that failed to build leaves its labels null).
        static void SetOptionsLabelText(FluentLabel label, Func<string> text)
        {
            if (label != null) label.Text = text();
        }

        static void ShowOptionsMessage(string text, MessageBoxIcon icon)
        {
            FluentMessageBox.Show(text, Constants.APP_NAME,
                MessageBoxButtons.OK, icon);
        }

        void InitOptionsUi()
        {
            if (_optRoot != null) return;
            // Vertical scroll only, inside the root; the tab itself
            // never scrolls horizontally.
            optionsTab.AutoScroll = false;
            optionsTab.SuspendLayout();
            try
            {
                _optRoot = CreateOptionsRoot();
                _optLeft = NewOptionsColumn("optionsLeft");
                _optRight = NewOptionsColumn("optionsRight");
                _optRoot.Controls.Add(_optLeft);
                _optRoot.Controls.Add(_optRight);
                optionsTab.Controls.Add(_optRoot);
                _optRoot.BringToFront();

                HideOptionsDesignerLeftovers();
                foreach (OptionsSectionSpec spec in OptionsSectionSpecs())
                    AddOptionsSection(spec.Column, spec.Name, spec.Build, spec.KeepHeader);

                optionsTab.Resize += delegate { FitOptionsLayout(); };
            }
            finally
            {
                optionsTab.ResumeLayout(true);
            }

            RefreshOptionsStrings();
            RefreshOptionsState();
            FitOptionsLayout();
            LogOptionsGeometrySimulated();
            AppLog.Info("options", "InitOptionsUi controls=" + CountOptionsControls(optionsTab) +
                " root=" + _optRoot.Width + "x" + _optRoot.Height +
                " sections=" + _optCards.Count);
        }

        // Standard page root: ColumnsPanel with page padding 20,
        // column/section gap 20, two columns when wide and one when
        // narrow, scrollbar width reserved inside ColumnsPanel, and
        // a centred max content width applied by FitOptionsLayout.
        // Created on first select, after form AutoScale, so Padding
        // is runtime device px via Draw.SI; Gap and MinColumnWidth
        // are logical (ColumnsPanel scales them itself).
        static ColumnsPanel CreateOptionsRoot()
        {
            ColumnsPanel root = new ColumnsPanel
            {
                Name = "optionsRoot",
                Dock = DockStyle.None,
                AutoScroll = true,
                MaxColumns = 2,
                MinColumnWidth = 370,
                Gap = 20,
                Margin = new Padding(0),
                Padding = new Padding(Draw.SI(20))
            };
            root.HorizontalScroll.Enabled = false;
            root.HorizontalScroll.Visible = false;
            return root;
        }

        // Hide the legacy designer layout up front. Its real
        // controls are reparented into the sections; hiding the
        // parents first cannot hide a reparented child, whose own
        // Visible flag stays true.
        void HideOptionsDesignerLeftovers()
        {
            foreach (Control c in new Control[] {
                optionsLayout, panel9, languagesL, lblTheming,
                pictureBox3, pictureBox5, pictureBox6, pictureBox7,
                pictureBox12, pictureBox13, pictureBox14, pictureBox17,
                pictureBox85 })
            {
                if (c != null) c.Visible = false;
            }
        }

        // Section table, in display order: left column Behavior /
        // Appearance / Language, right column Updates / Settings
        // backup / Troubleshooting / About. Behavior is the
        // existing general-settings section (tray/autostart/DPI).
        OptionsSectionSpec[] OptionsSectionSpecs()
        {
            return new OptionsSectionSpec[] {
                new OptionsSectionSpec { Column = _optLeft, Name = "Behavior",
                    Build = delegate { return BuildOptionsBehavior(); },
                    KeepHeader = delegate(FluentLabel h) { _optBehaviorHeader = h; } },
                new OptionsSectionSpec { Column = _optLeft, Name = "Appearance",
                    Build = delegate { return BuildOptionsAppearance(); },
                    KeepHeader = delegate(FluentLabel h) { _optAppearanceHeader = h; } },
                new OptionsSectionSpec { Column = _optLeft, Name = "Language",
                    Build = delegate { return BuildOptionsLanguage(); },
                    KeepHeader = delegate(FluentLabel h) { _optLanguageHeader = h; } },
                new OptionsSectionSpec { Column = _optRight, Name = "Updates",
                    Build = delegate { return BuildOptionsUpdates(); },
                    KeepHeader = delegate(FluentLabel h) { _optUpdatesHeader = h; } },
                new OptionsSectionSpec { Column = _optRight, Name = "Settings backup",
                    Build = delegate { return BuildOptionsSettingsBackup(); },
                    KeepHeader = delegate(FluentLabel h) { _optSetxHeader = h; } },
                new OptionsSectionSpec { Column = _optRight, Name = "Troubleshooting",
                    Build = delegate { return BuildOptionsTroubleshooting(); },
                    KeepHeader = delegate(FluentLabel h) { _optTroubleHeader = h; } },
                new OptionsSectionSpec { Column = _optRight, Name = "About",
                    Build = delegate { return BuildOptionsAbout(); },
                    KeepHeader = delegate(FluentLabel h) { _optAboutHeader = h; } }
            };
        }

        static StackPanel CreateOptionsStack(string name)
        {
            StackPanel stack = new StackPanel
            {
                Margin = new Padding(0),
                Padding = new Padding(0),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            if (name != null) stack.Name = name;
            return stack;
        }

        static StackPanel NewOptionsColumn(string name)
        {
            return CreateOptionsStack(name);
        }

        StackPanel NewOptionsStack()
        {
            StackPanel stack = CreateOptionsStack(null);
            _optBodies.Add(stack);
            return stack;
        }

        // Section header + body in one StackPanel, built isolated so
        // one failing section shows a placeholder instead of blanking
        // the whole tab.
        void AddOptionsSection(StackPanel column, string name, Func<Control> build, Action<FluentLabel> keepHeader)
        {
            StackPanel section = new StackPanel
            {
                Name = "optionsSection" + name,
                Margin = new Padding(0, 0, 0, Draw.SI(20)),
                Padding = new Padding(0),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            FluentLabel header = OptionsLabel(name, Typography.SectionPt, Typography.Weight.Semibold, LabelTone.Primary);
            header.Margin = new Padding(0, 0, 0, Draw.SI(8));
            keepHeader(header);
            section.Controls.Add(header);
            try
            {
                Control body = build();
                if (body == null) throw new InvalidOperationException("Options section " + name + " built no control.");
                body.Visible = true;
                body.Margin = new Padding(0);
                body.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                section.Controls.Add(body);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options." + name, ex);
                section.Controls.Add(OptionsSectionPlaceholder(name, ex));
            }
            column.Controls.Add(section);
            _optSections.Add(section);
        }

        FluentLabel OptionsSectionPlaceholder(string name, Exception ex)
        {
            FluentLabel placeholder = OptionsLabel(
                T("optSectionFailed", "This section could not be loaded. See the logs folder (Troubleshooting) for details.") +
                " (" + name + ": " + ex.Message + ")",
                Typography.DescPt, Typography.Weight.Regular, LabelTone.Danger);
            placeholder.Margin = new Padding(0, 0, 0, Draw.SI(8));
            return placeholder;
        }

        // Wrapping label: AutoSize with MaximumSize constrained to
        // the card/section width in FitOptionsLayout, so its
        // preferred size wraps instead of pushing controls past the
        // right edge (the old Dock=Fill unwrapped-label clip).
        FluentLabel OptionsLabel(string text, float pt, Typography.Weight weight, LabelTone tone)
        {
            FluentLabel label = new FluentLabel(Typography.Get(pt, weight), tone)
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Left | AnchorStyles.Top,
                Margin = new Padding(0, 0, 0, Draw.SI(8))
            };
            _optWrapLabels.Add(label);
            _optLabelFonts.Add(new KeyValuePair<FluentLabel, KeyValuePair<float, Typography.Weight>>(
                label, new KeyValuePair<float, Typography.Weight>(pt, weight)));
            return label;
        }

        // Re-pin every Options label/button/combo/toggle to its exact
        // standard pt. Pin() is a no-op when already exact, so this
        // is safe on every refresh/show/fit and cannot thrash layout.
        void PinOptionsFonts()
        {
            foreach (KeyValuePair<FluentLabel, KeyValuePair<float, Typography.Weight>> entry in _optLabelFonts)
                Typography.Pin(entry.Key, entry.Value.Key, entry.Value.Value);
            foreach (OptionsAction action in _optActions)
                Typography.Pin(action.Button, Typography.ButtonPt, Typography.Weight.Semibold);
            foreach (LinkChip chip in _optChips)
                Typography.Pin(chip, Typography.ButtonPt, Typography.Weight.Regular);
            if (boxLang != null)
                Typography.Pin(boxLang, Typography.LabelPt, Typography.Weight.Regular);
            foreach (ToggleCard toggle in OptionsToggles())
            {
                if (toggle != null) toggle.PinStandardFonts();
            }
        }

        ToggleCard[] OptionsToggles()
        {
            return new ToggleCard[] {
                themeModeToggle, quickAccessToggle, autoStartToggle,
                autoUpdateToggle, _dpiAwarenessToggle };
        }

        // Card inner table: one Percent column, AutoSize rows. Safe
        // now that every label inside is width-constrained and card
        // height comes from GetPreferredSize at the real card width.
        static TableLayoutPanel NewOptionsTable(int columns)
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            return table;
        }

        static void AddOptionsRow(TableLayoutPanel table, Control control)
        {
            int row = table.RowCount;
            table.RowCount = row + 1;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(control, 0, row);
        }

        static void AddOptionsRows(TableLayoutPanel table, params Control[] controls)
        {
            foreach (Control control in controls)
                AddOptionsRow(table, control);
        }

        CardPanel NewOptionsCard(out TableLayoutPanel inner)
        {
            CardPanel card = new CardPanel
            {
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Margin = new Padding(0, 0, 0, Draw.SI(8)),
                Padding = new Padding(Draw.SI(20), Draw.SI(12), Draw.SI(16), Draw.SI(12))
            };
            inner = NewOptionsTable(1);
            card.Controls.Add(inner);
            _optCards.Add(card);
            _optCardTables.Add(inner);
            return card;
        }

        // Standard row: 52 high, gap 8, stretched to the column;
        // ToggleCard (AutoScaleMode.None) lays out label left and
        // the integrated ON/OFF + 52x28 switch right-inset 16 in
        // device px. Height is runtime device px (Draw.SI), set
        // after form AutoScale, so it is never scaled twice.
        static ToggleCard PrepareOptionsToggle(ToggleCard toggle)
        {
            // Designer toggles were AutoScaled with the form before
            // Options was built; restore label 10pt / switch 9pt.
            toggle.PinStandardFonts();
            toggle.Dock = DockStyle.None;
            toggle.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            toggle.MinimumSize = new Size(Draw.SI(280), Draw.SI(52));
            toggle.Height = Draw.SI(52);
            toggle.Margin = new Padding(0, 0, 0, Draw.SI(8));
            toggle.Visible = true;
            return toggle;
        }

        static FluentButton PrepareOptionsButton(Button button)
        {
            FluentButton fluent = button as FluentButton;
            button.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            button.Dock = DockStyle.None;
            button.Font = Typography.Get(Typography.ButtonPt, Typography.Weight.Semibold);
            button.Visible = true;
            // Standard button: 36 high, measured auto width (never
            // clipped); wrapping flows move it to the next row.
            Size size = PanelUi.MeasuredButtonSize(button.Text, button.Font, 120, 36);
            button.Size = size;
            button.Margin = new Padding(0, 0, Draw.SI(8), Draw.SI(8));
            return fluent;
        }

        // ------------------------------------------------ Appearance
        Control BuildOptionsAppearance()
        {
            StackPanel outer = NewOptionsStack();
            outer.Controls.Add(PrepareOptionsToggle(themeModeToggle));

            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _optAccentTitle = OptionsLabel("Accent color", Typography.LabelPt, Typography.Weight.Semibold, LabelTone.Primary);
            _optAccentHint = OptionsLabel("Pick a preset or fine-tune it on the color wheel.", Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            AddOptionsRows(inner, _optAccentTitle, _optAccentHint);

            FlowLayoutPanel flow = NewOptionsFlow(new Padding(0));
            colorPicker1.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            colorPicker1.Dock = DockStyle.None;
            colorPicker1.Size = new Size(Draw.SI(140), Draw.SI(100));
            colorPicker1.Margin = new Padding(0, 0, Draw.SI(20), Draw.SI(8));
            colorPicker1.Visible = true;
            DetachFromParent(colorPicker1);
            flow.Controls.Add(colorPicker1);

            _optSwatches = new AccentSwatches(delegate { return colorPicker1.Color; });
            _optSwatches.Picked += delegate(Color c) { colorPicker1.Color = c; };
            _optSwatches.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            _optSwatches.Margin = new Padding(0, 0, 0, Draw.SI(8));
            int swatchWidth = Draw.SI(280);
            _optSwatches.Size = new Size(swatchWidth, _optSwatches.HeightFor(swatchWidth));
            flow.Controls.Add(_optSwatches);
            colorPicker1.ColorChanged += delegate { _optSwatches.Invalidate(); };
            AddOptionsRow(inner, flow);

            outer.Controls.Add(card);
            return outer;
        }

        // -------------------------------------------------- Language
        Control BuildOptionsLanguage()
        {
            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _optLangTitle = OptionsLabel(CleanText(languagesL.Text), Typography.LabelPt, Typography.Weight.Semibold, LabelTone.Primary);
            languagesL.TextChanged += delegate
            {
                _optLangTitle.Text = CleanText(languagesL.Text);
                FitOptionsLayout();
            };
            _optLangHint = OptionsLabel("Changes apply instantly across the app.", Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            AddOptionsRows(inner, _optLangTitle, _optLangHint);

            FlowLayoutPanel flow = NewOptionsFlow(new Padding(0));
            picFlag.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            picFlag.Dock = DockStyle.None;
            picFlag.Size = new Size(Draw.SI(30), Draw.SI(20));
            picFlag.Margin = new Padding(0, Draw.SI(8), Draw.SI(10), Draw.SI(8));
            picFlag.Visible = true;
            DetachFromParent(picFlag);
            flow.Controls.Add(picFlag);

            boxLang.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            boxLang.Dock = DockStyle.None;
            boxLang.Font = Typography.Get(Typography.LabelPt, Typography.Weight.Regular);
            boxLang.Size = new Size(Draw.SI(220), Draw.SI(36));
            boxLang.Margin = new Padding(0, 0, 0, Draw.SI(8));
            boxLang.Visible = true;
            DetachFromParent(boxLang);
            flow.Controls.Add(boxLang);
            AddOptionsRow(inner, flow);
            return card;
        }

        // -------------------------------------------------- Behavior
        Control BuildOptionsBehavior()
        {
            // Real existing settings/handlers only: tray (EnableTray),
            // start with Windows (AutoStart + HKCU Run value), and the
            // PerMonitorV2 DPI config toggle.
            _dpiAwarenessToggle = new ToggleCard
            {
                Name = "dpiAwarenessToggle",
                Tag = "themeable",
                LabelText = "High-DPI compatibility"
            };
            try { _dpiAwarenessToggle.ToggleChecked = OptionsHelper.IsPerMonitorV2DpiEnabled(); }
            catch (Exception ex)
            {
                // A malformed exe.config must not blank Options (the old
                // all-or-nothing init died exactly here).
                AppLog.Error("MainForm.Options.DpiState", ex);
                _dpiAwarenessToggle.ToggleChecked = false;
            }
            _dpiAwarenessToggle.ToggleClicked += DpiAwarenessToggle_ToggleClicked;

            StackPanel outer = NewOptionsStack();
            foreach (ToggleCard toggle in new ToggleCard[] {
                quickAccessToggle, autoStartToggle, _dpiAwarenessToggle })
                outer.Controls.Add(PrepareOptionsToggle(toggle));
            return outer;
        }

        // --------------------------------------------------- Updates
        Control BuildOptionsUpdates()
        {
            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _optAppName = OptionsLabel(Constants.APP_NAME, Typography.LabelPt, Typography.Weight.Semibold, LabelTone.Primary);
            _optVersion = OptionsLabel(string.Empty, Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            _optUpdateHint = OptionsLabel(
                "Update check is notify-only: this app never downloads or installs an update by itself. Open GitHub Releases and download the ZIP manually so you can verify it.",
                Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            AddOptionsRows(inner, _optAppName, _optVersion, _optUpdateHint);

            FlowLayoutPanel flow = NewOptionsFlow(new Padding(0));
            PrepareOptionsButton(btnUpdate);
            btnUpdate.Margin = new Padding(0, 0, Draw.SI(8), Draw.SI(8));
            DetachFromParent(btnUpdate);
            flow.Controls.Add(btnUpdate);

            _btnOpenReleases = NewOptionsFluentButton("btnOpenReleases",
                I18n.T("Open GitHub Releases"), delegate { OpenGitHubReleases(); });
            PrepareOptionsButton(_btnOpenReleases);
            _btnOpenReleases.Margin = new Padding(0, 0, Draw.SI(8), Draw.SI(8));
            flow.Controls.Add(_btnOpenReleases);
            AddOptionsRow(inner, flow);

            StackPanel outer = NewOptionsStack();
            outer.Controls.Add(card);
            outer.Controls.Add(PrepareOptionsToggle(autoUpdateToggle));
            return outer;
        }

        void OpenGitHubReleases()
        {
            string url = Constants.GITHUB_REPO + "/releases";
            try
            {
                Process.Start(url);
                AppLog.Info("options", "opened GitHub Releases page");
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.OpenReleases", ex);
                ShowOptionsMessage(
                    T("optOpenReleasesFailed", "Could not open the Releases page. Visit this address manually:") +
                    "\n" + url,
                    MessageBoxIcon.Information);
            }
        }

        // ------------------------------------------ Settings backup
        // Export/import app settings as JSON (schema v1) via
        // SettingsTransferHelper: allowlisted settings only, never
        // channel secrets or machine-specific paths. Import is
        // validated fully before anything changes, shows what will
        // change, and backs up the current settings first.
        Control BuildOptionsSettingsBackup()
        {
            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _btnSetxExport = NewOptionsFluentButton("btnSetxExport",
                T("setxExport", "Export settings"), delegate { ExportSettingsJson(); });
            AddOptionsAction(inner, _btnSetxExport, "setxExportDesc",
                "Save language, theme, behaviour, tweak states, report identity and masking toggles to a JSON file for another PC. Passwords, tokens, webhook URLs and channel settings are never included.");
            _btnSetxImport = NewOptionsFluentButton("btnSetxImport",
                T("setxImport", "Import settings"), delegate { ImportSettingsJson(); });
            AddOptionsAction(inner, _btnSetxImport, "setxImportDesc",
                "Load a settings JSON file exported by this app. The file is checked first, you confirm what will change, and the current settings are backed up before anything is applied.");
            return card;
        }

        void ExportSettingsJson()
        {
            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Title = T("setxExport", "Export settings"),
                Filter = T("setxJsonFilter", "Settings JSON (*.json)|*.json|All files (*.*)|*.*"),
                FileName = "aio-settings-" +
                    DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".json",
                AddExtension = true,
                DefaultExt = "json"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    SettingsTransferHelper.ExportToFile(dialog.FileName);
                    AppLog.Info("options", "settings exported");
                    ShowOptionsMessage(
                        string.Format(T("setxExported",
                            "Settings exported to:\n{0}\n\nThe file contains no passwords, tokens, webhook URLs or channel settings."),
                            dialog.FileName),
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    AppLog.Error("MainForm.Options.ExportSettings", ex);
                    ShowOptionsMessage(
                        T("setxExportFailed", "Could not export settings.") +
                        "\n\n" + ex.Message,
                        MessageBoxIcon.Error);
                }
            }
        }

        void ImportSettingsJson()
        {
            string fileName;
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Title = T("setxImport", "Import settings"),
                Filter = T("setxJsonFilter", "Settings JSON (*.json)|*.json|All files (*.*)|*.*"),
                CheckFileExists = true,
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                fileName = dialog.FileName;
            }

            SettingsTransferHelper.ImportPlan plan;
            try
            {
                // Full validation first: a wrong/corrupt file throws
                // here and nothing has been changed.
                plan = SettingsTransferHelper.ParseAndValidate(fileName);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.ImportSettingsValidate", ex);
                ShowOptionsMessage(
                    T("setxImportFailed", "Could not import settings. Nothing was changed.") +
                    "\n\n" + ex.Message,
                    MessageBoxIcon.Error);
                return;
            }

            if (plan.ChangedKeys.Count == 0)
            {
                ShowOptionsMessage(
                    T("setxNoChanges",
                        "This file matches the current settings, so there is nothing to change."),
                    MessageBoxIcon.Information);
                return;
            }

            StringBuilder list = ChangedKeysList(plan);

            string themeText = plan.ThemeMode == "Dark"
                ? T("setxThemeDark", "Dark") : T("setxThemeLight", "Light");
            string confirm = string.Format(T("setxConfirm",
                "Import these settings?\n\n{0} setting(s) will change:\n{1}\nLanguage: {2}\nTheme: {3}\nOrganization: {4}\n\nYour current settings are backed up first (the backup file can be imported to undo). Channel settings, passwords and tokens on this PC are not touched. Tweak on/off states are copied as settings only - Windows tweaks themselves are not applied or undone. Tray and start-with-Windows will match the file. Some changes may need an app restart."),
                plan.ChangedKeys.Count, list.ToString().TrimEnd(),
                plan.LanguageCode, themeText, plan.Organization);
            if (FluentMessageBox.Show(confirm, Constants.APP_NAME,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string backupPath;
            try
            {
                backupPath = SettingsTransferHelper.Apply(plan);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.ImportSettingsApply", ex);
                ShowOptionsMessage(
                    T("setxImportFailed", "Could not import settings. Nothing was changed.") +
                    "\n\n" + ex.Message,
                    MessageBoxIcon.Error);
                return;
            }

            SyncUiAfterSettingsImport();
            AppLog.Info("options", "settings imported changed=" + plan.ChangedKeys.Count);
            ShowOptionsMessage(
                string.Format(T("setxImported",
                    "Settings imported. Backup of the previous settings:\n{0}\n\nImport that backup file here if you want to undo."),
                    backupPath),
                MessageBoxIcon.Information);
        }

        // Confirmation list for an import plan: at most 30 changed
        // keys spelled out, the rest summarised in one line.
        static StringBuilder ChangedKeysList(SettingsTransferHelper.ImportPlan plan)
        {
            StringBuilder list = new StringBuilder();
            int shown = Math.Min(plan.ChangedKeys.Count, 30);
            for (int i = 0; i < shown; i++)
                list.AppendLine("- " + plan.ChangedKeys[i]);
            if (plan.ChangedKeys.Count > shown)
                list.AppendLine(string.Format(
                    T("setxMoreChanges", "- and {0} more"), plan.ChangedKeys.Count - shown));
            return list;
        }

        // Make the running UI match the imported settings right away:
        // accent color, tray, start-with-Windows registration, theme
        // and language (same paths the Options controls themselves use).
        void SyncUiAfterSettingsImport()
        {
            try
            {
                colorPicker1.ColorChanged -= colorPicker1_ColorChanged;
                try { colorPicker1.Color = OptionsHelper.CurrentOptions.Theme; }
                finally { colorPicker1.ColorChanged += colorPicker1_ColorChanged; }

                _trayMenu = OptionsHelper.CurrentOptions.EnableTray;
                if (launcherIcon != null)
                    launcherIcon.Visible = OptionsHelper.CurrentOptions.EnableTray;

                try
                {
                    if (OptionsHelper.CurrentOptions.AutoStart)
                        Utilities.RegisterAutoStart();
                    else
                        Utilities.UnregisterAutoStart();
                }
                catch (Exception ex)
                {
                    AppLog.Error("MainForm.Options.ImportAutoStart", ex);
                }

                RefreshTheme();
                OptionsHelper.LoadTranslation();
                LoadTranslation();
                RefreshOptionsStrings();
                RefreshOptionsState();
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.SyncAfterImport", ex);
            }
        }

        // -------------------------------------------- Troubleshooting
        Control BuildOptionsTroubleshooting()
        {
            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _optLogFolder = OptionsLabel(string.Empty, Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            AddOptionsRow(inner, _optLogFolder);

            AddOptionsAction(inner, btnViewLog, "optDescViewLog",
                "Review errors AIO_PC_Doctor has logged on this PC.");
            _btnOpenLogs = NewOptionsFluentButton("btnOpenLogs",
                I18n.T("Open logs folder"), delegate { AppLog.OpenLogFolder(); });
            AddOptionsAction(inner, _btnOpenLogs, "optDescOpenLogs",
                "Open the logs folder (app.log, startup-trace.log, crash.log) next to the exe, or the AppData fallback if that folder is not writable.");
            _btnCopyDiagnostics = NewOptionsFluentButton("btnCopyDiagnostics",
                I18n.T("Copy diagnostics"), delegate { CopyOptionsDiagnostics(); });
            AddOptionsAction(inner, _btnCopyDiagnostics, "optDescCopyDiagnostics",
                "Copy version, build, Windows, language/theme and log-folder details to the clipboard for a support report. No passwords, tokens or settings values are included.");
            AddOptionsAction(inner, btnOpenConf, "optDescOpenConf",
                "Open the folder where settings and logs are stored.");
            AddOptionsAction(inner, btnResetConfig, "optDescReset",
                "Deletes this app's data folder (settings, logs, icons, startup backups) and restarts. Applied Windows tweaks and Integrator registry entries are NOT undone.");
            AddOptionsAction(inner, btnReinforce, "optDescReinforce",
                "Re-apply the tweaks you enabled, in case Windows reverted them.");
            return card;
        }

        // Label+description left, standard button right; the row
        // wraps the description to the space left of the button and
        // stacks the button below it when the column is too narrow,
        // so neither can clip at the right edge.
        void AddOptionsAction(TableLayoutPanel inner, Button button, string descKey, string descFallback)
        {
            OptionsAction action = new OptionsAction
            {
                Button = button,
                DescKey = descKey,
                DescFallback = descFallback,
                Desc = OptionsLabel(descFallback, Typography.DescPt, Typography.Weight.Regular, LabelTone.Primary)
            };
            _optWrapLabels.Remove(action.Desc); // row constrains it
            action.Desc.Margin = new Padding(0);
            PrepareOptionsButton(button);
            button.Margin = new Padding(0);
            DetachFromParent(button);
            OptionsActionRow row = new OptionsActionRow(action.Desc, button)
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Margin = new Padding(0, 0, 0, Draw.SI(8))
            };
            AddOptionsRow(inner, row);
            button.TextChanged += delegate { FitOptionsLayout(); };
            _optActions.Add(action);
        }

        void CopyOptionsDiagnostics()
        {
            try
            {
                string text = BuildOptionsDiagnosticsText();
                Clipboard.SetText(text);
                AppLog.Info("options", "diagnostics copied chars=" + text.Length);
                ShowOptionsMessage(
                    T("optCopiedDiagnostics", "Diagnostics copied to the clipboard. Paste them into your support report."),
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.CopyDiagnostics", ex);
                ShowOptionsMessage(ex.Message, MessageBoxIcon.Error);
            }
        }

        // Real local data only; never settings values, tokens or paths
        // beyond the app's own log/settings folders.
        string BuildOptionsDiagnosticsText()
        {
            string build = Program.GetBuildStampString();
            bool registered = IsAutoStartRegistered();
            bool dpi = false;
            try { dpi = OptionsHelper.IsPerMonitorV2DpiEnabled(); } catch { }

            string[] lines = new string[] {
                Constants.APP_NAME + " diagnostics",
                "Version: " + Program.GetCurrentVersionTostring(),
                "Build: " + (string.IsNullOrEmpty(build) ? "(unknown)" : build),
                "Windows: " + Environment.OSVersion.VersionString +
                    " (" + (Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit") + " OS, " +
                    (Environment.Is64BitProcess ? "64-bit" : "32-bit") + " process)",
                "CLR: " + Environment.Version.ToString(),
                "Language: " + OptionsHelper.CurrentOptions.LanguageCode.ToString(),
                "Theme: " + OptionsHelper.CurrentOptions.ThemeMode.ToString(),
                "Tray icon: " + OptionsHelper.CurrentOptions.EnableTray,
                "Start with Windows (setting): " + OptionsHelper.CurrentOptions.AutoStart,
                "Start with Windows (registry Run): " + registered,
                "Update on launch: " + OptionsHelper.CurrentOptions.UpdateOnLaunch,
                "High-DPI PerMonitorV2 config: " + dpi,
                "Logs folder: " + AppLog.LogDirectory +
                    (AppLog.UsingFallback ? " (fallback)" : " (next to exe)"),
                "Settings file: " + OptionsHelper.SettingsFile,
                "Generated (UTC): " +
                    DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            };
            StringBuilder sb = new StringBuilder();
            foreach (string line in lines)
                sb.AppendLine(line);
            return sb.ToString();
        }

        static bool IsAutoStartRegistered()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", false))
                {
                    return key != null && key.GetValue("AIO_PC_Doctor") != null;
                }
            }
            catch
            {
                return false;
            }
        }

        // ----------------------------------------------------- About
        Control BuildOptionsAbout()
        {
            TableLayoutPanel inner;
            CardPanel card = NewOptionsCard(out inner);
            _optAboutText = OptionsLabel(string.Empty, Typography.DescPt, Typography.Weight.Regular, LabelTone.Primary);
            _optAboutVersion = OptionsLabel(string.Empty, Typography.DescPt, Typography.Weight.Regular, LabelTone.Secondary);
            _optContact = OptionsLabel(string.Empty, Typography.DescPt,
                Typography.Weight.Regular, LabelTone.Primary);
            _optTrust = OptionsLabel(string.Empty, Typography.DescPt,
                Typography.Weight.Regular, LabelTone.Secondary);
            AddOptionsRows(inner, _optAboutText, _optAboutVersion, _optContact, _optTrust);

            // Direct support channels (icons + links). WhatsApp is a
            // tap-to-chat link button instead of a QR image: no extra
            // dependency or binary asset, and it works on the same PC.
            FlowLayoutPanel supportFlow = NewOptionsFlow(new Padding(0, Draw.SI(4), 0, 0));
            foreach (SupportChipSpec spec in SupportChipSpecs())
                AddSupportChip(supportFlow, spec.Glyph, spec.Text, spec.Url);
            AddOptionsRow(inner, supportFlow);

            FlowLayoutPanel flow = NewOptionsFlow(new Padding(0, Draw.SI(4), 0, 0));
            foreach (LegacyChipSpec spec in LegacyChipSpecs())
                AddOptionsChip(flow, spec.Source, spec.Glyph, spec.Handler);
            AddOptionsRow(inner, flow);
            return card;
        }

        static SupportChipSpec[] SupportChipSpecs()
        {
            return new SupportChipSpec[] {
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Chat,
                    Text = () => AboutContent.Pick("WhatsApp chat", "Chat WhatsApp", "WhatsApp 聊天"),
                    Url = Constants.SUPPORT_WHATSAPP_URL },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Chat,
                    Text = () => AboutContent.Pick("Telegram", "Telegram", "Telegram"),
                    Url = Constants.SUPPORT_TELEGRAM_URL },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Document,
                    Text = () => AboutContent.Pick("Email support", "Email hỗ trợ", "邮件支持"),
                    Url = Constants.SUPPORT_EMAIL_URL },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Code,
                    Text = () => "GitHub",
                    Url = Constants.GITHUB_REPO },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Bug,
                    Text = () => AboutContent.Pick("Report a bug", "Báo lỗi", "报告问题"),
                    Url = Constants.GITHUB_REPO + "/issues/new?labels=bug" },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Bulb,
                    Text = () => AboutContent.Pick("Request a feature", "Đề xuất tính năng", "功能建议"),
                    Url = Constants.GITHUB_REPO + "/issues/new?labels=enhancement" },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Document,
                    Text = () => AboutContent.Pick("License (GPL)", "Giấy phép (GPL)", "许可证 (GPL)"),
                    Url = Constants.GITHUB_REPO + "/blob/main/LICENSE" },
                new SupportChipSpec { Glyph = SidebarNav.Glyph.Help,
                    Text = () => AboutContent.Pick("Changelog / Releases", "Nhật ký thay đổi / Bản phát hành", "更新日志 / 发布"),
                    Url = Constants.GITHUB_REPO + "/releases" }
            };
        }

        LegacyChipSpec[] LegacyChipSpecs()
        {
            return new LegacyChipSpec[] {
                new LegacyChipSpec { Source = linkLabel7, Glyph = SidebarNav.Glyph.Help, Handler = linkLabel7_LinkClicked },
                new LegacyChipSpec { Source = linkLabel1, Glyph = SidebarNav.Glyph.Chat, Handler = linkLabel1_LinkClicked_1 },
                new LegacyChipSpec { Source = linkLabel4, Glyph = SidebarNav.Glyph.Bug, Handler = linkLabel4_LinkClicked_1 },
                new LegacyChipSpec { Source = linkLabel6, Glyph = SidebarNav.Glyph.Bulb, Handler = linkLabel6_LinkClicked },
                new LegacyChipSpec { Source = linkLabel2, Glyph = SidebarNav.Glyph.Code, Handler = linkLabel2_LinkClicked_1 },
                new LegacyChipSpec { Source = linkLabel5, Glyph = SidebarNav.Glyph.Document, Handler = linkLabel5_LinkClicked },
                new LegacyChipSpec { Source = linkLabel3, Glyph = SidebarNav.Glyph.Heart, Handler = linkLabel3_LinkClicked_1 },
                new LegacyChipSpec { Source = l2, Glyph = SidebarNav.Glyph.User, Handler = l2_LinkClicked }
            };
        }

        LinkChip NewOptionsChip(SidebarNav.Glyph glyph, string text)
        {
            LinkChip chip = new LinkChip(glyph)
            {
                Text = text,
                AccessibleName = text,
                Height = Draw.SI(36),
                Margin = new Padding(0, 0, Draw.SI(8), Draw.SI(8))
            };
            chip.Width = chip.PreferredWidth;
            return chip;
        }

        void AddOptionsChip(FlowLayoutPanel flow, LinkLabel source, SidebarNav.Glyph glyph,
            LinkLabelLinkClickedEventHandler handler)
        {
            LinkChip chip = NewOptionsChip(glyph, CleanText(source.Text));
            source.Visible = false;
            source.TextChanged += delegate
            {
                chip.Text = CleanText(source.Text);
                chip.AccessibleName = chip.Text;
                chip.Width = chip.PreferredWidth;
                FitOptionsLayout();
            };
            chip.Click += delegate { handler(source, null); };
            flow.Controls.Add(chip);
            _optChips.Add(chip);
        }

        void AddSupportChip(FlowLayoutPanel flow, SidebarNav.Glyph glyph,
            Func<string> text, string url)
        {
            LinkChip chip = NewOptionsChip(glyph, text());
            chip.Click += delegate { OpenSupportUrl(url); };
            flow.Controls.Add(chip);
            _optChips.Add(chip);
            _supportChips.Add(new KeyValuePair<LinkChip, Func<string>>(chip, text));
        }

        void OpenSupportUrl(string url)
        {
            try
            {
                Process.Start(url);
                AppLog.Info("options", "opened support link");
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.OpenSupport", ex);
                ShowOptionsMessage(
                    AboutContent.Pick(
                        "Could not open the link. Visit this address manually:",
                        "Không mở được liên kết. Hãy truy cập địa chỉ này thủ công:",
                        "无法打开链接。请手动访问此地址：") + "\n" + url,
                    MessageBoxIcon.Information);
            }
        }

        void DpiAwarenessToggle_ToggleClicked(object sender, EventArgs e)
        {
            if (_updatingDpiAwarenessToggle) return;

            bool enabled = _dpiAwarenessToggle.ToggleChecked;
            try
            {
                OptionsHelper.SetPerMonitorV2DpiEnabled(enabled);
            }
            catch (Exception ex)
            {
                RevertDpiAwarenessToggle(enabled);
                Logger.LogError("MainForm.DpiAwarenessToggle_ToggleClicked", ex.Message, ex.StackTrace);
                ShowOptionsMessage(Constants.APP_NAME + " could not update its application configuration file.\n\n" + ex.Message,
                    MessageBoxIcon.Error);
                return;
            }

            string state = enabled ? "enabled" : "disabled";
            if (FluentMessageBox.Show("High-DPI compatibility has been " + state + ".\n\nRestart " + Constants.APP_NAME + " now to apply the change?",
                Constants.APP_NAME, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                RestartAfterDpiChange();
            }
        }

        void RevertDpiAwarenessToggle(bool enabled)
        {
            _updatingDpiAwarenessToggle = true;
            _dpiAwarenessToggle.ToggleChecked = !enabled;
            _updatingDpiAwarenessToggle = false;
        }

        void RestartAfterDpiChange()
        {
            _trayMenu = false;
            if (Program.MUTEX != null)
            {
                Program.MUTEX.ReleaseMutex();
                Program.MUTEX.Dispose();
                Program.MUTEX = null;
            }
            Application.Restart();
        }

        // --------------------------------------------------- refresh
        // Null-guarded: a failed section must never take the string
        // refresh (or the tabs chained after it) down with it.
        void RefreshOptionsStrings()
        {
            try
            {
                PinOptionsFonts();
                SetOptionsLabelText(_optAppearanceHeader, () => T("optAppearance", "Appearance"));
                SetOptionsLabelText(_optLanguageHeader, () => T("optLanguage", "Language"));
                SetOptionsLabelText(_optBehaviorHeader, () => T("optBehavior", "Behavior"));
                SetOptionsLabelText(_optUpdatesHeader, () => T("optUpdates", "Updates"));
                SetOptionsLabelText(_optTroubleHeader, () => CleanText(T("lblTroubleshoot", "Troubleshooting")));
                SetOptionsLabelText(_optAboutHeader, () => T("optAbout", "About & support"));
                SetOptionsLabelText(_optSetxHeader, () => T("setxHeader", "Settings backup"));
                SetOptionsLabelText(_optAccentTitle, () => T("optAccent", "Accent color"));
                SetOptionsLabelText(_optAccentHint, () => T("optAccentHint", "Pick a preset or fine-tune it on the color wheel."));
                SetOptionsLabelText(_optLangHint, () => T("optLangHint", "Changes apply instantly across the app."));
                SetOptionsLabelText(_optVersion, () => OptionsVersionText());
                SetOptionsLabelText(_optAboutVersion, () => OptionsVersionText());
                SetOptionsLabelText(_optUpdateHint, () => T("optUpdateHint",
                    "Update check is notify-only: this app never downloads or installs an update by itself. Open GitHub Releases and download the ZIP manually so you can verify it."));
                SetOptionsLabelText(_optLogFolder, () =>
                    T("optLogFolder", "Logs folder:") + " " + AppLog.LogDirectory);
                SetOptionsLabelText(_optContact, () => string.Format(
                    T("optContact", "Design by {0} - {1} - Whatsapp/Telegram: {2}"),
                    Constants.AUTHOR, Constants.CONTACT_EMAIL,
                    Constants.CONTACT_WHATSAPP));
                SetOptionsLabelText(_optTrust, () => AboutContent.Pick(
                    "Open source under the GPL license \u00b7 No telemetry \u00b7 No account needed \u00b7 Updates are manual and verified by you. Tip: use Copy diagnostics (Troubleshooting) and paste it into your bug report.",
                    "Mã nguồn mở theo giấy phép GPL \u00b7 Không thu thập dữ liệu (no telemetry) \u00b7 Không cần tài khoản \u00b7 Cập nhật thủ công và do bạn kiểm chứng. Mẹo: dùng Sao chép chẩn đoán (Khắc phục sự cố) và dán vào báo lỗi.",
                    "基于 GPL 许可证开源 \u00b7 无遥测 \u00b7 无需账户 \u00b7 手动更新并由你自行验证。提示：使用“复制诊断信息”（故障排除）并粘贴到问题报告中。"));
                foreach (KeyValuePair<LinkChip, Func<string>> pair in _supportChips)
                {
                    pair.Key.Text = pair.Value();
                    pair.Key.AccessibleName = pair.Key.Text;
                    pair.Key.Width = pair.Key.PreferredWidth;
                }
                SetOptionsLabelText(_optAboutText, () => string.Format(
                    T("optAboutText", "{0} by {1}. All-in-one Windows endpoint hardening, network diagnostics, execution control and ISO/IEC 27001 audit toolkit for IT Helpdesk engineers."),
                    Constants.APP_NAME, Constants.AUTHOR));
                if (_btnOpenLogs != null) _btnOpenLogs.Text = T("optOpenLogs", "Open logs folder");
                if (_btnOpenReleases != null) _btnOpenReleases.Text = T("optOpenReleases", "Open GitHub Releases");
                if (_btnCopyDiagnostics != null) _btnCopyDiagnostics.Text = T("optCopyDiagnostics", "Copy diagnostics");
                if (_btnSetxExport != null) _btnSetxExport.Text = T("setxExport", "Export settings");
                if (_btnSetxImport != null) _btnSetxImport.Text = T("setxImport", "Import settings");
                foreach (OptionsAction action in _optActions)
                    action.Desc.Text = T(action.DescKey, action.DescFallback);

                bool vn = OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN;
                themeModeToggle.LabelText = T("themeModeToggle", "Dark mode");
                themeModeToggle.Label.Tag = vn
                    ? "Là gì: Chế độ tối/sáng của giao diện.\n\nKhi BẬT: Giao diện tối.\n\nKhi TẮT: Giao diện sáng hiện đại (mặc định). Màu nhấn vẫn giữ nguyên và lựa chọn được lưu ngay."
                    : "What it does: Dark or light appearance.\n\nWhen ON: Dark theme.\n\nWhen OFF: Light modern theme (default). The accent color is kept and the choice is saved immediately.";
                if (_dpiAwarenessToggle != null)
                {
                    _dpiAwarenessToggle.LabelText = T("dpiAwarenessToggle", "High-DPI compatibility");
                    _dpiAwarenessToggle.Label.Tag = vn
                        ? "Là gì: Thêm/xoá cài đặt PerMonitorV2 trong file cấu hình của ứng dụng (AIO_PC_Doctor_<Version>.exe.config).\n\nKhi BẬT: Windows co giãn giao diện theo từng màn hình ở độ phân giải cao.\n\nKhi TẮT: Dùng cách co giãn mặc định.\n\nLưu ý: Cần khởi động lại ứng dụng để áp dụng."
                        : "What it does: Adds or removes the PerMonitorV2 setting in the app config file (AIO_PC_Doctor_<Version>.exe.config).\n\nWhen ON: Windows scales the UI per monitor at high DPI.\n\nWhen OFF: Default scaling is used.\n\nCaution: Restart AIO_PC_Doctor to apply the change.";
                }

                // Buttons are re-measured after every text change so a
                // longer EN/VN label can never clip at any DPI.
                foreach (OptionsAction action in _optActions) PrepareOptionsButton(action.Button);
                if (_btnOpenReleases != null) PrepareOptionsButton(_btnOpenReleases);
                PrepareOptionsButton(btnUpdate);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.RefreshStrings", ex);
            }
            FitOptionsLayout();
        }

        static string OptionsVersionText()
        {
            string build = Program.GetBuildStampString();
            string text = string.Format(T("optVersion", "Version {0}"),
                Program.GetCurrentVersionTostring());
            if (!string.IsNullOrEmpty(build))
                text += "  ·  " + string.Format(T("optBuild", "Build {0}"), build);
            return text;
        }

        // Read the real state on show: saved settings for tray/theme/
        // update-on-launch, the HKCU Run value for start-with-Windows,
        // and the exe config file for DPI. Handlers are detached while
        // refreshing so showing the tab never rewrites a setting.
        void RefreshOptionsState()
        {
            try
            {
                WithOptionsToggleHandlersDetached(delegate
                {
                    quickAccessToggle.ToggleChecked = OptionsHelper.CurrentOptions.EnableTray;
                    bool registered = IsAutoStartRegistered();
                    if (registered != OptionsHelper.CurrentOptions.AutoStart)
                        AppLog.Warn("options", "autostart setting=" +
                            OptionsHelper.CurrentOptions.AutoStart + " registry=" + registered +
                            " (showing registry state)");
                    autoStartToggle.ToggleChecked = registered;
                    autoUpdateToggle.ToggleChecked = OptionsHelper.CurrentOptions.UpdateOnLaunch;
                    themeModeToggle.ToggleChecked =
                        OptionsHelper.CurrentOptions.ThemeMode == ThemeMode.Dark;
                    if (_dpiAwarenessToggle != null)
                    {
                        _updatingDpiAwarenessToggle = true;
                        try { _dpiAwarenessToggle.ToggleChecked = OptionsHelper.IsPerMonitorV2DpiEnabled(); }
                        catch { _dpiAwarenessToggle.ToggleChecked = false; }
                        finally { _updatingDpiAwarenessToggle = false; }
                    }
                });
                if (_optSwatches != null) _optSwatches.Invalidate();
                SetOptionsLabelText(_optLogFolder, () =>
                    T("optLogFolder", "Logs folder:") + " " + AppLog.LogDirectory);
                SetOptionsLabelText(_optVersion, () => OptionsVersionText());
                SetOptionsLabelText(_optAboutVersion, () => OptionsVersionText());
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.RefreshState", ex);
            }
        }

        // Run a state refresh with the four designer toggle
        // handlers detached, so showing the tab never rewrites a
        // setting; handlers are always re-attached, in the same
        // order they were detached.
        void WithOptionsToggleHandlersDetached(Action body)
        {
            quickAccessToggle.ToggleClicked -= quickAccessToggle_ToggleClicked;
            autoStartToggle.ToggleClicked -= autoStartToggle_ToggleClicked;
            autoUpdateToggle.ToggleClicked -= autoUpdateToggle_ToggleClicked;
            themeModeToggle.ToggleClicked -= themeModeToggle_ToggleClicked;
            try
            {
                body();
            }
            finally
            {
                quickAccessToggle.ToggleClicked += quickAccessToggle_ToggleClicked;
                autoStartToggle.ToggleClicked += autoStartToggle_ToggleClicked;
                autoUpdateToggle.ToggleClicked += autoUpdateToggle_ToggleClicked;
                themeModeToggle.ToggleClicked += themeModeToggle_ToggleClicked;
            }
        }

        // Show-time recovery, same contract as Overview EnsureReady:
        // visible, in front, real state, fitted, logged size.
        // Diagnostics are log-only (no header taking page space).
        void EnsureOptionsReady()
        {
            try
            {
                if (_optRoot == null) InitOptionsUi();
                if (_optRoot == null) return;
                optionsTab.AutoScroll = false;
                optionsTab.BackColor = ThemeManager.Current.WindowBg;
                optionsTab.ForeColor = ThemeManager.Current.TextPrimary;
                // Re-theme the whole Options tree on show: labels built
                // before a theme change must never stay white-on-light.
                ThemeManager.Apply(_optRoot);
                PinOptionsFonts();
                _optRoot.AutoScrollPosition = Point.Empty;
                _optRoot.Visible = true;
                _optRoot.BringToFront();
                RefreshOptionsState();
                FitOptionsLayout();
                _optRoot.Invalidate(true);
                LogOptionsReady();
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.EnsureReady", ex);
            }
        }

        void LogOptionsReady()
        {
            AppLog.Info("options", "EnsureReady tab=" + optionsTab.ClientSize.Width + "x" +
                optionsTab.ClientSize.Height +
                " root=" + _optRoot.Width + "x" + _optRoot.Height +
                " rootBounds=" + _optRoot.Bounds +
                " rootVisible=" + _optRoot.Visible +
                " controls=" + CountOptionsControls(optionsTab) +
                " sections=" + _optCards.Count +
                " scrollMin=" + _optRoot.AutoScrollMinSize.Height +
                " scrollPos=" + _optRoot.AutoScrollPosition.X + "," +
                _optRoot.AutoScrollPosition.Y);
        }

        static int CountOptionsControls(Control root)
        {
            int count = 0;
            Stack<Control> pending = new Stack<Control>();
            foreach (Control child in root.Controls)
                pending.Push(child);
            while (pending.Count > 0)
            {
                Control current = pending.Pop();
                count++;
                foreach (Control child in current.Controls)
                    pending.Push(child);
            }
            return count;
        }

        // Standard-page fit: root is centred at max content width
        // 1280 (logical) and fills the tab height; ColumnsPanel
        // assigns column widths (2 wide / 1 narrow, scrollbar
        // reserved); wrapping labels are constrained to their
        // card/section width; card height = inner preferred height
        // at the real card width + card padding; section/column
        // heights come from StackPanel auto-height; the scroll
        // extent is set explicitly so the bottom always covers the
        // content. Bounds move via LayoutUtil.Arrange (device px,
        // never re-scaled by AutoScale). No stale summed heights.
        void FitOptionsLayout()
        {
            if (_optRoot == null || _optFitting) return;
            int tabWidth = optionsTab.ClientSize.Width;
            int tabHeight = optionsTab.ClientSize.Height;
            if (tabWidth <= 0 || tabHeight <= 0) return;
            _optFitting = true;
            try
            {
                int contentWidth = Math.Min(tabWidth, Draw.SI(1280));
                Rectangle bounds = new Rectangle(
                    (tabWidth - contentWidth) / 2, 0, contentWidth, tabHeight);
                if (_optRoot.Bounds != bounds)
                    LayoutUtil.Arrange(_optRoot, bounds);
                Draw.UpdateDpiScale(_optRoot);
                PinOptionsFonts();
                _optRoot.PerformLayout();

                for (int pass = 0; pass < 2; pass++)
                    FitOptionsPass();

                int columns = OptionsColumnCount();
                int totalHeight = columns == 2
                    ? Math.Max(_optLeft.Height, _optRight.Height)
                    : _optLeft.Height + Draw.SI(20) + _optRight.Height;
                int scrollHeight = Draw.SI(20) + totalHeight + Draw.SI(20);
                Size min = new Size(0, scrollHeight);
                if (_optRoot.AutoScrollMinSize != min)
                    _optRoot.AutoScrollMinSize = min;
                LogOptionsGeometryActual(columns, scrollHeight);
            }
            catch (Exception ex)
            {
                AppLog.Error("MainForm.Options.FitLayout", ex);
            }
            finally
            {
                _optFitting = false;
            }
        }

        // One fit pass: constrain wrapping labels and controls to
        // their card, size each card from its inner table's
        // preferred height at the real card width, then lay the
        // stacks/columns/root out bottom-up. Two passes run so a
        // height change in the first is reflected in the second.
        void FitOptionsPass()
        {
            ConstrainOptionsLabels();
            FitOptionsSwatches();
            FitOptionsControls();
            for (int i = 0; i < _optCards.Count; i++)
            {
                CardPanel card = _optCards[i];
                if (card.Width <= 0) continue;
                int innerWidth = Math.Max(1,
                    card.Width - card.Padding.Horizontal);
                int height = _optCardTables[i]
                    .GetPreferredSize(new Size(innerWidth, 0)).Height
                    + card.Padding.Vertical;
                if (height > 0 && card.Height != height)
                    LayoutUtil.Arrange(card, new Rectangle(
                        card.Left, card.Top, card.Width, height));
            }
            foreach (StackPanel body in _optBodies) body.PerformLayout();
            foreach (StackPanel section in _optSections) section.PerformLayout();
            _optLeft.PerformLayout();
            _optRight.PerformLayout();
            _optRoot.PerformLayout();
        }

        int OptionsColumnCount()
        {
            int scrollReserve = SystemInformation.VerticalScrollBarWidth + Draw.SI(4);
            int avail = _optRoot.ClientSize.Width
                - _optRoot.Padding.Horizontal - scrollReserve;
            return avail >= Draw.SI(370) * 2 + Draw.SI(20) ? 2 : 1;
        }

        // Inner width of the card/section hosting a control, in
        // device px; 0 when not hosted yet.
        int OptionsAvailWidth(Control control)
        {
            return OptionsHostWidth(control, true);
        }

        int OptionsHostWidth(Control control, bool clamp)
        {
            for (Control parent = control.Parent; parent != null; parent = parent.Parent)
            {
                CardPanel card = parent as CardPanel;
                if (card != null && (!clamp || card.Width > 0))
                {
                    int inner = card.Width - card.Padding.Horizontal;
                    return clamp ? Math.Max(1, inner) : inner;
                }
                StackPanel stack = parent as StackPanel;
                if (stack != null && _optSections.Contains(stack)
                    && (!clamp || stack.Width > 0))
                    return stack.Width;
            }
            return 0;
        }

        // No control may exceed its card: long EN/VN button text
        // wraps inside a capped width with grown height instead of
        // clipping at the right edge; the language combo shrinks
        // to the card (flag + combo flow wraps first).
        void FitOptionsControls()
        {
            foreach (Button button in OptionsButtons())
                FitOptionsButton(button);
            FitOptionsLanguageCombo();
            foreach (LinkChip chip in _optChips)
                FitOptionsChip(chip);
        }

        List<Button> OptionsButtons()
        {
            List<Button> buttons = new List<Button>();
            foreach (OptionsAction action in _optActions) buttons.Add(action.Button);
            if (_btnOpenReleases != null) buttons.Add(_btnOpenReleases);
            if (btnUpdate != null) buttons.Add(btnUpdate);
            return buttons;
        }

        void FitOptionsButton(Button button)
        {
            int avail = OptionsAvailWidth(button);
            if (avail <= 0) return;
            // Action rows reserve desc space; only cap when the
            // button alone would overflow the whole card.
            if (button.Width > avail)
            {
                Size text = TextRenderer.MeasureText(button.Text, button.Font,
                    new Size(Math.Max(1, avail - Draw.SI(28)), 0),
                    TextFormatFlags.WordBreak);
                button.Size = new Size(avail,
                    Math.Max(Draw.SI(36), text.Height + Draw.SI(14)));
            }
        }

        void FitOptionsLanguageCombo()
        {
            if (boxLang == null) return;
            int avail = OptionsAvailWidth(boxLang);
            if (avail > 0)
            {
                int width = Math.Min(Draw.SI(220), avail);
                if (boxLang.Width != width)
                    boxLang.Size = new Size(width, Draw.SI(36));
            }
        }

        void FitOptionsChip(LinkChip chip)
        {
            int avail = OptionsAvailWidth(chip);
            int width = chip.PreferredWidth;
            if (avail > 0) width = Math.Min(width, avail);
            if (chip.Width != width) chip.Width = width;
            if (chip.Height != Draw.SI(36)) chip.Height = Draw.SI(36);
        }

        void ConstrainOptionsLabels()
        {
            foreach (FluentLabel label in _optWrapLabels)
            {
                int avail = OptionsHostWidth(label, false);
                if (avail <= 0) continue;
                if (label.MaximumSize.Width != avail)
                    label.MaximumSize = new Size(avail, 0);
            }
        }

        void FitOptionsSwatches()
        {
            if (_optSwatches == null) return;
            int avail = Draw.SI(280);
            for (Control parent = _optSwatches.Parent; parent != null; parent = parent.Parent)
            {
                CardPanel card = parent as CardPanel;
                if (card != null && card.Width > 0)
                {
                    avail = Math.Max(Draw.SI(120),
                        card.Width - card.Padding.Horizontal);
                    break;
                }
            }
            int width = Math.Min(Draw.SI(280), avail);
            Size size = new Size(width, _optSwatches.HeightFor(width));
            if (_optSwatches.Size != size) _optSwatches.Size = size;
        }

        // Geometry assertions, actual layout: column right edges
        // stay inside client width minus scrollbar reserve and page
        // padding (no horizontal overflow), scroll extent covers
        // the content bottom. Toggle inset 16 is asserted inside
        // ToggleCard itself. Logged once per distinct geometry.
        void LogOptionsGeometryActual(int columns, int scrollHeight)
        {
            int scrollReserve = SystemInformation.VerticalScrollBarWidth + Draw.SI(4);
            int right = Math.Max(_optLeft.Right, _optRight.Right)
                - _optRoot.AutoScrollPosition.X;
            int limit = _optRoot.ClientSize.Width - scrollReserve
                - _optRoot.Padding.Right;
            bool ok = right <= limit + 2
                && _optRoot.AutoScrollMinSize.Height >= scrollHeight
                && _optLeft.Left >= 0 && _optRight.Left >= 0;
            float sectionPt = OptionsFontPt(_optBehaviorHeader);
            float labelPt = OptionsFontPt(_optAccentTitle);
            float descPt = _optActions.Count > 0
                ? OptionsFontPt(_optActions[0].Desc) : 0f;
            float buttonPt = _optActions.Count > 0
                ? OptionsFontPt(_optActions[0].Button) : 0f;
            bool fontsOk = Math.Abs(sectionPt - Typography.SectionPt) < 0.01f
                && Math.Abs(labelPt - Typography.LabelPt) < 0.01f
                && Math.Abs(descPt - Typography.DescPt) < 0.01f
                && Math.Abs(buttonPt - Typography.ButtonPt) < 0.01f;
            ok = ok && fontsOk;
            string key = columns + "/" + _optRoot.Width + "/" + right
                + "/" + limit + "/" + scrollHeight + "/" + ok
                + "/" + sectionPt + "/" + labelPt + "/" + descPt + "/" + buttonPt;
            if (key == _optGeometryKey) return;
            _optGeometryKey = key;
            string message = "options geometry " + (ok ? "ok" : "BAD")
                + " columns=" + columns
                + " root=" + _optRoot.Bounds
                + " left=" + _optLeft.Bounds + " rightCol=" + _optRight.Bounds
                + " colRight=" + right + " limit=" + limit
                + " scrollReserve=" + scrollReserve
                + " scrollMinH=" + _optRoot.AutoScrollMinSize.Height
                + " contentBottom=" + scrollHeight
                + " hOverflow=" + (right > limit + 2)
                + " sectionPt=" + sectionPt.ToString("0.0")
                + " labelPt=" + labelPt.ToString("0.0")
                + " descPt=" + descPt.ToString("0.0")
                + " buttonPt=" + buttonPt.ToString("0.0")
                + " dpiScale=" + Draw.DpiScale.ToString("0.00");
            if (ok) AppLog.Info("options", message);
            else AppLog.Error("options", message);
        }

        static float OptionsFontPt(Control control)
        {
            return control != null && control.Font != null
                ? control.Font.SizeInPoints : 0f;
        }

        // Geometry assertions, simulated 100/150/200% DPI (pure
        // arithmetic on the standard specs, logged once): right
        // edge <= content - scrollbar - padding, toggle inset 16,
        // no horizontal overflow at narrow/standard/max widths.
        void LogOptionsGeometrySimulated()
        {
            if (_optGeometrySimLogged) return;
            _optGeometrySimLogged = true;
            foreach (double scale in new double[] { 1.0, 1.5, 2.0 })
            {
                foreach (int logicalWidth in new int[] { 760, 1000, 1280 })
                {
                    bool ok;
                    string message = SimulatedGeometryMessage(scale, logicalWidth, out ok);
                    if (ok) AppLog.Info("options", message);
                    else AppLog.Error("options", message);
                }
            }
        }

        static string SimulatedGeometryMessage(double scale, int logicalWidth, out bool ok)
        {
            int content = (int)Math.Round(
                Math.Min(logicalWidth, 1280) * scale);
            int pad = (int)Math.Round(20 * scale);
            int gap = (int)Math.Round(20 * scale);
            int scroll = (int)Math.Round(17 * scale)
                + (int)Math.Round(4 * scale);
            int avail = content - pad * 2 - scroll;
            int columns = avail >= (int)Math.Round(370 * scale) * 2 + gap
                ? 2 : 1;
            int colWidth = (avail - (columns - 1) * gap) / columns;
            int right = pad + columns * colWidth + (columns - 1) * gap;
            int limit = content - scroll - pad;
            int toggleInset = (int)Math.Round(16 * scale);
            ok = right <= limit + 1 && colWidth > 0;
            return "options geometry sim "
                + (ok ? "ok" : "BAD")
                + " dpi=" + (int)(scale * 100)
                + " width=" + logicalWidth
                + " columns=" + columns
                + " colWidth=" + colWidth
                + " right=" + right + " limit=" + limit
                + " toggleInset=" + toggleInset
                + " hOverflow=" + (right > limit + 1);
        }
    }

    /// <summary>
    /// Troubleshooting action row: description left (wrapping),
    /// standard button right; stacks the button below the
    /// description when the column is too narrow for both, so
    /// neither clips. Manual device-px layout via Draw.SI +
    /// LayoutUtil.Arrange; row min height 52, gap 8 (margin).
    /// </summary>
    internal sealed class OptionsActionRow : Panel, IThemeable {
        readonly FluentLabel _desc;
        readonly Button _button;
        bool _layingOut;

        internal OptionsActionRow(FluentLabel desc, Button button)
        {
            _desc = desc;
            _button = button;
            Margin = new Padding(0);
            Padding = new Padding(0);
            BackColor = ThemeManager.Current.Layer1;
            Controls.Add(desc);
            Controls.Add(button);
        }

        public void ApplyTheme(Palette palette)
        {
            Typography.Pin(_desc, Typography.DescPt, Typography.Weight.Regular);
            Typography.Pin(_button, Typography.ButtonPt, Typography.Weight.Semibold);
            BackColor = palette.Layer1;
            Invalidate();
        }

        int RowHeight(int width, out int descWidth, out bool stacked)
        {
            int buttonWidth = Math.Min(_button.Width, width);
            descWidth = width - buttonWidth - Draw.SI(8);
            stacked = descWidth < Draw.SI(140);
            if (stacked) descWidth = width;
            descWidth = Math.Max(1, descWidth);
            int descHeight = DescHeight(descWidth);
            return stacked
                ? descHeight + Draw.SI(8) + _button.Height
                : Math.Max(Draw.SI(52),
                    Math.Max(descHeight, _button.Height));
        }

        int DescHeight(int descWidth)
        {
            if (_desc.MaximumSize.Width != descWidth)
                _desc.MaximumSize = new Size(descWidth, 0);
            return _desc.GetPreferredSize(new Size(descWidth, 0)).Height;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = proposedSize.Width > 0 ? proposedSize.Width : Width;
            if (width <= 0) width = Draw.SI(370);
            int descWidth;
            bool stacked;
            return new Size(width, RowHeight(width, out descWidth, out stacked));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ArrangeRow();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            ArrangeRow();
            base.OnLayout(levent);
        }

        void ArrangeRow()
        {
            if (_layingOut || Width <= 0) return;
            _layingOut = true;
            try
            {
                int descWidth;
                bool stacked;
                int height = RowHeight(Width, out descWidth, out stacked);
                int descHeight = DescHeight(descWidth);
                int buttonWidth = Math.Min(_button.Width, Width);
                if (stacked)
                {
                    LayoutUtil.Arrange(_desc,
                        new Rectangle(0, 0, descWidth, descHeight));
                    LayoutUtil.Arrange(_button, new Rectangle(
                        Width - buttonWidth, descHeight + Draw.SI(8),
                        buttonWidth, _button.Height));
                }
                else
                {
                    LayoutUtil.Arrange(_desc, new Rectangle(
                        0, (height - descHeight) / 2, descWidth, descHeight));
                    LayoutUtil.Arrange(_button, new Rectangle(
                        Width - buttonWidth, (height - _button.Height) / 2,
                        buttonWidth, _button.Height));
                }
                if (Height != height)
                    LayoutUtil.Arrange(this,
                        new Rectangle(Left, Top, Width, height));
            }
            finally { _layingOut = false; }
        }
    }

    /// <summary>Row of preset accent colors; the active one gets a ring.</summary>
    internal sealed class AccentSwatches : Control, IThemeable {
        static readonly Color[] Presets =
        {
            Color.FromArgb(153, 102, 204), Color.FromArgb(0, 120, 212), Color.FromArgb(0, 153, 188), Color.FromArgb(0, 178, 148),
            Color.FromArgb(16, 137, 62), Color.FromArgb(255, 185, 0), Color.FromArgb(202, 80, 16), Color.FromArgb(232, 17, 35),
            Color.FromArgb(227, 0, 140), Color.FromArgb(107, 105, 214)
        };

        readonly Func<Color> _current;
        readonly ToolTip _tips = new ToolTip();
        int _hover = -1, _focus;

        internal event Action<Color> Picked;

        internal AccentSwatches(Func<Color> current)
        {
            _current = current;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.List;
        }

        static int D { get { return Draw.SI(28); } }
        static int G { get { return Draw.SI(10); } }
        static int Ring { get { return Draw.SI(3); } }

        int PerRow(int width) { return Math.Max(1, (width - Ring * 2 + G) / (D + G)); }

        internal int HeightFor(int width)
        {
            int rows = (Presets.Length + PerRow(width) - 1) / PerRow(width);
            return rows * D + (rows - 1) * G + Ring * 2;
        }

        Rectangle Cell(int i)
        {
            int per = PerRow(Width);
            return new Rectangle(Ring + (i % per) * (D + G), Ring + (i / per) * (D + G), D, D);
        }

        int HitTest(Point p)
        {
            for (int i = 0; i < Presets.Length; i++)
                if (Cell(i).Contains(p)) return i;
            return -1;
        }

        public void ApplyTheme(Palette palette) { Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != _hover)
            {
                _hover = h;
                _tips.SetToolTip(this, h < 0 ? null : SwatchToolTip(h));
                Cursor = h < 0 ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h >= 0) Pick(h);
            base.OnMouseClick(e);
        }

        static string SwatchToolTip(int i)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", Presets[i].R, Presets[i].G, Presets[i].B);
        }

        void Pick(int i)
        {
            _focus = i;
            if (Picked != null) Picked(Presets[i]);
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int per = PerRow(Width);
            switch (e.KeyCode)
            {
                case Keys.Left: MoveFocus(-1); break;
                case Keys.Right: MoveFocus(1); break;
                case Keys.Up: MoveFocus(-per); break;
                case Keys.Down: MoveFocus(per); break;
                case Keys.Space:
                case Keys.Enter: Pick(_focus); break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
            Invalidate();
        }

        void MoveFocus(int delta)
        {
            _focus = Math.Max(0, Math.Min(Presets.Length - 1, _focus + delta));
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tips.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.Layer1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int current = _current().ToArgb();

            for (int i = 0; i < Presets.Length; i++)
                PaintSwatch(g, p, i, current);
        }

        void PaintSwatch(Graphics g, Palette p, int i, int current)
        {
            RectangleF r = Cell(i);
            bool selected = Presets[i].ToArgb() == current;
            if (selected || i == _hover)
            {
                RectangleF ring = RectangleF.Inflate(r, Ring - 0.5f, Ring - 0.5f);
                using (Pen pen = new Pen(selected ? p.TextPrimary : p.StrokeStrong, Draw.S(selected ? 2f : 1.5f)))
                    g.DrawEllipse(pen, ring);
            }
            RectangleF dot = selected ? RectangleF.Inflate(r, -Draw.S(2), -Draw.S(2)) : r;
            using (SolidBrush b = new SolidBrush(Presets[i]))
                g.FillEllipse(b, dot);

            if (Focused && ShowFocusCues && i == _focus)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(Cell(i), Ring + 1, Ring + 1));
        }
    }

    /// <summary>Rounded clickable chip with a leading glyph, used for the About &amp; support links.</summary>
    internal sealed class LinkChip : Control, IThemeable {
        readonly SidebarNav.Glyph _glyph;
        bool _hover, _pressed;

        internal LinkChip(SidebarNav.Glyph glyph)
        {
            _glyph = glyph;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = Typography.Get(Typography.ButtonPt, Typography.Weight.Regular);
            AccessibleRole = AccessibleRole.Link;
        }

        internal int PreferredWidth
        {
            get { return Draw.SI(12) + Draw.SI(16) + Draw.SI(10) + TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix).Width + Draw.SI(16); }
        }

        public void ApplyTheme(Palette palette)
        {
            Typography.Pin(this, Typography.ButtonPt, Typography.Weight.Regular);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            Color surface = Parent != null ? Parent.BackColor : p.Layer1;
            g.Clear(surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill = ChipFill(p, surface);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Draw.RoundedRect(r, Draw.S(5)))
            using (SolidBrush b = new SolidBrush(fill))
            using (Pen pen = new Pen(p.IsDark ? ColorMath.Blend(surface, Color.White, 0.08) : p.Stroke))
            {
                g.FillPath(b, path);
                g.DrawPath(pen, path);
            }

            int gs = Draw.SI(16);
            Rectangle glyph = new Rectangle(Draw.SI(12), (Height - gs) / 2, gs, gs);
            SidebarNav.PaintGlyph(g, _glyph, glyph, p.AccentText);

            Rectangle text = new Rectangle(glyph.Right + Draw.SI(10), 0, Width - glyph.Right - Draw.SI(20), Height);
            TextRenderer.DrawText(g, Text, Font, text, p.TextPrimary, fill,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -Draw.SI(3), -Draw.SI(3)));
        }

        Color ChipFill(Palette p, Color surface)
        {
            double amount = _pressed ? (p.IsDark ? 0.03 : 0.05)
                : _hover ? (p.IsDark ? 0.08 : 0.05)
                : (p.IsDark ? 0.045 : 0.025);
            return ColorMath.Blend(surface, p.TextPrimary, amount);
        }
    }
}
