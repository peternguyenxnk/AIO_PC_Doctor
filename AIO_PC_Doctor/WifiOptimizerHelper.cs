using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Read-only Wi-Fi Optimizer engine for Wi-Fi Analyzer.
    /// Reads only real data exposed by Windows (netsh wlan + gateway Ping).
    /// Never modifies Wi-Fi, adapter, router, or controller settings.
    /// Any metric Windows cannot provide is left null/N/A with a clear reason.
    /// </summary>
    internal static class WifiOptimizerHelper {
        internal enum WifiBand { Unknown, Band24GHz, Band5GHz, Band6GHz }
        internal enum SignalTier { Weak, Fair, Good, Excellent }

        internal const int WeakSignalThreshold = 40;
        internal const int FairSignalThreshold = 60;
        internal const int GoodSignalThreshold = 80;
        internal const int MaxHistorySamples = 180;

        /// <summary>Read-only abstraction prepared for future UniFi Controller integration.
        /// Current release ships only DisconnectedControllerProvider (no credentials, no API calls).</summary>
        internal interface IWifiControllerProvider {
            bool IsConnected { get; }
            string ProviderName { get; }
            bool HasPerApClientCounts { get; }
            bool HasRealTxPower { get; }
            bool HasLoadBalanceMetrics { get; }
            bool HasRoamingEvents { get; }
            bool HasAirtimeUtilization { get; }
            string LimitationSummary(int langIndex);
        }

        internal sealed class DisconnectedControllerProvider : IWifiControllerProvider {
            public bool IsConnected { get { return false; } }
            public string ProviderName { get { return "Local Windows Scan Only"; } }
            public bool HasPerApClientCounts { get { return false; } }
            public bool HasRealTxPower { get { return false; } }
            public bool HasLoadBalanceMetrics { get { return false; } }
            public bool HasRoamingEvents { get { return false; } }
            public bool HasAirtimeUtilization { get { return false; } }

            public string LimitationSummary(int langIndex)
            {
                if (langIndex == 1)
                    return "Chưa kết nối bộ điều khiển Wi-Fi: ứng dụng không biết chính xác số thiết bị trên từng AP, tín hiệu từng thiết bị, công suất phát thật (Tx Power), cân bằng tải, chuyển vùng (roaming) và thời gian chiếm sóng (airtime). Các mục này hiển thị N/A, không suy đoán.";
                if (langIndex == 2)
                    return "未连接 Wi-Fi 控制器：无法准确获取每个 AP 的终端数、终端信号、真实发射功率（Tx Power）、负载均衡、漫游事件和空口占用率（airtime）。相关指标显示为 N/A，不作猜测。";
                return "No Wi-Fi controller connected: exact client count per AP, per-client signal, real Tx power, load balancing, roaming events, and airtime utilization are unavailable from a Windows scan. These show N/A and are never guessed.";
            }
        }

        internal sealed class WifiBssInfo {
            public string Ssid { get; set; }
            public string Bssid { get; set; }
            public int SignalPercent { get; set; }
            public int EstimatedDbm { get; set; }
            public WifiBand Band { get; set; }
            public int Channel { get; set; }
            public int? ChannelWidthMhz { get; set; }
            public string ChannelWidthNote { get; set; }
            public string RadioType { get; set; }
            public string Authentication { get; set; }
            public string Encryption { get; set; }
            public bool IsWeakSecurity { get; set; }
            public bool IsConnected { get; set; }
        }

        internal sealed class WifiInterfaceInfo {
            public bool Connected { get; set; }
            public string AdapterName { get; set; }
            public string Ssid { get; set; }
            public string Bssid { get; set; }
            public int SignalPercent { get; set; }
            public int EstimatedDbm { get; set; }
            public WifiBand Band { get; set; }
            public int Channel { get; set; }
            public int? ChannelWidthMhz { get; set; }
            public string ChannelWidthNote { get; set; }
            public double? RxRateMbps { get; set; }
            public double? TxRateMbps { get; set; }
            public string RadioType { get; set; }
            public string Authentication { get; set; }
            public string Encryption { get; set; }
            public string GatewayAddress { get; set; }
            public long? GatewayLatencyMs { get; set; }
            public string GatewayLatencyNote { get; set; }
            public string Reason { get; set; }
        }

        internal sealed class ChannelMetric {
            public WifiBand Band { get; set; }
            public int Channel { get; set; }
            public int DirectCount { get; set; }
            public int OverlapCount { get; set; }
            public int InterferenceScore { get; set; }
            public bool IsRecommended { get; set; }
        }

        internal sealed class SignalSample {
            public DateTime Timestamp { get; set; }
            public int SignalPercent { get; set; }
            public int EstimatedDbm { get; set; }
            public bool Connected { get; set; }
            public bool IsWeak { get; set; }
        }

        internal sealed class HealthDeduction {
            public int Points { get; set; }
            public string Code { get; set; }
            public string ReasonEn { get; set; }
            public string ReasonVi { get; set; }
            public string ReasonZh { get; set; }
            public string FixEn { get; set; }
            public string FixVi { get; set; }
            public string FixZh { get; set; }

            public string Reason(int langIndex)
            {
                return langIndex == 1 ? ReasonVi : langIndex == 2 ? ReasonZh : ReasonEn;
            }

            public string Fix(int langIndex)
            {
                return langIndex == 1 ? FixVi : langIndex == 2 ? FixZh : FixEn;
            }
        }

        internal sealed class HealthReport {
            public int Score { get; set; }
            public int CoverageScore { get; set; }
            public int TotalBssids { get; set; }
            public int WeakCount { get; set; }
            public int DistWeak { get; set; }
            public int DistFair { get; set; }
            public int DistGood { get; set; }
            public int DistExcellent { get; set; }
            public readonly List<HealthDeduction> Deductions = new List<HealthDeduction>();
        }

        internal sealed class WifiScanSnapshot {
            public DateTime Timestamp { get; set; }
            public WifiInterfaceInfo Interface { get; set; }
            public List<WifiBssInfo> Bssids { get; set; }
            public List<ChannelMetric> Channels24 { get; set; }
            public List<ChannelMetric> Channels5 { get; set; }
            public List<ChannelMetric> Channels6 { get; set; }
            public HealthReport Health { get; set; }
            public IWifiControllerProvider Controller { get; set; }
            public string StatusMessage { get; set; }
        }

        // ---------------- Pure conversions & classification ----------------

        internal static int EstimateDbm(int signalPercent)
        {
            int clamped = Math.Max(0, Math.Min(100, signalPercent));
            return (clamped / 2) - 100;
        }

        internal static SignalTier ClassifySignal(int signalPercent)
        {
            if (signalPercent < WeakSignalThreshold) return SignalTier.Weak;
            if (signalPercent < FairSignalThreshold) return SignalTier.Fair;
            if (signalPercent < GoodSignalThreshold) return SignalTier.Good;
            return SignalTier.Excellent;
        }

        internal static string BandLabel(WifiBand band)
        {
            switch (band)
            {
                case WifiBand.Band24GHz: return "2.4 GHz";
                case WifiBand.Band5GHz: return "5 GHz";
                case WifiBand.Band6GHz: return "6 GHz";
                default: return "N/A";
            }
        }

        internal static WifiBand InferBand(int channel, string bandHint)
        {
            string hint = (bandHint ?? string.Empty).ToLowerInvariant();
            if (hint.Contains("6 ghz") || hint.Contains("6ghz")) return WifiBand.Band6GHz;
            if (hint.Contains("5 ghz") || hint.Contains("5ghz")) return WifiBand.Band5GHz;
            if (hint.Contains("2.4 ghz") || hint.Contains("2.4ghz")) return WifiBand.Band24GHz;
            if (channel >= 1 && channel <= 14) return WifiBand.Band24GHz;
            if (channel >= 32 && channel <= 177) return WifiBand.Band5GHz;
            if (channel > 177) return WifiBand.Band6GHz;
            return WifiBand.Unknown;
        }

        internal static string SecurityDisplay(WifiBssInfo info)
        {
            if (info == null) return "N/A";
            string auth = string.IsNullOrWhiteSpace(info.Authentication) ? "Unknown" : info.Authentication.Trim();
            string enc = string.IsNullOrWhiteSpace(info.Encryption) ? string.Empty : info.Encryption.Trim();
            return enc.Length > 0 ? auth + " / " + enc : auth;
        }

        // ---------------- Netsh parsing (pure, unit-tested) ----------------

        static readonly Regex SsidHeaderRx = new Regex(@"^SSID\s+\d+\s*:\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex BssidRx = new Regex(@"([0-9A-Fa-f]{2}[:\-]){5}[0-9A-Fa-f]{2}", RegexOptions.Compiled);
        static readonly Regex SignalRx = new Regex(@"(\d+)\s*%", RegexOptions.Compiled);
        static readonly Regex RadioRx = new Regex(@"802\.11[a-zA-Z0-9/]+", RegexOptions.Compiled);
        static readonly Regex WidthRx = new Regex(@"(\d+)\s*MHz", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex NumberRx = new Regex(@"(\d+(?:[.,]\d+)?)", RegexOptions.Compiled);

        internal static List<WifiBssInfo> ParseNetworksBssidOutput(string output, string connectedBssid)
        {
            var list = new List<WifiBssInfo>();
            if (string.IsNullOrWhiteSpace(output)) return list;

            string normConnected = NormalizeBssid(connectedBssid);
            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string curSsid = null;
            string curAuth = "Unknown";
            string curEnc = string.Empty;
            WifiBssInfo curBss = null;

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                Match ssidM = SsidHeaderRx.Match(line);
                if (ssidM.Success)
                {
                    if (curBss != null) FinalizeBss(curBss, normConnected, list);
                    curBss = null;
                    string s = ssidM.Groups[1].Value.Trim();
                    curSsid = string.IsNullOrEmpty(s) ? "(Hidden Network)" : s;
                    curAuth = "Unknown";
                    curEnc = string.Empty;
                    continue;
                }

                if (curSsid == null) continue;

                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string key = line.Substring(0, colon).Trim();
                string val = line.Substring(colon + 1).Trim();
                string keyLow = key.ToLowerInvariant();

                if (keyLow.StartsWith("bssid", StringComparison.Ordinal))
                {
                    Match bm = BssidRx.Match(val);
                    if (bm.Success)
                    {
                        if (curBss != null) FinalizeBss(curBss, normConnected, list);
                        curBss = new WifiBssInfo
                        {
                            Ssid = curSsid,
                            Bssid = NormalizeBssid(bm.Value),
                            Authentication = curAuth,
                            Encryption = curEnc,
                            RadioType = "N/A",
                            ChannelWidthNote = "Not exposed by Windows netsh"
                        };
                    }
                    continue;
                }

                if (curBss == null)
                {
                    if (keyLow.Contains("auth") || keyLow.Contains("xác thực") || keyLow.Contains("身份验证"))
                        curAuth = string.IsNullOrEmpty(val) ? "Unknown" : val;
                    else if (keyLow.Contains("encrypt") || keyLow.Contains("cipher") || keyLow.Contains("mã hóa") || keyLow.Contains("加密"))
                        curEnc = val;
                    continue;
                }

                if (keyLow.Contains("signal") || keyLow.Contains("tín hiệu") || keyLow.Contains("信号"))
                {
                    Match sm = SignalRx.Match(val);
                    int sig;
                    if (sm.Success && int.TryParse(sm.Groups[1].Value, out sig))
                    {
                        curBss.SignalPercent = Math.Max(0, Math.Min(100, sig));
                        curBss.EstimatedDbm = EstimateDbm(curBss.SignalPercent);
                    }
                }
                else if (keyLow.Contains("radio") || keyLow.Contains("vô tuyến") || keyLow.Contains("无线"))
                {
                    Match rm = RadioRx.Match(val);
                    curBss.RadioType = rm.Success ? rm.Value : val;
                }
                else if (keyLow.Contains("band") || keyLow.Contains("băng") || keyLow.Contains("频段"))
                {
                    curBss.Band = InferBand(curBss.Channel, val);
                }
                else if (keyLow.Contains("width") || keyLow.Contains("độ rộng") || keyLow.Contains("宽度"))
                {
                    Match wm = WidthRx.Match(val);
                    int mhz;
                    if (wm.Success && int.TryParse(wm.Groups[1].Value, out mhz))
                    {
                        curBss.ChannelWidthMhz = mhz;
                        curBss.ChannelWidthNote = null;
                    }
                }
                else if (keyLow.Contains("channel") || keyLow.Contains("kênh") || keyLow.Contains("信道"))
                {
                    int ch;
                    if (int.TryParse(val, out ch) && ch > 0)
                    {
                        curBss.Channel = ch;
                        if (curBss.Band == WifiBand.Unknown)
                            curBss.Band = InferBand(ch, null);
                    }
                }
            }

            if (curBss != null) FinalizeBss(curBss, normConnected, list);
            return list.OrderByDescending(b => b.SignalPercent).ThenBy(b => b.Ssid).ToList();
        }

        static void FinalizeBss(WifiBssInfo bss, string normConnected, List<WifiBssInfo> list)
        {
            if (bss.Band == WifiBand.Unknown && bss.Channel > 0)
                bss.Band = InferBand(bss.Channel, null);
            bss.EstimatedDbm = EstimateDbm(bss.SignalPercent);
            bss.IsWeakSecurity = SuppCHelpers.IsWeakSecurity(bss.Authentication);
            bss.IsConnected = !string.IsNullOrEmpty(normConnected) &&
                string.Equals(bss.Bssid, normConnected, StringComparison.OrdinalIgnoreCase);
            list.Add(bss);
        }

        internal static WifiInterfaceInfo ParseInterfaceOutput(string output)
        {
            var info = new WifiInterfaceInfo
            {
                Connected = false,
                ChannelWidthNote = "Not exposed by Windows netsh",
                GatewayLatencyNote = "Not measured"
            };
            if (string.IsNullOrWhiteSpace(output))
            {
                info.Reason = "No output from netsh wlan show interfaces";
                return info;
            }

            string bandHint = null;
            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string key = line.Substring(0, colon).Trim();
                string val = line.Substring(colon + 1).Trim();
                string keyLow = key.ToLowerInvariant();
                string valLow = val.ToLowerInvariant();

                if (keyLow == "name" || keyLow == "tên" || keyLow == "名称")
                    info.AdapterName = val;
                else if (keyLow == "state" || keyLow == "trạng thái" || keyLow == "状态")
                    info.Connected = valLow.Contains("connected") && !valLow.Contains("disconnected")
                        || valLow.Contains("đã kết nối") || valLow.Contains("已连接");
                else if (keyLow == "ssid")
                    info.Ssid = val;
                else if (keyLow == "bssid" || keyLow.Contains("ap bssid"))
                {
                    Match bm = BssidRx.Match(val);
                    if (bm.Success) info.Bssid = NormalizeBssid(bm.Value);
                }
                else if (keyLow.Contains("band") || keyLow.Contains("băng") || keyLow.Contains("频段"))
                    bandHint = val;
                else if (keyLow.Contains("radio") || keyLow.Contains("vô tuyến") || keyLow.Contains("无线"))
                {
                    Match rm = RadioRx.Match(val);
                    info.RadioType = rm.Success ? rm.Value : val;
                }
                else if (keyLow.Contains("auth") || keyLow.Contains("xác thực") || keyLow.Contains("身份验证"))
                    info.Authentication = val;
                else if (keyLow.Contains("cipher") || keyLow.Contains("encrypt") || keyLow.Contains("mã hóa") || keyLow.Contains("加密"))
                    info.Encryption = val;
                else if (keyLow.Contains("channel") || keyLow.Contains("kênh") || keyLow.Contains("信道"))
                {
                    int ch;
                    if (int.TryParse(val, out ch) && ch > 0) info.Channel = ch;
                }
                else if (keyLow.Contains("width") || keyLow.Contains("độ rộng") || keyLow.Contains("宽度"))
                {
                    Match wm = WidthRx.Match(val);
                    int mhz;
                    if (wm.Success && int.TryParse(wm.Groups[1].Value, out mhz))
                    {
                        info.ChannelWidthMhz = mhz;
                        info.ChannelWidthNote = null;
                    }
                }
                else if (keyLow.Contains("receive rate") || keyLow.Contains("nhận") || keyLow.Contains("接收速率"))
                    info.RxRateMbps = ParseDouble(val);
                else if (keyLow.Contains("transmit rate") || keyLow.Contains("truyền") || keyLow.Contains("发送速率"))
                    info.TxRateMbps = ParseDouble(val);
                else if (keyLow.Contains("signal") || keyLow.Contains("tín hiệu") || keyLow.Contains("信号"))
                {
                    Match sm = SignalRx.Match(val);
                    int sig;
                    if (sm.Success && int.TryParse(sm.Groups[1].Value, out sig))
                    {
                        info.SignalPercent = Math.Max(0, Math.Min(100, sig));
                        info.EstimatedDbm = EstimateDbm(info.SignalPercent);
                    }
                }
            }

            info.Band = InferBand(info.Channel, bandHint);
            if (!info.Connected && string.IsNullOrEmpty(info.Reason))
                info.Reason = "Wi-Fi adapter is disconnected or unavailable.";
            return info;
        }

        static double? ParseDouble(string text)
        {
            Match m = NumberRx.Match(text ?? string.Empty);
            if (!m.Success) return null;
            string s = m.Groups[1].Value.Replace(',', '.');
            double v;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? (double?)v : null;
        }

        static string NormalizeBssid(string bssid)
        {
            if (string.IsNullOrWhiteSpace(bssid)) return string.Empty;
            return bssid.Trim().Replace('-', ':').ToUpperInvariant();
        }

        // ---------------- Channel overlap & recommendations ----------------

        internal static List<ChannelMetric> AnalyzeChannels(IEnumerable<WifiBssInfo> bssids, WifiBand band)
        {
            int[] candidates;
            if (band == WifiBand.Band24GHz)
                candidates = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            else if (band == WifiBand.Band5GHz)
                candidates = new[] { 36, 40, 44, 48, 52, 56, 60, 64, 100, 104, 108, 112, 116, 132, 136, 140, 149, 153, 157, 161, 165 };
            else if (band == WifiBand.Band6GHz)
                candidates = new[] { 1, 5, 9, 13, 17, 21, 25, 29, 33, 37, 41, 45, 49, 53, 57, 61 };
            else
                return new List<ChannelMetric>();

            List<WifiBssInfo> bandNets = bssids == null
                ? new List<WifiBssInfo>()
                : bssids.Where(b => b.Band == band && b.Channel > 0).ToList();

            var metrics = new List<ChannelMetric>();
            foreach (int ch in candidates)
            {
                int direct = 0;
                int overlap = 0;
                int score = 0;
                foreach (WifiBssInfo net in bandNets)
                {
                    int dist = Math.Abs(net.Channel - ch);
                    if (band == WifiBand.Band24GHz)
                    {
                        if (dist == 0)
                        {
                            direct++;
                            score += net.SignalPercent * 5;
                        }
                        else if (dist < 5)
                        {
                            overlap++;
                            score += net.SignalPercent * (5 - dist);
                        }
                    }
                    else
                    {
                        if (dist == 0)
                        {
                            direct++;
                            score += net.SignalPercent * 5;
                        }
                        else if (dist <= 4 && net.ChannelWidthMhz.HasValue && net.ChannelWidthMhz.Value >= 40)
                        {
                            overlap++;
                            score += net.SignalPercent * 2;
                        }
                    }
                }
                metrics.Add(new ChannelMetric
                {
                    Band = band,
                    Channel = ch,
                    DirectCount = direct,
                    OverlapCount = overlap,
                    InterferenceScore = score
                });
            }

            if (bandNets.Count > 0 && metrics.Count > 0)
            {
                IEnumerable<ChannelMetric> recPool = band == WifiBand.Band24GHz
                    ? metrics.Where(m => m.Channel == 1 || m.Channel == 6 || m.Channel == 11)
                    : metrics;
                ChannelMetric best = recPool.OrderBy(m => m.InterferenceScore).ThenBy(m => m.Channel).FirstOrDefault();
                if (best != null) best.IsRecommended = true;
            }
            return metrics;
        }

        // ---------------- Health scoring & coverage ----------------

        internal static HealthReport ComputeHealth(
            WifiInterfaceInfo iface,
            IList<WifiBssInfo> bssids,
            IList<ChannelMetric> c24,
            IList<ChannelMetric> c5,
            IList<ChannelMetric> c6)
        {
            var report = new HealthReport();
            int score = 100;
            IList<WifiBssInfo> list = bssids ?? new List<WifiBssInfo>();
            report.TotalBssids = list.Count;

            foreach (WifiBssInfo b in list)
            {
                SignalTier tier = ClassifySignal(b.SignalPercent);
                if (tier == SignalTier.Weak) { report.DistWeak++; report.WeakCount++; }
                else if (tier == SignalTier.Fair) report.DistFair++;
                else if (tier == SignalTier.Good) report.DistGood++;
                else report.DistExcellent++;
            }

            if (iface == null || !iface.Connected)
            {
                score -= 40;
                report.Deductions.Add(new HealthDeduction
                {
                    Points = 40,
                    Code = "disconnected",
                    ReasonEn = "PC is not connected to any Wi-Fi network.",
                    ReasonVi = "Máy hiện chưa kết nối mạng Wi-Fi nào.",
                    ReasonZh = "当前电脑未连接到任何 Wi-Fi 网络。",
                    FixEn = "Connect to your target Wi-Fi or verify the wireless adapter is enabled.",
                    FixVi = "Kết nối tới mạng Wi-Fi cần đo hoặc kiểm tra card Wi-Fi đã bật chưa.",
                    FixZh = "请连接目标 Wi-Fi 或确认无线网卡已启用。"
                });
            }
            else
            {
                if (iface.SignalPercent < WeakSignalThreshold)
                {
                    score -= 30;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 30,
                        Code = "signal_weak",
                        ReasonEn = "Connected signal is weak (" + iface.SignalPercent + "%, ~" + iface.EstimatedDbm + " dBm est.).",
                        ReasonVi = "Tín hiệu đang kết nối yếu (" + iface.SignalPercent + "%, ước tính ~" + iface.EstimatedDbm + " dBm).",
                        ReasonZh = "当前连接信号弱（" + iface.SignalPercent + "%，估计约 " + iface.EstimatedDbm + " dBm）。",
                        FixEn = "Move closer to the access point, reduce walls/obstacles, or check AP placement.",
                        FixVi = "Di chuyển gần điểm phát hơn, giảm vật cản tường/kính hoặc xem lại vị trí AP.",
                        FixZh = "靠近接入点、减少墙体遮挡，或检查 AP 部署位置。"
                    });
                }
                else if (iface.SignalPercent < FairSignalThreshold)
                {
                    score -= 15;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 15,
                        Code = "signal_fair",
                        ReasonEn = "Connected signal is fair (" + iface.SignalPercent + "%, ~" + iface.EstimatedDbm + " dBm est.).",
                        ReasonVi = "Tín hiệu đang kết nối ở mức trung bình (" + iface.SignalPercent + "%, ước tính ~" + iface.EstimatedDbm + " dBm).",
                        ReasonZh = "当前连接信号一般（" + iface.SignalPercent + "%，估计约 " + iface.EstimatedDbm + " dBm）。",
                        FixEn = "For stable calls/uploads, aim for 60%+ (~-70 dBm or better).",
                        FixVi = "Để họp trực tuyến/tải lên ổn định, nên đạt từ 60% (~-70 dBm) trở lên.",
                        FixZh = "为保证通话和上传稳定，建议信号达到 60%（约 -70 dBm）以上。"
                    });
                }

                if (iface.Band == WifiBand.Band24GHz && list.Any(b => b.Ssid == iface.Ssid && (b.Band == WifiBand.Band5GHz || b.Band == WifiBand.Band6GHz)))
                {
                    score -= 10;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 10,
                        Code = "band_24_preferred",
                        ReasonEn = "Connected on 2.4 GHz even though the same SSID offers 5/6 GHz nearby.",
                        ReasonVi = "Đang kết nối 2.4 GHz dù cùng tên mạng có sóng 5/6 GHz xung quanh.",
                        ReasonZh = "当前连接在 2.4 GHz，但周边同名网络提供 5/6 GHz。",
                        FixEn = "Use 5 GHz or 6 GHz for higher throughput and less interference.",
                        FixVi = "Ưu tiên chuyển sang 5 GHz hoặc 6 GHz để tốc độ cao và ít nhiễu hơn.",
                        FixZh = "优先使用 5 GHz 或 6 GHz 以获得更高速率和更少干扰。"
                    });
                }

                if (SuppCHelpers.IsWeakSecurity(iface.Authentication))
                {
                    score -= 20;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 20,
                        Code = "weak_security",
                        ReasonEn = "Connected network uses weak security (" + iface.Authentication + ").",
                        ReasonVi = "Mạng đang kết nối dùng bảo mật yếu (" + iface.Authentication + ").",
                        ReasonZh = "当前网络安全性较弱（" + iface.Authentication + "）。",
                        FixEn = "Switch the router/AP to WPA2-AES or WPA3.",
                        FixVi = "Nâng cấp bảo mật router/điểm phát lên WPA2-AES hoặc WPA3.",
                        FixZh = "建议将路由器/AP 升级至 WPA2-AES 或 WPA3。"
                    });
                }

                if (iface.GatewayLatencyMs.HasValue && iface.GatewayLatencyMs.Value > 50)
                {
                    score -= 10;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 10,
                        Code = "gateway_latency",
                        ReasonEn = "High gateway latency (" + iface.GatewayLatencyMs.Value + " ms).",
                        ReasonVi = "Độ trễ tới cổng mạng (gateway) cao (" + iface.GatewayLatencyMs.Value + " ms).",
                        ReasonZh = "网关延迟较高（" + iface.GatewayLatencyMs.Value + " ms）。",
                        FixEn = "Check Wi-Fi interference, AP load, or local LAN congestion.",
                        FixVi = "Kiểm tra nhiễu sóng Wi-Fi, tải của điểm phát hoặc nghẽn mạng LAN nội bộ.",
                        FixZh = "请排查 Wi-Fi 干扰、AP 负载或局域网拥堵。"
                    });
                }

                ChannelMetric curMetric = FindChannelMetric(iface.Band, iface.Channel, c24, c5, c6);
                if (curMetric != null && (curMetric.DirectCount > 2 || curMetric.OverlapCount > 2))
                {
                    score -= 10;
                    ChannelMetric best = BestRecommended(iface.Band, c24, c5, c6);
                    string recTextEn = best != null ? " Consider channel " + best.Channel + "." : string.Empty;
                    string recTextVi = best != null ? " Gợi ý chuyển sang kênh " + best.Channel + "." : string.Empty;
                    string recTextZh = best != null ? " 建议考虑信道 " + best.Channel + "。" : string.Empty;
                    report.Deductions.Add(new HealthDeduction
                    {
                        Points = 10,
                        Code = "channel_congestion",
                        ReasonEn = "Current channel " + iface.Channel + " has " + curMetric.DirectCount + " co-channel and " + curMetric.OverlapCount + " overlapping AP(s).",
                        ReasonVi = "Kênh hiện tại " + iface.Channel + " có " + curMetric.DirectCount + " AP cùng kênh và " + curMetric.OverlapCount + " AP chồng lấn.",
                        ReasonZh = "当前信道 " + iface.Channel + " 存在 " + curMetric.DirectCount + " 个同频 AP 及 " + curMetric.OverlapCount + " 个重叠 AP。",
                        FixEn = "Set a less crowded non-overlapping channel on the router/AP." + recTextEn,
                        FixVi = "Chọn kênh ít trùng, không chồng lấn trên router/AP." + recTextVi,
                        FixZh = "请在路由器/AP 上切换至较空闲的非重叠信道。" + recTextZh
                    });
                }
            }

            report.Score = Math.Max(0, Math.Min(100, score));
            if (list.Count > 0)
            {
                double avg = list.Average(b => b.SignalPercent);
                double strongBonus = iface != null && iface.Connected ? iface.SignalPercent * 0.6 + avg * 0.4 : avg;
                report.CoverageScore = Math.Max(0, Math.Min(100, (int)Math.Round(strongBonus)));
            }
            else if (iface != null && iface.Connected)
            {
                report.CoverageScore = iface.SignalPercent;
            }
            return report;
        }

        static ChannelMetric FindChannelMetric(
            WifiBand band, int channel,
            IList<ChannelMetric> c24, IList<ChannelMetric> c5, IList<ChannelMetric> c6)
        {
            IList<ChannelMetric> src = band == WifiBand.Band24GHz ? c24
                : band == WifiBand.Band5GHz ? c5
                : band == WifiBand.Band6GHz ? c6 : null;
            return src == null ? null : src.FirstOrDefault(m => m.Channel == channel);
        }

        static ChannelMetric BestRecommended(
            WifiBand band,
            IList<ChannelMetric> c24, IList<ChannelMetric> c5, IList<ChannelMetric> c6)
        {
            IList<ChannelMetric> src = band == WifiBand.Band24GHz ? c24
                : band == WifiBand.Band5GHz ? c5
                : band == WifiBand.Band6GHz ? c6 : null;
            return src == null ? null : src.FirstOrDefault(m => m.IsRecommended);
        }

        // ---------------- Live read-only collection ----------------

        internal static WifiScanSnapshot CaptureSnapshot(IWifiControllerProvider controller = null)
        {
            IWifiControllerProvider ctrl = controller ?? new DisconnectedControllerProvider();
            string ifaceOut = RunNetsh("wlan show interfaces");
            WifiInterfaceInfo iface = ParseInterfaceOutput(ifaceOut);

            string netsOut = RunNetsh("wlan show networks mode=bssid");
            List<WifiBssInfo> bssids = ParseNetworksBssidOutput(netsOut, iface.Bssid);

            if (iface.Connected)
                MeasureGatewayLatency(iface);

            List<ChannelMetric> c24 = AnalyzeChannels(bssids, WifiBand.Band24GHz);
            List<ChannelMetric> c5 = AnalyzeChannels(bssids, WifiBand.Band5GHz);
            List<ChannelMetric> c6 = AnalyzeChannels(bssids, WifiBand.Band6GHz);
            HealthReport health = ComputeHealth(iface, bssids, c24, c5, c6);

            string status = bssids.Count > 0
                ? bssids.Count + " AP(s) detected."
                : "No Wi-Fi APs detected (adapter disabled, disconnected, or VM without Wi-Fi).";

            return new WifiScanSnapshot
            {
                Timestamp = DateTime.Now,
                Interface = iface,
                Bssids = bssids,
                Channels24 = c24,
                Channels5 = c5,
                Channels6 = c6,
                Health = health,
                Controller = ctrl,
                StatusMessage = status
            };
        }

        static string RunNetsh(string args)
        {
            try
            {
                using (var proc = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "netsh",
                        Arguments = args,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8
                    }
                })
                {
                    proc.Start();
                    string output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(5000);
                    return output;
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        static void MeasureGatewayLatency(WifiInterfaceInfo iface)
        {
            try
            {
                IPAddress gw = FindDefaultGateway(iface.AdapterName);
                if (gw == null)
                {
                    iface.GatewayLatencyNote = "No IPv4 default gateway found";
                    return;
                }
                iface.GatewayAddress = gw.ToString();
                using (var ping = new Ping())
                {
                    PingReply reply = ping.Send(gw, 1500);
                    if (reply != null && reply.Status == IPStatus.Success)
                    {
                        iface.GatewayLatencyMs = reply.RoundtripTime;
                        iface.GatewayLatencyNote = null;
                    }
                    else
                    {
                        iface.GatewayLatencyNote = reply != null ? reply.Status.ToString() : "Ping failed";
                    }
                }
            }
            catch (Exception ex)
            {
                iface.GatewayLatencyNote = ex.Message;
            }
        }

        static IPAddress FindDefaultGateway(string adapterName)
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                    (string.IsNullOrEmpty(adapterName) ||
                     !string.Equals(ni.Name, adapterName, StringComparison.OrdinalIgnoreCase)))
                    continue;
                IPInterfaceProperties props = ni.GetIPProperties();
                foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                {
                    if (gw.Address != null && gw.Address.AddressFamily == AddressFamily.InterNetwork)
                        return gw.Address;
                }
            }
            return null;
        }

        // ---------------- Export (HTML / CSV with privacy redaction) ----------------

        internal static string MaskSsid(string ssid, bool mask)
        {
            if (string.IsNullOrEmpty(ssid)) return "N/A";
            if (!mask || ssid == "(Hidden Network)") return ssid;
            return "[SSID-MASKED]";
        }

        internal static string MaskBssid(string bssid, bool mask)
        {
            if (string.IsNullOrEmpty(bssid)) return "N/A";
            if (!mask) return bssid;
            string[] parts = bssid.Split(':');
            if (parts.Length == 6)
                return parts[0] + ":" + parts[1] + ":" + parts[2] + ":XX:XX:XX";
            return "[BSSID-MASKED]";
        }

        internal static string ExportCsv(WifiScanSnapshot snap, ReportRedactionOptions redaction)
        {
            ReportRedactionOptions opt = redaction ?? ReportRedactionHelper.Load();
            var sb = new StringBuilder();
            sb.AppendLine("Timestamp,SSID,BSSID,Band,Channel,ChannelWidthMhz,SignalPercent,EstimatedDbm,Radio,Security,Connected,HealthScore");
            if (snap == null || snap.Bssids == null) return sb.ToString();
            string ts = snap.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            foreach (WifiBssInfo b in snap.Bssids)
            {
                sb.Append(CsvEscape(ts)).Append(',')
                  .Append(CsvEscape(MaskSsid(b.Ssid, opt.MaskWifi))).Append(',')
                  .Append(CsvEscape(MaskBssid(b.Bssid, opt.MaskSerials))).Append(',')
                  .Append(CsvEscape(BandLabel(b.Band))).Append(',')
                  .Append(b.Channel > 0 ? b.Channel.ToString(CultureInfo.InvariantCulture) : "N/A").Append(',')
                  .Append(b.ChannelWidthMhz.HasValue ? b.ChannelWidthMhz.Value.ToString(CultureInfo.InvariantCulture) : "N/A").Append(',')
                  .Append(b.SignalPercent.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(b.EstimatedDbm.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(CsvEscape(b.RadioType ?? "N/A")).Append(',')
                  .Append(CsvEscape(SecurityDisplay(b))).Append(',')
                  .Append(b.IsConnected ? "Yes" : "No").Append(',')
                  .Append(snap.Health != null ? snap.Health.Score.ToString(CultureInfo.InvariantCulture) : "N/A")
                  .AppendLine();
            }
            return sb.ToString();
        }

        internal static string ExportHtml(WifiScanSnapshot snap, ReportRedactionOptions redaction, int langIndex)
        {
            ReportRedactionOptions opt = redaction ?? ReportRedactionHelper.Load();
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset=\"utf-8\"/>");
            sb.AppendLine("<title>Wi-Fi Optimizer Report</title>");
            sb.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#222;}table{border-collapse:collapse;width:100%;margin-top:12px;}th,td{border:1px solid #ddd;padding:6px 8px;text-align:left;font-size:13px;}th{background:#f3f4f6;}h1{font-size:20px;margin:0 0 8px;}.note{background:#fef3c7;padding:10px;border-left:4px solid #d97706;margin:12px 0;font-size:13px;}.kpi{display:inline-block;border:1px solid #ddd;border-radius:6px;padding:10px 16px;margin-right:10px;min-width:120px;}</style></head><body>");
            sb.AppendLine("<h1>Wi-Fi Optimizer Report</h1>");
            if (snap != null)
            {
                string ts = snap.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                sb.AppendLine("<p>Generated: " + HtmlEscape(ts) + " | Redaction: Wi-Fi=" + (opt.MaskWifi ? "masked" : "shown") + ", MAC/BSSID=" + (opt.MaskSerials ? "masked" : "shown") + ", IP=" + (opt.MaskIpAddresses ? "masked" : "shown") + "</p>");
                string lim = snap.Controller != null ? snap.Controller.LimitationSummary(langIndex) : string.Empty;
                sb.AppendLine("<div class=\"note\">" + HtmlEscape(lim) + "</div>");
                int score = snap.Health != null ? snap.Health.Score : 0;
                int total = snap.Bssids != null ? snap.Bssids.Count : 0;
                int weak = snap.Health != null ? snap.Health.WeakCount : 0;
                string conn = snap.Interface != null && snap.Interface.Connected ? MaskSsid(snap.Interface.Ssid, opt.MaskWifi) : "N/A";
                sb.Append("<div class=\"kpi\"><b>Health</b><br/>").Append(score).Append("/100</div>");
                sb.Append("<div class=\"kpi\"><b>APs (BSSID)</b><br/>").Append(total).Append("</div>");
                sb.Append("<div class=\"kpi\"><b>Connected</b><br/>").Append(HtmlEscape(conn)).Append("</div>");
                sb.Append("<div class=\"kpi\"><b>Weak APs</b><br/>").Append(weak).Append("</div>");

                sb.AppendLine("<table><tr><th>SSID</th><th>BSSID</th><th>Band</th><th>Channel</th><th>Width (MHz)</th><th>Signal %</th><th>Est. dBm</th><th>Security</th></tr>");
                if (snap.Bssids != null)
                {
                    foreach (WifiBssInfo b in snap.Bssids)
                    {
                        sb.Append("<tr><td>").Append(HtmlEscape(MaskSsid(b.Ssid, opt.MaskWifi)))
                          .Append("</td><td>").Append(HtmlEscape(MaskBssid(b.Bssid, opt.MaskSerials)))
                          .Append("</td><td>").Append(HtmlEscape(BandLabel(b.Band)))
                          .Append("</td><td>").Append(b.Channel > 0 ? b.Channel.ToString(CultureInfo.InvariantCulture) : "N/A")
                          .Append("</td><td>").Append(b.ChannelWidthMhz.HasValue ? b.ChannelWidthMhz.Value.ToString(CultureInfo.InvariantCulture) : "N/A")
                          .Append("</td><td>").Append(b.SignalPercent)
                          .Append("</td><td>").Append(b.EstimatedDbm)
                          .Append("</td><td>").Append(HtmlEscape(SecurityDisplay(b)))
                          .AppendLine("</td></tr>");
                    }
                }
                sb.AppendLine("</table>");
            }
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        static string CsvEscape(string s)
        {
            if (s == null) return string.Empty;
            if (s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        static string HtmlEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
