using System; using System.Collections.Generic; using System.IO; using System.Net; using System.Net.Sockets;
namespace AIO_PC_Doctor {
 // LAN 5-7: Wake-on-LAN, inventory export, new-device alert.
 internal static class LanExtras {
  internal static void WakeOnLan(string mac) {
   var bytes = new List<byte>();
   for (int i = 0; i < 6; i++) bytes.Add(0xFF);
   var parts = mac.Replace('-', ':').Split(':');
   if (parts.Length != 6) return;
   for (int r = 0; r < 16; r++)
    foreach (var p in parts) bytes.Add(Convert.ToByte(p, 16));
   using (var udp = new UdpClient()) {
    udp.EnableBroadcast = true;
    udp.Send(bytes.ToArray(), bytes.Count, new IPEndPoint(IPAddress.Broadcast, 9));
   }
  }
  internal static void ExportInventory(string path, IEnumerable<string> rows) {
   File.WriteAllLines(path, rows);
  }
  internal static List<string> NewDevices(IEnumerable<string> known, IEnumerable<string> seen) {
   var k = new HashSet<string>(known); var fresh = new List<string>();
   foreach (var s in seen) if (!k.Contains(s)) fresh.Add(s);
   return fresh;
  }
 }
}
