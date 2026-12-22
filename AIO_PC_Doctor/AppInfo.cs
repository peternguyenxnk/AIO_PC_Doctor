using System.Collections.Generic;
namespace AIO_PC_Doctor {
 // Hover info for App Installer: plain description + official site.
 // Tooltip text = description + official URL; click opens site in
 // UI wiring. EN/VI descriptions, zh fallback EN until translated.
 internal static class AppInfo {
  internal sealed class Info { public string En; public string Vi; public string Url; }
  internal static readonly Dictionary<string,Info> Catalog =
   new Dictionary<string,Info> {
    {"7-zip", new Info{En="Free file archiver (zip/7z/rar).",Vi="Nén/giải nén miễn phí (zip/7z/rar).",Url="https://www.7-zip.org"}},
    {"PeaZip", new Info{En="Free archiver with encryption.",Vi="Nén file miễn phí có mã hóa.",Url="https://peazip.github.io"}},
    {"WinRAR", new Info{En="Popular archiver, RAR format.",Vi="Nén file phổ biến, định dạng RAR.",Url="https://www.win-rar.com"}},
    {"LibreOffice", new Info{En="Free office suite.",Vi="Bộ văn phòng miễn phí.",Url="https://www.libreoffice.org"}},
    {"Adobe Reader", new Info{En="PDF reader by Adobe.",Vi="Đọc PDF của Adobe.",Url="https://www.adobe.com/acrobat/pdf-reader.html"}},
    {"Mozilla Firefox", new Info{En="Web browser by Mozilla.",Vi="Trình duyệt web Mozilla.",Url="https://www.mozilla.org/firefox"}},
    {"Google Chrome", new Info{En="Web browser by Google.",Vi="Trình duyệt web Google.",Url="https://www.google.com/chrome"}},
    {"Microsoft Edge", new Info{En="Web browser by Microsoft.",Vi="Trình duyệt web Microsoft.",Url="https://www.microsoft.com/edge"}},
    {"Brave", new Info{En="Privacy browser with ad block.",Vi="Trình duyệt riêng tư chặn quảng cáo.",Url="https://brave.com"}},
    {"Discord", new Info{En="Chat and voice for communities.",Vi="Chat và thoại cộng đồng.",Url="https://discord.com"}},
    {"Telegram", new Info{En="Messaging app.",Vi="Ứng dụng nhắn tin.",Url="https://telegram.org"}},
    {"TeamViewer", new Info{En="Remote support tool.",Vi="Công cụ hỗ trợ từ xa.",Url="https://www.teamviewer.com"}},
    {"VirtualBox", new Info{En="Virtual machines by Oracle.",Vi="Máy ảo của Oracle.",Url="https://www.virtualbox.org"}},
    {"Rufus", new Info{En="Create bootable USB drives.",Vi="Tạo USB khởi động.",Url="https://rufus.ie"}},
    {"Everything", new Info{En="Instant file search.",Vi="Tìm file tức thì.",Url="https://www.voidtools.com"}},
   };
  internal static string Tooltip(string appName, bool vietnamese) {
   Info info;
   if (!Catalog.TryGetValue(appName ?? "", out info)) return appName;
   return (vietnamese ? info.Vi : info.En) + "\n" + info.Url;
  }
 }
}
