using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace AIO_PC_Doctor
{
    // Network visibility: adapter throughput, PID-mapped TCP/UDP
    // tables, ARP table, DNS cache and Wi-Fi discovery. IPv4 tables
    // come from iphlpapi so each socket carries its owning process.
    internal static class NetworkMonitor
    {
        const int AfInet = 2;
        const int ErrorInsufficientBuffer = 122;
        const int TcpTableOwnerPidAll = 5;
        const int UdpTableOwnerPid = 1;

        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern int GetIpNetTable(IntPtr table, ref int size, bool order);

        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern uint GetExtendedTcpTable(IntPtr table, ref int size,
            bool sort, int ipVersion, int tableClass, uint reserved);

        [DllImport("iphlpapi.dll", SetLastError = true)]
        static extern uint GetExtendedUdpTable(IntPtr table, ref int size,
            bool sort, int ipVersion, int tableClass, uint reserved);

#pragma warning disable 0649 // fields are filled by marshaling
        // MIB_IPNETROW: 24 bytes on x86 and x64.
        [StructLayout(LayoutKind.Sequential)]
        struct IpNetRow
        {
            public int InterfaceIndex;
            public int PhysicalAddressLength;
            public byte Mac0, Mac1, Mac2, Mac3, Mac4, Mac5, Mac6, Mac7;
            public uint Address;
            public int Type;
        }

        // MIB_TCPROW_OWNER_PID: 24 bytes. Ports are network byte
        // order in the first two of the four port bytes.
        [StructLayout(LayoutKind.Sequential)]
        struct TcpRowOwnerPid
        {
            public uint State;
            public uint LocalAddress;
            public byte LocalPortHigh, LocalPortLow, LocalPortPad1, LocalPortPad2;
            public uint RemoteAddress;
            public byte RemotePortHigh, RemotePortLow, RemotePortPad1, RemotePortPad2;
            public int OwningPid;
        }

        // MIB_UDPROW_OWNER_PID: 12 bytes.
        [StructLayout(LayoutKind.Sequential)]
        struct UdpRowOwnerPid
        {
            public uint LocalAddress;
            public byte LocalPortHigh, LocalPortLow, LocalPortPad1, LocalPortPad2;
            public int OwningPid;
        }
#pragma warning restore 0649

        static int Port(byte high, byte low) { return (high << 8) | low; }

        static string IpText(uint address) { return new IPAddress(address).ToString(); }

        // ---- adapters with throughput sampling --------------------

        sealed class NicSample
        {
            internal long Received;
            internal long Sent;
            internal DateTime AtUtc;
        }

        static readonly object SampleGate = new object();
        static readonly Dictionary<string, NicSample> PreviousSamples =
            new Dictionary<string, NicSample>(StringComparer.OrdinalIgnoreCase);

        public static List<NetworkAdapterInfo> GetNetworkAdapters()
        {
            List<NetworkAdapterInfo> adapters = new List<NetworkAdapterInfo>();
            try
            {
                DateTime now = DateTime.UtcNow;
                foreach (NetworkInterface iface in NetworkInterface.GetAllNetworkInterfaces())
                    adapters.Add(DescribeAdapter(iface, now));
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetNetworkAdapters",
                    ex.Message, ex.StackTrace);
            }
            return adapters;
        }

        static NetworkAdapterInfo DescribeAdapter(NetworkInterface iface, DateTime now)
        {
            long received = 0, sent = 0, packetsIn = 0, packetsOut = 0;
            try
            {
                IPInterfaceStatistics stats = iface.GetIPStatistics();
                received = stats.BytesReceived;
                sent = stats.BytesSent;
                packetsIn = stats.UnicastPacketsReceived;
                packetsOut = stats.UnicastPacketsSent;
            }
            catch
            {
                try
                {
                    IPv4InterfaceStatistics stats = iface.GetIPv4Statistics();
                    received = stats.BytesReceived;
                    sent = stats.BytesSent;
                }
                catch { }
            }

            double downloadKBps = 0, uploadKBps = 0;
            lock (SampleGate)
            {
                NicSample previous;
                if (PreviousSamples.TryGetValue(iface.Id, out previous))
                {
                    double elapsed = (now - previous.AtUtc).TotalSeconds;
                    if (elapsed >= 0.15)
                    {
                        downloadKBps = Math.Max(0, received - previous.Received) / 1024.0 / elapsed;
                        uploadKBps = Math.Max(0, sent - previous.Sent) / 1024.0 / elapsed;
                    }
                }
                PreviousSamples[iface.Id] = new NicSample
                {
                    Received = received,
                    Sent = sent,
                    AtUtc = now
                };
            }

            byte[] mac = iface.GetPhysicalAddress().GetAddressBytes();
            NetworkAdapterInfo adapter = new NetworkAdapterInfo
            {
                Id = iface.Id,
                Name = iface.Name,
                Description = iface.Description,
                Type = iface.NetworkInterfaceType.ToString(),
                Status = iface.OperationalStatus.ToString(),
                Speed = iface.Speed,
                MacAddress = mac.Length == 0
                    ? string.Empty
                    : string.Join(":", mac.Select(
                        b => b.ToString("X2", CultureInfo.InvariantCulture)).ToArray()),
                BytesReceived = received,
                BytesSent = sent,
                PacketsReceived = packetsIn,
                PacketsSent = packetsOut,
                DownloadKBps = downloadKBps,
                UploadKBps = uploadKBps,
                IsReceiveOnly = iface.IsReceiveOnly,
                SupportsMulticast = iface.SupportsMulticast
            };

            try
            {
                IPInterfaceProperties properties = iface.GetIPProperties();
                foreach (UnicastIPAddressInformation unicast in properties.UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        adapter.IPv4Addresses.Add(unicast.Address.ToString());
                    else if (unicast.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                        adapter.IPv6Addresses.Add(unicast.Address.ToString());
                }
                foreach (GatewayIPAddressInformation gateway in properties.GatewayAddresses)
                {
                    if (gateway.Address != null &&
                        gateway.Address.ToString() != "0.0.0.0")
                        adapter.Gateways.Add(gateway.Address.ToString());
                }
                foreach (IPAddress dns in properties.DnsAddresses)
                    adapter.DnsServers.Add(dns.ToString());
            }
            catch { }

            return adapter;
        }

        // ---- TCP / UDP tables -------------------------------------

        static Dictionary<int, string> ProcessNames()
        {
            Dictionary<int, string> names = new Dictionary<int, string>
            {
                { 0, "Idle" },
                { 4, "System" }
            };
            try
            {
                foreach (Process process in Process.GetProcesses())
                {
                    try { names[process.Id] = process.ProcessName; }
                    catch { }
                    finally { process.Dispose(); }
                }
            }
            catch { }
            return names;
        }

        static string ProcessName(Dictionary<int, string> names, int pid)
        {
            string name;
            return names.TryGetValue(pid, out name) ? name : "PID " + pid;
        }

        static readonly string[] TcpStates =
        {
            "", "Closed", "Listen", "SynSent", "SynReceived", "Established",
            "FinWait1", "FinWait2", "CloseWait", "Closing", "LastAck",
            "TimeWait", "DeleteTcb"
        };

        static string TcpStateName(uint state)
        {
            return state >= 1 && state < TcpStates.Length
                ? TcpStates[state]
                : state.ToString(CultureInfo.InvariantCulture);
        }

        // Reads one iphlpapi table into managed rows. The row count
        // from the header is clamped to what the buffer can hold.
        static List<TRow> ReadTable<TRow>(
            Func<IntPtr, int, uint> fill, Func<int, int> sizeProbe)
            where TRow : struct
        {
            int size = sizeProbe(0);
            if (size <= 0) return null;

            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (fill(buffer, size) != 0) return null;
                int rowSize = Marshal.SizeOf(typeof(TRow));
                int count = Math.Min(Marshal.ReadInt32(buffer),
                    Math.Max(0, (size - 4) / rowSize));
                List<TRow> rows = new List<TRow>(count);
                IntPtr current = IntPtr.Add(buffer, 4);
                for (int i = 0; i < count; i++)
                {
                    rows.Add((TRow)Marshal.PtrToStructure(current, typeof(TRow)));
                    current = IntPtr.Add(current, rowSize);
                }
                return rows;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public static List<ActiveConnection> GetActiveTcpConnections()
        {
            List<ActiveConnection> connections = new List<ActiveConnection>();
            Dictionary<int, string> names = ProcessNames();

            try
            {
                List<TcpRowOwnerPid> rows = ReadTable<TcpRowOwnerPid>(
                    delegate(IntPtr buffer, int size)
                    {
                        return GetExtendedTcpTable(buffer, ref size, true,
                            AfInet, TcpTableOwnerPidAll, 0);
                    },
                    delegate(int ignored)
                    {
                        int size = 0;
                        GetExtendedTcpTable(IntPtr.Zero, ref size, true,
                            AfInet, TcpTableOwnerPidAll, 0);
                        return size;
                    });

                if (rows != null)
                {
                    foreach (TcpRowOwnerPid row in rows)
                    {
                        string localIp = IpText(row.LocalAddress);
                        string remoteIp = IpText(row.RemoteAddress);
                        int localPort = Port(row.LocalPortHigh, row.LocalPortLow);
                        int remotePort = Port(row.RemotePortHigh, row.RemotePortLow);
                        connections.Add(new ActiveConnection
                        {
                            Protocol = "TCP",
                            LocalAddress = localIp,
                            LocalPort = localPort,
                            LocalEndPoint = localIp + ":" + localPort,
                            RemoteAddress = remoteIp,
                            RemotePort = remotePort,
                            RemoteEndPoint = row.State == 2
                                ? "*:*" : remoteIp + ":" + remotePort,
                            State = TcpStateName(row.State),
                            ProcessId = row.OwningPid,
                            ProcessName = ProcessName(names, row.OwningPid)
                        });
                    }
                    return connections;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetActiveTcpConnections",
                    ex.Message, ex.StackTrace);
            }

            // Managed fallback: no owning PID, but still the sockets.
            try
            {
                foreach (TcpConnectionInformation connection in IPGlobalProperties
                    .GetIPGlobalProperties().GetActiveTcpConnections())
                {
                    connections.Add(new ActiveConnection
                    {
                        Protocol = "TCP",
                        LocalAddress = connection.LocalEndPoint.Address.ToString(),
                        LocalPort = connection.LocalEndPoint.Port,
                        LocalEndPoint = connection.LocalEndPoint.ToString(),
                        RemoteAddress = connection.RemoteEndPoint.Address.ToString(),
                        RemotePort = connection.RemoteEndPoint.Port,
                        RemoteEndPoint = connection.RemoteEndPoint.ToString(),
                        State = connection.State.ToString(),
                        ProcessId = 0,
                        ProcessName = "N/A"
                    });
                }
            }
            catch { }
            return connections;
        }

        public static List<ActiveConnection> GetActiveUdpListeners()
        {
            List<ActiveConnection> connections = new List<ActiveConnection>();
            Dictionary<int, string> names = ProcessNames();

            try
            {
                List<UdpRowOwnerPid> rows = ReadTable<UdpRowOwnerPid>(
                    delegate(IntPtr buffer, int size)
                    {
                        return GetExtendedUdpTable(buffer, ref size, true,
                            AfInet, UdpTableOwnerPid, 0);
                    },
                    delegate(int ignored)
                    {
                        int size = 0;
                        GetExtendedUdpTable(IntPtr.Zero, ref size, true,
                            AfInet, UdpTableOwnerPid, 0);
                        return size;
                    });

                if (rows != null)
                {
                    foreach (UdpRowOwnerPid row in rows)
                    {
                        string localIp = IpText(row.LocalAddress);
                        int localPort = Port(row.LocalPortHigh, row.LocalPortLow);
                        connections.Add(new ActiveConnection
                        {
                            Protocol = "UDP",
                            LocalAddress = localIp,
                            LocalPort = localPort,
                            LocalEndPoint = localIp + ":" + localPort,
                            RemoteAddress = "*",
                            RemotePort = 0,
                            RemoteEndPoint = "*:*",
                            State = "Listen",
                            ProcessId = row.OwningPid,
                            ProcessName = ProcessName(names, row.OwningPid)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetActiveUdpListeners",
                    ex.Message, ex.StackTrace);
            }
            return connections;
        }

        public static List<ListeningPort> GetListeningPorts()
        {
            List<ListeningPort> ports = new List<ListeningPort>();
            try
            {
                foreach (ActiveConnection tcp in GetActiveTcpConnections())
                {
                    if (!string.Equals(tcp.State, "Listen", StringComparison.OrdinalIgnoreCase))
                        continue;
                    ports.Add(new ListeningPort
                    {
                        Port = tcp.LocalPort,
                        Address = tcp.LocalAddress,
                        Protocol = "TCP",
                        State = "Listen",
                        ProcessId = tcp.ProcessId,
                        ProcessName = tcp.ProcessName
                    });
                }
                foreach (ActiveConnection udp in GetActiveUdpListeners())
                {
                    ports.Add(new ListeningPort
                    {
                        Port = udp.LocalPort,
                        Address = udp.LocalAddress,
                        Protocol = "UDP",
                        State = "Listen",
                        ProcessId = udp.ProcessId,
                        ProcessName = udp.ProcessName
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetListeningPorts",
                    ex.Message, ex.StackTrace);
            }
            return ports.OrderBy(p => p.Port).ThenBy(p => p.Protocol).ToList();
        }

        // ---- ARP table --------------------------------------------

        public static List<ArpEntry> GetArpTable()
        {
            List<ArpEntry> entries = new List<ArpEntry>();
            try
            {
                int size = 0;
                int result = GetIpNetTable(IntPtr.Zero, ref size, true);
                if ((result != ErrorInsufficientBuffer && result != 0) || size <= 4)
                    return entries;

                IntPtr buffer = Marshal.AllocHGlobal(size);
                try
                {
                    if (GetIpNetTable(buffer, ref size, true) != 0) return entries;
                    int rowSize = Marshal.SizeOf(typeof(IpNetRow));
                    int count = Math.Min(Marshal.ReadInt32(buffer),
                        Math.Max(0, (size - 4) / rowSize));
                    IntPtr current = IntPtr.Add(buffer, 4);

                    for (int i = 0; i < count; i++)
                    {
                        IpNetRow row = (IpNetRow)Marshal.PtrToStructure(
                            current, typeof(IpNetRow));
                        current = IntPtr.Add(current, rowSize);
                        if (row.Type == 2) continue; // invalid entry

                        byte[] macBytes =
                        {
                            row.Mac0, row.Mac1, row.Mac2, row.Mac3,
                            row.Mac4, row.Mac5, row.Mac6, row.Mac7
                        };
                        int macLength = Math.Max(0, Math.Min(row.PhysicalAddressLength, 8));
                        string mac = macLength == 0
                            ? "00:00:00:00:00:00"
                            : string.Join(":", macBytes.Take(macLength).Select(
                                b => b.ToString("X2", CultureInfo.InvariantCulture)).ToArray());

                        entries.Add(new ArpEntry
                        {
                            InterfaceIndex = row.InterfaceIndex,
                            IPAddress = new IPAddress((long)row.Address).ToString(),
                            MacAddress = mac,
                            EntryType = row.Type == 4 ? "Static"
                                : row.Type == 3 ? "Dynamic" : "Other",
                            Vendor = NetworkScanner.GetMacVendor(mac)
                        });
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetArpTable", ex.Message, ex.StackTrace);
            }
            return entries;
        }

        // ---- DNS cache --------------------------------------------

        static string RunTool(string fileName, string arguments, int timeoutMs)
        {
            ProcessStartInfo start = new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (Process process = Process.Start(start))
            {
                // Drain stderr on a side thread so a chatty tool
                // cannot deadlock against a full pipe.
                System.Threading.Tasks.Task<string> errors =
                    System.Threading.Tasks.Task.Run(
                        delegate { return process.StandardError.ReadToEnd(); });
                string output = process.StandardOutput.ReadToEnd();
                errors.Wait(timeoutMs);
                if (!process.WaitForExit(timeoutMs))
                {
                    try { process.Kill(); } catch { }
                    return null;
                }
                return process.ExitCode == 0 ? output : null;
            }
        }

        public static List<DnsCacheEntry> GetDnsCache()
        {
            List<DnsCacheEntry> entries = new List<DnsCacheEntry>();
            try
            {
                string output = RunTool("ipconfig", "/displaydns", 5000);
                if (output == null) return entries;

                DnsCacheEntry current = null;
                foreach (string rawLine in output.Split(
                    new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string line = rawLine.Trim();
                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = line.Substring(0, colon).Trim();
                    string value = line.Substring(colon + 1).Trim();

                    if (key.IndexOf("Record Name", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (current != null && !string.IsNullOrEmpty(current.RecordName))
                            entries.Add(current);
                        current = new DnsCacheEntry { RecordName = value };
                    }
                    else if (current != null)
                    {
                        ApplyDnsField(current, key, value);
                    }
                }
                if (current != null && !string.IsNullOrEmpty(current.RecordName))
                    entries.Add(current);
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetDnsCache", ex.Message, ex.StackTrace);
            }
            return entries;
        }

        static void ApplyDnsField(DnsCacheEntry entry, string key, string value)
        {
            int number;
            if (key.IndexOf("Record Type", StringComparison.OrdinalIgnoreCase) >= 0)
                entry.RecordType = DnsRecordTypeName(value);
            else if (key.IndexOf("Time To Live", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (int.TryParse(value, out number)) entry.TTL = number;
            }
            else if (key.IndexOf("Data Length", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (int.TryParse(value, out number)) entry.DataLength = number;
            }
            else if (string.IsNullOrEmpty(entry.DataValue) &&
                     (key.IndexOf("Record", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      key.IndexOf("Host", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      key.IndexOf("CNAME", StringComparison.OrdinalIgnoreCase) >= 0))
                entry.DataValue = value;
        }

        static string DnsRecordTypeName(string raw)
        {
            switch (raw)
            {
                case "1": return "A (IPv4)";
                case "5": return "CNAME";
                case "12": return "PTR";
                case "15": return "MX";
                case "16": return "TXT";
                case "28": return "AAAA (IPv6)";
                case "33": return "SRV";
                case "65": return "HTTPS";
                default: return raw;
            }
        }

        public static bool FlushDnsCache()
        {
            try
            {
                return RunTool("ipconfig", "/flushdns", 5000) != null;
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.FlushDnsCache",
                    ex.Message, ex.StackTrace);
                return false;
            }
        }

        // ---- per-process socket footprint -------------------------

        public static List<ProcessNetworkActivity> GetProcessNetworkActivity()
        {
            Dictionary<int, ProcessNetworkActivity> byPid =
                new Dictionary<int, ProcessNetworkActivity>();
            try
            {
                foreach (ActiveConnection tcp in GetActiveTcpConnections())
                {
                    ProcessNetworkActivity item = ActivityFor(byPid, tcp);
                    if (string.Equals(tcp.State, "Established", StringComparison.OrdinalIgnoreCase))
                        item.EstablishedTcpCount++;
                    else if (string.Equals(tcp.State, "Listen", StringComparison.OrdinalIgnoreCase))
                        item.ListeningTcpCount++;
                    else
                        item.OtherTcpCount++;
                }
                foreach (ActiveConnection udp in GetActiveUdpListeners())
                    ActivityFor(byPid, udp).UdpEndpointCount++;

                foreach (Process process in Process.GetProcesses())
                {
                    try
                    {
                        ProcessNetworkActivity item;
                        if (byPid.TryGetValue(process.Id, out item))
                            item.WorkingSetMB = process.WorkingSet64 / (1024 * 1024);
                    }
                    catch { }
                    finally { process.Dispose(); }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetProcessNetworkActivity",
                    ex.Message, ex.StackTrace);
            }
            return byPid.Values
                .OrderByDescending(x => x.EstablishedTcpCount)
                .ThenByDescending(x => x.TotalSockets)
                .ToList();
        }

        static ProcessNetworkActivity ActivityFor(
            Dictionary<int, ProcessNetworkActivity> byPid, ActiveConnection connection)
        {
            ProcessNetworkActivity item;
            if (!byPid.TryGetValue(connection.ProcessId, out item))
            {
                item = new ProcessNetworkActivity
                {
                    ProcessId = connection.ProcessId,
                    ProcessName = connection.ProcessName
                };
                byPid[connection.ProcessId] = item;
            }
            return item;
        }

        // ---- Wi-Fi discovery --------------------------------------

        static readonly Regex SsidHeader = new Regex(
            @"^SSID\s+\d+\s*:\s*(.*)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex BssidPattern = new Regex(
            @"([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}", RegexOptions.Compiled);
        static readonly Regex SignalPattern = new Regex(
            @"(\d+)\s*%", RegexOptions.Compiled);
        static readonly Regex RadioPattern = new Regex(
            @"802\.11[a-zA-Z0-9/]+", RegexOptions.Compiled);

        public static List<WirelessNetworkInfo> GetWirelessNetworks(out string statusMessage)
        {
            List<WirelessNetworkInfo> networks = new List<WirelessNetworkInfo>();
            statusMessage = "Ready";

            try
            {
                string output = RunTool("netsh", "wlan show networks mode=bssid", 5000);
                if (string.IsNullOrWhiteSpace(output))
                {
                    statusMessage =
                        "Wireless AutoConfig (wlansvc) not running or no Wi-Fi adapter present.";
                    return networks;
                }

                WirelessNetworkInfo current = null;
                string lastBssid = string.Empty;

                foreach (string rawLine in output.Split(
                    new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string line = rawLine.Trim();

                    Match ssid = SsidHeader.Match(line);
                    if (ssid.Success)
                    {
                        if (current != null) networks.Add(current);
                        string name = ssid.Groups[1].Value.Trim();
                        current = new WirelessNetworkInfo
                        {
                            Ssid = name.Length == 0 ? "(Hidden Network)" : name,
                            Security = "Unknown",
                            RadioType = "-",
                            Channel = "-"
                        };
                        lastBssid = string.Empty;
                        continue;
                    }
                    if (current == null) continue;

                    Match bssid = BssidPattern.Match(line);
                    if (bssid.Success)
                    {
                        lastBssid = bssid.Value.ToUpperInvariant();
                        if (string.IsNullOrEmpty(current.PrimaryBssid))
                            current.PrimaryBssid = lastBssid;
                        current.BssidCount++;
                        continue;
                    }

                    Match signal = SignalPattern.Match(line);
                    if (signal.Success)
                    {
                        int percent;
                        if (int.TryParse(signal.Groups[1].Value, out percent) &&
                            percent > current.SignalPercent)
                        {
                            current.SignalPercent = percent;
                            if (lastBssid.Length > 0) current.PrimaryBssid = lastBssid;
                        }
                        continue;
                    }

                    Match radio = RadioPattern.Match(line);
                    if (radio.Success)
                    {
                        current.RadioType = radio.Value;
                        continue;
                    }

                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = line.Substring(0, colon).Trim();
                    string value = line.Substring(colon + 1).Trim();

                    if (key.IndexOf("Auth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("WPA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("Open", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        value.IndexOf("WEP", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (current.Security == "Unknown" && value.Length > 0)
                            current.Security = value;
                    }
                    else if (key.IndexOf("Channel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             key.IndexOf("Kênh", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        int channel;
                        if (int.TryParse(value, out channel))
                            current.Channel = channel.ToString(CultureInfo.InvariantCulture);
                    }
                }
                if (current != null) networks.Add(current);

                statusMessage = networks.Count > 0
                    ? string.Format(CultureInfo.InvariantCulture,
                        "Detected {0} Wi-Fi network(s).", networks.Count)
                    : "No Wi-Fi networks found (adapter disconnected or Wi-Fi disabled).";
            }
            catch (Exception ex)
            {
                Logger.LogError("NetworkMonitor.GetWirelessNetworks",
                    ex.Message, ex.StackTrace);
                statusMessage = "Wi-Fi scan error: " + ex.Message;
            }

            return networks.OrderByDescending(n => n.SignalPercent).ToList();
        }

        // ---- data models ------------------------------------------

        public sealed class NetworkAdapterInfo
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Type { get; set; }
            public string Status { get; set; }
            public long Speed { get; set; }
            public string MacAddress { get; set; }
            public long BytesReceived { get; set; }
            public long BytesSent { get; set; }
            public long PacketsReceived { get; set; }
            public long PacketsSent { get; set; }
            public double DownloadKBps { get; set; }
            public double UploadKBps { get; set; }
            public bool IsReceiveOnly { get; set; }
            public bool SupportsMulticast { get; set; }
            public List<string> IPv4Addresses { get; set; } = new List<string>();
            public List<string> IPv6Addresses { get; set; } = new List<string>();
            public List<string> Gateways { get; set; } = new List<string>();
            public List<string> DnsServers { get; set; } = new List<string>();
        }

        public sealed class ActiveConnection
        {
            public string LocalAddress { get; set; }
            public int LocalPort { get; set; }
            public string LocalEndPoint { get; set; }
            public string RemoteAddress { get; set; }
            public int RemotePort { get; set; }
            public string RemoteEndPoint { get; set; }
            public string State { get; set; }
            public string Protocol { get; set; }
            public int ProcessId { get; set; }
            public string ProcessName { get; set; }
        }

        public sealed class ListeningPort
        {
            public int Port { get; set; }
            public string Address { get; set; }
            public string Protocol { get; set; }
            public string State { get; set; }
            public int ProcessId { get; set; }
            public string ProcessName { get; set; }
        }

        public sealed class ArpEntry
        {
            public int InterfaceIndex { get; set; }
            public string IPAddress { get; set; }
            public string MacAddress { get; set; }
            public string EntryType { get; set; }
            public string Vendor { get; set; }
        }

        public sealed class DnsCacheEntry
        {
            public string RecordName { get; set; }
            public string RecordType { get; set; }
            public int TTL { get; set; }
            public int DataLength { get; set; }
            public string DataValue { get; set; }
        }

        public sealed class ProcessNetworkActivity
        {
            public int ProcessId { get; set; }
            public string ProcessName { get; set; }
            public int EstablishedTcpCount { get; set; }
            public int ListeningTcpCount { get; set; }
            public int OtherTcpCount { get; set; }
            public int UdpEndpointCount { get; set; }
            public int TotalSockets
            {
                get
                {
                    return EstablishedTcpCount + ListeningTcpCount +
                           OtherTcpCount + UdpEndpointCount;
                }
            }
            public long WorkingSetMB { get; set; }
        }

        public sealed class WirelessNetworkInfo
        {
            public string Ssid { get; set; }
            public string PrimaryBssid { get; set; }
            public int BssidCount { get; set; }
            public int SignalPercent { get; set; }
            public string RadioType { get; set; }
            public string Channel { get; set; }
            public string Security { get; set; }
        }
    }
}
