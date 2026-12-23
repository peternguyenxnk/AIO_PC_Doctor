using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace AIO_PC_Doctor
{
    public sealed partial class MainForm
    {
        // Keep SDK types out of the MainForm fields and startup signature.
        // The native overview remains mounted and owns both samplers.
        Control doctorView;
        bool doctorNative, doctorReady;
        void SyncDoctor()
        {
            if (IsDisposed || Disposing) return;
            bool active = !doctorNative && overviewTab != null &&
                tabCollection.SelectedTab == overviewTab && _overviewPanel != null;
            if (doctorView != null)
            {
                doctorView.Visible = active && doctorReady;
                if (active) doctorView.BringToFront();
            }
            else if (active)
            {
                try { StartDoctor(); }
                catch (Exception ex) { DoctorFallback(ex); }
            }
        }

        void DoctorFallback(Exception ex)
        {
            doctorNative = true;
            doctorReady = false;
            var old = doctorView;
            doctorView = null;
            if (old != null && !old.IsDisposed) old.Dispose();
            AppLog.Info("Dashboard", ex.GetType().Name + " " + ex.Message);
        }

        static string DoctorAsset(string name)
        {
            using (var reader = new StreamReader(typeof(MainForm).Assembly.GetManifestResourceStream("Doctor." + name)))
                return reader.ReadToEnd();
        }

        async void StartDoctor()
        {
            try
            {
                var web = new WebView2 { Dock = DockStyle.Fill, Visible = false };
                doctorView = web;
                Controls.Add(web);
                var env = await CoreWebView2Environment.CreateAsync(null,
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "AIO_PC_Doctor", "WebView2"));
                if (web.IsDisposed || Disposing || IsDisposed) return;
                await web.EnsureCoreWebView2Async(env);
                if (web.IsDisposed || Disposing || IsDisposed) return;
                var core = web.CoreWebView2;
                core.Settings.AreHostObjectsAllowed = false;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                web.AllowExternalDrop = false;
                core.NewWindowRequested += (s,e) => e.Handled = true;
                core.PermissionRequested += (s,e) => e.State = CoreWebView2PermissionState.Deny;
                bool loading = true, ready = false;
                core.NavigationStarting += (s,e) => {
                    e.Cancel = !loading || e.Uri != "about:blank";
                    loading = false;
                };
                Action fail = () => {
                    if (!web.IsDisposed && !IsDisposed && !Disposing)
                        BeginInvoke((Action)(() => {
                            if (doctorView == web) DoctorFallback(new InvalidOperationException("Web surface unavailable"));
                        }));
                };
                core.ProcessFailed += (s,e) => fail();
                var clock = new System.Windows.Forms.Timer { Interval = 1000 };
                web.Disposed += (s,e) => clock.Dispose();
                int waits = 0;
                Action send = () => {
                    if (web.IsDisposed || !web.Visible || !ready) return;
                    try { core.PostWebMessageAsJson(DoctorPayload()); }
                    catch (Exception) { fail(); }
                };
                clock.Tick += (s,e) => {
                    if (!ready && ++waits > 15) fail();
                    else send();
                };
                core.WebMessageReceived += (s,e) => {
                    if (e.Source != "about:blank" || doctorView != web || IsDisposed) return;
                    string action;
                    try { action = e.TryGetWebMessageAsString(); }
                    catch (ArgumentException) { return; }
                    if (action == "ready") { ready = doctorReady = true; SyncDoctor(); send(); return; }
                    if (action == "error") { fail(); return; }
                    if (!ready || !web.Visible) return;
                    BeginInvoke((Action)(() => {
                        if (web.IsDisposed || !web.Visible || doctorView != web) return;
                        try { DoctorAction(action); }
                        catch (Exception ex) { DoctorFallback(ex); }
                    }));
                };
                var nonce = Guid.NewGuid().ToString("N");
                var shell = DoctorAsset("index.html");
                string html = "<!doctype html><html lang='vi'><meta charset='utf-8'>" +
                    "<meta http-equiv='Content-Security-Policy' content=\"default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-" + nonce + "'; base-uri 'none'; form-action 'none'\">" +
                    "<style>" + DoctorAsset("styles.css") + "</style>" +
                    shell.Substring(shell.IndexOf("<body>", StringComparison.Ordinal)).Replace("</body></html>", "") +
                    "<script nonce=\""+nonce+"\">" + DoctorAsset("dashboard.js") + "\n" + DoctorAsset("live.js") + "</script></body></html>";
                core.NavigateToString(html);
                clock.Start();
            }
            catch (Exception ex) { if (!IsDisposed && !Disposing) DoctorFallback(ex); }
        }

        string DoctorPayload()
        {
            var s = _overviewPanel.DoctorHealth;
            var v = _overviewPanel.DoctorLive;
            return JsonConvert.SerializeObject(new {
                version = typeof(MainForm).Assembly.GetName().Version.ToString(3),
                author = Constants.AUTHOR,
                dark = ThemeManager.Current.IsDark,
                language = OptionsHelper.CurrentOptions.LanguageCode.ToString(),
                health = s == null ? null : new {
                    s.PhysicalCores, s.LogicalProcessors, s.RamType, s.RamSpeedMhz, s.MachineModel,
                    s.TemperatureC, s.TemperatureIsDisk, s.SystemDriveLetter,
                    s.ShutdownHistoryAvailable, s.UnexpectedShutdowns30d,
                    s.Score, s.MachineName, s.IsAdministrator, s.OsCaption, s.RamTotalBytes,
                    s.SystemDriveTotalBytes, s.SystemDriveFreeBytes, s.CpuName, s.GpuName,
                    s.DriverProbeOk, s.DriverProblemCount, s.BatteryPresent, s.BatteryHealthPercent,
                    s.TpmEnabled, s.Deductions, s.NotCountedVn, s.NotCountedEn, s.CollectedLocal
                },
                live = v == null ? null : new {
                    v.MemoryUsedBytes, v.MemoryTotalBytes, v.DiskBytesPerSecond,
                    v.TimestampLocal, v.CpuPercent, v.MemoryUsedPercent, v.DiskBusyPercent,
                    v.NetworkReceivedPerSecond, v.NetworkSentPerSecond, v.WarmingUp, v.AdapterSummary
                }
            });
        }

        internal void DoctorAction(string key)
        {
            switch (key)
            {
                case "theme":
                    if (_topThemeBtn != null) _topThemeBtn.SelectedIndex = ThemeManager.Current.IsDark ? 0 : 1;
                    return;
                case "refresh": _overviewPanel.DoctorRefresh(); return;
                case "native": doctorNative = true; SyncDoctor(); return;
                case "search": ShowCommandPalette(); return;
                case "help": ShowShortcutsHelp(); return;
                // CheckForUpdate returns Task (MainForm.cs); observe the
                // fault via FireAndForget like every MainForm call site -
                // a bare call is CS4014 (warnings-as-errors in CI).
                case "updates": FireAndForget(CheckForUpdate(), "CheckForUpdate"); return;
                case "github":
                    try { System.Diagnostics.Process.Start(Constants.GITHUB_REPO); }
                    catch (Exception) { MessageBox.Show(Constants.GITHUB_REPO); }
                    return;
                case "quick": OpenHelpdeskQuickTools(); return;
                case "profile": case "drift":
                    using (var dlg = new HelpdeskQuickToolsForm(key)) dlg.ShowDialog(this);
                    return;
                case "18":
                    if (SelectWorkspacePage(playbooksTab) && _playbooksPanel != null) _playbooksPanel.OpenUpdatePlaybook();
                    return;
                case "h1": SelectWorkspacePage(playbooksTab); return;
                case "h2": SelectWorkspacePage(universalTab); return;
                case "h3":
                    foreach (var page in new[] { _appsHostTab, appsTab, portableAppsTab, modernAppsTab, softwareLicenseTab })
                        if (SelectWorkspacePage(page)) break;
                    return;
                case "h4": case "41": ShowRestoreUndoSubTab(); return;
                case "h5": case "44": SelectWorkspacePage(cisBenchmarkTab); return;
                case "h6": case "53": case "55": SelectWorkspacePage(yaraScannerTab); return;
                case "h7": SelectWorkspacePage(pingerTab); return;
                case "h8": SelectWorkspacePage(indiciumTab); return;
                case "h9":
                    foreach (var page in new[] { _cleanupFilesHostTab, cleanerTab, fileHandlesTab, utilitiesTab, _fileSearchPage })
                        if (SelectWorkspacePage(page)) break;
                    return;
                case "h10": case "131": ShowReportsDispatchSubTab(); return;
                case "h11": SelectWorkspacePage(optionsTab); return;
                case "43":
                    if (ShowRestoreUndoSubTab() && _restoreUndoPanel != null) _restoreUndoPanel.ShowRestorePointTab();
                    return;
                case "48": case "49": case "51": case "52":
                    if (SelectWorkspacePage(browserAccountTab) && _browserAccountPanel != null)
                        _browserAccountPanel.OpenDoctorPage(key == "49" ? 1 : key == "51" ? 3 : key == "52" ? 4 : 0);
                    return;
                case "70": ShowNetworkMonitorSubTab(); return;
                case "79": case "80": case "81": case "83": case "85": case "102":
                    if (ShowHardwareInventorySubTab() && _hardwarePanel != null)
                        _hardwarePanel.OpenDoctorGroup(key == "80" ? "CPU" : key == "81" ? "RAM" :
                            key == "83" ? "Graphics & Board" : key == "85" ? "Battery & Power" :
                            key == "102" ? "Storage" : "Overview");
                    return;
                case "86":
                    if (ShowDiagnosticsSubTab() && _diagnosticsPanel != null) _diagnosticsPanel.SelectTroubleshootTab(false, null);
                    return;
                case "105": SelectWorkspacePage(deviceDriverTab); return;
                case "110": SelectWorkspacePage(cleanerTab); return;
            }
        }
    }
}
