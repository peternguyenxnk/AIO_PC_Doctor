using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    /// <summary>
    /// A teaching-tip callout shown as a non-activating layered overlay: it
    /// floats above the window (never taking part in layout, so nothing
    /// underneath moves), carries a soft shadow and anti-aliased corners,
    /// and points a caret at the control it explains. One instance is
    /// shared; hover tips dismiss on mouse-leave, clicked tips stay pinned
    /// until dismissed.
    /// </summary>
    internal sealed class TipBubble : Form, IMessageFilter
    {
        private static TipBubble _current;

        private Control _target;
        private Form _hostForm;
        private string _heading = string.Empty;
        private string _body = string.Empty;
        private Bitmap _surface;
        private Point _screenOrigin;
        private byte _opacity;
        private readonly Timer _fadeTimer = new Timer { Interval = 15 };
        private bool _filterAttached;
        private bool _sticky;

        private const int LayeredStyle = 0x80000;       // WS_EX_LAYERED
        private const int ToolWindowStyle = 0x80;       // WS_EX_TOOLWINDOW
        private const int NoActivateStyle = 0x8000000;  // WS_EX_NOACTIVATE
        private const int MouseActivateMessage = 0x21;  // WM_MOUSEACTIVATE
        private const int NoActivateResult = 3;         // MA_NOACTIVATE

        private TipBubble()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AccessibleRole = AccessibleRole.ToolTip;
            _fadeTimer.Tick += OnFadeTick;
        }

        /// <summary>Opens a pinned tip for <paramref name="anchor"/>, or closes it if already open there.</summary>
        internal static void Toggle(Control anchor, string title, string text)
        {
            if (anchor == null || string.IsNullOrWhiteSpace(text))
                return;
            if (IsOpenFor(anchor))
            {
                _current.CloseTip();
                return;
            }
            EnsureInstance();
            _current._sticky = true;
            _current.Present(anchor, title, text);
        }

        /// <summary>Shows an unpinned tip while the pointer hovers the anchor.</summary>
        internal static void ShowHover(Control anchor, string title, string text)
        {
            if (anchor == null || string.IsNullOrWhiteSpace(text))
                return;
            if (IsOpenFor(anchor))
                return;
            EnsureInstance();
            _current._sticky = false;
            _current.Present(anchor, title, text);
        }

        internal static void HideHover(Control anchor)
        {
            if (_current != null && !_current.IsDisposed && _current.Visible
                && !_current._sticky && _current._target == anchor)
            {
                _current.CloseTip();
            }
        }

        internal static bool IsOpenFor(Control anchor)
        {
            return _current != null && !_current.IsDisposed
                && _current.Visible && _current._target == anchor;
        }

        internal static void CloseAll()
        {
            if (_current != null && !_current.IsDisposed && _current.Visible)
                _current.CloseTip();
        }

        private static void EnsureInstance()
        {
            if (_current == null || _current.IsDisposed)
                _current = new TipBubble();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= LayeredStyle | ToolWindowStyle | NoActivateStyle;
                return parameters;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == MouseActivateMessage)
            {
                m.Result = (IntPtr)NoActivateResult;
                return;
            }
            base.WndProc(ref m);
        }

        // The layered surface is pushed directly to the window; the usual
        // paint cycle has nothing to draw.
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        // ---- geometry and type (device pixels, scaled by Draw) -------------

        private static int ShadowInset { get { return Draw.SI(14); } }
        private static int CaretSize { get { return Draw.SI(8); } }
        private static int PaddingInset { get { return Draw.SI(14); } }
        private static int BadgeSize { get { return Draw.SI(20); } }

        private static Font HeadingFont { get { return Typography.Get(11f, Typography.Weight.Semibold); } }
        private static Font BodyFont { get { return Typography.Get(10f, Typography.Weight.Regular); } }
        private static Font SectionFont { get { return Typography.Get(10f, Typography.Weight.Semibold); } }

        // Paragraphs may open with one of these labels; they are rendered as
        // an accent-coloured section heading on their own line.
        private static readonly string[] SectionHeadings =
        {
            "What it does:", "When ON:", "When OFF:", "Caution:",
            "Là gì:", "Khi BẬT:", "Khi TẮT:", "Lưu ý:"
        };

        private sealed class Paragraph
        {
            internal string Heading; // null when the paragraph has no section label
            internal string Text;
        }

        private static Paragraph[] SplitParagraphs(string text)
        {
            string[] blocks = text.Split(new string[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            Paragraph[] paragraphs = new Paragraph[blocks.Length];
            for (int i = 0; i < blocks.Length; i++)
            {
                Paragraph paragraph = new Paragraph { Text = blocks[i] };
                int colon = blocks[i].IndexOf(':');
                if (colon > 0 && colon < 24)
                {
                    string candidate = blocks[i].Substring(0, colon + 1);
                    foreach (string heading in SectionHeadings)
                    {
                        if (candidate == heading)
                        {
                            paragraph.Heading = candidate;
                            paragraph.Text = blocks[i].Substring(colon + 1).TrimStart();
                            break;
                        }
                    }
                }
                paragraphs[i] = paragraph;
            }
            return paragraphs;
        }

        private static StringFormat CreateFormat(bool rightToLeft)
        {
            StringFormat format = new StringFormat(StringFormat.GenericDefault);
            format.Trimming = StringTrimming.Word;
            if (rightToLeft)
                format.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
            return format;
        }

        // ---- presentation ----------------------------------------------------

        private void Present(Control anchor, string title, string text)
        {
            Form host = anchor.FindForm();
            if (host == null || !anchor.IsHandleCreated)
                return;

            Unhook();
            _target = anchor;
            _hostForm = host;
            _heading = title == null ? string.Empty : title.Trim();
            _body = text.Trim();
            AccessibleName = _heading.Length > 0 ? _heading : _body;
            AccessibleDescription = _body;

            bool rightToLeft = host.RightToLeft == RightToLeft.Yes;
            Rectangle anchorRect = anchor.RectangleToScreen(anchor.ClientRectangle);
            Rectangle work = Screen.FromControl(anchor).WorkingArea;

            // Aim the caret at the middle of the anchor's visible text
            // rather than the middle of a possibly much wider label.
            int textWidth = Math.Min(
                anchorRect.Width,
                TextRenderer.MeasureText(anchor.Text, anchor.Font, Size.Empty, TextFormatFlags.NoPrefix).Width);
            int caretTargetX = rightToLeft
                ? anchorRect.Right - Math.Max(Draw.SI(12), textWidth / 2)
                : anchorRect.Left + Math.Max(Draw.SI(12), textWidth / 2);
            caretTargetX = Math.Max(work.Left + Draw.SI(24), Math.Min(work.Right - Draw.SI(24), caretTargetX));

            int maxBodyWidth = Math.Min(Draw.SI(460), work.Width - Draw.SI(16));
            // A wide anchor sits left of its toggle; capping the bubble to
            // that column keeps the overlay off the toggle beside it and
            // the toggles in the rows below.
            if (anchorRect.Width > Draw.SI(200))
                maxBodyWidth = Math.Min(maxBodyWidth, Math.Max(Draw.SI(240), anchorRect.Width));
            Size bodySize = MeasureBody(maxBodyWidth);

            int gap = Draw.SI(2);
            bool below = anchorRect.Bottom + gap + CaretSize + bodySize.Height <= work.Bottom
                || anchorRect.Top - gap - CaretSize - bodySize.Height < work.Top;
            int bodyTop = below
                ? anchorRect.Bottom + gap + CaretSize
                : anchorRect.Top - gap - CaretSize - bodySize.Height;

            int lead = Draw.SI(30);
            int bodyLeft = rightToLeft ? caretTargetX + lead - bodySize.Width : caretTargetX - lead;
            int maxRight = anchorRect.Width > Draw.SI(200) && !rightToLeft
                ? Math.Min(work.Right - Draw.SI(8), anchorRect.Right)
                : work.Right - Draw.SI(8);
            bodyLeft = Math.Max(work.Left + Draw.SI(8), Math.Min(maxRight - bodySize.Width, bodyLeft));

            Rectangle bodyRect = new Rectangle(bodyLeft, bodyTop, bodySize.Width, bodySize.Height);
            Rectangle bounds = Rectangle.Inflate(bodyRect, ShadowInset, ShadowInset);

            DrawSurface(
                bounds.Size,
                new Rectangle(ShadowInset, ShadowInset, bodySize.Width, bodySize.Height),
                caretTargetX - bounds.Left,
                below,
                rightToLeft);
            _screenOrigin = bounds.Location;

            if (Owner != host)
                Owner = host;
            Bounds = bounds;
            Hook();

            _opacity = 0;
            PushToWindow();
            if (!Visible)
                Show();
            _fadeTimer.Start();
        }

        private Size MeasureBody(int maxWidth)
        {
            int textLeft = PaddingInset + BadgeSize + Draw.SI(10);
            int textWidth = maxWidth - textLeft - PaddingInset;

            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            using (StringFormat format = CreateFormat(false))
            {
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                SizeF headingSize = _heading.Length > 0
                    ? g.MeasureString(_heading, HeadingFont, textWidth, format)
                    : SizeF.Empty;

                float paragraphsHeight = 0;
                float widestParagraph = 0;
                Paragraph[] paragraphs = SplitParagraphs(_body);
                for (int i = 0; i < paragraphs.Length; i++)
                {
                    if (paragraphs[i].Heading != null)
                    {
                        paragraphsHeight += (float)Math.Ceiling(
                            g.MeasureString(paragraphs[i].Heading, SectionFont, textWidth, format).Height) + Draw.SI(2);
                    }
                    SizeF measured = g.MeasureString(paragraphs[i].Text, BodyFont, textWidth, format);
                    paragraphsHeight += (float)Math.Ceiling(measured.Height) + (i > 0 ? Draw.SI(6) : 0);
                    widestParagraph = Math.Max(widestParagraph, measured.Width);
                }

                int contentWidth = (int)Math.Ceiling(Math.Max(headingSize.Width, widestParagraph));
                int contentHeight = (int)Math.Ceiling(headingSize.Height)
                    + (_heading.Length > 0 ? Draw.SI(6) : 0)
                    + (int)Math.Ceiling(paragraphsHeight);

                int width = Math.Max(Draw.SI(200), Math.Min(maxWidth, textLeft + contentWidth + PaddingInset + Draw.SI(2)));
                int height = Math.Max(BadgeSize, contentHeight) + PaddingInset * 2;
                return new Size(width, height);
            }
        }

        private void DrawSurface(Size size, Rectangle body, int caretX, bool caretOnTop, bool rightToLeft)
        {
            Palette palette = ThemeManager.Current;
            if (_surface != null)
                _surface.Dispose();
            _surface = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(_surface))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                caretX = Math.Max(body.Left + Draw.SI(16), Math.Min(body.Right - Draw.SI(16), caretX));
                using (GraphicsPath outline = BuildOutline(body, caretX, caretOnTop))
                {
                    DrawShadow(g, outline, palette);

                    Color fill = palette.IsDark
                        ? ColorMath.Blend(palette.Layer2, Color.White, 0.04)
                        : palette.Layer2;
                    using (SolidBrush brush = new SolidBrush(fill))
                        g.FillPath(brush, outline);
                    using (Pen border = new Pen(
                        palette.IsDark ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(40, 0, 0, 0), 1f))
                    {
                        g.DrawPath(border, outline);
                    }
                }

                Rectangle badge = DrawBadge(g, palette, body, rightToLeft);

                int textLeft = rightToLeft ? body.Left + PaddingInset : badge.Right + Draw.SI(10);
                int textRight = rightToLeft ? badge.Left - Draw.SI(10) : body.Right - PaddingInset;
                RectangleF area = new RectangleF(
                    textLeft,
                    body.Top + PaddingInset,
                    textRight - textLeft,
                    body.Bottom - PaddingInset - (body.Top + PaddingInset));

                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                using (StringFormat format = CreateFormat(rightToLeft))
                {
                    if (_heading.Length > 0)
                    {
                        SizeF headingSize = g.MeasureString(_heading, HeadingFont, (int)area.Width, format);
                        using (SolidBrush brush = new SolidBrush(palette.TextPrimary))
                            g.DrawString(_heading, HeadingFont, brush, area, format);
                        float advance = (float)Math.Ceiling(headingSize.Height) + Draw.SI(4);
                        area.Y += advance;
                        area.Height -= advance;
                    }
                    else
                    {
                        // A lone block of text centres against the badge.
                        float lineHeight = BodyFont.GetHeight(g);
                        area.Y += Math.Max(0, (BadgeSize - lineHeight) / 2f);
                    }

                    Paragraph[] paragraphs = SplitParagraphs(_body);
                    float y = area.Y;
                    for (int i = 0; i < paragraphs.Length; i++)
                    {
                        if (i > 0)
                            y += Draw.SI(6);

                        if (paragraphs[i].Heading != null)
                        {
                            using (SolidBrush brush = new SolidBrush(palette.AccentText))
                            {
                                g.DrawString(paragraphs[i].Heading, SectionFont, brush,
                                    new RectangleF(area.X, y, area.Width, area.Bottom - y), format);
                            }
                            y += (float)Math.Ceiling(g.MeasureString(
                                paragraphs[i].Heading, SectionFont, (int)area.Width, format).Height) + Draw.SI(2);

                            using (SolidBrush brush = new SolidBrush(palette.TextSecondary))
                            {
                                g.DrawString(paragraphs[i].Text, BodyFont, brush,
                                    new RectangleF(area.X, y, area.Width, area.Bottom - y), format);
                            }
                            y += (float)Math.Ceiling(g.MeasureString(
                                paragraphs[i].Text, BodyFont, (int)area.Width, format).Height);
                        }
                        else
                        {
                            Color colour = _heading.Length > 0 ? palette.TextSecondary : palette.TextPrimary;
                            using (SolidBrush brush = new SolidBrush(colour))
                            {
                                g.DrawString(paragraphs[i].Text, BodyFont, brush,
                                    new RectangleF(area.X, y, area.Width, area.Bottom - y), format);
                            }
                            y += (float)Math.Ceiling(g.MeasureString(
                                paragraphs[i].Text, BodyFont, (int)area.Width, format).Height);
                        }
                    }
                }
            }
        }

        private Rectangle DrawBadge(Graphics g, Palette palette, Rectangle body, bool rightToLeft)
        {
            int top = body.Top + PaddingInset;
            Rectangle badge = rightToLeft
                ? new Rectangle(body.Right - PaddingInset - BadgeSize, top, BadgeSize, BadgeSize)
                : new Rectangle(body.Left + PaddingInset, top, BadgeSize, BadgeSize);

            using (SolidBrush brush = new SolidBrush(palette.Accent))
                g.FillEllipse(brush, badge);

            // The "i": a dot over a short stem, centred in the disc.
            using (SolidBrush brush = new SolidBrush(palette.OnAccent))
            {
                float centreX = badge.Left + badge.Width / 2f;
                float dot = BadgeSize * 0.14f;
                g.FillEllipse(brush, centreX - dot / 2f, badge.Top + BadgeSize * 0.2f, dot, dot);

                float stemWidth = BadgeSize * 0.12f;
                g.FillRectangle(brush, centreX - stemWidth / 2f, badge.Top + BadgeSize * 0.42f,
                    stemWidth, BadgeSize * 0.38f);
            }

            return badge;
        }

        private static GraphicsPath BuildOutline(Rectangle body, int caretX, bool caretOnTop)
        {
            float radius = Draw.S(8);
            float diameter = radius * 2;
            float caretHalfWidth = CaretSize;
            RectangleF box = new RectangleF(body.X + 0.5f, body.Y + 0.5f, body.Width - 1f, body.Height - 1f);

            GraphicsPath path = new GraphicsPath();
            path.AddArc(box.Left, box.Top, diameter, diameter, 180, 90);
            if (caretOnTop)
            {
                path.AddLine(caretX - caretHalfWidth, box.Top, caretX, box.Top - CaretSize);
                path.AddLine(caretX, box.Top - CaretSize, caretX + caretHalfWidth, box.Top);
            }
            path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 90);
            path.AddArc(box.Right - diameter, box.Bottom - diameter, diameter, diameter, 0, 90);
            if (!caretOnTop)
            {
                path.AddLine(caretX + caretHalfWidth, box.Bottom, caretX, box.Bottom + CaretSize);
                path.AddLine(caretX, box.Bottom + CaretSize, caretX - caretHalfWidth, box.Bottom);
            }
            path.AddArc(box.Left, box.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void DrawShadow(Graphics g, GraphicsPath outline, Palette palette)
        {
            int steps = ShadowInset;
            int peakAlpha = palette.IsDark ? 9 : 6;

            using (GraphicsPath shadow = (GraphicsPath)outline.Clone())
            using (Matrix shift = new Matrix())
            {
                shift.Translate(0, Draw.S(3));
                shadow.Transform(shift);

                // Concentric strokes of growing width and fading alpha fake
                // a blurred drop shadow under the bubble.
                for (int i = steps; i >= 1; i--)
                {
                    float t = 1f - i / (float)(steps + 1);
                    int alpha = (int)Math.Round(peakAlpha * t * t);
                    if (alpha <= 0)
                        continue;
                    using (Pen pen = new Pen(Color.FromArgb(alpha, 0, 0, 0), i * 2f) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPath(pen, shadow);
                    }
                }
            }
        }

        // ---- layered window --------------------------------------------------

        private void OnFadeTick(object sender, EventArgs e)
        {
            int next = Math.Min(255, _opacity + 48);
            _opacity = (byte)next;
            PushToWindow();
            if (next >= 255)
                _fadeTimer.Stop();
        }

        private void PushToWindow()
        {
            if (_surface == null || !IsHandleCreated && !EnsureHandle())
                return;

            IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
            IntPtr memoryDc = Win32.CreateCompatibleDC(screenDc);
            IntPtr bitmapHandle = IntPtr.Zero;
            IntPtr previous = IntPtr.Zero;
            try
            {
                bitmapHandle = _surface.GetHbitmap(Color.FromArgb(0));
                previous = Win32.SelectObject(memoryDc, bitmapHandle);

                Win32.SIZE size = new Win32.SIZE { cx = _surface.Width, cy = _surface.Height };
                Win32.POINT source = new Win32.POINT();
                Win32.POINT destination = new Win32.POINT { x = _screenOrigin.X, y = _screenOrigin.Y };
                Win32.BLENDFUNCTION blend = new Win32.BLENDFUNCTION
                {
                    BlendOp = 0,
                    BlendFlags = 0,
                    SourceConstantAlpha = _opacity,
                    AlphaFormat = 1
                };
                Win32.UpdateLayeredWindow(Handle, screenDc, ref destination, ref size,
                    memoryDc, ref source, 0, ref blend, 2);
            }
            finally
            {
                if (previous != IntPtr.Zero)
                    Win32.SelectObject(memoryDc, previous);
                if (bitmapHandle != IntPtr.Zero)
                    Win32.DeleteObject(bitmapHandle);
                Win32.DeleteDC(memoryDc);
                Win32.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private bool EnsureHandle()
        {
            try
            {
                CreateControl();
                return IsHandleCreated;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }

        private void CloseTip()
        {
            _fadeTimer.Stop();
            Unhook();
            Hide();
            _target = null;
            if (_surface != null)
            {
                _surface.Dispose();
                _surface = null;
            }
        }

        // ---- dismissal hooks -------------------------------------------------
        // Moving, resizing, deactivating or closing the host (or hiding the
        // anchor) closes the tip; clicks, wheel and Escape are caught by the
        // message filter so the overlay never steals focus to do it.

        private void Hook()
        {
            if (!_filterAttached)
            {
                Application.AddMessageFilter(this);
                _filterAttached = true;
            }
            _hostForm.Deactivate += OnContextChanged;
            _hostForm.Move += OnContextChanged;
            _hostForm.Resize += OnContextChanged;
            _hostForm.FormClosing += OnContextChanged;
            _target.VisibleChanged += OnContextChanged;
            _target.Disposed += OnContextChanged;
        }

        private void Unhook()
        {
            if (_filterAttached)
            {
                Application.RemoveMessageFilter(this);
                _filterAttached = false;
            }
            if (_hostForm != null)
            {
                _hostForm.Deactivate -= OnContextChanged;
                _hostForm.Move -= OnContextChanged;
                _hostForm.Resize -= OnContextChanged;
                _hostForm.FormClosing -= OnContextChanged;
            }
            if (_target != null)
            {
                _target.VisibleChanged -= OnContextChanged;
                _target.Disposed -= OnContextChanged;
            }
        }

        private void OnContextChanged(object sender, EventArgs e)
        {
            if (Visible)
                CloseTip();
        }

        private const int KeyDownMessage = 0x100;        // WM_KEYDOWN
        private const int SysKeyDownMessage = 0x104;     // WM_SYSKEYDOWN
        private const int LeftButtonDownMessage = 0x201; // WM_LBUTTONDOWN
        private const int RightButtonDownMessage = 0x204;
        private const int MiddleButtonDownMessage = 0x207;
        private const int NcLeftButtonDownMessage = 0xA1;
        private const int NcRightButtonDownMessage = 0xA4;
        private const int MouseWheelMessage = 0x20A;
        private const int MouseHorizontalWheelMessage = 0x20E;

        bool IMessageFilter.PreFilterMessage(ref Message m)
        {
            if (!Visible)
                return false;

            switch (m.Msg)
            {
                case LeftButtonDownMessage:
                case RightButtonDownMessage:
                case MiddleButtonDownMessage:
                case NcLeftButtonDownMessage:
                case NcRightButtonDownMessage:
                    // A click on the anchor itself goes to Toggle, which
                    // closes the tip; other clicks dismiss it here and are
                    // only swallowed when they land on the tip itself.
                    if (_target != null && _target.IsHandleCreated && m.HWnd == _target.Handle)
                        return false;
                    BeginInvoke((Action)CloseTip);
                    return m.HWnd == Handle;

                case MouseWheelMessage:
                case MouseHorizontalWheelMessage:
                    BeginInvoke((Action)CloseTip);
                    return false;

                case KeyDownMessage:
                case SysKeyDownMessage:
                    // Escape only: Tab, Space and friends must keep working
                    // on the underlying control while a tip is shown.
                    if (((int)m.WParam & 0xFFFF) != (int)Keys.Escape)
                        return false;
                    BeginInvoke((Action)CloseTip);
                    return true;
            }
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Unhook();
                _fadeTimer.Dispose();
                if (_surface != null)
                    _surface.Dispose();
            }
            base.Dispose(disposing);
        }

        private static class Win32
        {
            [StructLayout(LayoutKind.Sequential)]
            internal struct POINT
            {
                public int x;
                public int y;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct SIZE
            {
                public int cx;
                public int cy;
            }

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            internal struct BLENDFUNCTION
            {
                public byte BlendOp;
                public byte BlendFlags;
                public byte SourceConstantAlpha;
                public byte AlphaFormat;
            }

            [DllImport("user32.dll", SetLastError = true)]
            internal static extern bool UpdateLayeredWindow(
                IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
                IntPtr hdcSrc, ref POINT pprSrc, int crKey,
                ref BLENDFUNCTION pblend, int dwFlags);

            [DllImport("user32.dll")]
            internal static extern IntPtr GetDC(IntPtr hWnd);

            [DllImport("user32.dll")]
            internal static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

            [DllImport("gdi32.dll")]
            internal static extern IntPtr CreateCompatibleDC(IntPtr hDC);

            [DllImport("gdi32.dll")]
            internal static extern bool DeleteDC(IntPtr hdc);

            [DllImport("gdi32.dll")]
            internal static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

            [DllImport("gdi32.dll")]
            internal static extern bool DeleteObject(IntPtr hObject);
        }
    }
}
