using System; using System.Collections.Generic; using System.IO;
namespace AIO_PC_Doctor {
 // Phase C8/C10/C11 + B5: fleet list import, CLI JSON shape,
 // YAML playbook parse-only, new-PC wizard steps.
 // Safeguards: no remote execution here; WinRM run stays behind
 // explicit credentials + per-host confirm in UI wiring.
 internal static class FleetAndCli {
  internal static List<string> ImportFleet(string path) {
   var list = new List<string>();
   if (!File.Exists(path)) return list;
   foreach (var line in File.ReadAllLines(path)) {
    var t = line.Trim();
    if (t.Length > 0 && !t.StartsWith("#")) list.Add(t);
   }
   return list;
  }
  internal static string CheckJson(string name, bool pass, string detail) {
   return "{\"check\":\"" + name + "\",\"pass\":" + (pass ? "true" : "false") +
     ",\"detail\":\"" + (detail ?? "").Replace("\"", "'") + "\"}";
  }
  internal static string[] ParseYamlPlaybook(string path) {
   // Parse-only: returns lines; change steps require signed verify.
   return File.Exists(path) ? File.ReadAllLines(path) : new string[0];
  }
  internal static readonly string[] NewPcSteps = {
   "Windows Update", "Drivers", "Essential apps", "Hardening (CIS L1)",
   "Restore point", "Quick Report" };
 }
}
