using System;
using System.Globalization;

namespace AIO_PC_Doctor
{
    // A size measured in bits/bytes with decimal (KB, MB, ...) and
    // binary (KiB, MiB, ...) views. Equality and ordering use Bits.
    // The decimal and binary members live in the two companion files.
    public partial struct ByteSize : IComparable<ByteSize>, IEquatable<ByteSize>
    {
        public static readonly ByteSize MinValue = FromBits(long.MinValue);
        public static readonly ByteSize MaxValue = FromBits(long.MaxValue);

        public const long BitsInByte = 8;
        public const string BitSymbol = "b";
        public const string ByteSymbol = "B";

        public long Bits { get; private set; }
        public double Bytes { get; private set; }

        // Whole bytes only: a partial byte is truncated, as before.
        public ByteSize(long bits) : this()
        {
            Bits = bits;
            Bytes = bits / BitsInByte;
        }

        public ByteSize(double bytes) : this()
        {
            Bits = (long)Math.Ceiling(bytes * BitsInByte);
            Bytes = bytes;
        }

        public static ByteSize FromBits(long value) { return new ByteSize(value); }
        public static ByteSize FromBytes(double value) { return new ByteSize(value); }

        // Largest unit whose magnitude is at least one, else bits.
        static int LargestIndex(double[] magnitudes)
        {
            for (int i = magnitudes.Length - 1; i >= 0; i--)
                if (Math.Abs(magnitudes[i]) >= 1) return i;
            return -1;
        }

        double[] BinaryMagnitudes()
        {
            return new[] { Bytes, KibiBytes, MebiBytes, GibiBytes, TebiBytes, PebiBytes };
        }

        double[] DecimalMagnitudes()
        {
            return new[] { Bytes, KiloBytes, MegaBytes, GigaBytes, TeraBytes, PetaBytes };
        }

        static readonly string[] BinarySymbols =
            { ByteSymbol, KibiByteSymbol, MebiByteSymbol, GibiByteSymbol, TebiByteSymbol, PebiByteSymbol };
        static readonly string[] DecimalSymbols =
            { ByteSymbol, KiloByteSymbol, MegaByteSymbol, GigaByteSymbol, TeraByteSymbol, PetaByteSymbol };

        public string LargestWholeNumberBinarySymbol
        {
            get
            {
                int i = LargestIndex(BinaryMagnitudes());
                return i < 0 ? BitSymbol : BinarySymbols[i];
            }
        }

        public string LargestWholeNumberDecimalSymbol
        {
            get
            {
                int i = LargestIndex(DecimalMagnitudes());
                return i < 0 ? BitSymbol : DecimalSymbols[i];
            }
        }

        public double LargestWholeNumberBinaryValue
        {
            get
            {
                double[] values = BinaryMagnitudes();
                int i = LargestIndex(values);
                return i < 0 ? Bits : values[i];
            }
        }

        public double LargestWholeNumberDecimalValue
        {
            get
            {
                double[] values = DecimalMagnitudes();
                int i = LargestIndex(values);
                return i < 0 ? Bits : values[i];
            }
        }

        public override string ToString()
        {
            return ToString("0.##", CultureInfo.CurrentCulture);
        }

        public string ToString(string format)
        {
            return ToString(format, CultureInfo.CurrentCulture);
        }

        // A unit symbol inside the format selects that unit, e.g.
        // "0.0 MB" or "0.## GiB"; otherwise the largest whole unit is
        // used (decimal, or binary when useBinaryByte is set).
        public string ToString(string format, IFormatProvider provider, bool useBinaryByte = false)
        {
            if (format == null) throw new ArgumentNullException("format");
            if (provider == null) provider = CultureInfo.CurrentCulture;
            if (format.IndexOf('#') < 0 && format.IndexOf('0') < 0)
                format = "0.## " + format;

            // Longest symbols first so "PiB" wins over "B", "KB" over "B".
            string[] symbols =
            {
                PebiByteSymbol, TebiByteSymbol, GibiByteSymbol, MebiByteSymbol, KibiByteSymbol,
                PetaByteSymbol, TeraByteSymbol, GigaByteSymbol, MegaByteSymbol, KiloByteSymbol
            };
            double[] values =
            {
                PebiBytes, TebiBytes, GibiBytes, MebiBytes, KibiBytes,
                PetaBytes, TeraBytes, GigaBytes, MegaBytes, KiloBytes
            };
            for (int i = 0; i < symbols.Length; i++)
            {
                if (format.IndexOf(symbols[i], StringComparison.CurrentCultureIgnoreCase) >= 0)
                    return values[i].ToString(format, provider);
            }
            // Byte/bit symbols are case-sensitive: "B" is bytes, "b" bits.
            if (format.IndexOf(ByteSymbol, StringComparison.Ordinal) >= 0)
                return Bytes.ToString(format, provider);
            if (format.IndexOf(BitSymbol, StringComparison.Ordinal) >= 0)
                return Bits.ToString(format, provider);

            double value = useBinaryByte ? LargestWholeNumberBinaryValue : LargestWholeNumberDecimalValue;
            string symbol = useBinaryByte ? LargestWholeNumberBinarySymbol : LargestWholeNumberDecimalSymbol;
            return value.ToString(format, provider) + " " + symbol;
        }

        public override bool Equals(object value)
        {
            return value is ByteSize && Equals((ByteSize)value);
        }

        public bool Equals(ByteSize value) { return Bits == value.Bits; }

        public override int GetHashCode() { return Bits.GetHashCode(); }

        public int CompareTo(ByteSize other) { return Bits.CompareTo(other.Bits); }

        public ByteSize Add(ByteSize other) { return new ByteSize(Bytes + other.Bytes); }
        public ByteSize Subtract(ByteSize other) { return new ByteSize(Bytes - other.Bytes); }
        public ByteSize AddBits(long value) { return this + FromBits(value); }
        public ByteSize AddBytes(double value) { return this + FromBytes(value); }

        public static ByteSize operator +(ByteSize a, ByteSize b) { return new ByteSize(a.Bytes + b.Bytes); }
        public static ByteSize operator -(ByteSize a, ByteSize b) { return new ByteSize(a.Bytes - b.Bytes); }
        public static ByteSize operator -(ByteSize a) { return new ByteSize(-a.Bytes); }
        public static ByteSize operator ++(ByteSize a) { return new ByteSize(a.Bytes + 1); }
        public static ByteSize operator --(ByteSize a) { return new ByteSize(a.Bytes - 1); }
        public static bool operator ==(ByteSize a, ByteSize b) { return a.Bits == b.Bits; }
        public static bool operator !=(ByteSize a, ByteSize b) { return a.Bits != b.Bits; }
        public static bool operator <(ByteSize a, ByteSize b) { return a.Bits < b.Bits; }
        public static bool operator <=(ByteSize a, ByteSize b) { return a.Bits <= b.Bits; }
        public static bool operator >(ByteSize a, ByteSize b) { return a.Bits > b.Bits; }
        public static bool operator >=(ByteSize a, ByteSize b) { return a.Bits >= b.Bits; }

        public static ByteSize Parse(string s)
        {
            return Parse(s, NumberFormatInfo.CurrentInfo);
        }

        public static ByteSize Parse(string s, IFormatProvider formatProvider)
        {
            return Parse(s, NumberStyles.Float | NumberStyles.AllowThousands, formatProvider);
        }

        public static ByteSize Parse(string s, NumberStyles numberStyles, IFormatProvider formatProvider)
        {
            if (string.IsNullOrWhiteSpace(s))
                throw new ArgumentNullException("s", "String is null or whitespace");

            string text = s.TrimStart();
            NumberFormatInfo info = NumberFormatInfo.GetInstance(formatProvider);
            char decimalSeparator = Convert.ToChar(info.NumberDecimalSeparator);
            char groupSeparator = Convert.ToChar(info.NumberGroupSeparator);

            int split = 0;
            while (split < text.Length &&
                   (char.IsDigit(text[split]) || text[split] == decimalSeparator ||
                    text[split] == groupSeparator))
                split++;
            if (split == text.Length)
                throw new FormatException("No byte indicator found in value '" + s + "'.");

            double number;
            if (!double.TryParse(text.Substring(0, split).Trim(), numberStyles, formatProvider, out number))
                throw new FormatException("No number found in value '" + s + "'.");

            string unit = text.Substring(split).Trim();
            if (unit == BitSymbol)
            {
                if (number % 1 != 0)
                    throw new FormatException("Can't have partial bits for value '" + s + "'.");
                return FromBits((long)number);
            }
            if (unit == ByteSymbol) return FromBytes(number);

            switch (unit.ToLowerInvariant())
            {
                case "kib": return FromKibiBytes(number);
                case "mib": return FromMebiBytes(number);
                case "gib": return FromGibiBytes(number);
                case "tib": return FromTebiBytes(number);
                case "pib": return FromPebiBytes(number);
                case "kb": return FromKiloBytes(number);
                case "mb": return FromMegaBytes(number);
                case "gb": return FromGigaBytes(number);
                case "tb": return FromTeraBytes(number);
                case "pb": return FromPetaBytes(number);
                default:
                    throw new FormatException("Bytes of magnitude '" + unit + "' is not supported.");
            }
        }

        public static bool TryParse(string s, out ByteSize result)
        {
            try { result = Parse(s); return true; }
            catch { result = new ByteSize(); return false; }
        }

        public static bool TryParse(string s, NumberStyles numberStyles,
            IFormatProvider formatProvider, out ByteSize result)
        {
            try { result = Parse(s, numberStyles, formatProvider); return true; }
            catch { result = new ByteSize(); return false; }
        }
    }
}
