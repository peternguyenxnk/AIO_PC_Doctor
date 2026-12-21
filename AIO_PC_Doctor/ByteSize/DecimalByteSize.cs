namespace AIO_PC_Doctor
{
    // Decimal (powers of 1000) view of ByteSize.
    public partial struct ByteSize
    {
        public const long BytesInKiloByte = 1000;
        public const long BytesInMegaByte = 1000000;
        public const long BytesInGigaByte = 1000000000;
        public const long BytesInTeraByte = 1000000000000;
        public const long BytesInPetaByte = 1000000000000000;

        public const string KiloByteSymbol = "KB";
        public const string MegaByteSymbol = "MB";
        public const string GigaByteSymbol = "GB";
        public const string TeraByteSymbol = "TB";
        public const string PetaByteSymbol = "PB";

        public double KiloBytes { get { return Bytes / BytesInKiloByte; } }
        public double MegaBytes { get { return Bytes / BytesInMegaByte; } }
        public double GigaBytes { get { return Bytes / BytesInGigaByte; } }
        public double TeraBytes { get { return Bytes / BytesInTeraByte; } }
        public double PetaBytes { get { return Bytes / BytesInPetaByte; } }

        public static ByteSize FromKiloBytes(double value)
        { return new ByteSize(value * BytesInKiloByte); }
        public static ByteSize FromMegaBytes(double value)
        { return new ByteSize(value * BytesInMegaByte); }
        public static ByteSize FromGigaBytes(double value)
        { return new ByteSize(value * BytesInGigaByte); }
        public static ByteSize FromTeraBytes(double value)
        { return new ByteSize(value * BytesInTeraByte); }
        public static ByteSize FromPetaBytes(double value)
        { return new ByteSize(value * BytesInPetaByte); }

        public ByteSize AddKiloBytes(double value)
        { return this + FromKiloBytes(value); }
        public ByteSize AddMegaBytes(double value)
        { return this + FromMegaBytes(value); }
        public ByteSize AddGigaBytes(double value)
        { return this + FromGigaBytes(value); }
        public ByteSize AddTeraBytes(double value)
        { return this + FromTeraBytes(value); }
        public ByteSize AddPetaBytes(double value)
        { return this + FromPetaBytes(value); }
    }
}
