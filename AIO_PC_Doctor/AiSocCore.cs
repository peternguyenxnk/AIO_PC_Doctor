using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AIO_PC_Doctor {
    /// <summary>
    /// AiSOC Phase 0 signal contract + Phase 1 correlation core
    /// (docs/FEATURE_PLAN_AISOC_TASKMANAGER.md sections 3.1 and 5).
    ///
    /// AiSOC is a local-first correlation and triage layer over
    /// signals the owning panels already produce. It is NOT a second
    /// scanner: CIS state is probed only through CisBenchmarkHelper
    /// (the CIS tab's own engine, read-only ProbeAll), YARA verdicts
    /// are read only from YaraScannerHelper.ReportStore.Last (the
    /// last scan the operator ran in the YARA tab; AiSOC never starts
    /// a scan), and timeline context comes from ScanHistoryStore.
    /// It never auto-fixes, kills, quarantines, changes policy or
    /// contacts the cloud; every action stays in its owning panel
    /// behind that panel's existing confirmation flow. The only
    /// writes AiSOC makes are its own local decision ledger
    /// (acknowledge / suppress with reason and expiry, export
    /// record) and a redacted export file the operator chooses.
    ///
    /// Scoring is deterministic and explainable: every incident score
    /// lists each contributing finding and bonus. "No findings" is
    /// never rendered as "this PC is safe". MITRE ATT&amp;CK mapping
    /// is indicative context only, never attribution or proof that a
    /// technique was used.
    /// </summary>
    internal enum AiSocSeverity { Info = 0, Low = 1, Medium = 2, High = 3, Critical = 4 }

    internal enum AiSocSource { Cis = 0, Yara = 1, History = 2 }

    // Signal health is reported honestly: a source that never ran is
    // NotRun, an old result is Stale, an unreadable probe is Error.
    // None of these is ever shown as a green pass.
    internal enum AiSocSignalState { Ran = 0, Stale = 1, NotRun = 2, NotApplicable = 3, Error = 4 }

    internal sealed class AiSocFinding {
        public string Id { get; set; } = string.Empty;
        public AiSocSource Source { get; set; }
        public AiSocSeverity Severity { get; set; }
        public string TitleEn { get; set; } = string.Empty;
        public string TitleVi { get; set; } = string.Empty;
        public string TitleZh { get; set; } = string.Empty;
        // Evidence values only (control id, current/expected value,
        // rule name, target, SHA-256). Never file contents, secrets
        // or passwords.
        public string Evidence { get; set; } = string.Empty;
        public DateTime ObservedUtc { get; set; }
        // Deep-link target understood by MainForm ("cis", "yara",
        // "playbooks", "reports"). AiSOC only navigates.
        public string DeepLinkTarget { get; set; } = string.Empty;
        // Indicative MITRE ATT&CK technique, e.g. "T1562.001".
        // Empty when no honest mapping exists (shown as N/A).
        public string MitreTechniqueId { get; set; } = string.Empty;
        public string MitreTechniqueName { get; set; } = string.Empty;
        // Correlation group key (CIS category, "yara-match", ...).
        public string GroupKey { get; set; } = string.Empty;

        public string Title(LanguageCode lang)
        {
            if (lang == LanguageCode.VN && !string.IsNullOrEmpty(TitleVi)) return TitleVi;
            if (lang == LanguageCode.CN && !string.IsNullOrEmpty(TitleZh)) return TitleZh;
            return TitleEn ?? string.Empty;
        }

        public string MitreText
        {
            get {
                return string.IsNullOrEmpty(MitreTechniqueId)
                    ? "N/A"
                    : MitreTechniqueId + " " + (MitreTechniqueName ?? string.Empty);
            }
        }
    }

    internal sealed class AiSocSignalHealth {
        public AiSocSource Source { get; set; }
        public AiSocSignalState State { get; set; }
        public string DetailEn { get; set; } = string.Empty;
        public string DetailVi { get; set; } = string.Empty;
        public string DetailZh { get; set; } = string.Empty;
        public DateTime ObservedUtc { get; set; }
        public int FindingCount { get; set; }

        public string Detail(LanguageCode lang)
        {
            if (lang == LanguageCode.VN && !string.IsNullOrEmpty(DetailVi)) return DetailVi;
            if (lang == LanguageCode.CN && !string.IsNullOrEmpty(DetailZh)) return DetailZh;
            return DetailEn ?? string.Empty;
        }
    }

    internal sealed class AiSocIncident {
        public string Id { get; set; } = string.Empty;
        public string RuleId { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string TitleVi { get; set; } = string.Empty;
        public string TitleZh { get; set; } = string.Empty;
        public List<AiSocFinding> Findings { get; set; } = new List<AiSocFinding>();
        public int Score { get; set; }
        // One line per score contributor, so the number is auditable.
        public List<string> ScoreBreakdown { get; set; } = new List<string>();
        public AiSocSeverity MaxSeverity { get; set; }

        public string Title(LanguageCode lang)
        {
            if (lang == LanguageCode.VN && !string.IsNullOrEmpty(TitleVi)) return TitleVi;
            if (lang == LanguageCode.CN && !string.IsNullOrEmpty(TitleZh)) return TitleZh;
            return TitleEn ?? string.Empty;
        }
    }

    /// <summary>One append-only operator decision. Acknowledged and
    /// suppressed findings stay visible in the audit list; nothing is
    /// deleted silently (plan Phase 2 rule, applied from Phase 1).</summary>
    internal sealed class AiSocLedgerEntry {
        [JsonProperty("id")] public string Id { get; set; } = string.Empty;
        [JsonProperty("createdUtc")] public DateTime CreatedUtc { get; set; }
        // "collect", "acknowledge", "suppress" or "export".
        [JsonProperty("action")] public string Action { get; set; } = string.Empty;
        [JsonProperty("findingId")] public string FindingId { get; set; } = string.Empty;
        [JsonProperty("incidentId")] public string IncidentId { get; set; } = string.Empty;
        [JsonProperty("reason")] public string Reason { get; set; } = string.Empty;
        [JsonProperty("expiresUtc")] public DateTime? ExpiresUtc { get; set; }
    }

    internal static class AiSocCore {
        // A YARA result older than this is labelled Stale (findings
        // are still shown with their timestamp, never hidden).
        internal static readonly TimeSpan YaraStaleAfter = TimeSpan.FromHours(24);

        internal static int SeverityPoints(AiSocSeverity severity)
        {
            switch (severity) {
                case AiSocSeverity.Critical: return 40;
                case AiSocSeverity.High: return 25;
                case AiSocSeverity.Medium: return 12;
                case AiSocSeverity.Low: return 5;
                default: return 1;
            }
        }

        internal static string SeverityToken(AiSocSeverity severity)
        {
            switch (severity) {
                case AiSocSeverity.Critical: return "CRITICAL";
                case AiSocSeverity.High: return "HIGH";
                case AiSocSeverity.Medium: return "MEDIUM";
                case AiSocSeverity.Low: return "LOW";
                default: return "INFO";
            }
        }

        internal static string SourceToken(AiSocSource source)
        {
            switch (source) {
                case AiSocSource.Cis: return "CIS";
                case AiSocSource.Yara: return "YARA";
                default: return "HISTORY";
            }
        }

        // ---------------- CIS adapter (read-only) ----------------

        /// <summary>Findings from already-probed CIS controls. Only
        /// FAIL controls become findings; PASS is signal health, N/A
        /// is counted honestly and never treated as PASS. This method
        /// does not probe; CollectLive probes via the CIS engine.</summary>
        internal static List<AiSocFinding> FromCisControls(
            IList<CisBenchmarkHelper.CisControl> controls, DateTime observedUtc)
        {
            var findings = new List<AiSocFinding>();
            if (controls == null) return findings;
            foreach (CisBenchmarkHelper.CisControl c in controls) {
                if (c == null || c.IsNotApplicable || c.IsCompliant) continue;
                CisBenchmarkHelper.CisCheckDetail detail =
                    CisBenchmarkHelper.GetDetail(c);
                string mitreId, mitreName;
                MitreForCis(c, out mitreId, out mitreName);
                findings.Add(new AiSocFinding {
                    Id = "cis:" + (c.CisId ?? string.Empty),
                    Source = AiSocSource.Cis,
                    Severity = CisSeverity(c),
                    TitleEn = c.Title ?? string.Empty,
                    TitleVi = detail != null && !string.IsNullOrEmpty(detail.TitleVn)
                        ? detail.TitleVn : (c.Title ?? string.Empty),
                    TitleZh = detail != null && !string.IsNullOrEmpty(detail.TitleZh)
                        ? detail.TitleZh : (c.Title ?? string.Empty),
                    Evidence = "CIS " + (c.CisId ?? "?") + " " + (c.Level ?? string.Empty) +
                        " | current: " + (c.CurrentValueText ?? "N/A") +
                        " | expected: " + CisBenchmarkHelper.ExpectedValueText(c),
                    ObservedUtc = observedUtc,
                    DeepLinkTarget = "cis",
                    MitreTechniqueId = mitreId,
                    MitreTechniqueName = mitreName,
                    GroupKey = "cis:" + (c.Category ?? "Uncategorised")
                });
            }
            return findings;
        }

        internal static AiSocSeverity CisSeverity(CisBenchmarkHelper.CisControl c)
        {
            if (c == null) return AiSocSeverity.Info;
            string risk = (c.RiskLevel ?? string.Empty).Trim();
            if (string.Equals(risk, "High", StringComparison.OrdinalIgnoreCase))
                return c.Level == "L2" ? AiSocSeverity.Critical : AiSocSeverity.High;
            if (string.Equals(risk, "Medium", StringComparison.OrdinalIgnoreCase))
                return AiSocSeverity.Medium;
            return AiSocSeverity.Low;
        }

        /// <summary>Indicative MITRE ATT&amp;CK mapping for a CIS
        /// control, by recorded title/category keywords only. Empty
        /// when no honest mapping exists; the UI labels every mapping
        /// "indicative" and never claims the technique was used.</summary>
        internal static void MitreForCis(CisBenchmarkHelper.CisControl c,
            out string techniqueId, out string techniqueName)
        {
            techniqueId = string.Empty;
            techniqueName = string.Empty;
            if (c == null) return;
            string text = ((c.Title ?? string.Empty) + " " +
                (c.Category ?? string.Empty)).ToLowerInvariant();
            if (ContainsAny(text, "defender", "antivirus", "tamper protection",
                    "cloud protection", "attack surface", "asr"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1562.001", "Impair Defenses: Disable or Modify Tools");
            else if (ContainsAny(text, "firewall"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1562.004", "Impair Defenses: Disable or Modify System Firewall");
            else if (ContainsAny(text, "smb"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1021.002", "Remote Services: SMB/Windows Admin Shares");
            else if (ContainsAny(text, "remote desktop", "rdp"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1021.001", "Remote Services: Remote Desktop Protocol");
            else if (ContainsAny(text, "wdigest", "credential", "lsa", "lsass"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1003.001", "OS Credential Dumping: LSASS Memory");
            else if (ContainsAny(text, "lockout", "password policy", "password length",
                    "password history", "password age"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1110", "Brute Force");
            else if (ContainsAny(text, "guest account", "guest"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1078", "Valid Accounts");
            else if (ContainsAny(text, "powershell", "script", "wscript", "cscript", "mshta"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1059", "Command and Scripting Interpreter");
            else if (ContainsAny(text, "autoplay", "autorun"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1091", "Replication Through Removable Media");
            else if (ContainsAny(text, "uac", "consent prompt", "elevation"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1548.002", "Abuse Elevation Control Mechanism: Bypass User Account Control");
            else if (ContainsAny(text, "smartscreen"))
                SetMitre(out techniqueId, out techniqueName,
                    "T1204.002", "User Execution: Malicious File");
        }

        static void SetMitre(out string id, out string name, string i, string n)
        {
            id = i; name = n;
        }

        static bool ContainsAny(string text, params string[] needles)
        {
            foreach (string needle in needles)
                if (text.IndexOf(needle, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // ---------------- YARA adapter (last result only) ----------------

        /// <summary>Findings from the last YARA scan the operator ran
        /// in the YARA tab. AiSOC never starts a scan, never
        /// quarantines and never deletes. A match is a rule hit, not
        /// a confirmed-malware verdict; an incomplete scan is itself
        /// a finding so it cannot be mistaken for clean.</summary>
        internal static List<AiSocFinding> FromYaraResult(
            YaraScannerHelper.ScanResult result)
        {
            var findings = new List<AiSocFinding>();
            if (result == null) return findings;
            DateTime observed = result.FinishedUtc != default(DateTime)
                ? result.FinishedUtc : result.StartedUtc;
            if (result.Findings != null) {
                foreach (YaraScannerHelper.Finding f in result.Findings) {
                    if (f == null) continue;
                    findings.Add(new AiSocFinding {
                        Id = "yara:" + (f.RuleName ?? string.Empty) + ":" +
                            (f.Sha256 ?? f.Target ?? string.Empty),
                        Source = AiSocSource.Yara,
                        Severity = AiSocSeverity.High,
                        TitleEn = "YARA rule match: " + (f.RuleName ?? "(unnamed rule)"),
                        TitleVi = "Khớp luật YARA: " + (f.RuleName ?? "(luật không tên)"),
                        TitleZh = "YARA 规则命中：" + (f.RuleName ?? "（未命名规则）"),
                        Evidence = "target: " + (f.Target ?? "N/A") +
                            (f.ProcessId > 0 ? " | pid: " + f.ProcessId : string.Empty) +
                            " | sha256: " + (string.IsNullOrEmpty(f.Sha256) ? "N/A" : f.Sha256),
                        ObservedUtc = observed,
                        DeepLinkTarget = "yara",
                        MitreTechniqueId = "T1204.002",
                        MitreTechniqueName = "User Execution: Malicious File",
                        GroupKey = "yara-match"
                    });
                }
            }
            if (YaraScannerHelper.IsIncomplete(result)) {
                findings.Add(new AiSocFinding {
                    Id = "yara:incomplete:" + observed.Ticks,
                    Source = AiSocSource.Yara,
                    Severity = AiSocSeverity.Medium,
                    TitleEn = "Last YARA scan did not complete (cancelled, timed out or errored)",
                    TitleVi = "Lần quét YARA gần nhất chưa hoàn tất (đã hủy, quá thời gian hoặc lỗi)",
                    TitleZh = "上次 YARA 扫描未完成（已取消、超时或出错）",
                    Evidence = "verdict: incomplete" +
                        (result.Errors != null && result.Errors.Count > 0
                            ? " | errors: " + result.Errors.Count : string.Empty),
                    ObservedUtc = observed,
                    DeepLinkTarget = "yara",
                    GroupKey = "yara-incomplete"
                });
            }
            return findings;
        }

        // ---------------- live collection (owning engines only) ----------------

        internal sealed class CollectResult {
            public List<AiSocFinding> Findings { get; set; } = new List<AiSocFinding>();
            public List<AiSocSignalHealth> Health { get; set; } = new List<AiSocSignalHealth>();
            public List<AiSocIncident> Incidents { get; set; } = new List<AiSocIncident>();
            public DateTime CollectedUtc { get; set; }
        }

        /// <summary>Collect current signals. Blocking (CIS probe):
        /// call from a background task, never the UI thread. Each
        /// source fails independently into an honest Error health row;
        /// one broken source never hides the others.</summary>
        internal static CollectResult CollectLive()
        {
            var result = new CollectResult { CollectedUtc = DateTime.UtcNow };
            CollectCis(result);
            CollectYara(result);
            CollectHistory(result);
            result.Incidents = Correlate(result.Findings);
            return result;
        }

        static void CollectCis(CollectResult result)
        {
            DateTime now = DateTime.UtcNow;
            try {
                List<CisBenchmarkHelper.CisControl> controls =
                    CisBenchmarkHelper.GetCatalogControls();
                CisScoringProfile profile = CisBenchmarkHelper.LoadSavedProfile();
                CisBenchmarkHelper.ProbeAll(controls, profile);
                CisBenchmarkHelper.CisScore score =
                    CisBenchmarkHelper.ComputeScore(controls);
                List<AiSocFinding> findings = FromCisControls(controls, now);
                result.Findings.AddRange(findings);
                result.Health.Add(new AiSocSignalHealth {
                    Source = AiSocSource.Cis,
                    State = AiSocSignalState.Ran,
                    ObservedUtc = now,
                    FindingCount = findings.Count,
                    DetailEn = string.Format(CultureInfo.InvariantCulture,
                        "Probed {0} controls ({1}): {2} pass, {3} fail, {4} N/A. Apply/restore stays in the CIS tab.",
                        score.Total, CisBenchmarkHelper.ProfileName(profile),
                        score.Pass, score.Fail, score.NotApplicable),
                    DetailVi = string.Format(CultureInfo.InvariantCulture,
                        "Đã kiểm tra {0} mục ({1}): {2} đạt, {3} không đạt, {4} N/A. Áp dụng/khôi phục vẫn ở tab CIS.",
                        score.Total, CisBenchmarkHelper.ProfileName(profile),
                        score.Pass, score.Fail, score.NotApplicable),
                    DetailZh = string.Format(CultureInfo.InvariantCulture,
                        "已检查 {0} 项（{1}）：{2} 通过，{3} 未通过，{4} 项 N/A。应用/还原仍在 CIS 页中进行。",
                        score.Total, CisBenchmarkHelper.ProfileName(profile),
                        score.Pass, score.Fail, score.NotApplicable)
                });
            } catch (Exception ex) {
                result.Health.Add(ErrorHealth(AiSocSource.Cis, now, ex));
            }
        }

        static void CollectYara(CollectResult result)
        {
            DateTime now = DateTime.UtcNow;
            try {
                YaraScannerHelper.ScanResult last =
                    YaraScannerHelper.ReportStore.Last;
                if (last == null) {
                    result.Health.Add(new AiSocSignalHealth {
                        Source = AiSocSource.Yara,
                        State = AiSocSignalState.NotRun,
                        ObservedUtc = now,
                        FindingCount = 0,
                        DetailEn = "No YARA scan has run in this session yet. AiSOC does not start scans; run one in the YARA tab.",
                        DetailVi = "Chưa có lần quét YARA nào trong phiên này. AiSOC không tự quét; hãy chạy quét ở tab YARA.",
                        DetailZh = "本次会话尚未运行 YARA 扫描。AiSOC 不会自行扫描；请在 YARA 页中运行。"
                    });
                    return;
                }
                List<AiSocFinding> findings = FromYaraResult(last);
                result.Findings.AddRange(findings);
                DateTime finished = last.FinishedUtc != default(DateTime)
                    ? last.FinishedUtc : last.StartedUtc;
                bool stale = finished != default(DateTime) &&
                    now - finished > YaraStaleAfter;
                string verdict = YaraScannerHelper.VerdictToken(
                    YaraScannerHelper.VerdictOf(last));
                result.Health.Add(new AiSocSignalHealth {
                    Source = AiSocSource.Yara,
                    State = stale ? AiSocSignalState.Stale : AiSocSignalState.Ran,
                    ObservedUtc = finished,
                    FindingCount = findings.Count,
                    DetailEn = "Last operator scan verdict: " + verdict +
                        " (finished " + FormatUtc(finished) + " UTC)." +
                        (stale ? " Older than 24 h: labelled stale." : string.Empty) +
                        " Quarantine stays manual in the YARA tab.",
                    DetailVi = "Kết quả lần quét gần nhất: " + verdict +
                        " (xong lúc " + FormatUtc(finished) + " UTC)." +
                        (stale ? " Quá 24 giờ: đánh dấu cũ." : string.Empty) +
                        " Cách ly vẫn thủ công ở tab YARA.",
                    DetailZh = "上次操作员扫描结果：" + verdict +
                        "（完成于 " + FormatUtc(finished) + " UTC）。" +
                        (stale ? " 已超过 24 小时：标记为过期。" : string.Empty) +
                        " 隔离仍在 YARA 页中手动进行。"
                });
            } catch (Exception ex) {
                result.Health.Add(ErrorHealth(AiSocSource.Yara, now, ex));
            }
        }

        static void CollectHistory(CollectResult result)
        {
            DateTime now = DateTime.UtcNow;
            try {
                List<ScanHistoryEntry> entries = ScanHistoryStore.LoadAll();
                if (entries.Count == 0) {
                    result.Health.Add(new AiSocSignalHealth {
                        Source = AiSocSource.History,
                        State = AiSocSignalState.NotRun,
                        ObservedUtc = now,
                        DetailEn = "No scan/report history recorded yet.",
                        DetailVi = "Chưa có lịch sử quét/báo cáo nào được ghi.",
                        DetailZh = "尚未记录扫描/报告历史。"
                    });
                    return;
                }
                ScanHistoryEntry latest = entries[0];
                result.Health.Add(new AiSocSignalHealth {
                    Source = AiSocSource.History,
                    State = AiSocSignalState.Ran,
                    ObservedUtc = latest.CreatedUtc,
                    DetailEn = entries.Count + " history entr" +
                        (entries.Count == 1 ? "y" : "ies") + "; latest: " +
                        latest.Kind + " - " + latest.Status +
                        " (" + FormatUtc(latest.CreatedUtc) + " UTC).",
                    DetailVi = entries.Count + " mục lịch sử; mới nhất: " +
                        latest.Kind + " - " + latest.Status +
                        " (" + FormatUtc(latest.CreatedUtc) + " UTC).",
                    DetailZh = entries.Count + " 条历史记录；最新：" +
                        latest.Kind + " - " + latest.Status +
                        "（" + FormatUtc(latest.CreatedUtc) + " UTC）。"
                });
            } catch (Exception ex) {
                result.Health.Add(ErrorHealth(AiSocSource.History, now, ex));
            }
        }

        static AiSocSignalHealth ErrorHealth(AiSocSource source,
            DateTime now, Exception ex)
        {
            string kind = ex != null ? ex.GetType().Name : "Error";
            return new AiSocSignalHealth {
                Source = source,
                State = AiSocSignalState.Error,
                ObservedUtc = now,
                DetailEn = "Signal could not be read (" + kind + "). Shown as an error, never as a pass. See the app log.",
                DetailVi = "Không đọc được tín hiệu (" + kind + "). Hiển thị là lỗi, không bao giờ là đạt. Xem nhật ký ứng dụng.",
                DetailZh = "无法读取信号（" + kind + "）。显示为错误，绝不显示为通过。请查看应用日志。"
            };
        }

        internal static string FormatUtc(DateTime utc)
        {
            return utc == default(DateTime)
                ? "N/A"
                : utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        // ---------------- correlation + explainable score ----------------

        /// <summary>Deterministic correlation rules:
        /// CORR-1 YARA match + High/Critical CIS gaps (possible
        /// compromise on a weakly hardened machine) when both exist;
        /// CORR-2 remaining YARA matches; CORR-3 incomplete YARA
        /// scan; CORR-4 CIS gaps grouped by category. Score = sum of
        /// severity points + 10 when two or more sources contribute
        /// + 5 when a YARA match is present, capped at 100, with a
        /// breakdown line for every contributor.</summary>
        internal static List<AiSocIncident> Correlate(IList<AiSocFinding> findings)
        {
            var incidents = new List<AiSocIncident>();
            if (findings == null || findings.Count == 0) return incidents;
            var remaining = new List<AiSocFinding>(findings);

            List<AiSocFinding> yaraMatches = remaining.FindAll(
                f => f.GroupKey == "yara-match");
            List<AiSocFinding> cisSevere = remaining.FindAll(
                f => f.Source == AiSocSource.Cis &&
                     f.Severity >= AiSocSeverity.High);
            if (yaraMatches.Count > 0 && cisSevere.Count > 0) {
                var group = new List<AiSocFinding>();
                group.AddRange(yaraMatches);
                group.AddRange(cisSevere);
                incidents.Add(MakeIncident("CORR-1",
                    "YARA match on a machine with serious hardening gaps",
                    "Khớp YARA trên máy có lỗ hổng tăng cường bảo mật nghiêm trọng",
                    "存在严重加固缺口的机器上出现 YARA 命中", group));
                foreach (AiSocFinding f in group) remaining.Remove(f);
            } else if (yaraMatches.Count > 0) {
                incidents.Add(MakeIncident("CORR-2",
                    "YARA rule match needs operator review",
                    "Khớp luật YARA cần người vận hành xem xét",
                    "YARA 规则命中需要操作员审查", yaraMatches));
                foreach (AiSocFinding f in yaraMatches) remaining.Remove(f);
            }

            List<AiSocFinding> incomplete = remaining.FindAll(
                f => f.GroupKey == "yara-incomplete");
            if (incomplete.Count > 0) {
                incidents.Add(MakeIncident("CORR-3",
                    "YARA coverage incomplete - result cannot be read as clean",
                    "Phạm vi quét YARA chưa đầy đủ - không thể coi là sạch",
                    "YARA 覆盖不完整——结果不能视为干净", incomplete));
                foreach (AiSocFinding f in incomplete) remaining.Remove(f);
            }

            var byGroup = new Dictionary<string, List<AiSocFinding>>(
                StringComparer.Ordinal);
            var groupOrder = new List<string>();
            foreach (AiSocFinding f in remaining) {
                string key = string.IsNullOrEmpty(f.GroupKey)
                    ? SourceToken(f.Source) : f.GroupKey;
                List<AiSocFinding> list;
                if (!byGroup.TryGetValue(key, out list)) {
                    list = new List<AiSocFinding>();
                    byGroup[key] = list;
                    groupOrder.Add(key);
                }
                list.Add(f);
            }
            foreach (string key in groupOrder) {
                List<AiSocFinding> group = byGroup[key];
                string category = key.StartsWith("cis:", StringComparison.Ordinal)
                    ? key.Substring(4) : key;
                incidents.Add(MakeIncident("CORR-4",
                    "Hardening gaps: " + category,
                    "Lỗ hổng tăng cường bảo mật: " + category,
                    "加固缺口：" + category, group));
            }

            incidents.Sort((a, b) => {
                int byScore = b.Score.CompareTo(a.Score);
                return byScore != 0 ? byScore
                    : string.Compare(a.Id, b.Id, StringComparison.Ordinal);
            });
            return incidents;
        }

        static AiSocIncident MakeIncident(string ruleId, string titleEn,
            string titleVi, string titleZh, List<AiSocFinding> group)
        {
            var incident = new AiSocIncident {
                RuleId = ruleId,
                TitleEn = titleEn,
                TitleVi = titleVi,
                TitleZh = titleZh,
                Findings = new List<AiSocFinding>(group)
            };
            incident.Findings.Sort((a, b) => {
                int bySeverity = b.Severity.CompareTo(a.Severity);
                return bySeverity != 0 ? bySeverity
                    : string.Compare(a.Id, b.Id, StringComparison.Ordinal);
            });
            incident.Id = ruleId + ":" + (incident.Findings.Count > 0
                ? incident.Findings[0].Id : "empty");
            int score = 0;
            var sources = new HashSet<AiSocSource>();
            bool hasYaraMatch = false;
            foreach (AiSocFinding f in incident.Findings) {
                int points = SeverityPoints(f.Severity);
                score += points;
                sources.Add(f.Source);
                if (f.GroupKey == "yara-match") hasYaraMatch = true;
                if (f.Severity > incident.MaxSeverity)
                    incident.MaxSeverity = f.Severity;
                // Finding id (not title) keeps the breakdown
                // language-neutral and exactly auditable.
                incident.ScoreBreakdown.Add("+" + points + " " +
                    SeverityToken(f.Severity) + " " + SourceToken(f.Source) +
                    " " + f.Id);
            }
            if (sources.Count >= 2) {
                score += 10;
                incident.ScoreBreakdown.Add(
                    "+10 correlation: two or more independent sources");
            }
            if (hasYaraMatch) {
                score += 5;
                incident.ScoreBreakdown.Add(
                    "+5 correlation: YARA rule match present");
            }
            if (score > 100) {
                incident.ScoreBreakdown.Add(
                    "capped at 100 (raw " + score + ")");
                score = 100;
            }
            incident.Score = score;
            return incident;
        }

        // ---------------- decision ledger ----------------

        internal static string LedgerPath
        {
            get {
                return Path.Combine(SecretProtectionHelper.AppDataFolder,
                    "aisoc-ledger.json");
            }
        }

        const int MaxLedgerEntries = 1000;
        static readonly object LedgerGate = new object();

        sealed class LedgerFile {
            [JsonProperty("version")] public int Version { get; set; } = 1;
            [JsonProperty("entries")]
            public List<AiSocLedgerEntry> Entries { get; set; } =
                new List<AiSocLedgerEntry>();
        }

        /// <summary>Newest first. Empty when nothing recorded yet.</summary>
        internal static List<AiSocLedgerEntry> LoadLedger()
        {
            lock (LedgerGate) {
                List<AiSocLedgerEntry> copy =
                    new List<AiSocLedgerEntry>(ReadLedgerLocked().Entries);
                copy.Sort((a, b) => b.CreatedUtc.CompareTo(a.CreatedUtc));
                return copy;
            }
        }

        /// <summary>Append one operator decision. Human approval is
        /// enforced here, not only in the UI: acknowledge/suppress
        /// require a non-empty reason, suppress requires a future
        /// expiry. Returns false (nothing written) when refused.</summary>
        internal static bool AppendDecision(string action, string findingId,
            string incidentId, string reason, DateTime? expiresUtc)
        {
            string cleanAction = (action ?? string.Empty).Trim().ToLowerInvariant();
            if (cleanAction != "collect" && cleanAction != "acknowledge" &&
                cleanAction != "suppress" && cleanAction != "export")
                return false;
            if ((cleanAction == "acknowledge" || cleanAction == "suppress") &&
                string.IsNullOrWhiteSpace(reason))
                return false;
            if (cleanAction == "suppress" &&
                (!expiresUtc.HasValue || expiresUtc.Value <= DateTime.UtcNow))
                return false;
            try {
                lock (LedgerGate) {
                    LedgerFile store = ReadLedgerLocked();
                    store.Entries.Add(new AiSocLedgerEntry {
                        Id = Guid.NewGuid().ToString("N"),
                        CreatedUtc = DateTime.UtcNow,
                        Action = cleanAction,
                        FindingId = Clean(findingId, 300),
                        IncidentId = Clean(incidentId, 300),
                        Reason = Clean(reason, 500),
                        ExpiresUtc = expiresUtc
                    });
                    while (store.Entries.Count > MaxLedgerEntries)
                        store.Entries.RemoveAt(0);
                    WriteLedgerLocked(store);
                }
                return true;
            } catch (Exception ex) {
                Logger.LogError("AiSocCore.AppendDecision",
                    "AiSOC ledger entry could not be recorded.",
                    ex.GetType().Name);
                return false;
            }
        }

        /// <summary>Latest live decision for a finding:
        /// "suppress", "acknowledge" or null. Expired suppressions
        /// stop applying but remain in the audit list.</summary>
        internal static string DecisionFor(string findingId,
            IList<AiSocLedgerEntry> ledger, DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(findingId) || ledger == null) return null;
            AiSocLedgerEntry latest = null;
            foreach (AiSocLedgerEntry e in ledger) {
                if (e == null || e.FindingId != findingId) continue;
                if (e.Action != "acknowledge" && e.Action != "suppress") continue;
                if (latest == null || e.CreatedUtc > latest.CreatedUtc)
                    latest = e;
            }
            if (latest == null) return null;
            if (latest.Action == "suppress" && latest.ExpiresUtc.HasValue &&
                latest.ExpiresUtc.Value <= nowUtc)
                return null;
            return latest.Action;
        }

        static string Clean(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            string clean = Regex.Replace(value, @"https?://\S+", "[url redacted]");
            clean = Regex.Replace(clean,
                @"(?i)\b(password|passwd|pwd)\b(\s*[:=]\s*)\S+", "$1$2[redacted]");
            clean = clean.Replace("\r", " ").Replace("\n", " ").Trim();
            if (clean.Length > maxLength)
                clean = clean.Substring(0, maxLength) + "...";
            return clean;
        }

        static LedgerFile ReadLedgerLocked()
        {
            try {
                if (!File.Exists(LedgerPath)) return new LedgerFile();
                string json = File.ReadAllText(LedgerPath, Encoding.UTF8);
                LedgerFile store = JsonConvert.DeserializeObject<LedgerFile>(json);
                if (store == null) return new LedgerFile();
                if (store.Entries == null)
                    store.Entries = new List<AiSocLedgerEntry>();
                return store;
            } catch (Exception ex) {
                Logger.LogError("AiSocCore.ReadLedger",
                    "AiSOC ledger could not be read; starting from an empty view.",
                    ex.GetType().Name);
                return new LedgerFile();
            }
        }

        static void WriteLedgerLocked(LedgerFile store)
        {
            Directory.CreateDirectory(SecretProtectionHelper.AppDataFolder);
            string path = LedgerPath;
            string json = JsonConvert.SerializeObject(store, Formatting.Indented);
            string tempFile = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                using (FileStream fs = new FileStream(tempFile, FileMode.CreateNew,
                           FileAccess.Write, FileShare.None, 4096,
                           FileOptions.WriteThrough)) {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(true);
                }
                if (File.Exists(path)) File.Replace(tempFile, path, null);
                else File.Move(tempFile, path);
            } finally {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        // ---------------- redacted export ----------------

        /// <summary>Plain-text incident export, redacted with the
        /// operator's Reports redaction settings (privacy-first
        /// defaults) before it leaves this method, with a SHA-256 of
        /// the redacted body appended. Local file only; AiSOC sends
        /// nothing anywhere.</summary>
        internal static string BuildRedactedExport(CollectResult collect,
            IList<AiSocLedgerEntry> ledger, ReportRedactionOptions options)
        {
            var sb = new StringBuilder();
            sb.AppendLine("AIO PC Doctor - AiSOC Security Operations export");
            sb.AppendLine("Collected (UTC): " + (collect != null
                ? FormatUtc(collect.CollectedUtc) : "N/A"));
            sb.AppendLine("Rules-only local correlation. No auto-fix was performed. " +
                "MITRE ATT&CK mapping is indicative only. " +
                "No findings never means this PC is safe.");
            sb.AppendLine();
            sb.AppendLine("== Signal health ==");
            if (collect != null)
                foreach (AiSocSignalHealth h in collect.Health)
                    sb.AppendLine(SourceToken(h.Source) + " | " + h.State +
                        " | findings: " + h.FindingCount + " | " + h.DetailEn);
            sb.AppendLine();
            sb.AppendLine("== Incidents (triage queue) ==");
            if (collect == null || collect.Incidents.Count == 0)
                sb.AppendLine("(no incidents from the signals that ran; " +
                    "check signal health above before drawing conclusions)");
            if (collect != null)
                foreach (AiSocIncident incident in collect.Incidents) {
                    sb.AppendLine("[" + incident.Score + "/100] " +
                        SeverityToken(incident.MaxSeverity) + " " +
                        incident.RuleId + " " + incident.TitleEn);
                    foreach (string line in incident.ScoreBreakdown)
                        sb.AppendLine("  score " + line);
                    foreach (AiSocFinding f in incident.Findings) {
                        string decision = DecisionFor(f.Id, ledger, DateTime.UtcNow);
                        sb.AppendLine("  - " + SeverityToken(f.Severity) + " " +
                            SourceToken(f.Source) + " " + f.TitleEn +
                            " | MITRE (indicative): " + f.MitreText +
                            (decision != null ? " | operator: " + decision : string.Empty));
                        sb.AppendLine("    evidence: " + f.Evidence);
                    }
                }
            sb.AppendLine();
            sb.AppendLine("== Operator ledger (latest 50) ==");
            if (ledger != null) {
                int shown = 0;
                foreach (AiSocLedgerEntry e in ledger) {
                    if (shown++ >= 50) break;
                    sb.AppendLine(FormatUtc(e.CreatedUtc) + " UTC | " + e.Action +
                        (string.IsNullOrEmpty(e.FindingId)
                            ? string.Empty : " | " + e.FindingId) +
                        (string.IsNullOrEmpty(e.Reason)
                            ? string.Empty : " | reason: " + e.Reason) +
                        (e.ExpiresUtc.HasValue
                            ? " | expires " + FormatUtc(e.ExpiresUtc.Value) + " UTC"
                            : string.Empty));
                }
            }
            string body = sb.ToString();
            string redacted = ReportRedactionHelper.Redact(body,
                options ?? new ReportRedactionOptions());
            return redacted + Environment.NewLine +
                "SHA-256 (redacted body above): " + Sha256Hex(redacted) +
                Environment.NewLine;
        }

        internal static string Sha256Hex(string text)
        {
            using (SHA256 sha = SHA256.Create()) {
                byte[] hash = sha.ComputeHash(
                    new UTF8Encoding(false).GetBytes(text ?? string.Empty));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
