using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AIO_PC_Doctor {
    /// <summary>
    /// Work that would otherwise delay the first paint - hardware
    /// probing, the app-feed download and the launch update check -
    /// runs on background threads. Only the results are applied on
    /// the UI thread, in the same way as the synchronous versions.
    /// </summary>
    public sealed partial class MainForm {
        // Plain data holder for one hardware probe. Each query is
        // isolated: a failing device class logs and leaves its field
        // at the empty default instead of aborting the whole probe.
        sealed class HardwareSnapshot {
            internal List<CPU> CPUs = new List<CPU>();
            internal List<RAM> RAM = new List<RAM>();
            internal VirtualMemory VM;
            internal List<GPU> GPUs = new List<GPU>();
            internal List<Motherboard> Motherboards = new List<Motherboard>();
            internal List<Disk> Disks = new List<Disk>();
            internal List<AudioDevice> Audio = new List<AudioDevice>();

            static void LogFailure(string what, Exception ex)
            {
                Logger.LogError("MainForm.HardwareSnapshot." + what, ex.Message, ex.StackTrace);
            }

            static T Safe<T>(Func<T> query, T fallback, string what) where T : class
            {
                try { return query() ?? fallback; }
                catch (Exception ex)
                {
                    LogFailure(what, ex);
                    return fallback;
                }
            }

            static void Safe(Action query, string what)
            {
                try { query(); }
                catch (Exception ex) { LogFailure(what, ex); }
            }

            // Queries run strictly in this order: several of them warm
            // shared caches that later ones (and the tree builder)
            // read from, including the three whose results are not
            // stored on the snapshot itself.
            internal static HardwareSnapshot Capture()
            {
                HardwareSnapshot hw = new HardwareSnapshot();
                Action[] probes =
                {
                    () => hw.CPUs = Safe(IndiciumHelper.GetCPUs, hw.CPUs, "CPUs"),
                    () => hw.RAM = Safe(IndiciumHelper.GetRAM, hw.RAM, "RAM"),
                    () => hw.VM = Safe(IndiciumHelper.GetVM, null, "VM"),
                    () => hw.GPUs = Safe(IndiciumHelper.GetGPUs, hw.GPUs, "GPUs"),
                    () => hw.Motherboards = Safe(IndiciumHelper.GetMotherboards, hw.Motherboards, "Motherboards"),
                    () => hw.Disks = Safe(IndiciumHelper.GetDisks, hw.Disks, "Disks"),
                    () => Safe(IndiciumHelper.GetVolumes, "Volumes"),
                    () => Safe(IndiciumHelper.GetNetworkAdapters, "NetworkAdapters"),
                    () => hw.Audio = Safe(IndiciumHelper.GetAudioDevices, hw.Audio, "Audio"),
                    () => Safe(IndiciumHelper.GetPeripherals, "Peripherals"),
                };
                foreach (Action probe in probes) probe();
                return hw;
            }
        }

        SynchronizationContext _uiContext;

        void CaptureUi()
        {
            if (_uiContext == null) _uiContext = SynchronizationContext.Current;
        }

        /// <summary>
        /// Runs an action on the UI thread. Posting through the
        /// captured synchronization context also works before the
        /// window handle exists, where BeginInvoke would not.
        /// </summary>
        void OnUi(Action a)
        {
            SynchronizationContext ctx = _uiContext;
            if (ctx == null) { UI(a); return; }
            ctx.Post(_ => { if (!IsDisposed) a(); }, null);
        }

        Panel _hwLoading;
        FluentLabel _hwLoadingText;
        BusyBar _hwBusy;

        void LoadHardwareSpecsAsync()
        {
            CaptureUi();
            ShowHardwareLoading(true);
            Task.Run(() => HardwareSnapshot.Capture())
                .ContinueWith(StartupD_OnHardwareCaptured, TaskScheduler.Default);
        }

        // A faulted probe still ends the loading state, with an empty
        // snapshot standing in for the missing results.
        void StartupD_OnHardwareCaptured(Task<HardwareSnapshot> t)
        {
            HardwareSnapshot hw = t.Status == TaskStatus.RanToCompletion ? t.Result : new HardwareSnapshot();
            OnUi(() =>
            {
                try
                {
                    BuildHardwareTree(hw);
                }
                catch (Exception ex)
                {
                    Logger.LogError("MainForm.BuildHardwareTree", ex.Message, ex.StackTrace);
                }
                finally
                {
                    ShowHardwareLoading(false);
                }
            });
        }

        void ShowHardwareLoading(bool loading)
        {
            if (_hwLoading == null && loading) StartupD_CreateHardwareLoading();
            if (_hwLoadingText != null) _hwLoadingText.Text = T("hwLoading", "Inspecting hardware…");

            specsTree.Visible = !loading;
            hwDetailed.Enabled = !loading;
            btnCopyHW.Enabled = !loading;
            btnSaveHW.Enabled = !loading;

            if (_hwLoading == null) return;
            _hwLoading.Visible = loading;
            _hwBusy.Running = loading;
            if (!loading) StartupD_DestroyHardwareLoading();
        }

        // Centred caption over a busy bar, rebuilt on each load and
        // disposed afterwards so no placeholder lingers in the tree.
        void StartupD_CreateHardwareLoading()
        {
            _hwLoading = new Panel { Dock = DockStyle.Fill };
            _hwLoadingText = new FluentLabel(Typography.Get(11f, Typography.Weight.Semibold), LabelTone.Secondary)
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _hwBusy = new BusyBar();
            _hwLoading.Controls.Add(_hwLoadingText);
            _hwLoading.Controls.Add(_hwBusy);
            _hwLoading.Layout += (s, e) =>
            {
                int w = Math.Min(_hwLoading.ClientSize.Width - Draw.SI(32), Draw.SI(320));
                int x = (_hwLoading.ClientSize.Width - w) / 2;
                int y = Math.Max(Draw.SI(24), _hwLoading.ClientSize.Height / 3);
                Place(_hwLoadingText, x, y, w, Draw.SI(28));
                Place(_hwBusy, x, y + Draw.SI(36), w, Draw.SI(3));
            };
            panel12.Controls.Add(_hwLoading);
            _hwLoading.BringToFront();
            ThemeManager.Apply(_hwLoading);
        }

        void StartupD_DestroyHardwareLoading()
        {
            panel12.Controls.Remove(_hwLoading);
            _hwLoading.Dispose();
            _hwLoading = null;
            _hwLoadingText = null;
            _hwBusy = null;
        }

        bool _appsLoading;
        bool _appsFeedAvailable;
        FluentLabel _appsLoadingText;
        BusyBar _appsBusy;

        /// <summary>
        /// Refreshes the app feed in the background. The online copy
        /// is preferred; any failure falls back to the embedded feed.
        /// Icons are downloaded one by one from images/feed/ - there
        /// is no bundle archive any more - and an icon that cannot be
        /// fetched degrades to a placeholder instead of failing the
        /// whole feed.
        /// </summary>
        void GetFeedAsync()
        {
            if (_appsLoading || _appsDownloading) return;
            CaptureUi();
            SetAppsLoading(true);

            Task.Run(() => StartupD_DownloadOnlineFeed())
                .ContinueWith(t =>
                {
                    Tuple<string, Dictionary<string, byte[]>> online =
                        t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                    OnUi(() =>
                    {
                        try
                        {
                            ApplyFeed(online);
                        }
                        finally
                        {
                            SetAppsLoading(false);
                        }
                    });
                }, TaskScheduler.Default);
        }

        // Background half of GetFeedAsync. Returns the feed text plus
        // its icons keyed by file name, or null when the online feed
        // is unavailable for any reason (unverified release source,
        // network error, malformed response).
        Tuple<string, Dictionary<string, byte[]>> StartupD_DownloadOnlineFeed()
        {
            try
            {
                if (!Constants.ReleaseSourceVerified) return null;
                string feed;
                using (WebClient client = new FeedWebClient { Encoding = Encoding.UTF8 })
                {
                    client.Headers.Add("Cache-Control", "no-cache");
                    feed = client.DownloadString(_feedLink);
                }
                HashSet<string> names = StartupD_FeedIconNames(feed);
                string baseUrl = StartupD_FeedImagesBaseUrl();
                var images = new System.Collections.Concurrent.ConcurrentDictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                Parallel.ForEach(names, new ParallelOptions { MaxDegreeOfParallelism = 8 },
                    name => StartupD_DownloadFeedIcon(baseUrl, name, images));
                return Tuple.Create(feed, new Dictionary<string, byte[]>(images, StringComparer.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.GetFeed", ex.ToString(), string.Empty);
                return null;
            }
        }

        // Icon file names referenced by the feed's "Image" entries;
        // only the final path segment is kept, duplicates removed.
        static HashSet<string> StartupD_FeedIconNames(string feed)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (System.Text.RegularExpressions.Match m in
                System.Text.RegularExpressions.Regex.Matches(feed, "\"Image\"\\s*:\\s*\"[^\"]*/([^\"/]+)\""))
            {
                names.Add(m.Groups[1].Value);
            }
            return names;
        }

        // Older feed links point at a feed.zip bundle; icons now live
        // beside it under feed/, so translate the suffix away.
        string StartupD_FeedImagesBaseUrl()
        {
            return _feedImages.EndsWith("feed.zip", StringComparison.OrdinalIgnoreCase)
                ? _feedImages.Substring(0, _feedImages.Length - "feed.zip".Length) + "feed/"
                : _feedImages;
        }

        // One icon; failures are logged and simply leave the name
        // absent, which ApplyFeed turns into the placeholder image.
        static void StartupD_DownloadFeedIcon(string baseUrl, string name,
            System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> images)
        {
            try
            {
                using (WebClient client = new FeedWebClient())
                {
                    client.Headers.Add("Cache-Control", "no-cache");
                    images[name] = client.DownloadData(baseUrl + Uri.EscapeDataString(name));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.GetFeedImage", name + ": " + ex.Message, string.Empty);
            }
        }

        // 1x1 muted BMP used wherever a feed icon is missing.
        static readonly byte[] PlaceholderFeedIconBmp = Convert.FromBase64String(
            "Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAYFBYAA==");

        void ApplyFeed(Tuple<string, Dictionary<string, byte[]>> online)
        {
            if (online != null && StartupD_TryPopulateOnlineFeed(online)) return;
            PopulateEmbeddedFeed();
        }

        // True when the online feed populated cleanly. A failure
        // part-way through is logged and reported as false so the
        // caller falls back to the embedded copy.
        bool StartupD_TryPopulateOnlineFeed(Tuple<string, Dictionary<string, byte[]>> online)
        {
            try
            {
                PopulateFeed(online.Item1, name =>
                {
                    byte[] bytes;
                    return new MemoryStream(
                        online.Item2.TryGetValue(name, out bytes) ? bytes : PlaceholderFeedIconBmp);
                });
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError("MainForm.GetFeed", ex.ToString(), string.Empty);
                return false;
            }
        }

        void UpdateAppsOperationButtons()
        {
            bool busy = _appsLoading || _appsDownloading;
            btnGetFeed.Enabled = !busy;
            btnDownloadApps.Enabled = !busy && _appsFeedAvailable;
        }

        void SetAppsLoading(bool loading)
        {
            _appsLoading = loading;
            UpdateAppsOperationButtons();

            if (_appsHost == null) return;
            if (_appsLoadingText == null)
            {
                _appsLoadingText = NewLabel(_appsHost, 11f, Typography.Weight.Semibold, LabelTone.Secondary);
                _appsLoadingText.TextAlign = ContentAlignment.MiddleCenter;
                _appsBusy = new BusyBar();
                _appsHost.Controls.Add(_appsBusy);
            }
            _appsLoadingText.Text = T("appsLoading", "Loading apps…");
            _appsBusy.Running = loading;
            LayoutAppsCards();
        }

        /// <summary>
        /// Positions the feed-loading placeholder inside the card
        /// host. Returns true while it is shown, so the caller can
        /// keep the feed-error message hidden behind it.
        /// </summary>
        bool LayoutAppsLoading(bool anyTiles, int hostW, int hostH)
        {
            if (_appsLoadingText == null) return false;
            bool show = _appsLoading && !anyTiles;
            _appsLoadingText.Visible = show;
            _appsBusy.Visible = show;
            if (!show) return false;

            int w = Math.Min(hostW - Draw.SI(32), Draw.SI(320));
            int x = (hostW - w) / 2;
            int y = Math.Max(Draw.SI(24), Math.Min(hostH / 3, Draw.SI(160)));
            Place(_appsLoadingText, x, y, w, Draw.SI(28));
            Place(_appsBusy, x, y + Draw.SI(36), w, Draw.SI(3));
            return true;
        }

        /// <summary>
        /// Quiet update check at launch: same outcome as
        /// <see cref="CheckForUpdate"/> in its silent form - the
        /// update indicator appears when a newer release exists,
        /// and every failure is only logged.
        /// </summary>
        void CheckForUpdateOnLaunchAsync()
        {
            if (!Constants.ReleaseSourceVerified) return;
            CaptureUi();
            Task.Run(() => StartupD_DownloadLatestVersion())
                .ContinueWith(t => OnUi(() => StartupD_OnLatestVersionChecked(t)),
                    TaskScheduler.Default);
        }

        // HTTPS is probed directly: ICMP can be blocked on networks
        // where the update host is perfectly reachable.
        string StartupD_DownloadLatestVersion()
        {
            using (WebClient client = new UpdateWebClient { Encoding = Encoding.UTF8 })
            {
                return client.DownloadString(_latestVersionLink).Trim();
            }
        }

        void StartupD_OnLatestVersionChecked(Task<string> t)
        {
            if (t.IsFaulted)
            {
                Exception ex = t.Exception.GetBaseException();
                WebException webException = ex as WebException;
                string message = webException == null
                    ? ex.ToString()
                    : GetWebExceptionMessage("Could not check for updates", webException, _latestVersionLink);
                Logger.LogError("MainForm.CheckForUpdate", message, ex.StackTrace);
                return;
            }
            string latestVersion = t.Result;
            if (string.IsNullOrWhiteSpace(latestVersion)) return;

            Version latest;
            if (!TryParseReleaseVersion(latestVersion, out latest))
            {
                Logger.LogError("MainForm.CheckForUpdate", "The update service returned an invalid version number. Value: " + latestVersion, string.Empty);
                return;
            }

            if (latest.CompareTo(GetCurrentReleaseVersion()) > 0)
            {
                SetUpdateAvailableIndicatorVisible(true);
            }
        }
    }
}
