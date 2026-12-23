using System;
using System.Collections.Generic;
using System.Management;
using System.Text.RegularExpressions;

namespace AIO_PC_Doctor {
    /// <summary>
    /// The one safe way to read WMI in this app (2026-12-23, after the
    /// PurgeHelper MSFT_Partition and IndiciumHelper.GetMotherboards
    /// "Not found" log spam).
    ///
    /// Two distinct provider behaviours make direct WMI access throw:
    ///  1. A property that exists in the documented class schema may be
    ///     absent from the instance a provider returns (e.g.
    ///     Win32_BaseBoard.Model, Win32_IDEController.RevisionNumber).
    ///     obj.Properties["X"] / obj["X"] then throw a
    ///     ManagementException ("Not found") instead of returning null,
    ///     losing the whole row/section.
    ///  2. An explicit SELECT list naming such a property (e.g.
    ///     MSFT_Partition.IsSystem/IsBoot on a provider that does not
    ///     expose them) fails the WHOLE query, so every row is lost.
    ///
    /// Rules enforced here, for every WMI class:
    ///  - Prop() checks property existence by enumerating
    ///    obj.Properties before reading; a missing property is null
    ///    (honest N/A), never an exception.
    ///  - Query() retries a failed explicit SELECT once as
    ///    "SELECT * FROM &lt;class&gt;" (WHERE tail preserved), then
    ///    materializes plain dictionaries from the properties the
    ///    provider actually returned, filling requested-but-absent
    ///    properties with null so callers' row["X"] cannot throw.
    ///  - Every distinct failure/missing property is logged ONCE per
    ///    process (LogOnce), so a refresh loop cannot spam app.log
    ///    with the same "Not found" line.
    /// New WMI reads go through here; do not add another raw
    /// ManagementObjectSearcher + Properties["..."] site.
    /// </summary>
    internal static class WmiSafe {
        static readonly object Sync = new object();
        static readonly HashSet<string> Logged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        const int MaxLoggedKeys = 256;

        // Log a distinct WMI problem once per process. The key decides
        // distinctness (usually scope+query or class+property); repeat
        // refreshes hitting the same absent property stay silent.
        internal static void LogOnce(string key, string context, string message, bool warn = false)
        {
            try {
                lock (Sync) {
                    if (Logged.Count >= MaxLoggedKeys) return;
                    if (!Logged.Add(key ?? string.Empty)) return;
                }
                string detail = (message ?? string.Empty) +
                    " (logged once per process; repeats suppressed)";
                if (warn) Logger.LogWarn(context ?? "WmiSafe", detail);
                else Logger.LogError(context ?? "WmiSafe", detail, string.Empty);
            } catch (Exception ex) {
                // Logging must never break a hardware read.
                try { Logger.LogError("WmiSafe.LogOnce", ex.Message, ex.GetType().Name); }
                catch { /* last resort: nowhere left to report */ }
            }
        }

        // Existence-checked property read: null when the provider did
        // not return the property, instead of ManagementException.
        internal static object Prop(ManagementBaseObject obj, string name)
        {
            if (obj == null || string.IsNullOrEmpty(name)) return null;
            try {
                foreach (PropertyData property in obj.Properties) {
                    if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                        return property.Value;
                }
            } catch (Exception ex) {
                LogOnce("prop-error:" + ClassName(obj) + "." + name, "WmiSafe.Prop",
                    "Reading " + ClassName(obj) + "." + name + " failed (" +
                    ex.GetType().Name + "); treating as not exposed.", true);
                return null;
            }
            LogOnce("prop-missing:" + ClassName(obj) + "." + name, "WmiSafe.Prop",
                ClassName(obj) + "." + name +
                " is not exposed by this provider; treating as N/A.", true);
            return null;
        }

        static string ClassName(ManagementBaseObject obj)
        {
            try {
                object value = null;
                foreach (PropertyData property in obj.SystemProperties) {
                    if (string.Equals(property.Name, "__CLASS", StringComparison.OrdinalIgnoreCase)) {
                        value = property.Value;
                        break;
                    }
                }
                string name = value == null ? string.Empty : value.ToString();
                return name.Length > 0 ? name : "WMI";
            } catch (Exception ex) {
                LogOnce("classname:" + ex.GetType().Name, "WmiSafe.ClassName",
                    "WMI class name unreadable (" + ex.GetType().Name + ").");
                return "WMI";
            }
        }

        internal static List<Dictionary<string, object>> Query(string scope, string query)
        {
            return Query(scope, query, 15);
        }

        // Materialized rows; never throws, never returns live
        // ManagementObjects. Empty list = source unavailable (caller
        // shows honest N/A / refuses to classify, as before).
        internal static List<Dictionary<string, object>> Query(
            string scope, string query, int timeoutSeconds)
        {
            List<string> requested = RequestedProperties(query);
            try {
                return Run(scope, query, requested, timeoutSeconds);
            } catch (Exception first) {
                string fallback = FallbackQuery(query);
                if (fallback == null ||
                    string.Equals(fallback, query, StringComparison.OrdinalIgnoreCase)) {
                    LogOnce("query:" + (scope ?? "root\\CIMV2") + ":" + query, "WmiSafe.Query",
                        "WMI query failed (" + (scope ?? "root\\CIMV2") + "): " + query +
                        " [" + first.GetType().Name + ": " + first.Message + "]");
                    return new List<Dictionary<string, object>>();
                }
                try {
                    List<Dictionary<string, object>> rows =
                        Run(scope, fallback, requested, timeoutSeconds);
                    LogOnce("query-fallback:" + (scope ?? "root\\CIMV2") + ":" + query,
                        "WmiSafe.Query",
                        "WMI query failed as written (" + first.GetType().Name +
                        ": " + first.Message + "); SELECT * fallback returned " +
                        rows.Count + " row(s): " + query, true);
                    return rows;
                } catch (Exception second) {
                    LogOnce("query:" + (scope ?? "root\\CIMV2") + ":" + query, "WmiSafe.Query",
                        "WMI query and SELECT * fallback both failed (" +
                        (scope ?? "root\\CIMV2") + "): " + query + " [" +
                        second.GetType().Name + ": " + second.Message + "]");
                    return new List<Dictionary<string, object>>();
                }
            }
        }

        static List<Dictionary<string, object>> Run(
            string scope, string query, List<string> requested, int timeoutSeconds)
        {
            List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
            using (ManagementObjectSearcher searcher = scope == null
                ? new ManagementObjectSearcher(query)
                : new ManagementObjectSearcher(scope, query)) {
                if (timeoutSeconds > 0)
                    searcher.Options.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
                searcher.Options.ReturnImmediately = false;
                using (ManagementObjectCollection found = searcher.Get()) {
                    foreach (ManagementBaseObject row in found) {
                        using (row) {
                            Dictionary<string, object> values =
                                new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                            foreach (PropertyData property in row.Properties)
                                values[property.Name] = property.Value;
                            // Requested-but-absent = null, so row["X"]
                            // at call sites can never throw.
                            foreach (string name in requested) {
                                if (!values.ContainsKey(name)) {
                                    values[name] = null;
                                    LogOnce("prop-missing:" + ClassOf(query) + "." + name,
                                        "WmiSafe.Query",
                                        ClassOf(query) + "." + name +
                                        " is not exposed by this provider; treating as N/A.", true);
                                }
                            }
                            rows.Add(values);
                        }
                    }
                }
            }
            return rows;
        }

        static readonly Regex SelectPattern = new Regex(
            @"^\s*SELECT\s+(.+?)\s+FROM\s+([A-Za-z0-9_]+)(.*)$",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        static List<string> RequestedProperties(string query)
        {
            List<string> names = new List<string>();
            Match match = SelectPattern.Match(query ?? string.Empty);
            if (!match.Success) return names;
            foreach (string part in match.Groups[1].Value.Split(',')) {
                string name = part.Trim();
                if (name.Length > 0 && name != "*") names.Add(name);
            }
            return names;
        }

        static string ClassOf(string query)
        {
            Match match = SelectPattern.Match(query ?? string.Empty);
            return match.Success ? match.Groups[2].Value : "WMI";
        }

        // "SELECT A, B FROM Class WHERE ..." -> "SELECT * FROM Class
        // WHERE ...". Null when the query is already SELECT * or is
        // not a plain SELECT (nothing safe to retry).
        internal static string FallbackQuery(string query)
        {
            Match match = SelectPattern.Match(query ?? string.Empty);
            if (!match.Success) return null;
            if (match.Groups[1].Value.Trim() == "*") return null;
            return "SELECT * FROM " + match.Groups[2].Value + match.Groups[3].Value;
        }
    }
}
