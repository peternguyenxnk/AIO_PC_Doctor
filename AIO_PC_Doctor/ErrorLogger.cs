using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace AIO_PC_Doctor
{
    // Legacy error log (AIO_PC_Doctor.log in the core folder) plus the
    // silent-mode report buffer. Every error is also mirrored into
    // AppLog. Logging must never throw into the caller.
    internal static class Logger
    {
        internal static string ErrorLogFile = Path.Combine(CoreHelper.CoreFolder, "AIO_PC_Doctor.log");

        static readonly object Gate = new object();
        static string _headerCheckedFor;
        static StringBuilder _silentReport;

        internal static void InitializeSilentReport()
        {
            _silentReport = new StringBuilder();
            _silentReport.AppendLine(Utilities.GetWindowsDetails());
            _silentReport.AppendLine(VersionLine(Program.GetCurrentVersionTostring()));
            _silentReport.AppendLine(DateTime.Now.ToLongDateString() + " - " +
                                     DateTime.Now.ToLongTimeString());
            _silentReport.AppendLine();
            _silentReport.AppendLine();
        }

        internal static void LogInfoSilent(string message)
        {
            if (_silentReport == null) return;
            _silentReport.AppendLine("[OK] " + message);
            _silentReport.AppendLine();
        }

        internal static void GenerateSilentReport()
        {
            try
            {
                string name = "AIO_PC_Doctor.SilentReport." +
                    DateTime.Now.ToString("yyyyMMddTHHmm", CultureInfo.InvariantCulture) + ".log";
                File.WriteAllText(Path.Combine(AppLog.LogDirectory, name),
                    _silentReport == null ? string.Empty : _silentReport.ToString());
            }
            catch { }
        }

        internal static void LogError(string functionName, string errorMessage, string errorStackTrace)
        {
            AppLog.Error(functionName, (errorMessage ?? string.Empty) +
                (string.IsNullOrEmpty(errorStackTrace)
                    ? string.Empty
                    : Environment.NewLine + errorStackTrace));

            if (Program.SILENT_MODE)
            {
                if (_silentReport != null) AppendEntry(_silentReport, functionName, errorMessage, errorStackTrace);
                return;
            }

            try
            {
                lock (Gate)
                {
                    EnsureHeader();
                    StringBuilder entry = new StringBuilder();
                    AppendEntry(entry, functionName, errorMessage, errorStackTrace);
                    entry.AppendLine();
                    File.AppendAllText(ErrorLogFile, entry.ToString());
                }
            }
            catch { }
        }

        static void AppendEntry(StringBuilder target, string functionName,
            string errorMessage, string errorStackTrace)
        {
            target.AppendLine("[ERROR] [" + DateTime.Now + "] in function [" + functionName + "]");
            target.AppendLine();
            target.AppendLine(errorMessage);
            target.AppendLine();
            target.AppendLine(errorStackTrace);
            target.AppendLine();
            target.AppendLine();
        }

        static string VersionLine(string version)
        {
            return "AIO_PC_Doctor " + version + " - .NET Framework " +
                   Utilities.GetNETFramework() + " - Experimental build: " +
                   Program.EXPERIMENTAL_BUILD;
        }

        // Writes the header into a new/empty log, and refreshes the
        // version in an existing header when the app was upgraded.
        static void EnsureHeader()
        {
            if (string.Equals(_headerCheckedFor, ErrorLogFile, StringComparison.OrdinalIgnoreCase))
                return;

            bool done = false;
            try
            {
                string current = Program.Major.ToString(CultureInfo.InvariantCulture) + "." +
                                 Program.Minor.ToString(CultureInfo.InvariantCulture);
                Version currentVersion;
                if (!Version.TryParse(current, out currentVersion)) return;

                if (!File.Exists(ErrorLogFile) || new FileInfo(ErrorLogFile).Length == 0)
                {
                    StringBuilder header = new StringBuilder();
                    header.AppendLine(Utilities.GetWindowsDetails());
                    header.AppendLine(VersionLine(current));
                    header.AppendLine();
                    header.AppendLine();
                    File.AppendAllText(ErrorLogFile, header.ToString());
                    done = true;
                    return;
                }

                string[] lines = File.ReadAllLines(ErrorLogFile);
                for (int i = 0; i < lines.Length; i++)
                {
                    const string prefix = "AIO_PC_Doctor ";
                    if (!lines[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

                    int separator = lines[i].IndexOf(" - ", prefix.Length, StringComparison.Ordinal);
                    if (separator > prefix.Length)
                    {
                        string loggedText = lines[i].Substring(prefix.Length, separator - prefix.Length);
                        Version logged;
                        if ((Version.TryParse(loggedText, out logged) ||
                             Version.TryParse(loggedText.Replace(',', '.'), out logged)) &&
                            logged < currentVersion)
                        {
                            lines[i] = prefix + current + lines[i].Substring(separator);
                            WriteAtomically(string.Join(Environment.NewLine, lines) + Environment.NewLine);
                        }
                    }
                    break;
                }
                done = true;
            }
            catch { }
            finally
            {
                if (done) _headerCheckedFor = ErrorLogFile;
            }
        }

        static void WriteAtomically(string contents)
        {
            string directory = Path.GetDirectoryName(ErrorLogFile);
            string temporary = Path.Combine(directory,
                Path.GetFileName(ErrorLogFile) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(contents);
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                File.Replace(temporary, ErrorLogFile, null);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
