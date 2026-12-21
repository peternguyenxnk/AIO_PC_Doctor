using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    // Match the mark in ui-demo/index.html and scripts/brand.cjs.
    internal static class LogoArt {
        sealed class State {
            public Image OwnedImage;
            public bool Hooked;
        }

        static Bitmap _cached;
        static readonly object _sync = new object();
        static readonly ConditionalWeakTable<PictureBox, State> _states = new ConditionalWeakTable<PictureBox, State>();

        internal static void Apply(PictureBox box)
        {
            if (box == null || box.IsDisposed) return;
            State state = _states.GetValue(box, key => new State());
            if (!state.Hooked)
            {
                state.Hooked = true;
                box.Disposed += Box_Disposed;
            }
            Bitmap copy;
            lock (_sync)
            {
                if (_cached == null) _cached = Create(256);
                copy = new Bitmap(_cached);
            }
            Image previous = state.OwnedImage;
            box.Image = copy;
            box.BackColor = Color.Transparent;
            state.OwnedImage = copy;
            if (previous != null) previous.Dispose();
        }

        static void Box_Disposed(object sender, EventArgs e)
        {
            State state;
            if (!_states.TryGetValue((PictureBox)sender, out state)) return;
            if (state.OwnedImage != null)
            {
                state.OwnedImage.Dispose();
                state.OwnedImage = null;
            }
        }

        static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static Bitmap Create(int size)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 36f, size / 36f);
                using (var path = Rounded(new RectangleF(0, 0, 36, 36), 10))
                using (var brush = new SolidBrush(Color.FromArgb(97, 88, 237)))
                    g.FillPath(brush, path);
                g.FillPolygon(Brushes.White, new Point[] { new Point(5,23), new Point(13,9), new Point(18,9), new Point(10,23) });
                g.FillPolygon(Brushes.White, new Point[] { new Point(15,23), new Point(21,12), new Point(30,27), new Point(24,27), new Point(21,21), new Point(20,23) });
            }
            return bmp;
        }
    }
}
