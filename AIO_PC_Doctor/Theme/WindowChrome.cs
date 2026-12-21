// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
// Uses documented Win32/DWM window attributes only.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public static class WindowChrome {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OsVersionInfo {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }
        [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OsVersionInfo info);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

        static readonly Version _osVersion = DetectVersion();
        internal static Version OSVersion { get { return _osVersion; } }
        internal static bool SupportsDarkMode { get { return _osVersion.Major >= 10 && _osVersion.Build >= 17763; } }
        internal static bool IsWindows11 { get { return _osVersion.Major >= 10 && _osVersion.Build >= 22000; } }

        static Version DetectVersion() {
            try {
                OsVersionInfo info = new OsVersionInfo();
                info.dwOSVersionInfoSize = Marshal.SizeOf(typeof(OsVersionInfo));
                if (RtlGetVersion(ref info) == 0)
                    return new Version(info.dwMajorVersion, info.dwMinorVersion, info.dwBuildNumber);
            } catch { }
            return Environment.OSVersion.Version;
        }
        static void SetAttr(IntPtr hwnd, int attr, int value) {
            try { DwmSetWindowAttribute(hwnd, attr, ref value, sizeof(int)); } catch { }
        }
        static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

        internal static bool Cloak(Form form, bool cloaked) {
            if (form == null || !form.IsHandleCreated) return false;
            const int DWMWA_CLOAK = 14;
            int value = cloaked ? 1 : 0;
            try { return DwmSetWindowAttribute(form.Handle, DWMWA_CLOAK, ref value, sizeof(int)) == 0; }
            catch { return false; }
        }
        internal static void PaintNow(Control control) {
            if (control == null || !control.IsHandleCreated) return;
            const uint RDW_INVALIDATE = 0x0001, RDW_UPDATENOW = 0x0100, RDW_ALLCHILDREN = 0x0080;
            try { RedrawWindow(control.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_UPDATENOW | RDW_ALLCHILDREN); }
            catch { }
        }
        internal static void Apply(Form form, Palette palette) {
            if (form == null || palette == null || !form.IsHandleCreated) return;
            if (SupportsDarkMode) {
                int dark = palette.IsDark ? 1 : 0;
                SetAttr(form.Handle, 20, dark); // DWMWA_USE_IMMERSIVE_DARK_MODE (Win10 1903+)
                SetAttr(form.Handle, 19, dark); // earlier Win10 builds
            }
            if (IsWindows11) {
                SetAttr(form.Handle, 34, ColorRef(palette.Stroke));      // border
                SetAttr(form.Handle, 35, ColorRef(palette.WindowBg));    // caption
                SetAttr(form.Handle, 36, ColorRef(palette.TextPrimary)); // caption text
                SetAttr(form.Handle, 33, 2);                             // rounded corners
            }
            ApplyScrollbars(form, palette);
        }
        internal static void ApplyScrollbars(Control control, Palette palette) {
            if (control == null || palette == null || !control.IsHandleCreated) return;
            try {
                SetWindowTheme(control.Handle, palette.IsDark ? "DarkMode_Explorer" : "Explorer", null);
            } catch { }
        }
        internal static void ApplyComboTheme(Control combo, Palette palette) {
            if (combo == null || palette == null || !combo.IsHandleCreated) return;
            try {
                SetWindowTheme(combo.Handle, palette.IsDark ? "DarkMode_CFD" : "CFD", null);
            } catch { }
        }
        internal static void ApplyPopup(Control popup, Palette palette) {
            if (popup == null || palette == null) return;
            if (!popup.IsHandleCreated) {
                EventHandler once = null;
                once = delegate { popup.HandleCreated -= once; ApplyPopup(popup, palette); };
                popup.HandleCreated += once;
                return;
            }
            if (SupportsDarkMode) SetAttr(popup.Handle, 20, palette.IsDark ? 1 : 0);
            if (IsWindows11) {
                SetAttr(popup.Handle, 33, 2);
                SetAttr(popup.Handle, 34, ColorRef(palette.Stroke));
            }
            ApplyScrollbars(popup, palette);
        }
    }
}
