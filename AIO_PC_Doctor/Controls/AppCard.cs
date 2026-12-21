using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Tile for one selectable application: a check box carrying the
    // title, the logo to its left and a smaller label underneath
    // for the package name or a short note. Clicking anywhere on
    // the tile flips the check; the fill lifts while hovered.
    public sealed partial class AppCard : UserControl, IThemeable
    {
        private bool pointerInside;
        private Control hostingParent;
        private UwpApp boundApp;

        private readonly ToolTip hoverTips = new ToolTip
        {
            InitialDelay = 500,
            ReshowDelay = 100,
            AutoPopDelay = 10000
        };

        // Owner sets this when the logo bitmap belongs to this card
        // alone, so disposal may release it via the tint helper.
        internal bool OwnsImage { get; set; }

        // Some packaged-app logos arrive flattened onto opaque
        // black. When all four corners look like that matte, walk
        // inward from the border through near-black pixels and
        // rebuild alpha from the brightest channel, restoring soft
        // edges over either theme. Anything else (or a very large
        // image) comes back as a plain copy.
        internal static Bitmap CreateThemeAwareImage(Image source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var copy = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            try
            {
                using (Graphics g = Graphics.FromImage(copy))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
                }

                long pixelCount = (long)copy.Width * copy.Height;
                if (pixelCount > 4L * 1024L * 1024L || !CornersAreBlackMatte(copy))
                    return copy;

                StripBorderMatte(copy);
                return copy;
            }
            catch
            {
                copy.Dispose();
                throw;
            }
        }

        private static bool CornersAreBlackMatte(Bitmap image)
        {
            int right = image.Width - 1;
            int bottom = image.Height - 1;
            return IsMatteCorner(image.GetPixel(0, 0))
                && IsMatteCorner(image.GetPixel(right, 0))
                && IsMatteCorner(image.GetPixel(0, bottom))
                && IsMatteCorner(image.GetPixel(right, bottom));
        }

        private static bool IsMatteCorner(Color c)
        {
            return c.A >= 240 && Math.Max(c.R, Math.Max(c.G, c.B)) <= 16;
        }

        // Matte membership: (nearly) opaque, no channel above mid.
        private static bool BelongsToMatte(int argb)
        {
            int a = (argb >> 24) & 0xFF;
            int brightest = Math.Max((argb >> 16) & 0xFF,
                Math.Max((argb >> 8) & 0xFF, argb & 0xFF));
            return a >= 240 && brightest <= 128;
        }

        private static void StripBorderMatte(Bitmap image)
        {
            int w = image.Width;
            int h = image.Height;
            int total = checked(w * h);
            BitmapData bits = null;
            try
            {
                bits = image.LockBits(new Rectangle(0, 0, w, h),
                    ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int[] pixels = ReadPixels(bits, w, h, total);

                var seen = new bool[total];
                var frontier = new Stack<int>();

                for (int x = 0; x < w; x++)
                {
                    PushIfMatte(x, pixels, seen, frontier);
                    PushIfMatte((h - 1) * w + x, pixels, seen, frontier);
                }
                for (int y = 1; y < h - 1; y++)
                {
                    PushIfMatte(y * w, pixels, seen, frontier);
                    PushIfMatte(y * w + (w - 1), pixels, seen, frontier);
                }

                while (frontier.Count > 0)
                {
                    int index = frontier.Pop();
                    pixels[index] = Unpremultiply(pixels[index]);

                    int x = index % w;
                    int y = index / w;
                    if (x > 0) PushIfMatte(index - 1, pixels, seen, frontier);
                    if (x < w - 1) PushIfMatte(index + 1, pixels, seen, frontier);
                    if (y > 0) PushIfMatte(index - w, pixels, seen, frontier);
                    if (y < h - 1) PushIfMatte(index + w, pixels, seen, frontier);
                }

                WritePixels(bits, pixels, w, h);
            }
            finally
            {
                if (bits != null) image.UnlockBits(bits);
            }
        }

        private static void PushIfMatte(int index, int[] pixels, bool[] seen, Stack<int> frontier)
        {
            if (seen[index] || !BelongsToMatte(pixels[index])) return;
            seen[index] = true;
            frontier.Push(index);
        }

        // Recover straight colour + alpha from a pixel composited
        // over black: alpha is the brightest channel, each channel
        // is scaled back up by it (rounded to nearest).
        private static int Unpremultiply(int argb)
        {
            int r = (argb >> 16) & 0xFF;
            int g = (argb >> 8) & 0xFF;
            int b = argb & 0xFF;
            int a = Math.Max(r, Math.Max(g, b));
            if (a == 0) return 0;

            int half = a / 2;
            r = Math.Min(255, (r * 255 + half) / a);
            g = Math.Min(255, (g * 255 + half) / a);
            b = Math.Min(255, (b * 255 + half) / a);
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        private static int[] ReadPixels(BitmapData bits, int w, int h, int total)
        {
            var pixels = new int[total];
            if (bits.Stride == w * 4)
            {
                Marshal.Copy(bits.Scan0, pixels, 0, total);
                return pixels;
            }
            var row = new int[w];
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), row, 0, w);
                Array.Copy(row, 0, pixels, y * w, w);
            }
            return pixels;
        }

        private static void WritePixels(BitmapData bits, int[] pixels, int w, int h)
        {
            if (bits.Stride == w * 4)
            {
                Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length);
                return;
            }
            var row = new int[w];
            for (int y = 0; y < h; y++)
            {
                Array.Copy(pixels, y * w, row, 0, w);
                Marshal.Copy(row, 0, IntPtr.Add(bits.Scan0, y * bits.Stride), w);
            }
        }

        public AppCard()
        {
            InitializeComponent();

            appTitle.Font = Typography.Get(11f, Typography.Weight.Semibold);
            appSubtitle.Font = Typography.Get(9.5f, Typography.Weight.Regular);

            // OnLayout assigns fixed bounds; neither label may
            // auto-size over a neighbouring tile. Long text
            // ellipsizes here, full text lives in the tooltip.
            appTitle.AutoSize = false;
            appSubtitle.AutoSize = false;
            appSubtitle.AutoEllipsis = true;

            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);

            WireChildPointer(appTitle);
            WireChildPointer(appImage);
            WireChildPointer(appSubtitle);

            appImage.Click += delegate { FlipChecked(); };
            appSubtitle.Click += delegate { FlipChecked(); };
            appTitle.CheckedChanged += delegate { Invalidate(); };

            ApplyTheme(ThemeManager.Current);
        }

        private void WireChildPointer(Control child)
        {
            child.MouseEnter += delegate { SetHover(true); };
            child.MouseLeave += delegate { SetHover(PointerStillInside()); };
        }

        private bool PointerStillInside()
        {
            return ClientRectangle.Contains(PointToClient(Cursor.Position));
        }

        private void FlipChecked()
        {
            appTitle.Checked = !appTitle.Checked;
        }

        /// <summary>
        /// Packaged app shown by this card. Assigning one switches
        /// to the two-line form: friendly name over package name.
        /// </summary>
        public UwpApp App
        {
            get { return boundApp; }
            set
            {
                boundApp = value;
                if (value == null) return;

                appTitle.Text = value.Title;
                appSubtitle.Text = value.Name;
                appSubtitle.Visible = true;
                appImage.Image = value.Logo;
                GlyphTint.Apply(appImage, ThemeManager.Current);
                PerformLayout();
            }
        }

        /// <summary>
        /// True (default): card follows its host's width as a list
        /// row. False: owner keeps control of the size (grid tile).
        /// </summary>
        public bool StretchToHost { get; set; } = true;

        protected override void OnClick(EventArgs e)
        {
            FlipChecked();
            base.OnClick(e);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (boundApp == null) LayoutOwnerSized();
            else LayoutPackagedApp();
        }

        // Owner-sized tile: small icon, title beside it, optional
        // short description tucked under the title text.
        private void LayoutOwnerSized()
        {
            if (StretchToHost || AutoSize) return;

            int pad = Draw.SI(10);
            int icon = Draw.SI(24);
            appImage.Bounds = new Rectangle(pad, (Height - icon) / 2, icon, icon);

            int textX = pad + icon + Draw.SI(6);
            int textW = Math.Max(0, Width - textX - Draw.SI(10));
            int titleH = Math.Min(Height,
                Math.Max(Draw.SI(24), appTitle.GetPreferredSize(Size.Empty).Height));

            bool showSub = appSubtitle.Visible
                && !string.IsNullOrWhiteSpace(appSubtitle.Text);
            if (!showSub)
            {
                appTitle.Bounds = new Rectangle(textX, (Height - titleH) / 2, textW, titleH);
                return;
            }

            int subH = Math.Max(Draw.SI(16), appSubtitle.GetPreferredSize(Size.Empty).Height);
            int blockH = titleH + subH - Draw.SI(4);
            int titleY = Math.Max(Draw.SI(2), (Height - blockH) / 2);
            appTitle.Bounds = new Rectangle(textX, titleY, textW, titleH);

            // Indent past the check glyph so both lines align.
            int subX = textX + appTitle.Padding.Left + Draw.SI(27);
            appSubtitle.Bounds = new Rectangle(subX, titleY + titleH - Draw.SI(4),
                Math.Max(0, Width - subX - Draw.SI(10)), subH);
        }

        // Packaged-app row: larger logo, title, package name.
        private void LayoutPackagedApp()
        {
            int left = Draw.SI(10);
            int top = Draw.SI(6);
            int logo = Draw.SI(32);

            int titleX = left + logo + Draw.SI(8);
            int titleH = Math.Max(Draw.SI(24), appTitle.GetPreferredSize(Size.Empty).Height);
            appTitle.Bounds = new Rectangle(titleX, top,
                Math.Max(0, Width - titleX - Draw.SI(10)), titleH);

            int subX = titleX + appTitle.Padding.Left + Draw.SI(27);
            int subH = Math.Max(Draw.SI(16), appSubtitle.GetPreferredSize(Size.Empty).Height);
            appSubtitle.Bounds = new Rectangle(subX, top + titleH - Draw.SI(1),
                Math.Max(0, Width - subX - Draw.SI(10)), subH);

            int contentH = appSubtitle.Bottom - top;
            appImage.Bounds = new Rectangle(left, top + (contentH - logo) / 2, logo, logo);
        }

        private Color FillColour
        {
            get
            {
                Palette p = ThemeManager.Current;
                return pointerInside ? p.Layer1Hover : p.Layer1;
            }
        }

        public void ApplyTheme(Palette palette)
        {
            BackColor = FillColour;
            appImage.BackColor = Color.Transparent;
            appSubtitle.BackColor = BackColor;
            appSubtitle.ForeColor = palette.TextSecondary;
            appTitle.ApplyTheme(palette);
            Invalidate(true);
        }

        private void SetHover(bool hover)
        {
            if (pointerInside == hover) return;
            pointerInside = hover;
            ApplyTheme(ThemeManager.Current);
            if (!hover) return;

            // Build the tooltip at hover time from the text the
            // owner has placed on the card by now.
            string title = (appTitle.Text ?? string.Empty).Trim();
            string sub = (appSubtitle.Text ?? string.Empty).Trim();
            string tip = title;
            if (sub.Length > 0
                && !string.Equals(sub, title, StringComparison.OrdinalIgnoreCase))
            {
                tip = title.Length > 0 ? title + "\n" + sub : sub;
            }
            if (tip.Length == 0) return;

            hoverTips.SetToolTip(this, tip);
            hoverTips.SetToolTip(appTitle, tip);
            hoverTips.SetToolTip(appSubtitle, tip);
            hoverTips.SetToolTip(appImage, tip);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            SetHover(true);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            SetHover(PointerStillInside());
            base.OnMouseLeave(e);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            if (hostingParent != null) hostingParent.SizeChanged -= HostResized;
            hostingParent = Parent;
            if (hostingParent == null) return;

            hostingParent.SizeChanged += HostResized;
            ApplyTheme(ThemeManager.Current);
            HostResized(hostingParent, EventArgs.Empty);
        }

        private void HostResized(object sender, EventArgs e)
        {
            if (hostingParent == null || !StretchToHost) return;

            // Fill the host column less scroll bar and a gutter so
            // rows line up at one width.
            int reserve = SystemInformation.VerticalScrollBarWidth + Draw.SI(4);
            int target = hostingParent.ClientSize.Width - reserve - Left;
            if (target > MinimumSize.Width)
                Width = Math.Max(PreferredSize.Width, target);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette palette = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : palette.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var outline = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Draw.RoundedRect(outline, Draw.S(5)))
            using (var brush = new SolidBrush(FillColour))
            {
                g.FillPath(brush, path);
            }
        }
    }
}
