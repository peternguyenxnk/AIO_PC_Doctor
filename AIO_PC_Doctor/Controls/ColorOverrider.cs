// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
// NOTE: relies on WinForms internal KnownColor table layout via reflection;
// verify on the target framework before relying on it (see REPORT.md).
using Microsoft.Win32;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;

namespace AIO_PC_Doctor {
    /// <summary>Overrides entries in the process-wide KnownColor table so native
    /// controls that read SystemColors follow the app theme. Originals are kept
    /// for Save/Load/Reset. No-ops gracefully if internals move.</summary>
    public sealed class ColorOverrider {
        public static event Action SystemColorsChanging;
        public static event Action SystemColorsChanged;

        static ColorOverrider() {
            SystemEvents.UserPreferenceChanging += delegate(object sender, UserPreferenceChangingEventArgs e) {
                if (e.Category != UserPreferenceCategory.Color) return;
                Action changing = SystemColorsChanging;
                if (changing != null) changing();
                Action changed = SystemColorsChanged;
                if (changed != null) changed();
            };
        }

        readonly FieldInfo _colorTableField;
        readonly int[] _originals;
        readonly Dictionary<int, int> _overrides = new Dictionary<int, int>();

        public readonly HashSet<KnownColor> KnownColors = new HashSet<KnownColor>(new[] {
            KnownColor.ActiveBorder, KnownColor.ActiveCaption, KnownColor.ActiveCaptionText,
            KnownColor.AppWorkspace, KnownColor.ButtonFace, KnownColor.ButtonHighlight,
            KnownColor.ButtonShadow, KnownColor.Control, KnownColor.ControlDark,
            KnownColor.ControlDarkDark, KnownColor.ControlLight, KnownColor.ControlLightLight,
            KnownColor.ControlText, KnownColor.Desktop, KnownColor.GradientActiveCaption,
            KnownColor.GradientInactiveCaption, KnownColor.GrayText, KnownColor.Highlight,
            KnownColor.HighlightText, KnownColor.HotTrack, KnownColor.InactiveBorder,
            KnownColor.InactiveCaption, KnownColor.InactiveCaptionText, KnownColor.Info,
            KnownColor.InfoText, KnownColor.Menu, KnownColor.MenuBar, KnownColor.MenuHighlight,
            KnownColor.MenuText, KnownColor.ScrollBar, KnownColor.Window, KnownColor.WindowFrame,
            KnownColor.WindowText
        });

        public ColorOverrider() {
            _colorTableField = FindColorTableField();
            int[] table = Table;
            _originals = table != null ? (int[])table.Clone() : null;
        }

        static FieldInfo FindColorTableField() {
            try {
                Type tableType = typeof(Color).Assembly.GetType("System.Drawing.KnownColorTable");
                if (tableType == null) return null;
                foreach (FieldInfo f in tableType.GetFields(BindingFlags.Static | BindingFlags.NonPublic))
                    if (f.FieldType == typeof(int[])) return f;
            } catch { }
            return null;
        }
        int[] Table {
            get {
                if (_colorTableField == null) return null;
                try { return (int[])_colorTableField.GetValue(null); } catch { return null; }
            }
        }
        void FlushCachedBrushesAndPens() {
            // SystemBrushes/SystemPens cache per-thread; clearing the thread data
            // forces them to rebuild from the overridden table.
            try {
                Type brushes = typeof(SystemBrushes);
                PropertyInfo threadData = brushes.GetProperty("ThreadData",
                    BindingFlags.Static | BindingFlags.NonPublic);
                IDictionary data = threadData != null
                    ? threadData.GetValue(null, null) as IDictionary : null;
                if (data == null) return;
                foreach (string keyName in new[] { "SystemBrushesKey", "SystemPensKey" }) {
                    FieldInfo keyField = brushes.GetField(keyName,
                        BindingFlags.Static | BindingFlags.NonPublic);
                    object key = keyField != null ? keyField.GetValue(null) : null;
                    if (key != null && data.Contains(key)) data.Remove(key);
                }
            } catch { }
        }

        public void SetColor(KnownColor knownColor, int argb) {
            int[] table = Table;
            if (table == null || (int)knownColor < 0 || (int)knownColor >= table.Length) return;
            table[(int)knownColor] = argb;
            _overrides[(int)knownColor] = argb;
            FlushCachedBrushesAndPens();
        }
        public int GetOriginalColor(KnownColor knownColor) {
            if (_originals == null || (int)knownColor < 0 || (int)knownColor >= _originals.Length)
                return Color.FromKnownColor(knownColor).ToArgb();
            return _originals[(int)knownColor];
        }
        public int GetColor(KnownColor knownColor) {
            int[] table = Table;
            if (table == null || (int)knownColor < 0 || (int)knownColor >= table.Length)
                return Color.FromKnownColor(knownColor).ToArgb();
            return table[(int)knownColor];
        }
        public IReadOnlyDictionary<int, int> Save() {
            return _overrides.ToDictionary(kv => kv.Key, kv => kv.Value);
        }
        public void Load(IReadOnlyDictionary<int, int> saved) {
            ResetAll();
            if (saved == null) return;
            foreach (KeyValuePair<int, int> kv in saved)
                if (Enum.IsDefined(typeof(KnownColor), kv.Key))
                    SetColor((KnownColor)kv.Key, kv.Value);
        }
        public void Reset(KnownColor color) {
            int[] table = Table;
            if (table != null && _originals != null
                    && (int)color >= 0 && (int)color < table.Length)
                table[(int)color] = _originals[(int)color];
            _overrides.Remove((int)color);
            FlushCachedBrushesAndPens();
        }
        public void ResetAll() {
            foreach (int key in _overrides.Keys.ToList()) Reset((KnownColor)key);
        }
    }
}
