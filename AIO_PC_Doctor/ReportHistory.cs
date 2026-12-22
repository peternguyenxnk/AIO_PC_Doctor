using System; using System.IO;
namespace AIO_PC_Doctor {
 // Item 14: report history + score trend. Appends one line per
 // quick report: timestamp,score,pass,warn,crit. Read back for trend.
 internal static class ReportHistory {
  static string FilePath { get { return Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "AIO_PC_Doctor", "report-history.csv"); } }
  internal static void Append(int score, int pass, int warn, int crit) {
   try {
    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
    File.AppendAllText(FilePath, string.Format("{0:yyyy-MM-dd HH:mm},{1},{2},{3},{4}\n",
      DateTime.Now, score, pass, warn, crit));
   } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
  }
  internal static string[] ReadAll() {
   try { return File.Exists(FilePath) ? File.ReadAllLines(FilePath) : new string[0]; }
   catch { return new string[0]; }
  }
 }
}
