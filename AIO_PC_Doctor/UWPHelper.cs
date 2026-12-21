using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Xml;

namespace AIO_PC_Doctor
{
    // Packaged (UWP / Store) app listing and removal. The Windows
    // Runtime PackageManager is reached by late binding, so no WinMD
    // reference is needed; the Appx PowerShell module is the fallback
    // when the runtime API is unavailable or fails.
    internal static class UWPHelper
    {
        const int LogoSize = 64;

        sealed class Entry
        {
            internal UwpApp App;
            internal string LogoPath;
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int SHLoadIndirectString(string source,
            StringBuilder buffer, int bufferChars, IntPtr reserved);

        static Type WinRtType(string typeName, string assemblyName)
        {
            return Type.GetType(typeName + ", " + assemblyName +
                                ", ContentType=WindowsRuntime", false);
        }

        static object CreatePackageManager()
        {
            Type type = WinRtType("Windows.Management.Deployment.PackageManager",
                                  "Windows.Management.Deployment");
            return type == null ? null : Activator.CreateInstance(type);
        }

        // Late-bound property read; null when the property does not
        // exist on this Windows version or the package is broken.
        static object Prop(object target, string name)
        {
            if (target == null) return null;
            try
            {
                PropertyInfo property = target.GetType().GetProperty(name);
                return property == null ? null : property.GetValue(target, null);
            }
            catch
            {
                return null;
            }
        }

        internal static List<UwpApp> GetUWPApps(bool showAll)
        {
            // Removability is not exposed before Windows 10.
            if (Utilities.CurrentWindowsVersion == WindowsVersion.Windows8)
                showAll = true;

            List<Entry> entries = null;
            try
            {
                entries = EnumerateWinRt(showAll);
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.GetUWPApps-WinRT", ex.Message, ex.StackTrace);
            }
            if (entries == null) entries = EnumeratePowerShell(showAll);

            List<UwpApp> apps = new List<UwpApp>(entries.Count);
            foreach (Entry entry in entries)
            {
                Complete(entry);
                apps.Add(entry.App);
            }
            return apps;
        }

        // Groups architectures of one package into a single entry,
        // filling blank fields from whichever architecture has them.
        static void Add(Dictionary<string, Entry> byName, List<Entry> list,
            string name, string fullName, string location, bool isFramework,
            bool removable, string displayName, string logoPath,
            string publisher = null, string version = null,
            DateTime? installedOn = null, string description = null)
        {
            Entry entry;
            if (!byName.TryGetValue(name, out entry))
            {
                entry = new Entry
                {
                    App = new UwpApp
                    {
                        Name = name,
                        IsFramework = isFramework,
                        IsRemovable = removable
                    }
                };
                byName.Add(name, entry);
                list.Add(entry);
            }

            UwpApp app = entry.App;
            if (!app.FullNames.Contains(fullName, StringComparer.OrdinalIgnoreCase))
                app.FullNames.Add(fullName);
            if (string.IsNullOrEmpty(app.InstallLocation)) app.InstallLocation = location;
            if (string.IsNullOrWhiteSpace(app.DisplayName)) app.DisplayName = displayName;
            if (string.IsNullOrEmpty(entry.LogoPath)) entry.LogoPath = logoPath;
            if (string.IsNullOrWhiteSpace(app.Publisher)) app.Publisher = publisher;
            if (string.IsNullOrWhiteSpace(app.Version)) app.Version = version;
            if (!app.InstalledOn.HasValue) app.InstalledOn = installedOn;
            if (string.IsNullOrWhiteSpace(app.Description)) app.Description = description;
        }

        static List<Entry> EnumerateWinRt(bool showAll)
        {
            object manager = CreatePackageManager();
            if (manager == null) return null;

            MethodInfo find = manager.GetType()
                .GetMethod("FindPackagesForUser", new[] { typeof(string) });
            IEnumerable packages = find == null
                ? null
                : find.Invoke(manager, new object[] { string.Empty }) as IEnumerable;
            if (packages == null) return null;

            Dictionary<string, Entry> byName =
                new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            List<Entry> list = new List<Entry>();

            foreach (object package in packages)
            {
                object id = Prop(package, "Id");
                string name = Prop(id, "Name") as string;
                string fullName = Prop(id, "FullName") as string;
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(fullName))
                    continue;
                if (IsTrue(Prop(package, "IsResourcePackage"))) continue;

                // System-signed packages ship with the OS (Windows 10+).
                object kind = Prop(package, "SignatureKind");
                bool removable = kind == null || kind.ToString() != "System";
                if (!showAll && !removable) continue;

                Uri logo = Prop(package, "Logo") as Uri;
                Add(byName, list, name, fullName,
                    Prop(Prop(package, "InstalledLocation"), "Path") as string,
                    IsTrue(Prop(package, "IsFramework")),
                    removable,
                    Prop(package, "DisplayName") as string,
                    logo != null && logo.IsFile ? logo.LocalPath : null,
                    Prop(package, "PublisherDisplayName") as string ??
                        Prop(id, "Publisher") as string,
                    PackageVersion(id),
                    PackageInstalledOn(package),
                    Prop(package, "Description") as string);
            }
            return list;
        }

        static bool IsTrue(object value)
        {
            return value is bool && (bool)value;
        }

        static string PackageVersion(object id)
        {
            object version = Prop(id, "Version");
            if (version == null) return null;
            object major = Prop(version, "Major");
            if (major == null) return version.ToString();
            return major + "." + Prop(version, "Minor") + "." +
                   Prop(version, "Build") + "." + Prop(version, "Revision");
        }

        static DateTime? PackageInstalledOn(object package)
        {
            object installed = Prop(package, "InstalledDate");
            if (installed is DateTimeOffset) return ((DateTimeOffset)installed).DateTime;
            if (installed is DateTime) return (DateTime)installed;
            return null;
        }

        static object PsValue(PSObject item, string name)
        {
            try
            {
                PSPropertyInfo property = item.Properties[name];
                return property == null ? null : property.Value;
            }
            catch
            {
                return null;
            }
        }

        static bool PsBool(PSObject item, string name)
        {
            object value = PsValue(item, name);
            if (value is bool) return (bool)value;
            bool parsed;
            return value != null && bool.TryParse(value.ToString(), out parsed) && parsed;
        }

        static List<Entry> EnumeratePowerShell(bool showAll)
        {
            Dictionary<string, Entry> byName =
                new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            List<Entry> list = new List<Entry>();

            using (PowerShell script = PowerShell.Create())
            {
                script.AddScript("Get-AppxPackage");
                Collection<PSObject> results;
                try
                {
                    results = script.Invoke();
                }
                catch (Exception ex)
                {
                    Logger.LogError("UWPHelper.GetUWPApps-PowerShell",
                        ex.Message, ex.StackTrace);
                    return list;
                }
                if (results == null) return list;

                foreach (PSObject item in results)
                {
                    if (item == null) continue;
                    string name = PsValue(item, "Name") as string;
                    string fullName = PsValue(item, "PackageFullName") as string;
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(fullName))
                        continue;
                    if (PsBool(item, "IsResourcePackage")) continue;

                    bool removable = !PsBool(item, "NonRemovable");
                    if (!showAll && !removable) continue;

                    object version = PsValue(item, "Version");
                    Add(byName, list, name, fullName,
                        PsValue(item, "InstallLocation") as string,
                        PsBool(item, "IsFramework"), removable, null, null,
                        PsValue(item, "Publisher") as string,
                        version == null ? null : version.ToString());
                }
            }
            return list;
        }

        // ---- name and logo completion -----------------------------

        static void Complete(Entry entry)
        {
            UwpApp app = entry.App;
            bool needName = string.IsNullOrWhiteSpace(app.DisplayName) ||
                            IsResourceReference(app.DisplayName);
            string logo = ExistingFile(entry.LogoPath);

            string manifestName = null, manifestLogo = null;
            if (needName || logo == null)
                ReadManifest(app.InstallLocation, out manifestName, out manifestLogo);

            if (needName) app.DisplayName = ResolveString(manifestName, app);
            if (logo == null) logo = ResolveLogo(app.InstallLocation, manifestLogo);
            app.Logo = LoadLogo(logo);
        }

        static bool IsResourceReference(string value)
        {
            return value != null &&
                   value.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase);
        }

        static string ExistingFile(string path)
        {
            try
            {
                return !string.IsNullOrEmpty(path) && File.Exists(path) ? path : null;
            }
            catch
            {
                return null;
            }
        }

        static void ReadManifest(string location, out string displayName, out string logo)
        {
            displayName = null;
            logo = null;
            if (string.IsNullOrEmpty(location)) return;

            try
            {
                string manifest = Path.Combine(location, "AppxManifest.xml");
                if (!File.Exists(manifest)) return;

                XmlDocument document = new XmlDocument { XmlResolver = null };
                document.Load(manifest);
                displayName = ManifestText(document, "DisplayName");
                logo = ManifestText(document, "Logo");
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.ReadManifest", ex.Message, ex.StackTrace);
            }
        }

        static string ManifestText(XmlDocument document, string element)
        {
            XmlNode node = document.SelectSingleNode(
                "/*[local-name()='Package']/*[local-name()='Properties']/*[local-name()='" +
                element + "']");
            return node == null ? null : node.InnerText.Trim();
        }

        // Resolves an ms-resource: reference through the shell.
        static string ResolveString(string value, UwpApp app)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!IsResourceReference(value)) return value;

            string key = value.Substring("ms-resource:".Length);
            List<string> uris = new List<string>();
            if (key.StartsWith("//", StringComparison.Ordinal))
            {
                uris.Add("ms-resource:" + key);
            }
            else if (key.StartsWith("/", StringComparison.Ordinal))
            {
                uris.Add("ms-resource://" + app.Name + key);
            }
            else
            {
                uris.Add("ms-resource://" + app.Name + "/Resources/" + key);
                if (key.IndexOf('/') >= 0)
                    uris.Add("ms-resource://" + app.Name + "/" + key);
            }

            StringBuilder buffer = new StringBuilder(1024);
            foreach (string fullName in app.FullNames)
            {
                foreach (string uri in uris)
                {
                    buffer.Clear();
                    try
                    {
                        int result = SHLoadIndirectString(
                            "@{" + fullName + "?" + uri + "}",
                            buffer, buffer.Capacity, IntPtr.Zero);
                        if (result == 0)
                        {
                            string resolved = buffer.ToString().Trim();
                            if (resolved.Length > 0 && !IsResourceReference(resolved))
                                return resolved;
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError("UWPHelper.ResolveString",
                            ex.Message, ex.StackTrace);
                        return null;
                    }
                }
            }
            return null;
        }

        static int QualifierRank(string path)
        {
            string lowered = path.ToLowerInvariant();
            int rank;
            if (lowered.Contains("scale-100") || lowered.Contains("targetsize-48")) rank = 0;
            else if (lowered.Contains("scale-200") || lowered.Contains("targetsize-64")) rank = 1;
            else if (lowered.Contains("scale-150") || lowered.Contains("scale-125")) rank = 2;
            else rank = 3;
            // High-contrast variants look wrong on a regular card.
            if (lowered.Contains("contrast-")) rank += 10;
            return rank;
        }

        static string ResolveLogo(string location, string relative)
        {
            try
            {
                if (string.IsNullOrEmpty(location) || !Directory.Exists(location))
                    return null;

                if (!string.IsNullOrEmpty(relative))
                {
                    string full = Path.Combine(location, relative.TrimStart('\\', '/'));
                    if (File.Exists(full)) return full;

                    // Assets usually carry qualifiers, e.g.
                    // StoreLogo.scale-100.png beside the plain name.
                    string directory = Path.GetDirectoryName(full);
                    if (Directory.Exists(directory))
                    {
                        string pattern = Path.GetFileNameWithoutExtension(full) +
                                         "*" + Path.GetExtension(full);
                        string best = Directory
                            .EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
                            .OrderBy(QualifierRank)
                            .FirstOrDefault();
                        if (best != null) return best;
                    }
                }

                FileInfo largest = new DirectoryInfo(location)
                    .EnumerateFiles("*.png", SearchOption.AllDirectories)
                    .OrderByDescending(file => file.Length)
                    .FirstOrDefault();
                return largest == null ? null : largest.FullName;
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.ResolveLogo", ex.Message, ex.StackTrace);
                return null;
            }
        }

        // Small detached copy: no file handle or lazy GDI+ stream
        // stays alive after this returns.
        static Image LoadLogo(string path)
        {
            if (path == null) return null;
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                using (Image source = Image.FromStream(stream))
                {
                    double scale = Math.Min(1.0,
                        (double)LogoSize / Math.Max(source.Width, source.Height));
                    int width = Math.Max(1, (int)Math.Round(source.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(source.Height * scale));

                    Bitmap logo = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (Graphics graphics = Graphics.FromImage(logo))
                    {
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.DrawImage(source, new Rectangle(0, 0, width, height));
                    }
                    return logo;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.LoadLogo", ex.Message, ex.StackTrace);
                return null;
            }
        }

        // ---- removal and restore ----------------------------------

        // Removes every installed architecture for the current user.
        // Returns true when an error occurred.
        internal static bool UninstallUWPApp(UwpApp app)
        {
            if (app == null) return true;
            bool failed = app.FullNames.Count == 0;
            try
            {
                foreach (string fullName in app.FullNames)
                    if (!RemoveWithPackageManager(fullName)) failed = true;
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.UninstallUWPApp-WinRT",
                    ex.Message, ex.StackTrace);
                failed = true;
            }
            return failed ? RemoveWithPowerShell(app.Name) : false;
        }

        static bool RemoveWithPackageManager(string fullName)
        {
            object manager = CreatePackageManager();
            Type asyncInfo = WinRtType("Windows.Foundation.IAsyncInfo",
                                       "Windows.Foundation");
            if (manager == null || asyncInfo == null) return false;

            object operation = manager.GetType()
                .GetMethod("RemovePackageAsync", new[] { typeof(string) })
                .Invoke(manager, new object[] { fullName });
            PropertyInfo status = asyncInfo.GetProperty("Status");

            // Bounded wait: a wedged deployment must not hang the UI.
            DateTime deadline = DateTime.UtcNow.AddMinutes(5);
            string state;
            while ((state = status.GetValue(operation, null).ToString()) == "Started")
            {
                if (DateTime.UtcNow > deadline)
                {
                    Logger.LogError("UWPHelper.RemovePackage",
                        fullName + ": timed out", string.Empty);
                    return false;
                }
                Thread.Sleep(100);
            }
            if (state == "Completed") return true;

            Exception error = asyncInfo.GetProperty("ErrorCode")
                .GetValue(operation, null) as Exception;
            Logger.LogError("UWPHelper.RemovePackage",
                fullName + ": " + (error != null ? error.Message : state),
                string.Empty);
            return false;
        }

        static bool RemoveWithPowerShell(string appName)
        {
            // Single quotes are doubled so a package name can never
            // break out of the string literal.
            string quoted = (appName ?? string.Empty).Replace("'", "''");
            using (PowerShell script = PowerShell.Create())
            {
                script.AddScript("Get-AppxPackage -AllUsers '" + quoted +
                                 "' | Remove-AppxPackage");
                script.Invoke();
                return script.Streams.Error.Count > 0;
            }
        }

        // Re-registers every Appx package found for all users.
        // Returns the number of per-package errors; -1 means the
        // restore could not run at all. Packages whose files were
        // deleted cannot come back this way: they need the Store.
        internal static int RestoreAllUWPApps()
        {
            const string command =
                "Get-AppxPackage -AllUsers | Foreach {Add-AppxPackage " +
                "-DisableDevelopmentMode -Register " +
                "\"$($_.InstallLocation)\\AppXManifest.xml\" -ErrorAction Continue}";
            try
            {
                using (PowerShell script = PowerShell.Create())
                {
                    script.AddScript(command);
                    script.Invoke();
                    if (script.Streams.Error.Count > 0)
                        Logger.LogError("UWPHelper.RestoreAllUWPApps",
                            script.Streams.Error.Count +
                            " package(s) reported errors during re-registration",
                            string.Empty);
                    return script.Streams.Error.Count;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("UWPHelper.RestoreAllUWPApps",
                    ex.Message, ex.StackTrace);
                return -1;
            }
        }
    }
}
