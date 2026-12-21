using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace AIO_PC_Doctor
{
    // Builds the preview list for the cleaner (nothing is deleted
    // until Clean runs) and totals the space it would free.
    // Chromium-family paths are expanded to every "Profile N" folder
    // beside Default, so extra browser profiles are not skipped.
    internal static class CleanHelper
    {
        [DllImport("Shell32.dll")]
        static extern int SHEmptyRecycleBin(IntPtr hwnd, string rootPath, RecycleFlag flags);

        internal static readonly string System32Folder =
            Environment.GetFolderPath(Environment.SpecialFolder.System);
        internal static readonly string TempFolder = Path.GetTempPath();
        internal static readonly string ProfileAppDataRoaming =
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        internal static readonly string ProgramData =
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        internal static readonly string ProfileAppDataLocal =
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        internal static readonly string OSDriveWindows =
            Environment.GetEnvironmentVariable("WINDIR", EnvironmentVariableTarget.Machine);

        static string Local(params string[] parts)
        {
            string path = ProfileAppDataLocal;
            foreach (string part in parts) path = Path.Combine(path, part);
            return path;
        }

        static string[] LocalAll(string[][] paths)
        {
            return paths.Select(p => Local(p)).ToArray();
        }

        // Relative cache folders inside a Chromium "User Data" folder.
        static readonly string[] ChromiumCacheDirs =
        {
            @"Default\Cache", @"Default\Code Cache\", @"Default\GPUCache\",
            "ShaderCache", @"Default\Service Worker\CacheStorage\",
            @"Default\Service Worker\ScriptCache\", @"GrShaderCache\GPUCache\",
            @"Default\File System\", @"Default\JumpListIconsMostVisited\",
            @"Default\JumpListIconsRecentClosed\", @"Default\Service Worker\Database"
        };

        static readonly string ChromeFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            @"AppData\Local\Google\Chrome\User Data");
        static readonly string BraveFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            @"AppData\Local\BraveSoftware\Brave-Browser\User Data");

        static string[][] Under(string browser, params string[] tails)
        {
            return tails.Select(t => new[] { browser, t }).ToArray();
        }

        static readonly string[] IeCache = LocalAll(new[]
        {
            new[] { @"Microsoft\Windows\INetCache\IE" },
            new[] { @"Microsoft\Windows\WebCache.old" }
        });

        static readonly string ChromePasswords =
            Local(@"Google\Chrome\User Data\Default\Login Data");
        static readonly string[] ChromeSessions = LocalAll(Under(@"Google\Chrome\User Data",
            @"Default\Sessions", @"Default\Session Storage", @"Default\Extension State"));
        static readonly string[] ChromeCookies = LocalAll(Under(@"Google\Chrome\User Data",
            @"Default\IndexedDB", @"Default\Cookies", @"Default\Cookies-journal"));
        static readonly string[] ChromeHistory = LocalAll(Under(@"Google\Chrome\User Data",
            @"Default\History", @"Default\History Provider Cache", @"Default\History-journal"));

        static readonly string FirefoxRoaming =
            Path.Combine(ProfileAppDataRoaming, @"Mozilla\Firefox\Profiles");
        static readonly string FirefoxLocal =
            Local(@"Mozilla\Firefox\Profiles");

        static readonly string EdgeHistory =
            Local(@"Microsoft\Edge\User Data\Default\History");
        static readonly string[] EdgeCookies = LocalAll(Under(@"Microsoft\Edge\User Data",
            @"Default\Cookies", @"Default\IndexedDB", @"Default\Local Storage"));
        static readonly string[] EdgeSessions = LocalAll(Under(@"Microsoft\Edge\User Data",
            @"Default\Sessions", @"Default\Session Storage", @"Default\Extension State",
            @"Default\Local Extension Settings", @"Default\Local Storage"));
        static readonly string[] EdgeCache = LocalAll(Under(@"Microsoft\Edge\User Data",
            @"Default\Cache", @"Default\Code Cache", @"Default\GPUCache", "ShaderCache",
            @"Default\Service Worker\CacheStorage", @"Default\Service Worker\ScriptCache",
            @"GrShaderCache\GPUCache", @"Default\Service Worker\Database",
            @"Default\Service Worker", @"Default\LocalCache", @"Default\#!001\Cache"));

        static readonly string BravePasswords =
            Local(@"BraveSoftware\Brave-Browser\User Data\Default\Login Data");
        static readonly string[] BraveSessions = LocalAll(Under(@"BraveSoftware\Brave-Browser\User Data",
            @"Default\Sessions", @"Default\Session Storage", @"Default\Extension State",
            @"Default\Local Storage", @"Default\IndexedDB", @"Default\Service Worker"));
        static readonly string[] BraveCookies = LocalAll(Under(@"BraveSoftware\Brave-Browser\User Data",
            @"Default\IndexedDB", @"Default\Cookies", @"Default\Cookies-journal",
            @"Default\Local Storage"));
        static readonly string[] BraveHistory = LocalAll(Under(@"BraveSoftware\Brave-Browser\User Data",
            @"Default\History", @"Default\History Provider Cache", @"Default\History-journal",
            @"Default\Top Sites", @"Default\Visited Links"));

        internal static List<string> PreviewCleanList = new List<string>();
        internal static ByteSize PreviewSizeToBeFreed = new ByteSize(0);

        // ---- preview plumbing -------------------------------------

        internal static void PreviewFolder(string path)
        {
            foreach (string expanded in ExpandBrowserProfiles(path))
                PreviewOne(expanded);
        }

        static void PreviewOne(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    PreviewCleanList.Add(path);
                    return;
                }
                DirectoryInfo directory = new DirectoryInfo(path);
                foreach (FileInfo file in directory.GetFiles("*", SearchOption.AllDirectories))
                    PreviewCleanList.Add(file.FullName);
                foreach (DirectoryInfo sub in directory.GetDirectories("*", SearchOption.AllDirectories))
                    PreviewCleanList.Add(sub.FullName);
            }
            catch { /* missing or locked locations are skipped */ }
        }

        // Deletes everything the preview collected. Files go first,
        // then folders deepest-first so parents are empty by then.
        internal static void Clean()
        {
            foreach (string path in PreviewCleanList)
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch { }
            }
            foreach (string path in PreviewCleanList
                .OrderByDescending(p => p.Length))
            {
                try { if (Directory.Exists(path)) Directory.Delete(path); }
                catch { }
            }
        }

        // Empties the Recycle Bin; returns the shell HRESULT (0 = OK).
        // Confirmation is the caller's job: these flags only suppress
        // the shell's own prompt, never the app's.
        internal static int EmptyRecycleBin()
        {
            return SHEmptyRecycleBin(IntPtr.Zero, null,
                RecycleFlag.SHERB_NOSOUND | RecycleFlag.SHERB_NOCONFIRMATION);
        }

        static List<string> ExpandBrowserProfiles(string path)
        {
            List<string> result = new List<string> { path };
            try
            {
                const string marker = @"\User Data\Default\";
                int at = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (at < 0) return result;
                string userData = path.Substring(0, at + @"\User Data".Length);
                string tail = path.Substring(at + marker.Length);
                if (!Directory.Exists(userData)) return result;
                foreach (string profile in Directory.GetDirectories(userData, "Profile *"))
                    result.Add(Path.Combine(profile, tail));
            }
            catch { }
            return result;
        }

        internal static ByteSize CalculateSize(string fileOrFolder)
        {
            ByteSize total = new ByteSize(0);
            foreach (string expanded in ExpandBrowserProfiles(fileOrFolder))
                total += SizeOf(expanded);
            return total;
        }

        static ByteSize SizeOf(string fileOrFolder)
        {
            try
            {
                if (Directory.Exists(fileOrFolder))
                {
                    long bytes = new DirectoryInfo(fileOrFolder)
                        .EnumerateFiles("*", SearchOption.AllDirectories)
                        .Sum(file => file.Length);
                    return ByteSize.FromBytes(bytes);
                }
                return ByteSize.FromBytes(new FileInfo(fileOrFolder).Length);
            }
            catch
            {
                return new ByteSize(0);
            }
        }

        static void PreviewAndMeasure(string path)
        {
            PreviewFolder(path);
            PreviewSizeToBeFreed += CalculateSize(path);
        }

        static void PreviewAndMeasure(IEnumerable<string> paths)
        {
            foreach (string path in paths) PreviewAndMeasure(path);
        }

        // ---- preview categories -----------------------------------

        internal static void PreviewTemp()
        {
            PreviewAndMeasure(TempFolder);
        }

        internal static void PreviewMinidumps()
        {
            PreviewAndMeasure(Path.Combine(OSDriveWindows, "Minidump"));
        }

        internal static void PreviewErrorReports()
        {
            string[] folders = { "ReportArchive", "ReportQueue", "Temp", "ERC" };
            foreach (string root in new[] { ProfileAppDataLocal, ProgramData })
                foreach (string folder in folders)
                    PreviewAndMeasure(Path.Combine(root, @"Microsoft\Windows\WER", folder));
        }

        internal static void PreviewInternetExplorerCache()
        {
            PreviewAndMeasure(IeCache);
        }

        internal static void PreviewEdgeClean(bool cache, bool cookies,
            bool seachHistory, bool session)
        {
            if (cache) PreviewAndMeasure(EdgeCache);
            if (cookies) PreviewAndMeasure(EdgeCookies);
            if (seachHistory) PreviewAndMeasure(EdgeHistory);
            if (session) PreviewAndMeasure(EdgeSessions);
        }

        internal static void PreviewFireFoxClean(bool cache, bool cookies,
            bool searchHistory)
        {
            if (Directory.Exists(FirefoxRoaming))
            {
                foreach (string profile in Directory.EnumerateDirectories(FirefoxRoaming))
                {
                    if (cookies) PreviewAndMeasure(Path.Combine(profile, "cookies.sqlite"));
                    if (searchHistory) PreviewAndMeasure(Path.Combine(profile, "places.sqlite"));
                    if (cache) PreviewAndMeasure(Path.Combine(profile, "shader-cache"));
                }
            }
            if (cache && Directory.Exists(FirefoxLocal))
            {
                foreach (string profile in Directory.EnumerateDirectories(FirefoxLocal))
                    PreviewAndMeasure(Path.Combine(profile, "cache2"));
            }
        }

        static void PreviewChromium(string userDataFolder, string[] sessions,
            string[] cookies, string[] history, string passwords,
            bool cache, bool wantCookies, bool searchHistory,
            bool session, bool wantPasswords)
        {
            if (cache)
                PreviewAndMeasure(ChromiumCacheDirs
                    .Select(dir => Path.Combine(userDataFolder, dir)));
            if (session) PreviewAndMeasure(sessions);
            if (wantCookies) PreviewAndMeasure(cookies);
            if (searchHistory) PreviewAndMeasure(history);
            if (wantPasswords) PreviewAndMeasure(passwords);
        }

        internal static void PreviewChromeClean(bool cache, bool cookies,
            bool searchHistory, bool session, bool passwords)
        {
            PreviewChromium(ChromeFolder, ChromeSessions, ChromeCookies,
                ChromeHistory, ChromePasswords,
                cache, cookies, searchHistory, session, passwords);
        }

        internal static void PreviewBraveClean(bool cache, bool cookies,
            bool searchHistory, bool session, bool passwords)
        {
            PreviewChromium(BraveFolder, BraveSessions, BraveCookies,
                BraveHistory, BravePasswords,
                cache, cookies, searchHistory, session, passwords);
        }
    }
}
