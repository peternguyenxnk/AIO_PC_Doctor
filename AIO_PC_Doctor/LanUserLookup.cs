using System;
namespace AIO_PC_Doctor {
 // Isolated authorized LAN user lookup. Separate module: failure
 // here cannot affect other features (all calls try/catch, returns
 // null). Credentials passed in, never stored. WMI Win32_ComputerSystem
 // UserName per Microsoft documentation.
 internal static class LanUserLookup {
  internal static bool ValidInput(string ip, string user) {
   System.Net.IPAddress addr;
   return System.Net.IPAddress.TryParse(ip ?? "", out addr) &&
     !string.IsNullOrWhiteSpace(user);
  }
  internal static string QueryUser(string ip, string user, string password) {
   try {
    if (!ValidInput(ip, user)) return null;
    var options = new System.Management.ConnectionOptions {
     Username = user, Password = password, Timeout = TimeSpan.FromSeconds(5) };
    var scope = new System.Management.ManagementScope(
     "\\\\" + ip + "\\root\\cimv2", options);
    scope.Connect();
    using (var searcher = new System.Management.ManagementObjectSearcher(
      scope, new System.Management.ObjectQuery(
        "SELECT UserName FROM Win32_ComputerSystem"))) {
     foreach (System.Management.ManagementObject mo in searcher.Get()) {
      object v = mo["UserName"];
      return v == null ? null : v.ToString();
     }
    }
   } catch { return null; }
   return null;
  }
 }
}
