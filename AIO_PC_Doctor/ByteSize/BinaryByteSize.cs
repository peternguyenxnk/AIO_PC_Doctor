namespace AIO_PC_Doctor
{
    // Binary (powers of 1024) view of ByteSize.
    public partial struct ByteSize
    {
        public const long BytesInKibiByte = 1024;
        public const long BytesInMebiByte = 1048576;
        public const long BytesInGibiByte = 1073741824;
        public const long BytesInTebiByte = 1099511627776;
        public const long BytesInPebiByte = 1125899906842624;

        public const string KibiByteSymbol = "KiB";
        public const string MebiByteSymbol = "MiB";
        public const string GibiByteSymbol = "GiB";
        public const string TebiByteSymbol = "TiB";
        public const string PebiByteSymbol = "PiB";

        public double KibiBytes { get { return Bytes / BytesInKibiByte; } }
        public double MebiBytes { get { return Bytes / BytesInMebiByte; } }
        public double GibiBytes { get { return Bytes / BytesInGibiByte; } }
        public double TebiBytes { get { return Bytes / BytesInTebiByte; } }
        public double PebiBytes { get { return Bytes / BytesInPebiByte; } }

        public static ByteSize FromKibiBytes(double value)
        { return new ByteSize(value * BytesInKibiByte); }
        public static ByteSize FromMebiBytes(double value)
        { return new ByteSize(value * BytesInMebiByte); }
        public static ByteSize FromGibiBytes(double value)
        { return new ByteSize(value * BytesInGibiByte); }
        public static ByteSize FromTebiBytes(double value)
        { return new ByteSize(value * BytesInTebiByte); }
        public static ByteSize FromPebiBytes(double value)
        { return new ByteSize(value * BytesInPebiByte); }

        public ByteSize AddKibiBytes(double value)
        { return this + FromKibiBytes(value); }
        public ByteSize AddMebiBytes(double value)
        { return this + FromMebiBytes(value); }
        public ByteSize AddGibiBytes(double value)
        { return this + FromGibiBytes(value); }
        public ByteSize AddTebiBytes(double value)
        { return this + FromTebiBytes(value); }
        public ByteSize AddPebiBytes(double value)
        { return this + FromPebiBytes(value); }

        public string ToBinaryString()
        {
            return ToString("0.##", System.Globalization.CultureInfo.CurrentCulture, true);
        }

        public string ToBinaryString(System.IFormatProvider formatProvider)
        {
            return ToString("0.##", formatProvider, true);
        }
    }
}
