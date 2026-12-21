// AIO PC Doctor - independently written shell/theme code.
// License status: repository remains GPL-3.0 until provenance is proven clean
// for the whole tree; this file alone does not change that.
using System;
using System.Drawing;

namespace AIO_PC_Doctor {
    public enum ModuleKind { Overview, Hardening, Security, Monitoring, Maintenance, Reporting, Utilities }

    /// <summary>Immutable set of design tokens for one theme mode + accent.</summary>
    public sealed class Palette {
        internal static readonly Color DefaultAccent = Color.FromArgb(37, 99, 235);
        internal const int CardRadius = 12;
        internal const int ControlRadius = 6;

        public ThemeMode Mode { get; private set; }
        public bool IsDark { get { return Mode == ThemeMode.Dark; } }
        public Color WindowBg { get; private set; }
        public Color Sidebar { get; private set; }
        public Color Layer1 { get; private set; }
        public Color Layer1Hover { get; private set; }
        public Color Layer2 { get; private set; }
        public Color ControlFill { get; private set; }
        public Color ControlHover { get; private set; }
        public Color ControlPressed { get; private set; }
        public Color InputFill { get; private set; }
        public Color Stroke { get; private set; }
        public Color StrokeStrong { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextDisabled { get; private set; }
        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentPressed { get; private set; }
        public Color AccentText { get; private set; }
        public Color OnAccent { get; private set; }
        public Color Selection { get; private set; }
        public Color ToggleOff { get; private set; }
        public Color ToggleOn { get; private set; }
        public Color ToggleOnHover { get; private set; }
        public Color ToggleOnPressed { get; private set; }
        public Color ToggleOnText { get; private set; }
        public Color ToggleOnKnob { get; private set; }
        public Color ToggleOffTrack { get; private set; }
        public Color ToggleOffKnob { get; private set; }
        public Color Danger { get; private set; }
        public Color Success { get; private set; }
        public Color Warning { get; private set; }
        public Color Info { get; private set; }

        Palette() { }

        internal Color ModuleColor(ModuleKind kind) {
            Color raw;
            switch (kind) {
                case ModuleKind.Hardening: raw = Color.FromArgb(56, 189, 248); break;
                case ModuleKind.Security: raw = Color.FromArgb(167, 139, 250); break;
                case ModuleKind.Monitoring: raw = Color.FromArgb(52, 211, 153); break;
                case ModuleKind.Utilities: raw = Color.FromArgb(251, 191, 36); break;
                case ModuleKind.Maintenance: raw = Color.FromArgb(45, 212, 191); break;
                case ModuleKind.Reporting: raw = Color.FromArgb(244, 114, 182); break;
                default: raw = Accent; break;
            }
            return ColorMath.EnsureContrast(raw, Layer1, 3.0, IsDark ? Color.White : Color.Black);
        }

        internal static Palette Create(ThemeMode mode, Color accent) {
            if (accent.IsEmpty || accent.A == 0) accent = DefaultAccent;
            accent = Color.FromArgb(255, accent);
            Palette p = new Palette { Mode = mode, Accent = accent };
            p.OnAccent = ColorMath.Contrast(accent, Color.Black) >= ColorMath.Contrast(accent, Color.White)
                ? Color.Black : Color.White;
            Color stateTarget = p.OnAccent == Color.White ? Color.Black : Color.White;
            if (mode != ThemeMode.Dark) {
                p.WindowBg = C(245, 247, 250); p.Sidebar = C(238, 242, 246);
                p.Layer1 = C(255, 255, 255); p.Layer1Hover = C(248, 250, 252); p.Layer2 = C(241, 245, 249);
                p.ControlFill = C(255, 255, 255); p.ControlHover = C(241, 245, 249); p.ControlPressed = C(226, 232, 240);
                p.InputFill = C(255, 255, 255); p.Stroke = C(226, 232, 240); p.StrokeStrong = C(203, 213, 225);
                p.TextPrimary = C(15, 23, 42); p.TextSecondary = C(71, 85, 105); p.TextDisabled = C(148, 163, 184);
                p.Selection = C(239, 246, 255); p.ToggleOff = C(203, 213, 225);
                p.ToggleOn = C(37, 99, 235); p.ToggleOnHover = C(29, 78, 216); p.ToggleOnPressed = C(30, 64, 175);
                p.ToggleOnText = C(37, 99, 235); p.ToggleOnKnob = Color.White;
                p.ToggleOffTrack = C(203, 213, 225); p.ToggleOffKnob = Color.White;
                p.Danger = C(220, 38, 38); p.Success = C(22, 101, 52); p.Warning = C(146, 64, 14); p.Info = C(3, 105, 161);
                p.AccentHover = ColorMath.Blend(accent, stateTarget, 0.10);
                p.AccentPressed = ColorMath.Blend(accent, stateTarget, 0.20);
                p.AccentText = ColorMath.EnsureContrast(accent, p.Layer1, 4.5, Color.Black);
            } else {
                p.WindowBg = C(16, 21, 32); p.Sidebar = C(11, 15, 23);
                p.Layer1 = C(22, 29, 43); p.Layer1Hover = C(28, 37, 54); p.Layer2 = C(19, 26, 39);
                p.ControlFill = C(28, 37, 54); p.ControlHover = C(36, 48, 69); p.ControlPressed = C(19, 26, 39);
                p.InputFill = C(13, 18, 28); p.Stroke = C(36, 48, 69); p.StrokeStrong = C(54, 71, 102);
                p.TextPrimary = C(241, 245, 249); p.TextSecondary = C(148, 163, 184); p.TextDisabled = C(100, 116, 139);
                p.Selection = C(19, 37, 58); p.ToggleOff = C(51, 65, 85);
                p.ToggleOn = C(2, 132, 199); p.ToggleOnHover = C(14, 165, 233); p.ToggleOnPressed = C(3, 105, 161);
                p.ToggleOnText = C(56, 189, 248); p.ToggleOnKnob = C(240, 249, 255);
                p.ToggleOffTrack = C(30, 41, 59); p.ToggleOffKnob = C(148, 163, 184);
                p.Danger = C(251, 113, 133); p.Success = C(52, 211, 153); p.Warning = C(251, 191, 36); p.Info = C(56, 189, 248);
                p.AccentHover = ColorMath.Blend(accent, stateTarget, 0.12);
                p.AccentPressed = ColorMath.Blend(accent, stateTarget, 0.22);
                p.AccentText = ColorMath.EnsureContrast(accent, p.Layer1, 4.5, Color.White);
            }
            return p;
        }
        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    }

    /// <summary>WCAG 2.x relative-luminance / contrast helpers.</summary>
    public static class ColorMath {
        internal static Color Blend(Color from, Color to, double amount) {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                (int)Math.Round(from.A + (to.A - from.A) * amount),
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }
        internal static double Luminance(Color c) {
            return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        }
        static double Linear(int value) {
            double v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        internal static double Contrast(Color a, Color b) {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }
        internal static Color EnsureContrast(Color c, Color background, double ratio, Color direction) {
            Color result = c;
            for (int i = 1; i <= 20 && Contrast(result, background) < ratio; i++)
                result = Blend(c, direction, i * 0.05);
            return result;
        }
    }
}
