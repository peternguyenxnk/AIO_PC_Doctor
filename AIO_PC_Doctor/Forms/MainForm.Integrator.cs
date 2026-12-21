// Clean-room rewrite of the Integrator workspace adapter.
// Business actions (add/remove desktop items, Run commands, PATH, fonts)
// are wired by the shell/Designer; this partial provides the entry points
// the shell calls, keeps counts/preview text current, and applies a
// wrap-friendly layout so nothing clips at DPI 100/125/150% in EN/VI/zh-Hans.
// Final visual match to the approved sample is an integration/screenshot
// step (see REPORT.md). Product remains GPL-3.0 until provenance is clean.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed partial class MainForm {
        bool _intLayingOut;
        Font _intPreviewFont;
        string _intPreviewFamily;
        float _intPreviewPt;

        void InitIntegratorUi() {
            InitIntegratorInfo();
            InitIntegratorAdd();
            InitIntegratorDelete();
            InitIntegratorMenus();
            InitIntegratorRun();
            InitIntegratorVariables();
            InitIntegratorFonts();
            RefreshIntegratorStrings();
            UpdateIntegratorCounts();
            LayoutIntegratorTab();
        }
        void RefreshIntegratorStrings() {
            SetText("integratorHeroTitle", Tr("integratorHeroTitle", "Extend the desktop right-click menu"));
            SetText("integratorNotes", Tr("integratorNotes", "Good to know"));
            SetText("fontsPreviewTitle", Tr("fontsPreviewTitle", "Preview"));
            SetText("fontsPreview", Tr("fontsPreview",
                "The quick brown fox jumps over the lazy dog 0123456789"));
            UpdateIntegratorCounts();
        }
        void SetText(string controlName, string text) {
            Control control = FindControl(controlName);
            if (control != null) control.Text = text;
        }
        string GetText(string controlName) {
            Control control = FindControl(controlName);
            return control == null ? string.Empty : control.Text;
        }

        // Each Init* is intentionally idempotent: the shell may call
        // InitIntegratorUi again after a language/theme change.
        void InitIntegratorInfo() { HookPage("integratorInfoTab"); }
        void InitIntegratorAdd() { HookPage("tabPage8"); }
        void InitIntegratorDelete() { HookPage("tabPage9"); }
        void InitIntegratorMenus() { HookPage("tabPage10"); }
        void InitIntegratorRun() { HookPage("tabPage11"); }
        void InitIntegratorVariables() { HookPage("tabPage3"); }
        void InitIntegratorFonts() {
            HookPage("tabPage4");
            Control list = FindControl("listFonts");
            if (list is ListBox) {
                ListBox fonts = (ListBox)list;
                fonts.SelectedIndexChanged -= OnFontSelected;
                fonts.SelectedIndexChanged += OnFontSelected;
            }
            Control search = FindControl("txtSearchFonts");
            if (search != null) {
                search.TextChanged -= OnFontSearchChanged;
                search.TextChanged += OnFontSearchChanged;
            }
        }
        void OnFontSelected(object sender, EventArgs e) { UpdateFontPreview(); }
        void OnFontSearchChanged(object sender, EventArgs e) { UpdateIntegratorCounts(); }

        void HookPage(string pageName) {
            Control page = FindControl(pageName);
            if (page == null) return;
            ScrollableControl scrollable = page as ScrollableControl;
            if (scrollable != null) scrollable.AutoScroll = true;
            page.Resize -= OnIntegratorPageResize;
            page.Resize += OnIntegratorPageResize;
        }
        void OnIntegratorPageResize(object sender, EventArgs e) { LayoutIntegratorTab(); }

        void LayoutIntegratorTab() {
            if (_intLayingOut) return;
            _intLayingOut = true;
            try {
                // Wrap long labels instead of clipping them; keep inputs at
                // least a usable width on narrow windows.
                foreach (Control page in new[] { "integratorTab", "integratorInfoTab",
                        "tabPage3", "tabPage4", "tabPage8", "tabPage9", "tabPage10", "tabPage11" }
                        .Select(FindControl).Where(c => c != null)) {
                    foreach (Control control in Utilities.GetSelfAndChildrenRecursive(page)) {
                        Label label = control as Label;
                        if (label != null && label.AutoSize && page.ClientSize.Width > 0)
                            label.MaximumSize = new Size(
                                Math.Max(160, page.ClientSize.Width - 48), 0);
                        TextBox box = control as TextBox;
                        if (box != null && box.Width < 160) box.Width = 160;
                    }
                }
            } finally { _intLayingOut = false; }
        }

        void UpdateIntegratorCounts() {
            try {
                int items = IntegratorHelper.GetDesktopItems().Count;
                int commands = IntegratorHelper.GetCustomCommands().Count;
                int pathEntries = IntegratorHelper.GetPathSystemVariables().Length;
                SetText("integratorItemsCount",
                    string.Format(Tr("integratorItemsCount", "{0} items"), items));
                SetText("integratorCommandsCount",
                    string.Format(Tr("integratorCommandsCount", "{0} commands"), commands));
                SetText("integratorPathCount",
                    string.Format(Tr("integratorPathCount", "{0} entries"), pathEntries));
                SetText("integratorNoItems", items == 0
                    ? Tr("integratorNoItems", "No custom desktop items yet") : string.Empty);
                SetText("integratorNoCommands", commands == 0
                    ? Tr("integratorNoCommands", "No custom commands yet") : string.Empty);
                Control fonts = FindControl("listFonts");
                if (fonts is ListBox)
                    SetText("lblFontsCount", string.Format(
                        Tr("fontsShown", "{0} shown"), ((ListBox)fonts).Items.Count));
            } catch (Exception ex) {
                Logger.LogError("MainForm.UpdateIntegratorCounts", ex.Message, ex.StackTrace);
            }
        }

        void EnsurePreviewFont(string family, float points) {
            if (_intPreviewFont != null && _intPreviewFamily == family
                    && Math.Abs(_intPreviewPt - points) < 0.01f) return;
            Font old = _intPreviewFont;
            try { _intPreviewFont = new Font(family, points); }
            catch { _intPreviewFont = new Font(Font.FontFamily, points); }
            _intPreviewFamily = family;
            _intPreviewPt = points;
            if (old != null) old.Dispose();
        }
        void UpdateFontPreview() {
            Control list = FindControl("listFonts");
            Control preview = FindControl("fontsPreview");
            if (!(list is ListBox) || preview == null) return;
            string family = ((ListBox)list).SelectedItem as string;
            if (string.IsNullOrEmpty(family)) return;
            float points = preview.Width > 480 ? 18f : preview.Width > 320 ? 15f : 12f;
            EnsurePreviewFont(family, points);
            preview.Font = _intPreviewFont;
            SetText("lblCurrentFont", family);
        }
    }
}
