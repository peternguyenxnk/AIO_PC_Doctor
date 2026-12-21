using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // One settings row in the Windows 11 style: a semibold label on
    // the left and a single integrated switch (state word plus
    // track) pinned to the right edge, both on one centre line.
    // Children are positioned by hand in device pixels, so the
    // card opts out of AutoScale for itself and re-pins the label
    // and switch fonts to their exact point sizes whenever scaling
    // or theming might have multiplied them. A tweak that does not
    // apply to the running Windows can be marked obsolete: switch
    // disabled, name suffixed, state word replaced, hover kept.
    public sealed partial class ToggleCard : UserControl, IThemeable
    {
        public event EventHandler ToggleClicked;

        private bool pointerInside;
        private bool obsolete;
        private string plainLabelText;
        private bool arranging;

        // Hover explanations wait a beat so sweeping the pointer
        // down a column of rows does not flash tips.
        private readonly Timer tipDelay = new Timer { Interval = 650 };

        private static bool Vietnamese
        {
            get { return OptionsHelper.CurrentOptions.LanguageCode == LanguageCode.VN; }
        }

        public ToggleCard()
        {
            InitializeComponent();

            SetStyle(ControlStyles.UserPaint
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;

            // Manual device-pixel layout below; AutoScale on top of
            // it would count DPI twice.
            AutoScaleMode = AutoScaleMode.None;
            Padding = new Padding(0);
            MinimumSize = new Size(260, 46);

            Panel.Dock = DockStyle.None;
            Panel.Margin = new Padding(0);

            Label.Dock = DockStyle.None;
            Label.AutoSize = false;
            Label.AutoEllipsis = false;
            Label.Margin = new Padding(0);
            Label.Font = Typography.Get(Typography.LabelPt, Typography.Weight.Semibold);
            Label.TextAlign = ContentAlignment.MiddleLeft;

            Toggle.Dock = DockStyle.None;
            Toggle.AutoSize = false;
            Toggle.Margin = new Padding(0);
            Toggle.Font = Typography.Get(Typography.SwitchPt, Typography.Weight.Semibold);

            ThemeManager.SetRole(Label, TextRole.Primary);
            plainLabelText = Label.Text;

            IsAccessible = true;
            Label.IsAccessible = true;
            Toggle.IsAccessible = true;
            Panel.IsAccessible = true;

            HookPointer(Panel);
            HookPointer(Label);
            HookPointer(Toggle);

            tipDelay.Tick += TipDelayElapsed;
            ArrangeChildren();
            ApplyTheme(ThemeManager.Current);
        }

        private void HookPointer(Control child)
        {
            child.MouseEnter += Card_MouseEnter;
            child.MouseLeave += Card_MouseLeave;
            child.MouseMove += Card_MouseMove;
        }

        // Restore the exact standard point sizes. Form AutoScale
        // multiplies explicit child fonts on each pass and nothing
        // else puts them back, which is how labels once ballooned.
        internal void PinStandardFonts()
        {
            Typography.Pin(Label, Typography.LabelPt, Typography.Weight.Semibold);
            Typography.Pin(Toggle, Typography.SwitchPt, Typography.Weight.Semibold);
        }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            PinStandardFonts();
            MinimumSize = new Size(Draw.SI(260), Draw.SI(46));
            ArrangeChildren();
        }

        private void TipDelayElapsed(object sender, EventArgs e)
        {
            tipDelay.Stop();
            if (!pointerInside || Label.Tag == null || PointerOverSwitch()) return;
            TipBubble.ShowHover(Label, LabelText, Label.Tag.ToString());
        }

        public string LabelText
        {
            get { return plainLabelText ?? Label.Text; }
            set
            {
                plainLabelText = value;
                RefreshLabel();
            }
        }

        private void RefreshLabel()
        {
            string shown = LabelText;
            if (obsolete)
            {
                shown += Vietnamese
                    ? " (đã lỗi thời trên Windows này)"
                    : " (obsolete on this Windows)";
            }
            Label.Text = shown;
            if (Label.Tag != null) AccessibleDescription = Label.Tag.ToString();
            AccessibleName = shown;
            Label.AccessibleName = shown;
            Toggle.AccessibleName = shown;
            Panel.AccessibleName = shown;
            ArrangeChildren();
        }

        public bool ToggleChecked
        {
            get { return Toggle.Checked; }
            set
            {
                Toggle.Checked = value;
                RefreshStateText();
            }
        }

        public bool IsObsolete { get { return obsolete; } }

        /// <summary>
        /// Mark this tweak obsolete on the running Windows. Only
        /// the switch is disabled; the card stays enabled so its
        /// hover explanation still opens. The suffix and state word
        /// are re-derived on every refresh, so a language switch
        /// cannot drop them.
        /// </summary>
        public void SetObsolete(string hoverText)
        {
            obsolete = true;
            Toggle.Enabled = false;
            // The theme walk recolours labels by role after
            // ApplyTheme, so the muted colour must be the role.
            ThemeManager.SetRole(Label, TextRole.Secondary);
            if (!string.IsNullOrEmpty(hoverText)) Label.Tag = hoverText;
            RefreshLabel();
            ApplyTheme(ThemeManager.Current);
        }

        public void RefreshLanguage()
        {
            PinStandardFonts();
            RefreshLabel();
            RefreshStateText();
        }

        public void RefreshStateText()
        {
            Toggle.StateText = obsolete
                ? (Vietnamese ? "LỖI THỜI" : "OBSOLETE")
                : (Toggle.Checked ? (Vietnamese ? "BẬT" : "ON") : string.Empty);

            Color fill = FillColour;
            BackColor = fill;
            Panel.BackColor = fill;
            Label.BackColor = fill;
            Toggle.BackColor = fill;
            ArrangeChildren();
            Invalidate(true);
        }

        private Color FillColour
        {
            get
            {
                Palette p = ThemeManager.Current;
                if (obsolete || !Enabled) return p.Layer2;
                if (pointerInside) return p.Layer1Hover;
                if (Toggle != null && Toggle.Checked)
                    return ColorMath.Blend(p.Layer1, p.ToggleOn, p.IsDark ? 0.06 : 0.03);
                return p.Layer1;
            }
        }

        public void ApplyTheme(Palette palette)
        {
            PinStandardFonts();
            Color fill = FillColour;
            BackColor = fill;
            Panel.BackColor = fill;
            Label.BackColor = fill;
            Label.ForeColor = (obsolete || !Enabled)
                ? palette.TextSecondary
                : palette.TextPrimary;
            Toggle.ApplyTheme(palette);
            RefreshStateText();
            Invalidate(true);
        }

        // Standard row geometry, logical units: label starts 20
        // from the left, switch ends 16 from the right, 8 between
        // label and switch, everything centred vertically.
        // LayoutUtil.Arrange keeps AutoScale from re-scaling the
        // bounds we just computed in device pixels.
        private void ArrangeChildren()
        {
            if (arranging || Width <= 0 || Height <= 0) return;
            arranging = true;
            try
            {
                LayoutUtil.Arrange(Panel, ClientRectangle);

                int padLeft = Draw.SI(20);
                int padRight = Draw.SI(16);
                int gap = Draw.SI(8);

                Size wanted = Toggle.GetPreferredSize(Size.Empty);
                int switchW = Math.Min(wanted.Width,
                    Math.Max(Draw.SI(MoonToggle.TrackWidthLogical),
                        Width - padLeft - padRight));
                int switchH = Math.Min(Draw.SI(MoonToggle.ControlHeightLogical), Height);
                int switchX = Width - padRight - switchW;
                int switchY = (Height - switchH) / 2;
                LayoutUtil.Arrange(Toggle,
                    new Rectangle(switchX, switchY, switchW, switchH));

                // Label gets exactly the space left of the switch,
                // wrapping inside the row rather than sliding under
                // the track.
                int labelW = Math.Max(0, switchX - gap - padLeft);
                LayoutUtil.Arrange(Label, new Rectangle(padLeft, Draw.SI(6),
                    labelW, Math.Max(Draw.SI(20), Height - Draw.SI(12))));

                CheckGeometry(switchX + switchW, switchY + switchH / 2);
            }
            finally
            {
                arranging = false;
            }
        }

        // One log line per distinct geometry outcome, so a broken
        // row is visible in diagnostics without flooding the log.
        private static readonly HashSet<string> loggedGeometry = new HashSet<string>();

        private void CheckGeometry(int switchRight, int switchCentreY)
        {
            if (!IsHandleCreated) return;

            int rightInset = Width - switchRight;
            int centreDelta = Math.Abs(switchCentreY - Height / 2);
            float labelPt = Label.Font != null ? Label.Font.SizeInPoints : 0f;
            float switchPt = Toggle.Font != null ? Toggle.Font.SizeInPoints : 0f;

            bool ok = Math.Abs(rightInset - Draw.SI(16)) <= 1
                && centreDelta <= 1
                && Toggle.Left >= 0
                && Toggle.Bottom <= Height
                && Label.Right <= Toggle.Left
                && Math.Abs(labelPt - Typography.LabelPt) < 0.01f
                && Math.Abs(switchPt - Typography.SwitchPt) < 0.01f;

            string key = (Name ?? "?") + ":" + ok + ":" + Width + "x" + Height
                + ":" + labelPt + "/" + switchPt;
            lock (loggedGeometry)
            {
                if (!loggedGeometry.Add(key)) return;
            }

            string message = "ToggleCard geometry " + (ok ? "ok " : "BAD ") + Name
                + " card=" + Bounds + " label=" + Label.Bounds
                + " labelPt=" + labelPt.ToString("0.0")
                + " toggle=" + Toggle.Bounds
                + " switchPt=" + switchPt.ToString("0.0")
                + " rightInset=" + rightInset
                + " centreDelta=" + centreDelta
                + " dpiScale=" + Draw.DpiScale.ToString("0.00");
            if (ok) AppLog.Info("ui", message);
            else AppLog.Error("ui", message);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ArrangeChildren();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            ArrangeChildren();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : p.WindowBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var outline = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color border = obsolete
                ? ColorMath.Blend(p.Warning, p.Stroke, 0.45)
                : (pointerInside && Enabled ? p.StrokeStrong : p.Stroke);

            using (GraphicsPath path = Draw.RoundedRect(outline, Draw.S(10)))
            {
                using (var brush = new SolidBrush(FillColour))
                    g.FillPath(brush, path);
                using (var pen = new Pen(border, Math.Max(1f, Draw.S(1f))))
                    g.DrawPath(pen, path);
            }

            // Accent tick at the left edge while the tweak is on.
            bool active = !obsolete && Enabled && Toggle != null && Toggle.Checked;
            if (!active) return;

            float barW = Draw.S(2.5f);
            float barPad = Draw.S(8f);
            float barH = Math.Max(Draw.S(14f), Height - barPad * 2f);
            var bar = new RectangleF(Draw.S(1.5f), (Height - barH) / 2f, barW, barH);
            using (GraphicsPath barPath = Draw.RoundedRect(bar, barW / 2f))
            using (var brush = new SolidBrush(p.IsDark ? p.ToggleOnText : p.ToggleOn))
            {
                g.FillPath(brush, barPath);
            }
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            Invalidate();
            base.OnParentBackColorChanged(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyTheme(ThemeManager.Current);
        }

        private bool PointerOverSwitch()
        {
            return Toggle != null && Toggle.IsHandleCreated
                && Toggle.RectangleToScreen(Toggle.ClientRectangle).Contains(Cursor.Position);
        }

        private void SetHover(bool hover)
        {
            bool changed = pointerInside != hover;
            pointerInside = hover;
            if (changed) ApplyTheme(ThemeManager.Current);

            // The explanation is a delayed overlay and never opens
            // while the pointer sits on the switch itself.
            if (hover && Label.Tag != null && !PointerOverSwitch())
            {
                if (!TipBubble.IsOpenFor(Label) && !tipDelay.Enabled) tipDelay.Start();
            }
            else
            {
                tipDelay.Stop();
                TipBubble.HideHover(Label);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && TipBubble.IsOpenFor(Label))
            {
                TipBubble.CloseAll();
                return true;
            }
            if (keyData == Keys.F1 && Label.Tag != null)
            {
                TipBubble.Toggle(Label, LabelText, Label.Tag.ToString());
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Card_MouseEnter(object sender, EventArgs e)
        {
            SetHover(true);
        }

        private void Card_MouseMove(object sender, MouseEventArgs e)
        {
            SyncHoverWithCursor();
        }

        private void Card_MouseLeave(object sender, EventArgs e)
        {
            SyncHoverWithCursor();
        }

        private void SyncHoverWithCursor()
        {
            if (IsDisposed || Disposing || !IsHandleCreated || !Visible)
            {
                SetHover(false);
                return;
            }
            SetHover(RectangleToScreen(ClientRectangle).Contains(Cursor.Position));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            SetHover(true);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            SyncHoverWithCursor();
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            SyncHoverWithCursor();
            base.OnMouseLeave(e);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            tipDelay.Stop();
            TipBubble.HideHover(Label);
            base.OnHandleDestroyed(e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Draw.UpdateDpiScale(this);
            PinStandardFonts();

            // Enforce the standard row height and bottom gap in
            // device pixels, whatever the host or designer set.
            // Arrange avoids AutoScale re-scaling the height.
            MinimumSize = new Size(Draw.SI(260), Draw.SI(46));
            if (Height != Draw.SI(46))
                LayoutUtil.Arrange(this, new Rectangle(Left, Top, Width, Draw.SI(46)));
            if (Margin.Bottom != Draw.SI(6))
                Margin = new Padding(Margin.Left, Margin.Top, Margin.Right, Draw.SI(6));

            ArrangeChildren();
            SyncHoverWithCursor();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncHoverWithCursor();
        }

        private void Toggle_CheckedChanged(object sender, EventArgs e)
        {
            RefreshStateText();
            if (ToggleClicked != null) ToggleClicked(sender, e);
            // A handler may have flipped the switch back (for
            // example a declined confirmation); show the outcome.
            RefreshStateText();
        }

        private void Label_MouseEnter(object sender, EventArgs e)
        {
            Label.Cursor = Label.Tag == null ? Cursors.Default : Cursors.Hand;
            if (Label.Tag == null) return;
            Label.ForeColor = ThemeManager.Current.ToggleOnText;
        }

        private void Label_MouseLeave(object sender, EventArgs e)
        {
            // Colour only: restyling the font would reflow the
            // text and make the row appear to jump.
            Label.ForeColor = (obsolete || !Enabled)
                ? ThemeManager.Current.TextSecondary
                : ThemeManager.Current.TextPrimary;
        }

        private void Label_Click(object sender, EventArgs e)
        {
            if (Label.Tag == null) return;
            TipBubble.Toggle(Label, LabelText, Label.Tag.ToString());
        }

        private void Label_MouseHover(object sender, EventArgs e)
        {
            Label_MouseEnter(sender, e);
        }
    }
}
