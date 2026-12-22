using System; using System.IO;
namespace AIO_PC_Doctor {
 // Phase C9: baseline profile export/import as plain text key=value.
 // Import only parses; applying stays behind existing confirmations.
 internal static class BaselineProfile {
  internal static void Export(string path, string[] lines) {
   File.WriteAllLines(path, lines ?? new string[0]);
  }
  internal static string[] Import(string path) {
   return File.Exists(path) ? File.ReadAllLines(path) : new string[0];
  }
 }
}
