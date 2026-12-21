using System;
using System.Drawing;
using System.Text;

namespace AIO_PC_Doctor
{
    /// <summary>Conversions between RGB, HSV and HSL colour representations.</summary>
    public static class ColorHelper
    {
        /// <summary>
        /// Splits <paramref name="color"/> into hue (degrees), saturation and
        /// value. Pure black reports a hue of -1; achromatic colours keep the
        /// legacy arithmetic result for the hue.
        /// </summary>
        public static void HSVFromRGB(Color color, out double hue, out double saturation, out double value)
        {
            double red = color.R / 255d;
            double green = color.G / 255d;
            double blue = color.B / 255d;

            double lowest = Math.Min(red, Math.Min(green, blue));
            double highest = Math.Max(red, Math.Max(green, blue));
            double spread = highest - lowest;

            value = highest;
            if (highest == 0)
            {
                saturation = 0;
                hue = -1;
                return;
            }

            saturation = spread / highest;

            // The dominant channel selects which 60-degree sector the hue
            // falls in; ties resolve red first, then green, then blue.
            double sector;
            if (red == highest)
                sector = (green - blue) / spread;
            else if (green == highest)
                sector = 2 + (blue - red) / spread;
            else
                sector = 4 + (red - green) / spread;

            hue = sector * 60;
            if (hue < 0)
                hue += 360;
        }

        /// <summary>
        /// Builds an opaque colour from HSV components. Channel values are
        /// truncated, not rounded. Any component combination that cannot be
        /// represented yields <see cref="Color.Empty"/>.
        /// </summary>
        public static Color ColorFromHSV(double hue, double saturation, double value)
        {
            try
            {
                if (saturation == 0)
                {
                    int grey = (int)(255 * value);
                    return Color.FromArgb(grey, grey, grey);
                }

                double scaledHue = hue / 60;
                int sector = (int)Math.Floor(scaledHue);
                double fraction = scaledHue - sector;

                double floor = value * (1 - saturation);
                double falling = value * (1 - saturation * fraction);
                double rising = value * (1 - saturation * (1 - fraction));

                double red, green, blue;
                switch (sector)
                {
                    case 0:
                        red = value; green = rising; blue = floor;
                        break;
                    case 1:
                        red = falling; green = value; blue = floor;
                        break;
                    case 2:
                        red = floor; green = value; blue = rising;
                        break;
                    case 3:
                        red = floor; green = falling; blue = value;
                        break;
                    case 4:
                        red = rising; green = floor; blue = value;
                        break;
                    default:
                        red = value; green = floor; blue = falling;
                        break;
                }

                return Color.FromArgb((int)(255 * red), (int)(255 * green), (int)(255 * blue));
            }
            catch
            {
                return Color.Empty;
            }
        }

        /// <summary>
        /// Scales the HSL lightness of <paramref name="color"/> by
        /// <paramref name="darkenAmount"/> (values below 1 darken it).
        /// </summary>
        public static Color ChangeColorBrightness(Color color, double darkenAmount)
        {
            HslColor hsl = new HslColor(color);
            hsl.L *= darkenAmount;
            return hsl;
        }
    }

    /// <summary>
    /// An HSL colour: hue in degrees, saturation and lightness as fractions,
    /// plus an alpha channel. Converts implicitly to and from
    /// <see cref="Color"/>.
    /// </summary>
    [Serializable]
    public struct HslColor
    {
        // Field names are part of the serialised form; do not rename them.
        private double hue;
        private double saturation;
        private double luminance;
        private int alpha;
        private bool isEmpty;

        public static readonly HslColor Empty;

        static HslColor()
        {
            Empty = new HslColor { IsEmpty = true };
        }

        public HslColor(double h, double s, double l)
            : this(255, h, s, l)
        {
        }

        public HslColor(int a, double h, double s, double l)
        {
            alpha = a;
            hue = Math.Min(359, h);
            saturation = Math.Min(1, s);
            luminance = Math.Min(1, l);
            isEmpty = false;
        }

        public HslColor(Color color)
        {
            alpha = color.A;
            hue = color.GetHue();
            saturation = color.GetSaturation();
            luminance = color.GetBrightness();
            isEmpty = false;
        }

        public static bool operator ==(HslColor left, HslColor right)
        {
            return left.A == right.A
                && left.H == right.H
                && left.S == right.S
                && left.L == right.L;
        }

        public static bool operator !=(HslColor left, HslColor right)
        {
            return !(left == right);
        }

        public static implicit operator HslColor(Color color)
        {
            return new HslColor(color);
        }

        public static implicit operator Color(HslColor color)
        {
            return color.ToRgbColor();
        }

        public override bool Equals(object obj)
        {
            if (!(obj is HslColor))
                return false;

            HslColor other = (HslColor)obj;
            return A == other.A && H == other.H && S == other.S && L == other.L;
        }

        public override int GetHashCode()
        {
            return alpha.GetHashCode()
                ^ hue.GetHashCode()
                ^ saturation.GetHashCode()
                ^ luminance.GetHashCode();
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            text.Append(GetType().Name);
            text.Append(" [H=");
            text.Append(H);
            text.Append(", S=");
            text.Append(S);
            text.Append(", L=");
            text.Append(L);
            text.Append("]");
            return text.ToString();
        }

        /// <summary>
        /// Hue in degrees. Assigning past either end wraps to the opposite
        /// end of the wheel rather than taking a remainder.
        /// </summary>
        public double H
        {
            get { return hue; }
            set { hue = value > 359.0 ? 0 : (value < 0.0 ? 359 : value); }
        }

        public double S
        {
            get { return saturation; }
            set { saturation = Math.Min(1, Math.Max(0, value)); }
        }

        public double L
        {
            get { return luminance; }
            set { luminance = Math.Min(1, Math.Max(0, value)); }
        }

        public int A
        {
            get { return alpha; }
            // Legacy clamp order, kept for behavioural compatibility.
            set { alpha = Math.Min(0, Math.Max(255, value)); }
        }

        public bool IsEmpty
        {
            get { return isEmpty; }
            internal set { isEmpty = value; }
        }

        public Color ToRgbColor()
        {
            return ToRgbColor(A);
        }

        public Color ToRgbColor(int alpha)
        {
            double upper = L < 0.5
                ? L * (1 + S)
                : L + S - (L * S);
            double lower = 2 * L - upper;
            double hueTurns = H / 360;

            // Sample the hue wheel at the red, green and blue offsets.
            double[] positions =
            {
                hueTurns + (1d / 3d),
                hueTurns,
                hueTurns - (1d / 3d)
            };

            int[] channels = new int[3];
            for (int i = 0; i < positions.Length; i++)
            {
                double position = positions[i];
                if (position < 0)
                    position += 1;
                if (position > 1)
                    position -= 1;

                double level;
                if (position < (1d / 6d))
                    level = lower + ((upper - lower) * 6 * position);
                else if (position < (1d / 2d))
                    level = upper;
                else if (position < (2d / 3d))
                    level = lower + ((upper - lower) * 6 * (2d / 3d - position));
                else
                    level = lower;

                channels[i] = (int)(level * 255);
            }

            return Color.FromArgb(alpha, channels[0], channels[1], channels[2]);
        }
    }
}
