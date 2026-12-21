// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Draws the app mark (rounded violet tile, white medical cross)
    /// into a PictureBox, replacing any raster logo.</summary>
    internal static class LogoArt {
        sealed class State {
            public Image OwnedImage;
            public bool Hooked;
        }
        static readonly ConditionalWeakTable<PictureBox, State> States =
            new ConditionalWeakTable<PictureBox, State>();

        internal static void Apply(PictureBox box) {
            if (box == null) return;
            State state;
            if (!States.TryGetValue(box, out state)) { state = new State(); States.Add(box, state); }
            if (!state.Hooked) {
                state.Hooked = true;
                box.Disposed += delegate {
                    if (state.OwnedImage != null) state.OwnedImage.Dispose();
                    States.Remove(box);
                };
            }
            int size = Math.Max(16, Math.Min(box.Width > 0 ? box.Width : 36, box.Height > 0 ? box.Height : 36));
            if (state.OwnedImage != null && state.OwnedImage.Width == size * 2
                    && ReferenceEquals(box.Image, state.OwnedImage)) return;
            Image old = state.OwnedImage;
            state.OwnedImage = Render(size * 2);
            box.Image = state.OwnedImage;
            box.SizeMode = PictureBoxSizeMode.Zoom;
            if (old != null) old.Dispose();
        }

        static Image Render(int px) {
            Bitmap bmp = new Bitmap(px, px);
            using (Graphics g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float scale = px / 36f;
                using (GraphicsPath tile = Draw.RoundedRect(new RectangleF(0, 0, px - 1, px - 1), 10 * scale))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(97, 88, 237)))
                    g.FillPath(brush, tile);
                float arm = 5f * scale, len = 17f * scale, c = px / 2f;
                using (SolidBrush white = new SolidBrush(Color.White)) {
                    g.FillRectangle(white, c - arm / 2f, c - len / 2f, arm, len);
                    g.FillRectangle(white, c - len / 2f, c - arm / 2f, len, arm);
                }
            }
            return bmp;
        }
    }
}
