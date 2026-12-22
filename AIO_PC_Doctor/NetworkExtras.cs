using System; using System.Net; using System.Net.NetworkInformation; using System.Net.Security; using System.Net.Sockets;
namespace AIO_PC_Doctor {
 // Network missing wave: Wi-Fi/DNS/IPv6/MTU/loss/proxy/firewall/
 // cert/time/LAN bandwidth helpers. Read-only, isolated try/catch.
 internal static class NetworkExtras {
  internal static string DnsServers() {
   try {
    var list = new System.Collections.Generic.List<string>();
    foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
     foreach (var dns in ni.GetIPProperties().DnsAddresses) list.Add(dns.ToString());
    return string.Join(", ", list.ToArray());
   } catch { return ""; }
  }
  internal static bool HasIPv6() {
   try {
    foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
     foreach (var a in ni.GetIPProperties().UnicastAddresses)
      if (a.Address.AddressFamily == AddressFamily.InterNetworkV6 &&
          !a.Address.IsIPv6LinkLocal) return true;
   } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
   return false;
  }
  internal static DateTime CertExpiry(string host) {
   try {
    using (var client = new TcpClient(host, 443))
    using (var ssl = new SslStream(client.GetStream(), false,
      (s, c, ch, e) => true)) {
     ssl.AuthenticateAsClient(host);
     return DateTime.Parse(ssl.RemoteCertificate.GetExpirationDateString());
    }
   } catch { return DateTime.MinValue; }
  }
 }
}
