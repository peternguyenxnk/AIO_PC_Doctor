// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>Switch-style checkbox: label, 42x22 track, optional state text.</summary>
    public sealed class MoonToggle : CheckBox, IThemeable {
        internal const int TrackWidthLogical = 42;
        internal const int TrackHeightLogical = 22;
        internal const int TextGapLogical = 8;
        internal const int ControlHeightLogical = 28;
        bool _hover, _pressed;
        string _stateText;
        bool _solidStyle;

        [DefaultValue(null)]
        public string StateText {
            get { return _stateText; }
            set { _stateText = value; Invalidate(); }
        }
        [DefaultValue(false)]
        public bool SolidStyle {
            get { return _solidStyle; }
            set { _solidStyle = value; Invalidate(); }
        }
        public override string Text {
            get { return base.Text; }
            set { base.Text = value; Invalidate(); }
        }
        public MoonToggle() {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            AutoSize = true;
        }
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified) {
            base.ScaleControl(factor, specified);
            Typography.Pin(this, Typography.SwitchPt, Typography.Weight.Regular);
        }
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Typography.Pin(this, Typography.SwitchPt, Typography.Weight.Regular);
        }
        public override Size GetPreferredSize(Size proposedSize) {
            int trackW = Draw.SI(TrackWidthLogical), gap = Draw.SI(TextGapLogical);
            Size label = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            Size state = string.IsNullOrEmpty(_stateText) ? Size.Empty :
                TextRenderer.MeasureText(_stateText, Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int width = Padding.Horizontal + trackW + gap;
            if (label.Width > 0) width += label.Width + gap;
            if (state.Width > 0) width += state.Width + Draw.SI(4);
            return new Size(width, Math.Max(Draw.SI(ControlHeightLogical), label.Height) + Padding.Vertical);
        }
        public void ApplyTheme(Palette palette) {
            if (palette == null) return;
            ForeColor = palette.TextPrimary;
            if (Parent != null) BackColor = Parent.BackColor;
            Typography.Pin(this, Typography.SwitchPt, Typography.Weight.Regular);
            Invalidate();
        }
        protected override void OnParentBackColorChanged(EventArgs e) {
            if (Parent != null) BackColor = Parent.BackColor;
            base.OnParentBackColorChanged(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e) {
            Palette p = ThemeManager.Current;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            int gap = Draw.SI(TextGapLogical);
            int x = Padding.Left;
            if (!string.IsNullOrEmpty(Text)) {
                Size label = TextRenderer.MeasureText(Text, Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, Text, Font,
                    new Rectangle(x, 0, label.Width + Draw.SI(2), Height),
                    Enabled ? ForeColor : p.TextDisabled,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                    (ShowKeyboardCues ? 0 : TextFormatFlags.HidePrefix));
                x += label.Width + gap;
            }
            float trackW = Draw.S(TrackWidthLogical), trackH = Draw.S(TrackHeightLogical);
            RectangleF track = new RectangleF(x, (Height - trackH) / 2f, trackW, trackH);
            Color fill, stroke, knob;
            if (!Enabled) {
                fill = p.ToggleOffTrack; stroke = p.Stroke; knob = p.TextDisabled;
            } else if (Checked) {
                fill = _pressed ? p.ToggleOnPressed : _hover ? p.ToggleOnHover : p.ToggleOn;
                stroke = fill; knob = p.ToggleOnKnob;
            } else {
                fill = _solidStyle ? p.ToggleOffTrack : (_hover ? p.ControlHover : p.InputFill);
                stroke = p.StrokeStrong; knob = p.ToggleOffKnob;
            }
            float radius = trackH / 2f;
            using (GraphicsPath path = Draw.RoundedRect(track, radius)) {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                using (Pen pen = new Pen(stroke, Math.Max(1f, Draw.S(1f)))) g.DrawPath(pen, path);
            }
            float inset = Draw.S(3), knobD = trackH - inset * 2;
            float knobX = Checked ? track.Right - inset - knobD : track.X + inset;
            using (SolidBrush b = new SolidBrush(knob))
                g.FillEllipse(b, knobX, track.Y + inset, knobD, knobD);
            if (Focused && ShowFocusCues) {
                RectangleF ring = track; ring.Inflate(Draw.S(2), Draw.S(2));
                using (GraphicsPath path = Draw.RoundedRect(ring, radius + Draw.S(2)))
                using (Pen pen = new Pen(p.TextPrimary, Math.Max(1f, Draw.S(1.5f)))) g.DrawPath(pen, path);
            }
            if (!string.IsNullOrEmpty(_stateText)) {
                int sx = (int)(track.Right + gap);
                TextRenderer.DrawText(g, _stateText, Font,
                    new Rectangle(sx, 0, Math.Max(0, Width - sx - Padding.Right), Height),
                    !Enabled ? p.TextDisabled : Checked ? p.ToggleOnText : p.TextSecondary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }
    }
}
