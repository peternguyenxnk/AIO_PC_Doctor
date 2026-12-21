// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Shared, cached fonts: Segoe UI Variable where present, Segoe UI otherwise.
    /// Point sizes are absolute (never DPI-multiplied); Pin() re-asserts them after
    /// WinForms AutoScale passes that would otherwise inflate explicit fonts.</summary>
    internal static class Typography {
        internal enum Weight { Regular, Semibold, Bold, Display }
        internal const float TitlePt = 18f;
        internal const float SectionPt = 13f;
        internal const float LabelPt = 10f;
        internal const float DescPt = 9f;
        internal const float ButtonPt = 10f;
        internal const float SwitchPt = 9f;

        static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>(StringComparer.Ordinal);
        static readonly HashSet<string> Installed = LoadInstalled();
        static readonly string MonoFamily =
            Installed.Contains("Cascadia Mono") ? "Cascadia Mono" :
            Installed.Contains("JetBrains Mono") ? "JetBrains Mono" : "Consolas";

        static HashSet<string> LoadInstalled() {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                    foreach (FontFamily f in fonts.Families) names.Add(f.Name);
            } catch { }
            return names;
        }

        internal static void Pin(Control c, float pt, Weight weight) {
            if (c == null) return;
            FontStyle extra = c.Font != null
                ? c.Font.Style & (FontStyle.Italic | FontStyle.Underline | FontStyle.Strikeout)
                : FontStyle.Regular;
            Font target = Get(pt, weight, extra);
            if (!ReferenceEquals(c.Font, target)) c.Font = target;
        }

        internal static Font Get(float sizeInPoints, Weight weight, FontStyle extra = FontStyle.Regular) {
            if (sizeInPoints <= 0) sizeInPoints = LabelPt;
            string family; FontStyle style = extra & ~FontStyle.Bold;
            switch (weight) {
                case Weight.Display:
                    if (Installed.Contains("Segoe UI Variable Display Semib")) family = "Segoe UI Variable Display Semib";
                    else if (Installed.Contains("Segoe UI Semibold")) family = "Segoe UI Semibold";
                    else { family = "Segoe UI"; style |= FontStyle.Bold; }
                    break;
                case Weight.Semibold:
                    if (Installed.Contains("Segoe UI Variable Text Semibold")) family = "Segoe UI Variable Text Semibold";
                    else if (Installed.Contains("Segoe UI Semibold")) family = "Segoe UI Semibold";
                    else { family = "Segoe UI"; style |= FontStyle.Bold; }
                    break;
                case Weight.Bold:
                    family = Installed.Contains("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
                    style |= FontStyle.Bold;
                    break;
                default:
                    family = Installed.Contains("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
                    break;
            }
            return Cached(family, sizeInPoints, style);
        }

        internal static Font GetMono(float sizeInPoints, FontStyle style = FontStyle.Regular) {
            return Cached(MonoFamily, sizeInPoints <= 0 ? DescPt : sizeInPoints, style);
        }

        static Font Cached(string family, float size, FontStyle style) {
            string key = family + "|" + size.ToString("0.###") + "|" + (int)style;
            Font font;
            lock (Cache) {
                if (!Cache.TryGetValue(key, out font)) {
                    try { font = new Font(family, size, style, GraphicsUnit.Point); }
                    catch { font = new Font("Segoe UI", size, style, GraphicsUnit.Point); }
                    Cache[key] = font;
                }
            }
            return font;
        }

        static Weight WeightOf(Font font) {
            if (font == null) return Weight.Regular;
            string name = font.FontFamily != null ? font.FontFamily.Name : "";
            if (name.IndexOf("Display", StringComparison.OrdinalIgnoreCase) >= 0) return Weight.Display;
            if ((font.Style & FontStyle.Bold) != 0) return Weight.Bold;
            if (name.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) >= 0) return Weight.Semibold;
            return Weight.Regular;
        }

        internal static Font Emphasize(Font font) {
            if (font == null) return Get(LabelPt, Weight.Semibold);
            Weight w = WeightOf(font);
            if (w == Weight.Regular) w = Weight.Semibold;
            return Get(font.SizeInPoints, w, font.Style & ~FontStyle.Bold);
        }

        internal static Font WithStyle(Font font, FontStyle style) {
            if (font == null) return Get(LabelPt, Weight.Regular, style);
            Weight w = (style & FontStyle.Bold) != 0 ? Weight.Bold : WeightOf(font);
            if (w == Weight.Bold && (style & FontStyle.Bold) == 0) w = Weight.Regular;
            return Get(font.SizeInPoints, w, style & ~FontStyle.Bold);
        }

        internal static void Modernize(Control c) {
            if (c == null || c.Font == null) return;
            Font target = Get(c.Font.SizeInPoints, WeightOf(c.Font), c.Font.Style & ~FontStyle.Bold);
            if (!ReferenceEquals(c.Font, target)) c.Font = target;
        }

        internal static void Modernize(ToolStripItem item) {
            if (item == null || item.Font == null) return;
            Font target = Get(item.Font.SizeInPoints, WeightOf(item.Font), item.Font.Style & ~FontStyle.Bold);
            if (!ReferenceEquals(item.Font, target)) item.Font = target;
        }
    }
}
