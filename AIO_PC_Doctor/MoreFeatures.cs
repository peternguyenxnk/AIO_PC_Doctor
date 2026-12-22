using System; using System.Diagnostics;
namespace AIO_PC_Doctor {
 // More-features wave, grouped: Hardware (driver/disk/battery/
 // display), Maintenance (startup/printer/audio/energy/font),
 // Security (account), Recovery (backup verify), System (update).
 // Enhances existing panels, no duplicate feature. Read-only first.
 internal static class MoreFeatures {
  internal static string RunCapture(string exe, string args) {
   try {
    var psi = new ProcessStartInfo(exe, args) {
     UseShellExecute = false, RedirectStandardOutput = true,
     CreateNoWindow = true };
    using (var p = Process.Start(psi)) {
     string outText = p.StandardOutput.ReadToEnd();
     p.WaitForExit(15000);
     return outText;
    }
   } catch (Exception ex) { return ex.Message; }
  }
  internal static string BatteryReport() {
   return RunCapture("powercfg.exe", "/batteryreport /output \"%TEMP%\\battery.html\"");
  }
  internal static string EnergySleepBlockers() {
   return RunCapture("powercfg.exe", "/requests");
  }
 }
}
