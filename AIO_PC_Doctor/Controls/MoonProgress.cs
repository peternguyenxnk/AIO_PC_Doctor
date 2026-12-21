// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    internal sealed class MoonProgress : ProgressBar, IThemeable {
        readonly Timer _timer;
        bool _indeterminate, _timerDisposed;
        float _phase;
        public MoonProgress() {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            _timer = new Timer { Interval = 30 };
            _timer.Tick += delegate {
                _phase = (_phase + 0.02f) % 1.4f;
                Invalidate();
            };
        }
        internal bool IsIndeterminate {
            get { return _indeterminate; }
            set { if (_indeterminate != value) { _indeterminate = value; UpdateTimer(); Invalidate(); } }
        }
        void UpdateTimer() {
            if (_timerDisposed) return;
            if (_indeterminate && IsHandleCreated && Visible) _timer.Start(); else _timer.Stop();
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateTimer(); }
        protected override void OnHandleDestroyed(EventArgs e) { _timer.Stop(); base.OnHandleDestroyed(e); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateTimer(); }
        public void ApplyTheme(Palette palette) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(Parent != null ? Parent.BackColor : p.WindowBg))
                g.FillRectangle(bg, ClientRectangle);
            float h = Math.Min(Height, Draw.S(6));
            RectangleF track = new RectangleF(0, (Height - h) / 2f, Width, h);
            using (GraphicsPath path = Draw.RoundedRect(track, h / 2f))
            using (SolidBrush b = new SolidBrush(p.Stroke)) g.FillPath(b, path);
            RectangleF bar;
            if (_indeterminate || Style == ProgressBarStyle.Marquee) {
                float segW = Math.Max(Draw.S(40), Width * 0.3f);
                float left = -segW + _phase * (Width + segW);
                bar = new RectangleF(left, track.Y, segW, h);
                g.SetClip(track);
            } else {
                double ratio = Maximum > Minimum
                    ? Math.Max(0, Math.Min(1, (double)(Value - Minimum) / (Maximum - Minimum))) : 0;
                if (ratio <= 0) return;
                bar = new RectangleF(0, track.Y, Math.Max(h, (float)(Width * ratio)), h);
            }
            using (GraphicsPath path = Draw.RoundedRect(bar, h / 2f))
            using (SolidBrush b = new SolidBrush(p.Accent)) g.FillPath(b, path);
            g.ResetClip();
        }
        protected override void Dispose(bool disposing) {
            if (disposing && !_timerDisposed) {
                _timerDisposed = true;
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
