// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Paints a themed 1px border (accent underline on focus) in the
    /// non-client area of a borderless text box.</summary>
    public sealed class TextBoxChrome : NativeWindow {
        static readonly ConditionalWeakTable<TextBoxBase, TextBoxChrome> Attached =
            new ConditionalWeakTable<TextBoxBase, TextBoxChrome>();
        readonly TextBoxBase _box;
        bool _released;

        TextBoxChrome(TextBoxBase box) {
            _box = box;
            box.BorderStyle = BorderStyle.None;
            if (box.IsHandleCreated) AssignHandle(box.Handle);
            box.HandleCreated += OnHandleCreated;
            box.HandleDestroyed += OnHandleDestroyed;
            box.GotFocus += delegate { Redraw(); };
            box.LostFocus += delegate { Redraw(); };
            box.Disposed += delegate { Release(); };
        }
        internal static void Attach(TextBoxBase box) {
            if (box == null) return;
            TextBoxChrome existing;
            if (Attached.TryGetValue(box, out existing)) { existing.Redraw(); return; }
            Attached.Add(box, new TextBoxChrome(box));
        }
        void OnHandleCreated(object sender, EventArgs e) {
            if (!_released && Handle == IntPtr.Zero) AssignHandle(_box.Handle);
        }
        void OnHandleDestroyed(object sender, EventArgs e) {
            if (Handle != IntPtr.Zero) ReleaseHandle();
        }
        void Release() {
            if (_released) return;
            _released = true;
            if (Handle != IntPtr.Zero) ReleaseHandle();
        }
        void Redraw() {
            if (_box.IsHandleCreated) _box.Invalidate();
            if (Handle != IntPtr.Zero) SendMessage(Handle, 0x0085, IntPtr.Zero, IntPtr.Zero); // WM_NCPAINT
        }
        [DllImport("user32.dll")] static extern IntPtr GetWindowDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);

        protected override void WndProc(ref Message m) {
            base.WndProc(ref m);
            const int WM_NCPAINT = 0x0085, WM_SIZE = 0x0005;
            if ((m.Msg != WM_NCPAINT && m.Msg != WM_SIZE) || Handle == IntPtr.Zero) return;
            Palette p = ThemeManager.Current;
            int w = _box.Width, h = _box.Height;
            if (w <= 2 || h <= 2) return;
            IntPtr dc = GetWindowDC(Handle);
            if (dc == IntPtr.Zero) return;
            try {
                using (Graphics g = Graphics.FromHdc(dc)) {
                    Color border = _box.Focused ? p.Accent : p.Stroke;
                    using (Pen pen = new Pen(border)) g.DrawRectangle(pen, 0, 0, w - 1, h - 1);
                    using (Pen pen = new Pen(_box.BackColor)) g.DrawRectangle(pen, 1, 1, w - 3, h - 3);
                    if (_box.Focused)
                        using (Pen pen = new Pen(p.Accent)) g.DrawLine(pen, 0, h - 1, w - 1, h - 1);
                }
            } catch { } finally { ReleaseDC(Handle, dc); }
        }
    }
}
