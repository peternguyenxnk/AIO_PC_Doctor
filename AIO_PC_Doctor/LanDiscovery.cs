using System; using System.Collections.Generic; using System.Net; using System.Net.NetworkInformation; using System.Threading.Tasks;
namespace AIO_PC_Doctor {
 // LAN 1-3: discovery + common-port scan. Authorized networks only,
 // rate-limited, common ports default. Traffic of other machines is
 // NOT visible on switched LAN (documented limit).
 internal static class LanDiscovery {
  internal static readonly int[] CommonPorts = {22,53,80,135,139,443,445,3389,5900,5985,8080};
  internal static async Task<List<string>> ScanSubnetAsync(string prefix) {
   var found = new List<string>();
   for (int i = 1; i <= 254; i++) {
    string ip = prefix + i;
    using (var ping = new Ping()) {
     try {
      var reply = await ping.SendPingAsync(ip, 300);
      if (reply.Status == IPStatus.Success) {
       string host = "";
       try { host = Dns.GetHostEntry(ip).HostName; } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
       found.Add(ip + " " + host + " " + reply.RoundtripTime + "ms");
      }
     } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
    }
   }
   return found;
  }
  internal static bool PortOpen(string ip, int port, int timeoutMs) {
   try {
    using (var client = new System.Net.Sockets.TcpClient()) {
     var task = client.ConnectAsync(ip, port);
     return task.Wait(timeoutMs) && client.Connected;
    }
   } catch { return false; }
  }
 }
}
