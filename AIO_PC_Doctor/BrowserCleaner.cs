using System; using System.Collections.Generic; using System.IO;
namespace AIO_PC_Doctor {
 // Browser cache/history clearing. Preview sizes first, confirm,
 // close-browser warning in UI. Paths per vendor documentation.
 internal static class BrowserCleaner {
  internal static Dictionary<string,string> CachePaths() {
   string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
   return new Dictionary<string,string> {
    {"Chrome", Path.Combine(local, @"Google\Chrome\User Data\Default\Cache")},
    {"Edge", Path.Combine(local, @"Microsoft\Edge\User Data\Default\Cache")},
    {"Brave", Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data\Default\Cache")},
    {"Firefox", Path.Combine(roaming, @"Mozilla\Firefox\Profiles")},
    {"Opera", Path.Combine(roaming, @"Opera Software\Opera Stable\Cache")},
   };
  }
  internal static long SizeBytes(string path) {
   try {
    long total = 0;
    if (!Directory.Exists(path)) return 0;
    foreach (var f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
     try { total += new FileInfo(f).Length; } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
    return total;
   } catch { return 0; }
  }
 }
}
