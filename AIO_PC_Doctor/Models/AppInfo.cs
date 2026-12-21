namespace AIO_PC_Doctor
{
    // One downloadable app entry from the apps feed.
    public sealed class AppInfo
    {
        public string Title { get; set; }
        public string Link64 { get; set; }
        public string Link { get; set; }
        public string Tag { get; set; }
        public string Image { get; set; }
        public string Group { get; set; }
    }
}
