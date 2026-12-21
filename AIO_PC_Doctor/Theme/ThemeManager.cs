// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public interface IThemeable {
        void ApplyTheme(Palette palette);
    }
    public interface IThemeContainer {
        Color ChildSurface { get; }
    }
    public enum TextRole { Primary, Secondary, Accent, Title, Danger }

    /// <summary>Owns the current palette and walks a control tree applying it.
    /// Custom controls opt in via IThemeable; containers expose their surface
    /// colour so children blend with the card they sit on.</summary>
    public static class ThemeManager {
        static Palette _current = Palette.Create(ThemeMode.Light, Palette.DefaultAccent);
        sealed class RoleBox { public TextRole Role; }
        static readonly ConditionalWeakTable<Control, RoleBox> Roles =
            new ConditionalWeakTable<Control, RoleBox>();
        static readonly ConditionalWeakTable<Control, object> HandleHooks =
            new ConditionalWeakTable<Control, object>();

        internal static event EventHandler ThemeChanged;
        internal static Palette Current { get { return _current; } }

        internal static void SetTheme(ThemeMode mode, Color accent) {
            _current = Palette.Create(mode, accent);
            EventHandler handler = ThemeChanged;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        internal static void SetRole(Control c, TextRole role) {
            if (c == null) return;
            RoleBox box;
            if (!Roles.TryGetValue(c, out box)) { box = new RoleBox(); Roles.Add(c, box); }
            box.Role = role;
        }
        internal static TextRole GetRole(Control c) {
            RoleBox box;
            return c != null && Roles.TryGetValue(c, out box) ? box.Role : TextRole.Primary;
        }
        internal static Color RoleColor(TextRole role, Palette p) {
            switch (role) {
                case TextRole.Secondary: return p.TextSecondary;
                case TextRole.Accent: return p.AccentText;
                case TextRole.Danger: return p.Danger;
                default: return p.TextPrimary;
            }
        }

        internal static void EnableBuffering(Control c) {
            if (c == null) return;
            try {
                PropertyInfo prop = typeof(Control).GetProperty("DoubleBuffered",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (prop != null) prop.SetValue(c, true, null);
            } catch { }
        }

        internal static void Apply(Control root) {
            if (root == null) return;
            Apply(root, _current, null);
        }

        static void Apply(Control c, Palette p, Color? surface) {
            Draw.UpdateDpiScale(c);
            EnableBuffering(c);
            Typography.Modernize(c);

            IThemeable themeable = c as IThemeable;
            Form form = c as Form;
            if (form != null) {
                form.BackColor = p.WindowBg;
                form.ForeColor = p.TextPrimary;
                WindowChrome.Apply(form, p);
                surface = p.WindowBg;
            } else if (themeable != null) {
                themeable.ApplyTheme(p);
            } else if (c is Label) {
                c.ForeColor = RoleColor(GetRole(c), p);
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (c is LinkLabel) {
                LinkLabel link = (LinkLabel)c;
                link.LinkColor = p.AccentText;
                link.ActiveLinkColor = p.AccentHover;
                link.VisitedLinkColor = p.AccentText;
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (c is TextBoxBase) {
                c.BackColor = p.InputFill;
                c.ForeColor = p.TextPrimary;
                TextBoxChrome.Attach((TextBoxBase)c);
            } else if (c is ComboBox || c is ListBox || c is TreeView) {
                c.BackColor = p.InputFill;
                c.ForeColor = p.TextPrimary;
                if (c is ComboBox) WindowChrome.ApplyComboTheme(c, p);
            } else if (c is ListView) {
                c.BackColor = p.InputFill;
                c.ForeColor = p.TextPrimary;
            } else if (c is DataGridView) {
                DataGridView grid = (DataGridView)c;
                grid.BackgroundColor = p.Layer1;
                grid.GridColor = p.Stroke;
                grid.DefaultCellStyle.BackColor = p.Layer1;
                grid.DefaultCellStyle.ForeColor = p.TextPrimary;
                grid.DefaultCellStyle.SelectionBackColor = p.Selection;
                grid.DefaultCellStyle.SelectionForeColor = p.TextPrimary;
                grid.ColumnHeadersDefaultCellStyle.BackColor = p.Layer2;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = p.TextPrimary;
                grid.EnableHeadersVisualStyles = false;
            } else if (c is DateTimePicker || c is NumericUpDown) {
                c.BackColor = p.InputFill;
                c.ForeColor = p.TextPrimary;
            } else if (c is GroupBox) {
                c.ForeColor = p.TextPrimary;
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (c is TabControl) {
                c.BackColor = surface.HasValue ? surface.Value : p.WindowBg;
                c.ForeColor = p.TextPrimary;
            } else if (c is PictureBox) {
                GlyphTint.Apply((PictureBox)c, p);
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (c is ProgressBar) {
                c.ForeColor = p.Accent;
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (c is ButtonBase) {
                c.ForeColor = p.TextPrimary;
                if (surface.HasValue) c.BackColor = surface.Value;
            } else if (surface.HasValue && c.BackColor != Color.Transparent) {
                // Plain panels inherit the surface of the container they sit on,
                // unless they deliberately painted their own colour (cards do,
                // and expose it through IThemeContainer below).
                IThemeContainer container = c as IThemeContainer;
                if (container == null) c.BackColor = surface.Value;
            }

            IThemeContainer own = c as IThemeContainer;
            Color? childSurface = own != null ? own.ChildSurface : surface;
            if (c is ScrollableControl) ThemeScrollbars(c);
            ToolStrip strip = c as ToolStrip;
            if (strip != null) ApplyMenu(strip);
            foreach (Control child in c.Controls) Apply(child, p, childSurface);
            c.Invalidate();
        }

        internal static void ThemeScrollbars(Control c) {
            if (c == null) return;
            WindowChrome.ApplyScrollbars(c, _current);
            foreach (Control child in c.Controls)
                if (child is ScrollableControl) ThemeScrollbars(child);
        }

        internal static void ApplyMenu(ToolStrip strip) {
            if (strip == null) return;
            Palette p = _current;
            strip.Renderer = new MoonMenuRenderer();
            strip.BackColor = p.Layer2;
            strip.ForeColor = p.TextPrimary;
            ToolStripDropDown drop = strip as ToolStripDropDown;
            if (drop != null) WindowChrome.ApplyPopup(drop, p);
            foreach (ToolStripItem item in strip.Items) ApplyMenuItem(item, p);
        }
        static void ApplyMenuItem(ToolStripItem item, Palette p) {
            Typography.Modernize(item);
            item.ForeColor = item.Enabled ? p.TextPrimary : p.TextDisabled;
            item.BackColor = p.Layer2;
            ToolStripDropDownItem parent = item as ToolStripDropDownItem;
            if (parent != null && parent.HasDropDownItems) {
                parent.DropDown.Renderer = new MoonMenuRenderer();
                parent.DropDown.BackColor = p.Layer2;
                WindowChrome.ApplyPopup(parent.DropDown, p);
                foreach (ToolStripItem child in parent.DropDownItems) ApplyMenuItem(child, p);
            }
        }
    }

    /// <summary>DPI scaling + rounded-rectangle geometry shared by owner-drawn controls.</summary>
    public static class Draw {
        static float _dpiScale = -1f;
        internal static float DpiScale {
            get {
                if (_dpiScale <= 0) {
                    try {
                        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) _dpiScale = g.DpiX / 96f;
                    } catch { _dpiScale = 1f; }
                    if (_dpiScale <= 0) _dpiScale = 1f;
                }
                return _dpiScale;
            }
        }
        internal static void UpdateDpiScale(Control c) {
            if (c == null || !c.IsHandleCreated) return;
            try {
                using (Graphics g = Graphics.FromHwnd(c.Handle)) {
                    float scale = g.DpiX / 96f;
                    if (scale > 0) _dpiScale = scale;
                }
            } catch { }
        }
        internal static float S(float value) { return value * DpiScale; }
        internal static int SI(int value) { return (int)Math.Round(value * DpiScale); }

        internal static GraphicsPath RoundedRect(RectangleF r, float radius) {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return path;
            radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2f));
            if (radius <= 0.01f) { path.AddRectangle(r); return path; }
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
