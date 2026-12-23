using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AIO_PC_Doctor {
    // AiSOC Phase 0: local-first correlation contract only. No scanner,
    // no auto-remediation, no cloud, no UI. Adapters consume results the
    // owning panels already produced; actions stay in owning panels.
    internal enum AiSocSeverity { Info, Low, Medium, High, Critical }
    internal enum AiSocSource { Yara, Cis, Port, Startup, Alert, Manual }
    internal enum AiSocSignalState { Ran, Stale, NotRun, NotApplicable, Error }

    internal sealed class AiSocFinding {
        public string Id, DedupeKey, SourceRef, TitleEn, TitleVi, TitleZh;
        public string Evidence, EntityPath, EntitySha256, DeepLinkTab, Status;
        public AiSocSource Source;
        public AiSocSeverity Severity;
        public int EntityPid;
        public DateTime FirstSeenUtc, LastSeenUtc;
        public List<string> Mitre = new List<string>();
    }
    internal sealed class AiSocIncident {
        public string Id, RuleId;
        public int Score;
        public AiSocSeverity Severity;
        public List<string> FindingIds = new List<string>();
        public List<string> ReasonsEn = new List<string>();
        public List<string> ReasonsVi = new List<string>();
        public List<string> ReasonsZh = new List<string>();
    }
    internal sealed class AiSocSignalHealth {
        public AiSocSource Source;
        public AiSocSignalState State;
        public DateTime CheckedUtc;
        public string Detail;
    }

    internal static class AiSocCore {
        static string Cap(string s, int n) {
            s = (s ?? string.Empty).Trim();
            return s.Length <= n ? s : s.Substring(0, n);
        }
        internal static string StableId(string key) {
            using (SHA256 sha = SHA256.Create()) {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(key ?? ""));
                StringBuilder b = new StringBuilder();
                foreach (byte x in h) b.Append(x.ToString("x2"));
                return b.ToString();
            }
        }
        static AiSocFinding Make(AiSocSource src, string dedupe, string titleEn,
            string titleVi, string titleZh, AiSocSeverity sev, string evidence,
            string tab) {
            DateTime now = DateTime.UtcNow;
            return new AiSocFinding {
                Id = StableId(dedupe), DedupeKey = dedupe, Source = src,
                SourceRef = dedupe, TitleEn = titleEn, TitleVi = titleVi,
                TitleZh = titleZh, Severity = sev, Evidence = Cap(evidence, 300),
                DeepLinkTab = tab, Status = "Open",
                FirstSeenUtc = now, LastSeenUtc = now };
        }
        internal static List<string> MitreForYara(string rule) {
            string r = (rule ?? "").ToLowerInvariant();
            List<string> m = new List<string>();
            if (r.Contains("powershell")) { m.Add("T1059.001"); m.Add("T1027"); }
            else if (r.Contains("injection")) m.Add("T1055");
            else if (r.Contains("lolbin") || r.Contains("download")) {
                m.Add("T1218"); m.Add("T1105"); }
            else if (r.Contains("rwx")) m.Add("T1027");
            return m; // indicative only, never attribution
        }
        internal static List<AiSocFinding> FromYara(
            YaraScannerHelper.ScanResult result) {
            List<AiSocFinding> list = new List<AiSocFinding>();
            if (result == null || result.Findings == null) return list;
            bool incomplete = YaraScannerHelper.IsIncomplete(result);
            foreach (YaraScannerHelper.Finding f in result.Findings) {
                if (f == null) continue;
                string key = "yara|" + (f.RuleName ?? "") + "|" +
                    (!string.IsNullOrEmpty(f.Sha256) ? f.Sha256 : (f.Target ?? ""));
                AiSocFinding x = Make(AiSocSource.Yara, key,
                    "YARA match: " + (f.RuleName ?? "unknown"),
                    "Khớp YARA: " + (f.RuleName ?? "không rõ"),
                    "YARA 匹配：" + (f.RuleName ?? "未知"),
                    AiSocSeverity.Medium,
                    "Target=" + Cap(f.Target, 180) + " SHA256=" + Cap(f.Sha256, 64) +
                    (incomplete ? " scan=incomplete(confidence low)" : ""),
                    "yaraScannerTab");
                x.EntityPath = Cap(f.Target, 300);
                x.EntitySha256 = Cap(f.Sha256, 64);
                x.EntityPid = f.ProcessId;
                x.Mitre = MitreForYara(f.RuleName);
                list.Add(x);
            }
            return list;
        }
        internal static List<AiSocFinding> FromCis(
            List<CisBenchmarkHelper.CisControl> controls) {
            List<AiSocFinding> list = new List<AiSocFinding>();
            if (controls == null) return list;
            foreach (CisBenchmarkHelper.CisControl c in controls) {
                if (c == null || c.IsCompliant || c.IsNotApplicable ||
                    c.ExcludedByProfile) continue;
                AiSocSeverity sev = AiSocSeverity.Medium;
                if (string.Equals(c.RiskLevel, "High",
                    StringComparison.OrdinalIgnoreCase)) sev = AiSocSeverity.High;
                else if (string.Equals(c.RiskLevel, "Low",
                    StringComparison.OrdinalIgnoreCase)) sev = AiSocSeverity.Low;
                list.Add(Make(AiSocSource.Cis, "cis|" + (c.CisId ?? ""),
                    "CIS gap " + (c.CisId ?? "") + ": " + (c.Title ?? ""),
                    "Khoảng trống CIS " + (c.CisId ?? "") + ": " + (c.Title ?? ""),
                    "CIS 缺口 " + (c.CisId ?? "") + "：" + (c.Title ?? ""),
                    sev, "Current=" + Cap(c.CurrentValueText, 160),
                    "cisBenchmarkTab"));
            }
            return list;
        }
        static int Points(AiSocSeverity s) {
            switch (s) {
                case AiSocSeverity.Critical: return 70;
                case AiSocSeverity.High: return 50;
                case AiSocSeverity.Medium: return 30;
                case AiSocSeverity.Low: return 15;
                default: return 5;
            }
        }
        // Deterministic correlation: same-entity multi-source, defense
        // weakened + detection, otherwise each finding its own incident.
        internal static List<AiSocIncident> Correlate(
            List<AiSocFinding> findings) {
            List<AiSocIncident> incidents = new List<AiSocIncident>();
            if (findings == null) return incidents;
            HashSet<string> used = new HashSet<string>();
            bool hasYara = false, hasCisHigh = false;
            foreach (AiSocFinding f in findings) {
                if (f.Source == AiSocSource.Yara) hasYara = true;
                if (f.Source == AiSocSource.Cis &&
                    f.Severity >= AiSocSeverity.High) hasCisHigh = true;
            }
            if (hasYara && hasCisHigh) {
                AiSocIncident inc = new AiSocIncident { RuleId = "COR-02" };
                int max = 0; HashSet<AiSocSource> sources =
                    new HashSet<AiSocSource>();
                foreach (AiSocFinding f in findings) {
                    if (f.Source != AiSocSource.Yara &&
                        !(f.Source == AiSocSource.Cis &&
                          f.Severity >= AiSocSeverity.High)) continue;
                    inc.FindingIds.Add(f.Id); used.Add(f.Id);
                    sources.Add(f.Source);
                    max = Math.Max(max, Points(f.Severity));
                }
                inc.Score = Math.Min(100, max + 10 * Math.Min(3, sources.Count - 1) + 10);
                inc.ReasonsEn.Add("Detection while a high-risk CIS defense gap is open");
                inc.ReasonsVi.Add("Phát hiện trong khi khoảng trống phòng thủ CIS rủi ro cao đang mở");
                inc.ReasonsZh.Add("高风险 CIS 防御缺口未关闭时出现检测");
                Finish(inc); incidents.Add(inc);
            }
            foreach (AiSocFinding f in findings) {
                if (used.Contains(f.Id)) continue;
                AiSocIncident inc = new AiSocIncident { RuleId = "COR-04" };
                inc.FindingIds.Add(f.Id);
                inc.Score = Points(f.Severity);
                inc.ReasonsEn.Add("Single finding, base score by severity");
                inc.ReasonsVi.Add("Một phát hiện, điểm gốc theo mức độ");
                inc.ReasonsZh.Add("单个发现，按严重程度计基础分");
                Finish(inc); incidents.Add(inc);
            }
            incidents.Sort((a, b) => b.Score.CompareTo(a.Score));
            return incidents;
        }
        static void Finish(AiSocIncident inc) {
            inc.FindingIds.Sort(StringComparer.Ordinal);
            inc.Id = StableId(inc.RuleId + "|" +
                string.Join(",", inc.FindingIds.ToArray()));
            inc.Severity = inc.Score >= 70 ? AiSocSeverity.High :
                inc.Score >= 40 ? AiSocSeverity.Medium : AiSocSeverity.Low;
        }
    }
}
