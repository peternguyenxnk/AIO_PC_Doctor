using System; using System.Drawing; using System.IO; using System.Net;
namespace AIO_PC_Doctor {
 // Item 7: official app icons. Fetches the vendor site favicon at
 // runtime, caches under %AppData%, letter fallback offline.
 // No trademark icons are bundled in the repo.
 internal static class AppIconCache {
  internal static Image Get(string domain, string letter) {
   try {
    string dir = Path.Combine(Environment.GetFolderPath(
      Environment.SpecialFolder.ApplicationData), "AIO_PC_Doctor", "icons");
    Directory.CreateDirectory(dir);
    string file = Path.Combine(dir, domain.Replace('.', '_') + ".ico");
    if (!File.Exists(file)) {
     using (var wc = new WebClient())
      wc.DownloadFile("https://www.google.com/s2/favicons?domain=" + domain + "&sz=64", file);
    }
    using (var fs = File.OpenRead(file)) return Image.FromStream(fs);
   } catch { return Letter(letter); }
  }
  static Image Letter(string letter) {
   var bmp = new Bitmap(32, 32);
   using (var g = Graphics.FromImage(bmp)) {
    g.Clear(Color.FromArgb(63, 98, 126));
    using (var f = new Font("Segoe UI", 14, FontStyle.Bold))
     g.DrawString(string.IsNullOrEmpty(letter) ? "?" : letter.Substring(0,1).ToUpper(),
       f, Brushes.White, 6, 4);
   }
   return bmp;
  }
 }
}
