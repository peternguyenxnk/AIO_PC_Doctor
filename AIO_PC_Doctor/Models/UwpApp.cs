using System;
using System.Collections.Generic;
using System.Drawing;

namespace AIO_PC_Doctor
{
    // An installed packaged (UWP / Store) app, grouped by package name
    // across architectures. FullNames holds every architecture found.
    public sealed class UwpApp
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string InstallLocation { get; set; }
        public string Publisher { get; set; }
        public string Version { get; set; }
        public DateTime? InstalledOn { get; set; }
        public string Description { get; set; }
        public bool IsFramework { get; set; }
        public bool IsRemovable { get; set; }
        public List<string> FullNames { get; } = new List<string>();

        // Preloaded, detached copy of the package logo (may be null).
        public Image Logo { get; set; }

        public string Title
        {
            get { return string.IsNullOrWhiteSpace(DisplayName) ? Name : DisplayName; }
        }
    }
}
