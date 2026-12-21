// AIO PC Doctor - independently written shell code. GPL-3.0 until proven clean.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    public sealed class MoonRadio : RadioButton, IThemeable, IChoice {
        bool _hover, _pressed;
        public MoonRadio() {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            AutoSize = true;
        }
        bool IChoice.KeyboardCues { get { return ShowKeyboardCues; } }
        bool IChoice.FocusCues { get { return ShowFocusCues; } }
        public void ApplyTheme(Palette palette) {
            if (palette == null) return;
            ForeColor = palette.TextPrimary;
            if (Parent != null) BackColor = Parent.BackColor;
            Invalidate();
        }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        public override Size GetPreferredSize(Size proposedSize) {
            return ChoicePainter.PreferredSize(this, Image);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnParentBackColorChanged(EventArgs e) {
            if (Parent != null) BackColor = Parent.BackColor;
            base.OnParentBackColorChanged(e);
        }
        protected override void OnPaint(PaintEventArgs e) {
            ChoicePainter.Paint(this, e.Graphics, true, Checked ? CheckState.Checked : CheckState.Unchecked, _hover, _pressed, Image);
        }
    }
}
