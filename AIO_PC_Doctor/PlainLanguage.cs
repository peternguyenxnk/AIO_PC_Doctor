using System.Collections.Generic;
namespace AIO_PC_Doctor {
 // Phase B6: plain-language glossary EN/VI.
 internal static class PlainLanguage {
  internal static readonly Dictionary<string,string[]> Terms =
   new Dictionary<string,string[]> {
    {"SMART", new[]{"Disk health self-test","Tự kiểm tra sức khỏe ổ đĩa"}},
    {"DNS", new[]{"Translates names to IP addresses","Dịch tên thành địa chỉ IP"}},
    {"Gateway", new[]{"Router to other networks","Bộ định tuyến tới mạng khác"}},
    {"BitLocker", new[]{"Disk encryption","Mã hóa ổ đĩa"}},
    {"Restore point", new[]{"Snapshot to undo changes","Ảnh chụp để hoàn tác thay đổi"}},
   };
 }
}
