// AIO Agent Phase 2 — Windows service prototype (branch only, not in main app).
// Outbound HTTPS polling only; no listening port. Allowlisted commands only;
// never arbitrary shell/PowerShell. Token stored with DPAPI (LocalMachine).
// Run modes: service (default), --console (foreground test), --enroll <https-url>
// <one-time-code> --consent (explicit consent required, no silent install).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Net;
using System.Security.Cryptography;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace AioAgent
{
    internal static class Program
    {
        public const string Version = "0.2.0-phase2";
        private static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            try
            {
                if (args.Length > 0 && args[0] == "--enroll") return Agent.Enroll(args);
                if (args.Length > 0 && args[0] == "--console") { Agent.RunLoop(CancellationToken.None); return 0; }
                ServiceBase.Run(new AgentService());
                return 0;
            }
            catch (Exception ex) { Agent.Log("fatal: " + ex.Message); return 1; }
        }
    }

    internal sealed class AgentService : ServiceBase
    {
        private CancellationTokenSource _cts;
        public AgentService() { ServiceName = "AIO_PC_Doctor_Agent"; }
        protected override void OnStart(string[] args)
        {
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            ThreadPool.QueueUserWorkItem(delegate { Agent.RunLoop(token); });
        }
        protected override void OnStop() { if (_cts != null) _cts.Cancel(); }
    }

    internal static class Agent
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        private static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData), @"AIO_PC_Doctor\Agent"); }
        }
        public static void Log(string msg)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.AppendAllText(Path.Combine(Dir, "agent.log"),
                    DateTime.UtcNow.ToString("o") + " " + msg + Environment.NewLine);
            }
            catch (Exception) { /* logging must never crash the agent */ }
        }

        // ---- config / DPAPI token ----
        private static Dictionary<string, object> LoadJson(string name)
        {
            string p = Path.Combine(Dir, name);
            if (!File.Exists(p)) return new Dictionary<string, object>();
            return Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(p))
                   ?? new Dictionary<string, object>();
        }
        private static void SaveJson(string name, object value)
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, name), Json.Serialize(value));
        }
        private static void SaveToken(string token)
        {
            Directory.CreateDirectory(Dir);
            byte[] enc = ProtectedData.Protect(Encoding.UTF8.GetBytes(token), null,
                DataProtectionScope.LocalMachine);
            File.WriteAllBytes(Path.Combine(Dir, "token.dpapi"), enc);
        }
        private static string LoadToken()
        {
            string p = Path.Combine(Dir, "token.dpapi");
            if (!File.Exists(p)) return null;
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(p), null, DataProtectionScope.LocalMachine));
        }

        // ---- enrollment: consent + HTTPS + one-time code ----
        public static int Enroll(string[] args)
        {
            bool consent = Array.IndexOf(args, "--consent") >= 0;
            if (!consent || args.Length < 3)
            {
                Console.WriteLine("Refusing: usage --enroll <https://server> <one-time-code> --consent");
                Console.WriteLine("Collects: hostname, user, OS, RAM, apps, license status, disk health.");
                Console.WriteLine("Controls: allowlisted commands only; local uninstall always allowed.");
                return 2;
            }
            string server = args[1].TrimEnd('/');
            if (!server.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            { Console.WriteLine("Server must be https:// (LAN/VPN only)."); return 2; }
            var inv = Executors.Inventory();
            var body = new Dictionary<string, object> {
                { "enrollment_code", args[2] }, { "consent", true },
                { "hostname", Environment.MachineName }, { "user", Environment.UserName },
                { "os", inv["os"] }, { "ram_gb", inv["ram_gb"] },
                { "agent_version", Program.Version } };
            var resp = Http("POST", server + "/api/enroll", null, body);
            SaveToken((string)resp["device_token"]);
            SaveJson("config.json", new Dictionary<string, object> {
                { "server", server }, { "device_id", resp["device_id"] },
                { "consent_utc", DateTime.UtcNow.ToString("o") },
                { "allow_remote_uninstall", false } });
            Console.WriteLine("Enrolled device " + resp["device_id"]);
            return 0;
        }

        private static Dictionary<string, object> Http(string method, string url,
            string token, object body)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method; req.Timeout = 30000;
            if (token != null) req.Headers["Authorization"] = "Bearer " + token;
            if (body != null)
            {
                byte[] data = Encoding.UTF8.GetBytes(Json.Serialize(body));
                req.ContentType = "application/json"; req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
            }
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream()))
                return Json.Deserialize<Dictionary<string, object>>(reader.ReadToEnd())
                       ?? new Dictionary<string, object>();
        }

        // ---- poll loop: heartbeat -> claim commands -> execute allowlist -> report ----
        public static void RunLoop(CancellationToken ct)
        {
            var cfg = LoadJson("config.json");
            string server = cfg.ContainsKey("server") ? (string)cfg["server"] : null;
            string token = LoadToken();
            if (server == null || token == null) { Log("not enrolled; exiting"); return; }
            var seen = new HashSet<string>();
            foreach (object id in (ArrayList)(LoadJson("seen.json").ContainsKey("ids")
                         ? LoadJson("seen.json")["ids"] : new ArrayList()))
                seen.Add((string)id);
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    Http("POST", server + "/api/agent/heartbeat", token,
                        new Dictionary<string, object> { { "inventory", Executors.Inventory() } });
                    var resp = Http("GET", server + "/api/agent/commands", token, null);
                    foreach (object raw in (ArrayList)resp["commands"])
                    {
                        var cmd = (Dictionary<string, object>)raw;
                        string id = (string)cmd["id"];
                        if (seen.Contains(id)) { Log("replay ignored " + id); continue; }
                        seen.Add(id);
                        SaveJson("seen.json", new Dictionary<string, object> {
                            { "ids", new ArrayList(seen) } });
                        ExecuteAndReport(server, token, cmd);
                    }
                }
                catch (WebException ex)
                {
                    var r = ex.Response as HttpWebResponse;
                    if (r != null && (int)r.StatusCode == 401)
                    { Log("token revoked/rejected; stopping"); return; }
                    Log("poll error: " + ex.Message);
                }
                catch (Exception ex) { Log("poll error: " + ex.Message); }
                ct.WaitHandle.WaitOne(TimeSpan.FromSeconds(30));
            }
        }

        private static void ExecuteAndReport(string server, string token,
            Dictionary<string, object> cmd)
        {
            string name = (string)cmd["name"];
            var report = new Dictionary<string, object> { { "command_id", cmd["id"] } };
            try
            {
                string err = CommandValidator.Validate(cmd);
                if (err != null) throw new InvalidOperationException(err);
                object result = Executors.Execute(name,
                    cmd.ContainsKey("params") ? cmd["params"] as Dictionary<string, object> : null);
                report["ok"] = true; report["result"] = result;
                Log("command " + name + " done");
            }
            catch (Exception ex)
            {
                report["ok"] = false;
                report["result"] = new Dictionary<string, object> { { "error", ex.Message } };
                Log("command " + name + " failed: " + ex.Message);
            }
            Http("POST", server + "/api/agent/results", token, report);
        }
    }

    // Mirror of agent/protocol.py — agent re-validates everything server sends.
    internal static class CommandValidator
    {
        private static readonly HashSet<string> Allowed = new HashSet<string> {
            "inventory_now", "list_apps", "license_status", "disk_health",
            "set_policy", "uninstall_app", "update_agent", "uninstall_agent" };
        public static string Validate(Dictionary<string, object> cmd)
        {
            string name = cmd.ContainsKey("name") ? cmd["name"] as string : null;
            if (name == null || !Allowed.Contains(name)) return "command not allowlisted: " + name;
            if (!cmd.ContainsKey("id") || !cmd.ContainsKey("nonce")) return "id and nonce required";
            double expires = Convert.ToDouble(cmd["expires_at"]);
            double now = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
            if (expires <= now) return "command expired";
            var p = cmd.ContainsKey("params") ? cmd["params"] as Dictionary<string, object> : null;
            if (name == "set_policy") return ValidatePolicy(p);
            if (name == "uninstall_app")
            {
                string appId = p != null && p.ContainsKey("app_id") ? p["app_id"] as string : null;
                if (string.IsNullOrEmpty(appId) ||
                    !System.Text.RegularExpressions.Regex.IsMatch(appId, @"^[A-Za-z0-9][A-Za-z0-9._-]{1,80}$"))
                    return "valid catalog app_id required";
                if (!(p.ContainsKey("dry_run") && p["dry_run"] is bool && (bool)p["dry_run"]))
                    return "Phase 2: uninstall_app is dry-run only (real uninstall = Phase 3)";
            }
            if ((name == "uninstall_app" || name == "uninstall_agent") &&
                string.IsNullOrWhiteSpace(cmd.ContainsKey("reason") ? cmd["reason"] as string : null))
                return "destructive command requires admin reason";
            if (name == "update_agent")
            {
                string sha = p != null && p.ContainsKey("sha256") ? p["sha256"] as string : null;
                if (sha == null || !System.Text.RegularExpressions.Regex.IsMatch(sha, "^[0-9a-fA-F]{64}$"))
                    return "update_agent requires signed package sha256 (64 hex)";
            }
            return null;
        }
        private static string ValidatePolicy(Dictionary<string, object> p)
        {
            var policy = p != null && p.ContainsKey("policy")
                ? p["policy"] as Dictionary<string, object> : null;
            if (policy == null || policy.Count == 0) return "policy object required";
            foreach (var kv in policy)
            {
                switch (kv.Key)
                {
                    case "block_install": case "collect_license": case "collect_disk_health":
                        if (!(kv.Value is bool)) return kv.Key + " must be bool"; break;
                    case "inventory_interval_min":
                        int v = Convert.ToInt32(kv.Value);
                        if (v < 5 || v > 1440) return kv.Key + " must be int 5-1440"; break;
                    default: return "policy key not allowlisted: " + kv.Key;
                }
            }
            return null;
        }
    }

    internal static class Executors
    {
        public static object Execute(string name, Dictionary<string, object> p)
        {
            switch (name)
            {
                case "inventory_now": return Inventory();
                case "list_apps": return ListApps();
                case "license_status": return LicenseStatus();
                case "disk_health": return DiskHealth();
                case "set_policy": return SetPolicy(p);
                case "uninstall_app": return UninstallAppDryRun(p);
                case "update_agent":
                    // Honest Phase 2 limit: signed-package install lands Phase 3.
                    throw new InvalidOperationException(
                        "update_agent not executed in Phase 2 (signed installer = Phase 3)");
                case "uninstall_agent": return UninstallAgent();
                default: throw new InvalidOperationException("not allowlisted: " + name);
            }
        }

        public static Dictionary<string, object> Inventory()
        {
            double ramGb = 0; string os = Environment.OSVersion.VersionString;
            try
            {
                using (var s = new ManagementObjectSearcher(
                    "SELECT TotalPhysicalMemory, Caption FROM Win32_OperatingSystem"))
                    foreach (ManagementObject o in s.Get())
                    {
                        ramGb = Math.Round(Convert.ToDouble(o["TotalPhysicalMemory"]) / 1073741824.0, 1);
                        os = Convert.ToString(o["Caption"]);
                    }
            }
            catch (Exception ex) { Agent.Log("inventory WMI: " + ex.Message); }
            return new Dictionary<string, object> {
                { "hostname", Environment.MachineName }, { "user", Environment.UserName },
                { "os", os }, { "ram_gb", ramGb }, { "agent_version", Program.Version },
                { "disks", DiskHealth() } };
        }

        private static object ListApps()
        {
            var apps = new ArrayList();
            string[] roots = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                               @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
            foreach (string root in roots)
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(root))
            {
                if (key == null) continue;
                foreach (string sub in key.GetSubKeyNames())
                {
                    if (apps.Count >= 500) break;
                    using (RegistryKey app = key.OpenSubKey(sub))
                    {
                        string display = app == null ? null : app.GetValue("DisplayName") as string;
                        if (string.IsNullOrEmpty(display)) continue;
                        apps.Add(new Dictionary<string, object> {
                            { "name", display },
                            { "version", Convert.ToString(app.GetValue("DisplayVersion")) },
                            { "publisher", Convert.ToString(app.GetValue("Publisher")) } });
                    }
                }
            }
            return new Dictionary<string, object> { { "apps", apps }, { "count", apps.Count } };
        }

        private static object LicenseStatus()
        {
            // Status only; never send product keys.
            var rows = new ArrayList();
            try
            {
                using (var s = new ManagementObjectSearcher(
                    "SELECT Name, LicenseStatus FROM SoftwareLicensingProduct " +
                    "WHERE PartialProductKey IS NOT NULL"))
                    foreach (ManagementObject o in s.Get())
                        rows.Add(new Dictionary<string, object> {
                            { "name", Convert.ToString(o["Name"]) },
                            { "license_status", Convert.ToInt32(o["LicenseStatus"]) },
                            { "licensed", Convert.ToInt32(o["LicenseStatus"]) == 1 } });
            }
            catch (Exception ex)
            {
                return new Dictionary<string, object> {
                    { "license", "N/A (" + ex.Message + ")" } };
            }
            return new Dictionary<string, object> { { "license", rows } };
        }

        // HDD/SSD: power-on hours, SSD wear, cycles, temp — honest N/A + reason.
        private static object DiskHealth()
        {
            var rows = new ArrayList();
            try
            {
                var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                using (var s = new ManagementObjectSearcher(scope,
                    new ObjectQuery("SELECT FriendlyName, MediaType, BusType, HealthStatus, Size FROM MSFT_PhysicalDisk")))
                    foreach (ManagementObject d in s.Get())
                    {
                        int media = Convert.ToInt32(d["MediaType"]); // 3=HDD 4=SSD
                        var row = new Dictionary<string, object> {
                            { "model", Convert.ToString(d["FriendlyName"]) },
                            { "media", media == 3 ? "HDD" : media == 4 ? "SSD" : "N/A" },
                            { "bus_type", Convert.ToInt32(d["BusType"]) },
                            { "health", Convert.ToInt32(d["HealthStatus"]) },
                            { "power_on_hours", "N/A (not exposed by bus/bridge)" },
                            { "power_cycles", "N/A" }, { "temperature_c", "N/A" },
                            { "wear_used", media == 3 ? "N/A (not applicable to HDD)"
                                                       : "N/A (not exposed by bus/bridge)" },
                            { "source", "MSFT_PhysicalDisk" } };
                        try
                        {
                            using (var rel = new ManagementObjectSearcher(scope, new ObjectQuery(
                                "SELECT PowerOnHours, Wear, Temperature FROM MSFT_StorageReliabilityCounter")))
                                foreach (ManagementObject r in rel.Get())
                                {
                                    if (r["PowerOnHours"] != null) row["power_on_hours"] = Convert.ToInt64(r["PowerOnHours"]);
                                    if (r["Temperature"] != null) row["temperature_c"] = Convert.ToInt32(r["Temperature"]);
                                    if (media == 4 && r["Wear"] != null)
                                    {
                                        int wear = Convert.ToInt32(r["Wear"]);
                                        if (wear >= 0 && wear <= 100) row["wear_used"] = wear + "%";
                                    }
                                    row["source"] = "MSFT_StorageReliabilityCounter";
                                    break;
                                }
                        }
                        catch (Exception ex) { row["source"] = "MSFT_PhysicalDisk; reliability N/A: " + ex.Message; }
                        rows.Add(row);
                    }
            }
            catch (Exception ex)
            {
                rows.Add(new Dictionary<string, object> {
                    { "model", "N/A" }, { "power_on_hours", "N/A (" + ex.Message + ")" },
                    { "wear_used", "N/A (" + ex.Message + ")" } });
            }
            return rows;
        }

        private static object SetPolicy(Dictionary<string, object> p)
        {
            var policy = (Dictionary<string, object>)p["policy"];
            string dir = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData), @"AIO_PC_Doctor\Agent");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "policy.json"),
                new JavaScriptSerializer().Serialize(policy));
            Agent.Log("policy applied: " + string.Join(",", new List<string>(policy.Keys).ToArray()));
            return new Dictionary<string, object> { { "policy_applied", policy } };
        }

        private static object UninstallAppDryRun(Dictionary<string, object> p)
        {
            // Phase 2: report exact catalog match only; never run an uninstaller.
            string appId = (string)p["app_id"];
            return new Dictionary<string, object> {
                { "dry_run", true }, { "app_id", appId },
                { "message", "Phase 2 dry-run: would uninstall catalog app '" + appId +
                             "' after Phase 3 safeguards (confirm + restore point). Nothing removed." } };
        }

        private static object UninstallAgent()
        {
            string dir = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData), @"AIO_PC_Doctor\Agent");
            string cfgPath = Path.Combine(dir, "config.json");
            bool allowed = false;
            if (File.Exists(cfgPath))
            {
                var cfg = new JavaScriptSerializer()
                    .Deserialize<Dictionary<string, object>>(File.ReadAllText(cfgPath));
                allowed = cfg.ContainsKey("allow_remote_uninstall") &&
                          cfg["allow_remote_uninstall"] is bool &&
                          (bool)cfg["allow_remote_uninstall"];
            }
            if (!allowed)
                throw new InvalidOperationException(
                    "remote uninstall_agent disabled locally (allow_remote_uninstall=false); " +
                    "local uninstall always allowed");
            foreach (string f in new[] { "token.dpapi", "policy.json" })
            {
                string path = Path.Combine(dir, f);
                if (File.Exists(path)) File.Delete(path);
            }
            Agent.Log("agent credentials removed by remote uninstall_agent");
            return new Dictionary<string, object> {
                { "message", "credentials/policy removed; service stop + folder removal via local uninstaller" } };
        }
    }
}
