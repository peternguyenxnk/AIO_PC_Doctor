// AIO PC Doctor - independently written shell/theme code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Recolours monochrome (near-white) glyph images to the theme text
    /// colour, preserving alpha. Colour artwork is left untouched.</summary>
    internal static class GlyphTint {
        sealed class State {
            public Image Original;
            public Image Tinted;
            public Color TintColor;
            public bool Hooked;
        }
        static readonly ConditionalWeakTable<PictureBox, State> States =
            new ConditionalWeakTable<PictureBox, State>();

        internal static void Apply(PictureBox box, Palette palette) {
            if (box == null || palette == null) return;
            State state;
            if (!States.TryGetValue(box, out state)) { state = new State(); States.Add(box, state); }
            if (!state.Hooked) {
                state.Hooked = true;
                box.Disposed += delegate { Release(box, true); };
            }
            Image current = box.Image;
            if (current != null && !ReferenceEquals(current, state.Tinted))
                state.Original = current;
            if (state.Original == null) return;
            if (!IsMonochromeGlyph(state.Original)) {
                if (!ReferenceEquals(box.Image, state.Original)) box.Image = state.Original;
                return;
            }
            Color tint = palette.TextPrimary;
            if (state.Tinted == null || state.TintColor != tint) {
                Image old = state.Tinted;
                state.Tinted = Recolour(state.Original, tint);
                state.TintColor = tint;
                if (old != null && !ReferenceEquals(old, state.Original)) old.Dispose();
            }
            if (!ReferenceEquals(box.Image, state.Tinted)) box.Image = state.Tinted;
        }

        internal static void Release(PictureBox box, bool disposeOriginal) {
            if (box == null) return;
            State state;
            if (!States.TryGetValue(box, out state)) return;
            States.Remove(box);
            if (state.Tinted != null && !ReferenceEquals(state.Tinted, state.Original))
                state.Tinted.Dispose();
            if (disposeOriginal && state.Original != null) state.Original.Dispose();
            state.Tinted = null; state.Original = null;
        }

        static bool IsMonochromeGlyph(Image image) {
            Bitmap bmp = image as Bitmap;
            if (bmp == null) return false;
            int opaque = 0, nearWhite = 0;
            int stepX = Math.Max(1, bmp.Width / 32), stepY = Math.Max(1, bmp.Height / 32);
            for (int y = 0; y < bmp.Height; y += stepY)
                for (int x = 0; x < bmp.Width; x += stepX) {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A < 32) continue;
                    opaque++;
                    if (c.R > 200 && c.G > 200 && c.B > 200) nearWhite++;
                }
            return opaque > 0 && nearWhite >= opaque * 0.85;
        }

        static Image Recolour(Image image, Color tint) {
            Bitmap result = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
            using (Bitmap source = new Bitmap(image))
                for (int y = 0; y < source.Height; y++)
                    for (int x = 0; x < source.Width; x++) {
                        Color c = source.GetPixel(x, y);
                        if (c.A == 0) continue;
                        result.SetPixel(x, y, Color.FromArgb(c.A, tint.R, tint.G, tint.B));
                    }
            return result;
        }
    }
}
