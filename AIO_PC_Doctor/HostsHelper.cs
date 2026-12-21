using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AIO_PC_Doctor
{
    // Reads and edits the Windows hosts file. Every write goes to a
    // temporary file in the same folder and is swapped in atomically,
    // so a crash mid-write cannot leave a truncated hosts file.
    internal static class HostsHelper
    {
        internal static string NewLine = Environment.NewLine;
        internal static readonly string HostsFile =
            CleanHelper.System32Folder + @"\drivers\etc\hosts";

        // Timestamped backup beside the hosts file. Returns the backup
        // path, or null when there was nothing to back up. Throws when
        // the backup cannot be written, so callers must not overwrite
        // hosts without one.
        internal static string BackupHosts()
        {
            if (!File.Exists(HostsFile)) return null;
            string backup = HostsFile + ".backup-" + DateTime.Now.ToString(
                "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            File.Copy(HostsFile, backup, false);
            return backup;
        }

        // Restores the bundled default hosts content after a backup.
        // Returns the backup path (null = no prior file).
        internal static string RestoreDefaultHosts()
        {
            string backup = BackupHosts();
            WriteAtomically(Properties.Resources.hosts);
            return backup;
        }

        internal static string[] ReadHosts()
        {
            return ReadHostsFast().Split(Environment.NewLine.ToCharArray());
        }

        internal static string ReadHostsFast()
        {
            try
            {
                return File.Exists(HostsFile) ? File.ReadAllText(HostsFile) : string.Empty;
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadHostsFast", ex.Message, ex.StackTrace);
                return string.Empty;
            }
        }

        internal static void LocateHosts()
        {
            Utilities.FindFile(HostsFile);
        }

        internal static void SaveHosts(string[] lines)
        {
            try
            {
                string[] cleaned = (lines ?? new string[0])
                    .Select(line => string.IsNullOrEmpty(line) ||
                                    line.StartsWith("#", StringComparison.Ordinal)
                        ? line ?? string.Empty
                        : SanitizeEntry(line))
                    .ToArray();
                WriteLines(cleaned);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.SaveHosts", ex.Message, ex.StackTrace);
                ShowDnsCacheMessage(Constants.APP_NAME);
            }
        }

        internal static List<string> GetHostsEntries()
        {
            List<string> entries = new List<string>();
            foreach (string line in ReadHosts())
            {
                if (!string.IsNullOrEmpty(line) &&
                    !line.StartsWith("#", StringComparison.Ordinal))
                    entries.Add(line.Replace(" ", " : "));
            }
            return entries;
        }

        internal static void AddEntry(string entry)
        {
            try
            {
                string current = File.Exists(HostsFile)
                    ? File.ReadAllText(HostsFile) : string.Empty;
                WriteText(current + NewLine + entry);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.AddEntry", ex.Message, ex.StackTrace);
                ShowDnsCacheMessage("DNS Cache is running");
            }
        }

        internal static void RemoveEntry(string entry)
        {
            try
            {
                WriteLines(File.ReadAllLines(HostsFile)
                    .Where(line => !string.Equals(line, entry, StringComparison.Ordinal)));
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveEntry", ex.Message, ex.StackTrace);
                ShowDnsCacheMessage("DNS Cache is running");
            }
        }

        // Removes one host name wherever it appears, keeping other
        // names that share the same line (and any trailing comment).
        internal static void RemoveEntryFromTemplate(string domain)
        {
            try
            {
                string wanted = NormalizeHostName(domain);
                if (wanted.Length == 0) return;

                List<string> kept = new List<string>();
                foreach (string line in File.ReadAllLines(HostsFile))
                {
                    string updated = WithoutHostName(line, wanted);
                    if (updated != null) kept.Add(updated);
                }
                WriteLines(kept);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveEntryFromTemplate",
                    ex.Message, ex.StackTrace);
            }
        }

        internal static void RemoveAllEntries(List<string> collection)
        {
            try
            {
                if (collection == null || collection.Count == 0) return;
                HashSet<string> unwanted = new HashSet<string>(collection, StringComparer.Ordinal);
                WriteLines(File.ReadAllLines(HostsFile)
                    .Where(line => !unwanted.Contains(line)));
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveAllEntries", ex.Message, ex.StackTrace);
                ShowDnsCacheMessage("DNS Cache is running");
            }
        }

        static void ShowDnsCacheMessage(string title)
        {
            FluentMessageBox.Show(
                OptionsHelper.TranslationList("dnsCacheM").ToString(),
                title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        static string NormalizeHostName(string hostName)
        {
            return string.IsNullOrWhiteSpace(hostName)
                ? string.Empty : hostName.Trim().TrimEnd('.');
        }

        // Returns the line without the given host name, the original
        // line when it does not mention it, or null to drop the line.
        static string WithoutHostName(string line, string domain)
        {
            if (string.IsNullOrWhiteSpace(line) ||
                line.TrimStart().StartsWith("#", StringComparison.Ordinal))
                return line;

            int commentAt = line.IndexOf('#');
            string mapping = commentAt >= 0 ? line.Substring(0, commentAt) : line;
            string comment = commentAt >= 0 ? line.Substring(commentAt) : string.Empty;

            string[] tokens = mapping.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2) return line;

            List<string> names = new List<string>();
            bool removed = false;
            for (int i = 1; i < tokens.Length; i++)
            {
                if (string.Equals(NormalizeHostName(tokens[i]), domain,
                        StringComparison.OrdinalIgnoreCase))
                    removed = true;
                else
                    names.Add(tokens[i]);
            }
            if (!removed) return line;
            if (names.Count == 0) return null;

            string updated = tokens[0] + " " + string.Join(" ", names.ToArray());
            return comment.Length == 0 ? updated : updated + " " + comment;
        }

        internal static string SanitizeEntry(string entry)
        {
            // Collapse runs of whitespace to a single space.
            return Regex.Replace(entry ?? string.Empty, @"\s{2,}", " ");
        }

        internal static bool GetReadOnly()
        {
            try { return new FileInfo(HostsFile).IsReadOnly; }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadOnly", ex.Message, ex.StackTrace);
                return false;
            }
        }

        internal static void ReadOnly(bool enable)
        {
            try { new FileInfo(HostsFile).IsReadOnly = enable; }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadOnly", ex.Message, ex.StackTrace);
            }
        }

        static void WriteLines(IEnumerable<string> lines)
        {
            string[] values = lines == null ? new string[0] : lines.ToArray();
            WriteText(values.Length == 0
                ? string.Empty
                : string.Join(Environment.NewLine, values) + Environment.NewLine);
        }

        static void WriteText(string content)
        {
            WriteAtomically(new UTF8Encoding(false).GetBytes(content ?? string.Empty));
        }

        static void WriteAtomically(byte[] contents)
        {
            string directory = Path.GetDirectoryName(HostsFile);
            string temporary = Path.Combine(directory,
                ".hosts." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(contents, 0, contents.Length);
                    stream.Flush(true);
                }
                if (File.Exists(HostsFile)) File.Replace(temporary, HostsFile, null);
                else File.Move(temporary, HostsFile);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
