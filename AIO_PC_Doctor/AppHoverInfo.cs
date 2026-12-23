using System.Collections.Generic;
namespace AIO_PC_Doctor {
 // Hover info for App Installer: plain description + official site.
 // Tooltip text = description + official URL; click opens site in
 // UI wiring. EN/VI/zh-Hans descriptions.
 internal static class AppHoverInfo {
  internal sealed class Info { public string En; public string Vi; public string Zh; public string Url; }
  internal static readonly Dictionary<string,Info> Catalog =
   new Dictionary<string,Info> {
    {"7-zip", new Info{En="Free file archiver (zip/7z/rar).",Vi="Nén/giải nén miễn phí (zip/7z/rar).",Zh="免费文件压缩工具（zip/7z/rar）。",Url="https://www.7-zip.org"}},
    {"PeaZip", new Info{En="Free archiver with encryption.",Vi="Nén file miễn phí có mã hóa.",Zh="带加密的免费压缩工具。",Url="https://peazip.github.io"}},
    {"WinRAR", new Info{En="Popular archiver, RAR format.",Vi="Nén file phổ biến, định dạng RAR.",Zh="流行的 RAR 压缩工具。",Url="https://www.win-rar.com"}},
    {"LibreOffice", new Info{En="Free office suite.",Vi="Bộ văn phòng miễn phí.",Zh="免费办公套件。",Url="https://www.libreoffice.org"}},
    {"Adobe Reader", new Info{En="PDF reader by Adobe.",Vi="Đọc PDF của Adobe.",Zh="Adobe PDF 阅读器。",Url="https://www.adobe.com/acrobat/pdf-reader.html"}},
    {"Mozilla Firefox", new Info{En="Web browser by Mozilla.",Vi="Trình duyệt web Mozilla.",Zh="Mozilla 网络浏览器。",Url="https://www.mozilla.org/firefox"}},
    {"Google Chrome", new Info{En="Web browser by Google.",Vi="Trình duyệt web Google.",Zh="Google 网络浏览器。",Url="https://www.google.com/chrome"}},
    {"Microsoft Edge", new Info{En="Web browser by Microsoft.",Vi="Trình duyệt web Microsoft.",Zh="Microsoft 网络浏览器。",Url="https://www.microsoft.com/edge"}},
    {"Brave", new Info{En="Privacy browser with ad block.",Vi="Trình duyệt riêng tư chặn quảng cáo.",Zh="带广告拦截的隐私浏览器。",Url="https://brave.com"}},
    {"Discord", new Info{En="Chat and voice for communities.",Vi="Chat và thoại cộng đồng.",Zh="社区聊天与语音。",Url="https://discord.com"}},
    {"Telegram", new Info{En="Messaging app.",Vi="Ứng dụng nhắn tin.",Zh="即时通讯应用。",Url="https://telegram.org"}},
    {"TeamViewer", new Info{En="Remote support tool.",Vi="Công cụ hỗ trợ từ xa.",Zh="远程支持工具。",Url="https://www.teamviewer.com"}},
    {"VirtualBox", new Info{En="Virtual machines by Oracle.",Vi="Máy ảo của Oracle.",Zh="Oracle 虚拟机。",Url="https://www.virtualbox.org"}},
    {"Rufus", new Info{En="Create bootable USB drives.",Vi="Tạo USB khởi động.",Zh="制作可启动 USB。",Url="https://rufus.ie"}},
    {"Everything", new Info{En="Instant file search.",Vi="Tìm file tức thì.",Zh="即时文件搜索。",Url="https://www.voidtools.com"}},
    {"OpenShell", new Info{En="Start menu replacement.",Vi="Thay thế menu Start.",Zh="开始菜单替代工具。",Url="https://open-shell.github.io/Open-Shell-Menu"}},
    {"SumatraPDF", new Info{En="Lightweight PDF reader.",Vi="Đọc PDF nhẹ.",Zh="轻量 PDF 阅读器。",Url="https://www.sumatrapdfreader.org"}},
    {"Foxit PDF Reader", new Info{En="PDF reader by Foxit.",Vi="Đọc PDF Foxit.",Zh="Foxit PDF 阅读器。",Url="https://www.foxit.com/pdf-reader"}},
    {"DirectX", new Info{En="Microsoft graphics runtime.",Vi="Thư viện đồ họa Microsoft.",Zh="Microsoft 图形运行时。",Url="https://www.microsoft.com/download"}},
    {"F.lux", new Info{En="Screen color temperature.",Vi="Nhiệt độ màu màn hình.",Zh="屏幕色温调节。",Url="https://justgetflux.com"}},
    {"WinCDEmu", new Info{En="Mount ISO images.",Vi="Gắn ảnh ISO.",Zh="挂载 ISO 镜像。",Url="https://wincdemu.sysprogs.org"}},
    {"Revo Uninstaller", new Info{En="Thorough uninstaller.",Vi="Gỡ cài đặt triệt để.",Zh="彻底卸载工具。",Url="https://www.revouninstaller.com"}},
    {"DDU", new Info{En="Display driver uninstaller.",Vi="Gỡ driver hiển thị.",Zh="显示驱动卸载工具。",Url="https://www.wagnardsoft.com"}},
    {"Malwarebytes", new Info{En="Anti-malware scanner.",Vi="Quét phần mềm độc hại.",Zh="反恶意软件扫描。",Url="https://www.malwarebytes.com"}},
    {"Balena Etcher", new Info{En="Flash OS images to USB.",Vi="Ghi ảnh hệ điều hành USB.",Zh="将系统镜像写入 USB。",Url="https://etcher.balena.io"}},
    {"TCP Optimizer", new Info{En="Network tuning tool.",Vi="Tinh chỉnh mạng.",Zh="网络调优工具。",Url="https://www.speedguide.net"}},
    {"Chromium", new Info{En="Open-source browser base.",Vi="Nền trình duyệt mã mở.",Zh="开源浏览器基础。",Url="https://www.chromium.org"}},
    {"Vivaldi", new Info{En="Customizable browser.",Vi="Trình duyệt tùy biến.",Zh="可定制的浏览器。",Url="https://vivaldi.com"}},
    {"UniKey", new Info{En="Vietnamese input method.",Vi="Bộ gõ tiếng Việt.",Zh="越南语输入法。",Url="https://www.unikey.org"}},
   };
  internal static string Tooltip(string appName, bool vietnamese) {
   return Tooltip(appName);
  }
  // Language resolved at call/display time (EN/VI/zh-Hans).
  internal static string Tooltip(string appName) {
   Info info;
   if (!Catalog.TryGetValue(appName ?? "", out info)) return appName;
   LanguageCode lang = OptionsHelper.CurrentOptions != null
       ? OptionsHelper.CurrentOptions.LanguageCode : LanguageCode.EN;
   string desc = lang == LanguageCode.VN ? info.Vi
       : lang == LanguageCode.CN && !string.IsNullOrEmpty(info.Zh) ? info.Zh
       : info.En;
   return desc + "\n" + info.Url;
  }
 }
}
