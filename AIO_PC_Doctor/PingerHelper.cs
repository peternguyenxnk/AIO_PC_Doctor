using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace AIO_PC_Doctor
{
    // DNS provider presets, DNS switching through netsh, and simple
    // connectivity checks. Adapter names are quoted and every DNS
    // address is validated, and netsh runs directly (no shell), so
    // user text can never inject commands.
    internal static class PingerHelper
    {
        internal static string[] DNSOptions =
        {
            "Automatic", "Cloudflare", "OpenDNS", "Quad9", "Google",
            "AlternateDNS", "Adguard", "CleanBrowsing",
            "CleanBrowsing (adult filter)"
        };

        internal static string[] GoogleDNSv4 = { "8.8.8.8", "8.8.4.4" };
        internal static string[] GoogleDNSv6 = { "2001:4860:4860::8888", "2001:4860:4860::8844" };
        internal static string[] OpenDNSv4 = { "208.67.222.222", "208.67.220.220" };
        internal static string[] OpenDNSv6 = { "2620:0:ccc::2", "2620:0:ccd::2" };
        internal static string[] CloudflareDNSv4 = { "1.1.1.1", "1.0.0.1" };
        internal static string[] CloudflareDNSv6 = { "2606:4700:4700::1111", "2606:4700:4700::1001" };
        internal static string[] Quad9DNSv4 = { "9.9.9.9", "149.112.112.112" };
        internal static string[] Quad9DNSv6 = { "2620:fe::fe", string.Empty };
        internal static string[] CleanBrowsingDNSv4 = { "185.228.168.168", "185.228.168.169" };
        internal static string[] CleanBrowsingDNSv6 = { "2a0d:2a00:1::", "2a0d:2a00:2::" };
        internal static string[] CleanBrowsingAdultDNSv4 = { "185.228.168.10", "185.228.168.11" };
        internal static string[] CleanBrowsingAdultDNSv6 = { "2a0d:2a00:1::1", "2a0d:2a00:2::1" };
        internal static string[] AlternateDNSv4 = { "76.76.19.19", "76.223.122.150" };
        internal static string[] AlternateDNSv6 = { "2602:fcbc::ad", "2602:fcbc:2::ad" };
        internal static string[] AdguardDNSv4 = { "94.140.14.14", "94.140.15.15" };
        internal static string[] AdguardDNSv6 = { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" };

        internal static Ping pinger = new Ping();
        internal static bool ShowHiddenAdapters = false;
        internal static NetworkInterface[] NetworkAdapters = GetActiveNetworkAdapters();

        internal static NetworkInterface[] GetActiveNetworkAdapters()
        {
            try
            {
                NetworkInterface[] all = NetworkInterface.GetAllNetworkInterfaces();
                NetworkAdapters = ShowHiddenAdapters
                    ? all
                    : all.Where(IsUsableAdapter).ToArray();
            }
            catch (Exception ex)
            {
                Logger.LogError("PingerHelper.GetActiveNetworkAdapters",
                    ex.Message, ex.StackTrace);
                return null;
            }
            return NetworkAdapters;
        }

        static bool IsUsableAdapter(NetworkInterface adapter)
        {
            if (adapter.OperationalStatus != OperationalStatus.Up) return false;
            if (adapter.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                adapter.NetworkInterfaceType != NetworkInterfaceType.Ethernet)
                return false;
            return adapter.GetIPProperties().GatewayAddresses
                .Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
        }

        internal static IEnumerable<string> GetDNSFromNetworkAdapter(NetworkInterface nic)
        {
            try
            {
                return nic.GetIPProperties().DnsAddresses
                    .Select(address => address.ToString()).ToList();
            }
            catch (Exception ex)
            {
                Logger.LogError("PingerHelper.GetDNSFromNetworkAdapter",
                    ex.Message, ex.StackTrace);
                return null;
            }
        }

        // Empty string means every address is usable.
        internal static string ValidateDns(string[] v4, string[] v6)
        {
            string problem = ValidateFamily(v4, AddressFamily.InterNetwork, "IPv4");
            return problem.Length > 0
                ? problem
                : ValidateFamily(v6, AddressFamily.InterNetworkV6, "IPv6");
        }

        static string ValidateFamily(string[] addresses, AddressFamily family, string label)
        {
            foreach (string address in addresses ?? new string[0])
            {
                if (string.IsNullOrWhiteSpace(address)) continue;
                IPAddress parsed;
                if (!IPAddress.TryParse(address.Trim(), out parsed) ||
                    parsed.AddressFamily != family)
                    return "Invalid " + label + " DNS address: " + address;
            }
            return string.Empty;
        }

        static string[] CleanAddresses(string[] addresses)
        {
            return (addresses ?? new string[0])
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim()).ToArray();
        }

        static string QuotedName(string nic)
        {
            return "\"" + (nic ?? string.Empty).Replace("\"", string.Empty) + "\"";
        }

        // Returns an error string; empty means netsh exited cleanly.
        static string RunNetsh(string arguments)
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo("netsh.exe", arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process process = Process.Start(start))
                {
                    string output = process.StandardOutput.ReadToEnd() +
                                    process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(20000))
                    {
                        try { process.Kill(); } catch { }
                        return "netsh timed out: " + arguments;
                    }
                    return process.ExitCode == 0
                        ? string.Empty
                        : "netsh failed (exit " + process.ExitCode + "): " + output.Trim();
                }
            }
            catch (Exception ex)
            {
                return "netsh could not run: " + ex.Message;
            }
        }

        static void ApplyFamily(List<string> errors, string family,
            string quotedName, string[] addresses)
        {
            if (addresses.Length == 0) return;
            string error = RunNetsh("interface " + family +
                " set dnsservers name=" + quotedName + " static " + addresses[0] + " primary");
            if (error.Length > 0) errors.Add(error);
            if (addresses.Length > 1)
            {
                error = RunNetsh("interface " + family +
                    " add dnsservers name=" + quotedName + " " + addresses[1] + " index=2");
                if (error.Length > 0) errors.Add(error);
            }
        }

        internal static string SetDNS(string nic, string[] dnsv4, string[] dnsv6)
        {
            string invalid = ValidateDns(dnsv4, dnsv6);
            if (invalid.Length > 0) return invalid;

            List<string> errors = new List<string>();
            string name = QuotedName(nic);
            ApplyFamily(errors, "ipv4", name, CleanAddresses(dnsv4));
            ApplyFamily(errors, "ipv6", name, CleanAddresses(dnsv6));
            return string.Join("\n", errors.ToArray());
        }

        internal static string ResetDefaultDNS(string nic)
        {
            string name = QuotedName(nic);
            string[] results =
            {
                RunNetsh("interface ipv4 set dnsservers name=" + name + " dhcp"),
                RunNetsh("interface ipv6 set dnsservers name=" + name + " dhcp")
            };
            return string.Join("\n",
                results.Where(r => r.Length > 0).ToArray());
        }

        internal static string ResetDefaultDNSForAllNICs()
        {
            return ForEachAdapter(ResetDefaultDNS);
        }

        internal static string SetDNSForAllNICs(string[] dnsv4, string[] dnsv6)
        {
            return ForEachAdapter(nic => SetDNS(nic, dnsv4, dnsv6));
        }

        static string ForEachAdapter(Func<string, string> action)
        {
            List<string> errors = new List<string>();
            foreach (NetworkInterface adapter in NetworkAdapters ?? new NetworkInterface[0])
            {
                string error = action(adapter.Name);
                if (error.Length > 0) errors.Add(adapter.Name + ": " + error);
            }
            return string.Join("\n", errors.ToArray());
        }

        internal static PingReply PingHost(string nameOrAddress)
        {
            try
            {
                IPAddress target = Dns.GetHostAddresses(nameOrAddress)
                    .First(a => a.AddressFamily == AddressFamily.InterNetwork);
                return pinger.Send(target);
            }
            catch
            {
                return null;
            }
        }

        // Pings the configured internal DNS server once.
        internal static bool IsInternetAvailable()
        {
            string host = OptionsHelper.CurrentOptions.InternalDNS ?? Constants.INTERNAL_DNS;
            using (Ping ping = new Ping())
            {
                try
                {
                    PingReply reply = ping.Send(host, 1000, new byte[32], new PingOptions());
                    return reply != null && reply.Status == IPStatus.Success;
                }
                catch
                {
                    return false;
                }
            }
        }

        internal static void FlushDNSCache()
        {
            Utilities.RunCommand("ipconfig /flushdns");
        }
    }
}
