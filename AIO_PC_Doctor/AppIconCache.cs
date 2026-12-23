using System; using System.Drawing; using System.IO; using System.Net;
namespace AIO_PC_Doctor {
 // Item 7: official app icons. Fetches the vendor site favicon at
 // runtime, caches under %AppData%, letter fallback offline.
 // No trademark icons are bundled in the repo.
 internal static class AppIconCache {
  internal static string DomainFor(string appName) {
   switch ((appName ?? "").Trim().ToLowerInvariant()) {
    case "7-zip": return "7-zip.org"; case "peazip": return "peazip.github.io";
    case "winrar": return "win-rar.com"; case "libreoffice": return "libreoffice.org";
    case "adobe reader": return "adobe.com"; case "sumatrapdf": return "sumatrapdfreader.org";
    case "everything": return "voidtools.com"; case "rufus": return "rufus.ie";
    case "malwarebytes": return "malwarebytes.com"; case "virtualbox": return "virtualbox.org";
    case "mozilla firefox": case "mozilla firefox esr": return "mozilla.org";
    case "google chrome": return "google.com"; case "microsoft edge": return "microsoft.com";
    case "brave": return "brave.com"; case "opera": return "opera.com";
    case "discord": return "discord.com"; case "signal": return "signal.org";
    case "telegram": return "telegram.org"; case "viber": return "viber.com";
    case "teamviewer": return "teamviewer.com"; case "rustdesk": return "rustdesk.com";
    case "openshell": return "open-shell.github.io";
    case "foxit pdf reader": return "foxit.com";
    case "directx": case "visual c++ redist": return "microsoft.com";
    case "f.lux": return "justgetflux.com";
    case "wincdemu": return "wincdemu.sysprogs.org";
    case "revo uninstaller": return "revouninstaller.com";
    case "ddu": return "wagnardsoft.com";
    case "balena etcher": return "etcher.balena.io";
    case "tcp optimizer": return "speedguide.net";
    case "chromium": return "chromium.org";
    case "vivaldi": return "vivaldi.com";
    case "tor browser": return "torproject.org";
    case "unikey": return "unikey.org";
    case "anydesk": return "anydesk.com";
    case "mozilla thunderbird": return "thunderbird.net";
    case "evernote": return "evernote.com";
    case "visual studio": return "microsoft.com";
    case "vs codium": return "vscodium.com";
    case "steam": return "steampowered.com";
    case "github desktop": return "github.com";
    case "vs code": return "microsoft.com";
    case "battle.net": return "battle.net";
    case "sublime merge": return "sublimetext.com";
    case "ubisoft connect": return "ubisoft.com";
    case "android studio": return "developer.android.com";
    case "winscp": return "winscp.net";
    case "ea app": return "ea.com";
    case "eclipse": return "eclipse.org";
    case "postman": return "postman.com";
    case "python 3": return "python.org";
    case "epic games": return "epicgames.com";
    case "nodejs": return "nodejs.org";
    case "python 2": return "python.org";
    case "xampp": return "apachefriends.org";
    case "wireshark": return "wireshark.org";
    case "java 8 jdk": return "oracle.com";
    case "putty": return "putty.org";
    case "notepad++": return "notepad-plus-plus.org";
    case "session": return "getsession.org";
    case "sublime text": return "sublimetext.com";
    case "freetube": return "freetubeapp.io";
    case "zoom": return "zoom.us";
    case "microsoft teams": return "microsoft.com";
    case "onedrive": return "microsoft.com";
    case "qbittorrent": return "qbittorrent.org";
    case "motrix": return "motrix.app";
    case "deluge": return "deluge-torrent.org";
    case "megasync": return "mega" + ".nz";
    case "qview": return "github.com";
    case "foobar2000": return "foobar2000.org";
    case "vlc media player": return "videolan.org";
    case "potplayer": return "potplayer.tv";
    case "gimp": return "gimp.org";
    case "gyazo": return "gyazo.com";
    case "lightshot": return "app.prntscr.com";
    case "apple itunes": return "apple.com";
    case "spotify": return "spotify.com";
    case "bs.player": return "bsplayer.com";
    case "mp3 tag": return "mp3tag.de";
    case "audacity": return "audacityteam.org";
    case "blender": return "blender.org";
    case "obs studio": return "obsproject.com";
    case "sharex": return "getsharex.com";
    case "winamp": return "winamp.com";
    case "k-lite codec pack": return "codecguide.com";
    case "evkey": case "evkey for mac": return "evkeyvn.com";
    case "microsoft pinyin": case "macos pinyin": return "microsoft.com";
    case "rime weasel": case "rime squirrel": return "rime.im";
    case "ultraviewer": return "ultraviewer.net";
    case "everything (voidtools)": return "voidtools.com";
    case "cpu-z": return "cpuid.com"; case "hwinfo": return "hwinfo.com";
    case "eset online scanner": return "eset.com";
    case "macrium reflect": return "macrium.com";
    case "unikey on mac (built-in)": return "unikey.org";
    case "7-zip for mac": return "7-zip.org";
    default: return null;
   }
  }
  internal static Image GetFor(string appName) {
   string domain = DomainFor(appName);
   return domain == null ? Letter(appName) : Get(domain, appName);
  }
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
    using (var fs = File.OpenRead(file)) { using (var src = Image.FromStream(fs)) { return new Bitmap(src, new Size(32, 32)); } }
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
