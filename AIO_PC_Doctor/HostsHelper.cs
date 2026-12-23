using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    internal static class HostsHelper {
        internal static string NewLine = Environment.NewLine;
        internal static readonly string HostsFile = CleanHelper.System32Folder + "\\drivers\\etc\\hosts";

        /// <summary>Timestamped backup of the current hosts file beside it.
        /// Returns the backup path, or null when there was nothing to back
        /// up. Throws when the backup cannot be written, so callers must not
        /// overwrite hosts without a backup.</summary>
        internal static string BackupHosts()
        {
            if (!File.Exists(HostsFile)) return null;
            string backup = HostsFile + ".backup-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            File.Copy(HostsFile, backup, false);
            return backup;
        }

        /// <summary>Restores the default hosts content after writing a
        /// timestamped backup. Returns the backup path (null = no prior
        /// file). Throws on failure; the caller reports honestly.</summary>
        internal static string RestoreDefaultHosts()
        {
            string backup = BackupHosts();
            WriteHostsAtomically(Properties.Resources.hosts);
            return backup;
        }

        internal static string[] ReadHosts()
        {
            StringBuilder sb = new StringBuilder();

            try
            {
                using (StreamReader sr = File.OpenText(HostsFile))
                {
                    sb.Append(sr.ReadToEnd());
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadHosts", ex.Message, ex.StackTrace);
            }

            return sb.ToString().Split(Environment.NewLine.ToCharArray());
            //return File.ReadAllLines(HostsFile);
        }

        internal static string ReadHostsFast()
        {
            StringBuilder sb = new StringBuilder();

            try
            {
                using (StreamReader sr = File.OpenText(HostsFile))
                {
                    sb.Append(sr.ReadToEnd());
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadHostsFast", ex.Message, ex.StackTrace);
            }

            return sb.ToString();
        }

        internal static void LocateHosts()
        {
            Utilities.FindFile(HostsFile);
        }

        internal static void SaveHosts(string[] lines)
        {
            try
            {
                string[] sanitized = (lines ?? new string[0])
                    .Select(line => string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal) ? line ?? string.Empty : SanitizeEntry(line))
                    .ToArray();
                WriteHostsLinesAtomically(sanitized);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.SaveHosts", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(OptionsHelper.TranslationList("dnsCacheM").ToString(), Constants.APP_NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        internal static List<string> GetHostsEntries()
        {
            List<string> entries = new List<string>();

            //string[] lines = File.ReadAllLines(HostsFile);
            string[] lines = ReadHosts();

            foreach (string line in lines)
            {
                string disabled = DisabledEntryText(line);
                if (disabled != null)
                {
                    // Toggled-off entries stay visible/searchable with
                    // an [off] prefix; the file line itself is a
                    // comment, so Windows ignores it (2026-12-23).
                    entries.Add("[off] " + disabled.Replace(" ", " : "));
                }
                else if (!line.TrimStart().StartsWith("#") && !string.IsNullOrWhiteSpace(line))
                {
                    entries.Add(line.Trim().Replace(" ", " : "));
                }
            }

            return entries;
        }

        internal static void AddEntry(string entry)
        {
            try
            {
                string current = File.Exists(HostsFile) ? File.ReadAllText(HostsFile) : string.Empty;
                WriteHostsTextAtomically(current + NewLine + entry);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.AddEntry", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(OptionsHelper.TranslationList("dnsCacheM").ToString(), "DNS Cache is running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        internal static void RemoveEntry(string entry)
        {
            try
            {
                WriteHostsLinesAtomically(File.ReadAllLines(HostsFile).Where(line => !string.Equals(line, entry, StringComparison.Ordinal)));
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveEntry", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(OptionsHelper.TranslationList("dnsCacheM").ToString(), "DNS Cache is running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        internal static void RemoveEntryFromTemplate(string domain)
        {
            try
            {
                string normalizedDomain = NormalizeHostName(domain);
                if (normalizedDomain.Length == 0) return;

                List<string> lines = new List<string>();
                foreach (string line in File.ReadAllLines(HostsFile))
                {
                    string updatedLine = RemoveHostName(line, normalizedDomain);
                    if (updatedLine != null) lines.Add(updatedLine);
                }

                WriteHostsLinesAtomically(lines);
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveEntryFromTemplate", ex.Message, ex.StackTrace);
            }
        }

        internal static void RemoveAllEntries(List<string> collection)
        {
            try
            {
                if (collection == null || collection.Count == 0) return;

                HashSet<string> entries = new HashSet<string>(collection, StringComparer.Ordinal);
                WriteHostsLinesAtomically(File.ReadAllLines(HostsFile).Where(line => !entries.Contains(line)));
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.RemoveAllEntries", ex.Message, ex.StackTrace);
                FluentMessageBox.Show(OptionsHelper.TranslationList("dnsCacheM").ToString(), "DNS Cache is running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        internal const string DisabledMarker = "# AIO-DISABLED: ";

        /// <summary>Entry text of a toggled-off line, or null.</summary>
        internal static string DisabledEntryText(string line)
        {
            if (line == null) return null;
            string t = line.TrimStart();
            if (!t.StartsWith(DisabledMarker.TrimEnd(), StringComparison.OrdinalIgnoreCase))
                return null;
            string rest = t.Substring(DisabledMarker.TrimEnd().Length).TrimStart();
            if (rest.StartsWith(":", StringComparison.Ordinal)) rest = rest.Substring(1).Trim();
            return rest.Length == 0 ? null : SanitizeEntry(rest);
        }

        internal static bool IsDisabledDisplay(string display)
        {
            return display != null && display.StartsWith("[off] ", StringComparison.Ordinal);
        }

        static string DisplayToEntry(string display)
        {
            string d = (display ?? string.Empty).Trim();
            if (IsDisabledDisplay(d)) d = d.Substring(6).Trim();
            return SanitizeEntry(d.Replace(" : ", " "));
        }

        /// <summary>Toggle selected display entries on/off in place:
        /// enabled -> "# AIO-DISABLED: ip domain" comment, disabled ->
        /// plain entry again. Timestamped backup first; atomic write;
        /// every other line/comment/order preserved. Returns how many
        /// lines changed. Throws on backup/write failure so the caller
        /// reports honestly and hosts is never half-written.</summary>
        internal static int ToggleEntries(IEnumerable<string> displayEntries)
        {
            var wanted = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string d in displayEntries ?? new string[0])
            {
                string entry = DisplayToEntry(d);
                if (entry.Length == 0) continue;
                int n; wanted.TryGetValue(entry, out n); wanted[entry] = n + 1;
            }
            if (wanted.Count == 0) return 0;
            string[] lines = File.Exists(HostsFile)
                ? File.ReadAllLines(HostsFile) : new string[0];
            int changed = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string disabled = DisabledEntryText(lines[i]);
                string entry = disabled ?? (string.IsNullOrWhiteSpace(lines[i]) ||
                    lines[i].TrimStart().StartsWith("#", StringComparison.Ordinal)
                    ? null : SanitizeEntry(lines[i].Trim()));
                if (entry == null) continue;
                int n;
                if (!wanted.TryGetValue(entry, out n) || n == 0) continue;
                wanted[entry] = n - 1;
                lines[i] = disabled != null ? entry : DisabledMarker + entry;
                changed++;
            }
            if (changed == 0) return 0;
            BackupHosts();
            WriteHostsLinesAtomically(lines);
            return changed;
        }

        /// <summary>Latest timestamped hosts backup beside the file
        /// (both naming schemes), or null.</summary>
        internal static string LatestBackup()
        {
            string dir = Path.GetDirectoryName(HostsFile);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            string best = null; DateTime bestTime = DateTime.MinValue;
            foreach (string pattern in new[] { "hosts.aio-backup-*", "hosts.backup-*" })
                foreach (string f in Directory.GetFiles(dir, pattern))
                {
                    DateTime t = File.GetLastWriteTimeUtc(f);
                    if (t > bestTime) { bestTime = t; best = f; }
                }
            return best;
        }

        static HashSet<string> EntrySet(string path)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (path == null || !File.Exists(path)) return set;
            foreach (string line in File.ReadAllLines(path))
            {
                string disabled = DisabledEntryText(line);
                if (disabled != null) { set.Add("[off] " + disabled); continue; }
                if (string.IsNullOrWhiteSpace(line) ||
                    line.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;
                set.Add(SanitizeEntry(line.Trim()));
            }
            return set;
        }

        /// <summary>Diff current entries vs latest backup. Lines are
        /// "+ entry" (added since backup) / "- entry" (removed since
        /// backup); empty list = identical entry sets. backupPath is
        /// null when no backup exists yet.</summary>
        internal static List<string> DiffAgainstLatestBackup(out string backupPath)
        {
            backupPath = LatestBackup();
            var result = new List<string>();
            if (backupPath == null) return result;
            HashSet<string> now = EntrySet(HostsFile);
            HashSet<string> then = EntrySet(backupPath);
            foreach (string e in now.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                if (!then.Contains(e)) result.Add("+ " + e);
            foreach (string e in then.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                if (!now.Contains(e)) result.Add("- " + e);
            return result;
        }

        static string NormalizeHostName(string hostName)
        {
            return string.IsNullOrWhiteSpace(hostName) ? string.Empty : hostName.Trim().TrimEnd('.');
        }

        static string RemoveHostName(string line, string domain)
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#", StringComparison.Ordinal)) return line;

            int commentIndex = line.IndexOf('#');
            string mapping = commentIndex >= 0 ? line.Substring(0, commentIndex) : line;
            string comment = commentIndex >= 0 ? line.Substring(commentIndex) : string.Empty;
            string[] tokens = mapping.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2) return line;

            List<string> hostNames = new List<string>();
            bool removed = false;
            for (int i = 1; i < tokens.Length; i++)
            {
                if (string.Equals(NormalizeHostName(tokens[i]), domain, StringComparison.OrdinalIgnoreCase))
                    removed = true;
                else
                    hostNames.Add(tokens[i]);
            }

            if (!removed) return line;
            if (hostNames.Count == 0) return null;

            string updated = tokens[0] + " " + string.Join(" ", hostNames);
            return comment.Length == 0 ? updated : updated + " " + comment;
        }

        static void WriteHostsLinesAtomically(IEnumerable<string> lines)
        {
            string[] values = lines == null ? new string[0] : lines.ToArray();
            string content = values.Length == 0 ? string.Empty : string.Join(Environment.NewLine, values) + Environment.NewLine;
            WriteHostsTextAtomically(content);
        }

        static void WriteHostsTextAtomically(string content)
        {
            WriteHostsAtomically(new System.Text.UTF8Encoding(false).GetBytes(content ?? string.Empty));
        }

        static void WriteHostsAtomically(byte[] contents)
        {
            string directory = Path.GetDirectoryName(HostsFile);
            string temporaryFile = Path.Combine(directory, ".hosts." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream stream = new FileStream(temporaryFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(contents, 0, contents.Length);
                    stream.Flush(true);
                }

                if (File.Exists(HostsFile))
                    File.Replace(temporaryFile, HostsFile, null);
                else
                    File.Move(temporaryFile, HostsFile);
            }
            finally
            {
                if (File.Exists(temporaryFile)) File.Delete(temporaryFile);
            }
        }

        internal static string SanitizeEntry(string entry)
        {
            // remove multiple white spaces and keep only one
            return Regex.Replace(entry, @"\s{2,}", " ");
        }

        internal static bool GetReadOnly()
        {
            try
            {
                return new FileInfo(HostsFile).IsReadOnly;
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadOnly", ex.Message, ex.StackTrace);
                return false;
            }
        }

        internal static void ReadOnly(bool enable)
        {
            try
            {
                FileInfo fi = new FileInfo(HostsFile);
                fi.IsReadOnly = enable;
            }
            catch (Exception ex)
            {
                Logger.LogError("HostsHelper.ReadOnly", ex.Message, ex.StackTrace);
            }
        }
    }
}
