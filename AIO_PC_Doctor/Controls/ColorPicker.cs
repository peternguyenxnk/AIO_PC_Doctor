using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AIO_PC_Doctor.Controls
{
    /// <summary>
    /// A circular hue/saturation wheel. The centre is white, the rim is fully
    /// saturated, and the selected colour is marked with a small ringed dot.
    /// Dragging picks a colour; arrow and page keys step the hue.
    /// </summary>
    [DefaultProperty("Color")]
    [DefaultEvent("ColorChanged")]
    public sealed partial class ColorPicker : Control
    {
        private Brush _wheelBrush;
        private PointF _centre;
        private float _wheelRadius;
        private PointF[] _rimPoints;
        private Color[] _rimColours;
        private Image _marker;

        private Color _colour;
        private HslColor _hslColour;
        private int _colourStep;
        private int _selectionSize;
        private int _smallChange;
        private int _largeChange;

        private bool _draggingFromWheel;
        private bool _syncSuspended;
        private int _updateDepth;

        public ColorPicker()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.Selectable
                | ControlStyles.StandardClick
                | ControlStyles.StandardDoubleClick,
                true);

            // Assignment order matters: each setter raises its change
            // notification, which rebuilds the marker and/or the wheel.
            Color = Color.Black;
            ColorStep = 4;
            SelectionSize = 10;
            SmallChange = 1;
            LargeChange = 5;
        }

        [Category("Property Changed")]
        public event EventHandler ColorChanged;

        [Category("Property Changed")]
        public event EventHandler ColorStepChanged;

        [Category("Property Changed")]
        public event EventHandler HslColorChanged;

        [Category("Property Changed")]
        public event EventHandler LargeChangeChanged;

        [Category("Property Changed")]
        public event EventHandler SelectionSizeChanged;

        [Category("Property Changed")]
        public event EventHandler SmallChangeChanged;

        [Category("Appearance")]
        [DefaultValue(typeof(Color), "Black")]
        public Color Color
        {
            get { return _colour; }
            set
            {
                if (_colour == value)
                    return;
                _colour = value;
                NotifyColourChanged(EventArgs.Empty);
            }
        }

        [Category("Appearance")]
        [DefaultValue(4)]
        public int ColorStep
        {
            get { return _colourStep; }
            set
            {
                if (value < 1 || value > 359)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be between 1 and 359");
                if (_colourStep == value)
                    return;
                _colourStep = value;
                NotifyColourStepChanged(EventArgs.Empty);
            }
        }

        [Category("Appearance")]
        [DefaultValue(typeof(HslColor), "0, 0, 0")]
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public HslColor HslColor
        {
            get { return _hslColour; }
            set
            {
                if (_hslColour == value)
                    return;
                _hslColour = value;
                NotifyHslColourChanged(EventArgs.Empty);
            }
        }

        [Category("Behavior")]
        [DefaultValue(5)]
        public int LargeChange
        {
            get { return _largeChange; }
            set
            {
                if (_largeChange == value)
                    return;
                _largeChange = value;
                Raise(LargeChangeChanged, EventArgs.Empty);
            }
        }

        [Category("Appearance")]
        [DefaultValue(10)]
        public int SelectionSize
        {
            get { return _selectionSize; }
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException("value", value, "Value must be non-negative");
                if (_selectionSize == value)
                    return;
                _selectionSize = value;
                NotifySelectionSizeChanged(EventArgs.Empty);
            }
        }

        [Category("Behavior")]
        [DefaultValue(1)]
        public int SmallChange
        {
            get { return _smallChange; }
            set
            {
                if (_smallChange == value)
                    return;
                _smallChange = value;
                Raise(SmallChangeChanged, EventArgs.Empty);
            }
        }

        /// <summary>Suspends painting until a matching <see cref="EndUpdate"/>.</summary>
        public void BeginUpdate()
        {
            _updateDepth++;
        }

        public void EndUpdate()
        {
            if (_updateDepth > 0)
                _updateDepth--;
            if (_updateDepth == 0)
                Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_wheelBrush != null)
                    _wheelBrush.Dispose();
                if (_marker != null)
                    _marker.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys[] handled =
            {
                Keys.Left, Keys.Up, Keys.Down, Keys.Right, Keys.PageUp, Keys.PageDown
            };
            foreach (Keys key in handled)
            {
                if ((keyData & key) == key)
                    return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            HslColor colour = HslColor;
            double hue = colour.H;
            int step = e.Shift ? LargeChange : SmallChange;

            switch (e.KeyCode)
            {
                case Keys.Right:
                case Keys.Up:
                    hue += step;
                    break;
                case Keys.Left:
                case Keys.Down:
                    hue -= step;
                    break;
                case Keys.PageUp:
                    hue += LargeChange;
                    break;
                case Keys.PageDown:
                    hue -= LargeChange;
                    break;
            }

            // Stepping past either end of the wheel wraps to the other end.
            if (hue >= 360)
                hue = 0;
            if (hue < 0)
                hue = 359;

            if (hue != colour.H)
            {
                colour.H = hue;

                _syncSuspended = true;
                try
                {
                    Color = colour.ToRgbColor();
                    HslColor = colour;
                }
                finally
                {
                    _syncSuspended = false;
                }

                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (!Focused && TabStop)
                Focus();

            if (e.Button == MouseButtons.Left && IsInsideWheel(e.Location))
            {
                _draggingFromWheel = true;
                PickAt(e.Location);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (e.Button == MouseButtons.Left && _draggingFromWheel)
                PickAt(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _draggingFromWheel = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
                _draggingFromWheel = false;
        }

        protected override void OnPaddingChanged(EventArgs e)
        {
            base.OnPaddingChanged(e);
            RebuildWheel();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RebuildWheel();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_updateDepth != 0)
                return;

            base.OnPaintBackground(e);

            if (BackgroundImage == null && Parent != null
                && (BackColor == Parent.BackColor || Parent.BackColor.A != 255))
            {
                ButtonRenderer.DrawParentBackground(e.Graphics, DisplayRectangle, this);
            }

            if (_wheelBrush != null)
                e.Graphics.FillPie(_wheelBrush, ClientRectangle, 0, 360);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen rim = new Pen(BackColor, 2))
            {
                e.Graphics.DrawEllipse(
                    rim,
                    _centre.X - _wheelRadius,
                    _centre.Y - _wheelRadius,
                    _wheelRadius * 2,
                    _wheelRadius * 2);
            }

            if (!Color.IsEmpty)
                PaintMarker(e, HslColor);
        }

        // ---- change notifications -------------------------------------------
        // Color and HslColor mirror each other unless _syncSuspended is set
        // by code that updates both itself; the events fire either way.

        private void NotifyColourChanged(EventArgs e)
        {
            if (!_syncSuspended)
                HslColor = new HslColor(Color);
            RefreshMarker();
            Invalidate();
            Raise(ColorChanged, e);
        }

        private void NotifyHslColourChanged(EventArgs e)
        {
            if (!_syncSuspended)
                Color = HslColor.ToRgbColor();
            Invalidate();
            Raise(HslColorChanged, e);
        }

        private void NotifyColourStepChanged(EventArgs e)
        {
            RebuildWheel();
            Raise(ColorStepChanged, e);
        }

        private void NotifySelectionSizeChanged(EventArgs e)
        {
            RefreshMarker();
            RebuildWheel();
            Raise(SelectionSizeChanged, e);
        }

        private void Raise(EventHandler handler, EventArgs e)
        {
            if (handler != null)
                handler(this, e);
        }

        // ---- wheel geometry --------------------------------------------------

        private void RebuildWheel()
        {
            if (_wheelBrush != null)
                _wheelBrush.Dispose();

            MeasureWheel();
            _wheelBrush = CreateWheelBrush();
            Invalidate();
        }

        private void MeasureWheel()
        {
            float contentWidth = Math.Max(0, ClientSize.Width - Padding.Horizontal);
            float contentHeight = Math.Max(0, ClientSize.Height - Padding.Vertical);

            _centre = new PointF(
                Padding.Left + contentWidth / 2.0F,
                Padding.Top + contentHeight / 2.0F);
            _wheelRadius = 0;

            List<PointF> points = new List<PointF>();
            List<Color> colours = new List<Color>();

            if (contentWidth > 16 && contentHeight > 16)
            {
                _wheelRadius = Math.Max(0, AvailableRadius());

                for (double angle = 0; _wheelRadius > 0 && angle < 360; angle += ColorStep)
                {
                    points.Add(PointAt(angle * (Math.PI / 180), _wheelRadius));
                    colours.Add(new HslColor(angle, 1, 0.5).ToRgbColor());
                }
            }

            _rimPoints = points.ToArray();
            _rimColours = colours.ToArray();
        }

        private Brush CreateWheelBrush()
        {
            if (_rimPoints.Length == 0 || _rimPoints.Length != _rimColours.Length)
                return null;

            return new PathGradientBrush(_rimPoints, WrapMode.Clamp)
            {
                CenterPoint = _centre,
                CenterColor = Color.White,
                SurroundColors = _rimColours
            };
        }

        private float AvailableRadius()
        {
            float availableWidth = Math.Max(0, ClientSize.Width - Padding.Horizontal);
            float availableHeight = Math.Max(0, ClientSize.Height - Padding.Vertical);
            return Math.Min(availableWidth, availableHeight) / 2.0F - (SelectionSize / 2.0F);
        }

        private PointF PointAt(double angleRadians, double radius)
        {
            return new PointF(
                (float)(_centre.X + Math.Cos(angleRadians) * radius),
                (float)(_centre.Y - Math.Sin(angleRadians) * radius));
        }

        private PointF LocationOf(HslColor colour)
        {
            return PointAt(colour.H * Math.PI / 180, _wheelRadius * colour.S);
        }

        private bool IsInsideWheel(Point point)
        {
            float dx = point.X - _centre.X;
            float dy = point.Y - _centre.Y;
            return _wheelRadius > 0 && (dx * dx + dy * dy) <= (_wheelRadius * _wheelRadius);
        }

        private void PickAt(Point point)
        {
            if (_wheelRadius <= 0)
                return;

            double dx = point.X - _centre.X;
            double dy = _centre.Y - point.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            double hue;
            if (dx == 0 && dy == 0)
            {
                // The exact centre has no direction; keep the current hue.
                hue = HslColor.H;
                if (double.IsNaN(hue) || double.IsInfinity(hue))
                    hue = 0;
            }
            else
            {
                hue = Math.Atan2(dy, dx) * (180 / Math.PI);
                if (hue < 0)
                    hue += 360;
                if (hue >= 360)
                    hue -= 360;
            }

            double saturation = Math.Min(1, distance / _wheelRadius);

            _syncSuspended = true;
            try
            {
                HslColor = new HslColor(hue, saturation, 0.5);
                Color = HslColor.ToRgbColor();
            }
            finally
            {
                _syncSuspended = false;
            }
        }

        // ---- selection marker ------------------------------------------------

        private static Color ContrastFor(Color colour)
        {
            double brightness = colour.R * 0.299 + colour.G * 0.587 + colour.B * 0.114;
            return brightness > 149 ? Color.Black : Color.White;
        }

        private void RefreshMarker()
        {
            int size = SelectionSize + 1;
            if (_marker == null || _marker.Width != size || _marker.Height != size)
            {
                Image previous = _marker;
                _marker = new Bitmap(size, size);
                if (previous != null)
                    previous.Dispose();
            }

            int half = SelectionSize / 2;
            using (Graphics g = Graphics.FromImage(_marker))
            using (Pen ring = new Pen(ContrastFor(Color)))
            using (SolidBrush fill = new SolidBrush(Color))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.High;
                g.DrawEllipse(ring, half - 4.5f, half - 4.5f, 9f, 9f);
                g.FillEllipse(fill, half - 4, half - 4, 8, 8);
            }
        }

        private void PaintMarker(PaintEventArgs e, HslColor colour)
        {
            PointF location = LocationOf(colour);
            if (float.IsNaN(location.X) || float.IsNaN(location.Y))
                return;

            int x = (int)location.X - (SelectionSize / 2);
            int y = (int)location.Y - (SelectionSize / 2);

            if (_marker == null)
                e.Graphics.DrawRectangle(Pens.Black, x, y, SelectionSize, SelectionSize);
            else
                e.Graphics.DrawImage(_marker, x, y);
        }
    }
}
