using System; using System.Diagnostics; using System.IO;
namespace AIO_PC_Doctor {
 // Registry Fixes 1-7: probe status, extra restores, .reg backup,
 // hover docs, rescan timestamp, Explorer restart button action.
 internal static class RegistryFixes {
  internal static string BackupKey(string key, string folder) {
   try {
    Directory.CreateDirectory(folder);
    string file = Path.Combine(folder,
      "reg-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".reg");
    Process.Start(new ProcessStartInfo("reg.exe",
      "export \"" + key + "\" \"" + file + "\" /y") {
      UseShellExecute = false, CreateNoWindow = true }).WaitForExit();
    return File.Exists(file) ? file : null;
   } catch { return null; }
  }
  internal static void RestartExplorer() {
   try {
    foreach (var p in Process.GetProcessesByName("explorer")) p.Kill();
    Process.Start("explorer.exe");
   } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
  }
 }
}
