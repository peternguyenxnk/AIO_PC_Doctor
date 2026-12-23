using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace AIO_PC_Doctor {
    internal static class OptionsHelper {
        internal static Color ForegroundColor = Color.FromArgb(37, 99, 235);
        internal static Color ForegroundAccentColor = Color.FromArgb(29, 78, 216);
        internal static Color BackgroundColor = Color.FromArgb(10, 10, 10);
        internal static Color BackAccentColor = Color.FromArgb(40, 40, 40);
        internal static Color TextColor;

        internal readonly static string SettingsFile = CoreHelper.CoreFolder + "\\AIO_PC_Doctor.json";

        internal static Options CurrentOptions = new Options();

        internal static dynamic TranslationList;

        // Parsed display strings per effective language. A switch
        // used to re-parse the EN resource plus the VN/CN overlay
        // and re-merge every key (LoadTranslation ~2.2 s in the
        // 2026-12-22 startup profile); now the first switch to a
        // language pays the parse and later switches clone the
        // cached JObject. Clone, never the master: a caller that
        // mutated TranslationList must not poison the cache.
        static readonly Dictionary<LanguageCode, JObject> _displayStringsCache =
            new Dictionary<LanguageCode, JObject>();
        static readonly object _displayStringsLock = new object();

        internal static Color GetContrastColor(Color c)
        {
            double brightness = c.R * 0.299 + c.G * 0.587 + c.B * 0.114;
            return brightness > Constants.CONTRAST_THRESHOLD ? Color.Black : Color.White;
        }

        internal static void ApplyTheme(Form f)
        {
            SyncPalette();
            ThemeManager.Apply(f);
        }

        /// <summary>
        /// Rebuilds the palette from the saved options and keeps the legacy color fields in sync with it.
        /// </summary>
        internal static void SyncPalette()
        {
            ThemeManager.SetTheme(CurrentOptions.ThemeMode, CurrentOptions.Theme);
            Palette p = ThemeManager.Current;

            ForegroundColor = p.Accent;
            ForegroundAccentColor = p.AccentPressed;
            BackgroundColor = p.WindowBg;
            BackAccentColor = p.ControlFill;
            TextColor = p.OnAccent;
        }
        internal static bool IsPerMonitorV2DpiEnabled()
        {
            string configPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath)) return false;

            XDocument config = XDocument.Load(configPath);
            XElement section = config.Root == null
                ? null
                : config.Root.Element("System.Windows.Forms.ApplicationConfigurationSection");

            return section != null && section.Elements("add").Any(item =>
                IsDpiAwarenessSetting(item) &&
                string.Equals((string)item.Attribute("value"), "PerMonitorV2", StringComparison.OrdinalIgnoreCase));
        }

        internal static void SetPerMonitorV2DpiEnabled(bool enabled)
        {
            string configPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            if (string.IsNullOrWhiteSpace(configPath))
                throw new InvalidOperationException("The application configuration file path is unavailable.");

            bool configExists = File.Exists(configPath);
            if (!enabled && !configExists) return;

            XDocument config = configExists
                ? XDocument.Load(configPath)
                : new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("configuration"));

            XElement configuration = config.Element("configuration");
            if (configuration == null)
                throw new InvalidDataException("The application configuration file has no configuration root element.");

            XElement section = configuration.Element("System.Windows.Forms.ApplicationConfigurationSection");
            bool changed = false;

            if (enabled)
            {
                if (section == null)
                {
                    section = new XElement("System.Windows.Forms.ApplicationConfigurationSection");
                    configuration.AddFirst(section);
                    changed = true;
                }

                XElement[] existingSettings = section.Elements("add").Where(IsDpiAwarenessSetting).ToArray();
                foreach (XElement setting in existingSettings)
                    setting.Remove();

                section.Add(new XElement("add",
                    new XAttribute("key", "DpiAwareness"),
                    new XAttribute("value", "PerMonitorV2")));
                changed = true;
            }
            else if (section != null)
            {
                XElement[] existingSettings = section.Elements("add").Where(IsDpiAwarenessSetting).ToArray();
                foreach (XElement setting in existingSettings)
                    setting.Remove();

                changed = existingSettings.Length > 0;
                if (!section.HasElements && !section.Nodes().Any())
                {
                    section.Remove();
                    changed = true;
                }
            }

            if (changed)
                SaveApplicationConfig(configPath, config);
        }

        static bool IsDpiAwarenessSetting(XElement element)
        {
            return string.Equals((string)element.Attribute("key"), "DpiAwareness", StringComparison.OrdinalIgnoreCase);
        }

        static void SaveApplicationConfig(string configPath, XDocument config)
        {
            string directory = Path.GetDirectoryName(configPath);
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException("The application configuration directory is unavailable.");

            string temporaryFile = Path.Combine(directory, Path.GetFileName(configPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                XmlWriterSettings settings = new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true,
                    IndentChars = "    "
                };

                using (XmlWriter writer = XmlWriter.Create(temporaryFile, settings))
                {
                    config.Save(writer);
                }

                if (File.Exists(configPath))
                    File.Replace(temporaryFile, configPath, null);
                else
                    File.Move(temporaryFile, configPath);
            }
            finally
            {
                if (File.Exists(temporaryFile)) File.Delete(temporaryFile);
            }
        }

        internal static void LegacyCheck()
        {
            if (File.Exists(SettingsFile))
            {
                if (File.ReadAllText(SettingsFile).Contains("FirstRun"))
                {
                    File.Delete(SettingsFile);
                }
            }
        }

        internal static void SaveSettings()
        {
            string jsonMemory = JsonConvert.SerializeObject(CurrentOptions, Newtonsoft.Json.Formatting.Indented);

            if (File.Exists(SettingsFile))
            {
                string jsonFile = File.ReadAllText(SettingsFile);
                if (JToken.DeepEquals(JObject.Parse(jsonFile), JObject.Parse(jsonMemory))) return;
            }

            string directory = Path.GetDirectoryName(SettingsFile);
            Directory.CreateDirectory(directory);

            string temporaryFile = Path.Combine(directory, Path.GetFileName(SettingsFile) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                byte[] contents = new System.Text.UTF8Encoding(false).GetBytes(jsonMemory);
                using (FileStream stream = new FileStream(temporaryFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(contents, 0, contents.Length);
                    stream.Flush(true);
                }

                if (File.Exists(SettingsFile))
                    File.Replace(temporaryFile, SettingsFile, null);
                else
                    File.Move(temporaryFile, SettingsFile);
            }
            finally
            {
                if (File.Exists(temporaryFile)) File.Delete(temporaryFile);
            }
        }

        internal static void LoadSettings()
        {
            if (!File.Exists(SettingsFile) || File.ReadAllText(SettingsFile).Contains("\"Color\":"))
            {
                // settings migration for new color picker
                if (File.Exists(SettingsFile) && File.ReadAllText(SettingsFile).Contains("\"Color\":"))
                {
                    Options tmpJson = JsonConvert.DeserializeObject<Options>(File.ReadAllText(SettingsFile));
                    tmpJson.Theme = Palette.DefaultAccent;
                    CurrentOptions = tmpJson;
                }
                else
                {
                    // DEFAULT OPTIONS (light modern theme + English default;
                    // dark remains selectable in Options)
                    CurrentOptions.Theme = Palette.DefaultAccent;
                    CurrentOptions.ThemeMode = ThemeMode.Light;
                    CurrentOptions.ThemeDefaultVersion = 1;
                    CurrentOptions.AppsFolder = string.Empty;
                    CurrentOptions.EnableTray = false;
                    CurrentOptions.AutoStart = false;
                    CurrentOptions.InternalDNS = Constants.INTERNAL_DNS;
                    CurrentOptions.UpdateOnLaunch = true;

                    CurrentOptions.DisableIndicium = false;
                    CurrentOptions.DisableAppsTool = false;
                    CurrentOptions.DisableHostsEditor = false;
                    CurrentOptions.DisableUWPApps = false;
                    CurrentOptions.DisableStartupTool = false;
                    CurrentOptions.DisableCleaner = false;
                    CurrentOptions.DisableIntegrator = false;
                    CurrentOptions.DisablePinger = false;

                    //CurrentOptions.TelemetryClientID = Guid.NewGuid().ToString().ToUpperInvariant();
                    //CurrentOptions.DisableAIO_PC_DoctorTelemetry = false;

                    CurrentOptions.LanguageCode = LanguageCode.EN;

                    CurrentOptions.EnablePerformanceTweaks = false;
                    CurrentOptions.DisableNetworkThrottling = false;
                    CurrentOptions.DisableSystemRestore = false;
                    CurrentOptions.DisablePrintService = false;
                    CurrentOptions.DisableMediaPlayerSharing = false;
                    CurrentOptions.DisableErrorReporting = false;
                    CurrentOptions.DisableHomeGroup = false;
                    CurrentOptions.DisableSuperfetch = false;
                    CurrentOptions.DisableTelemetryTasks = false;
                    CurrentOptions.DisableDefenderTelemetry = false;
                    CurrentOptions.DisableOffice2016Telemetry = false;
                    CurrentOptions.DisableCompatibilityAssistant = false;
                    CurrentOptions.DisableFaxService = false;
                    CurrentOptions.DisableSmartScreen = false;
                    CurrentOptions.DisableStickyKeys = false;
                    CurrentOptions.EnableGamingMode = false;
                    CurrentOptions.EnableLegacyVolumeSlider = false;
                    CurrentOptions.DisableQuickAccessHistory = false;
                    CurrentOptions.DisableStartMenuAds = false;
                    CurrentOptions.UninstallOneDrive = false;
                    CurrentOptions.DisableMyPeople = false;
                    CurrentOptions.DisableAutomaticUpdates = false;
                    CurrentOptions.ExcludeDrivers = false;
                    CurrentOptions.DisableTelemetryServices = false;
                    CurrentOptions.DisablePrivacyOptions = false;
                    CurrentOptions.DisableCortana = false;
                    CurrentOptions.DisableSensorServices = false;
                    CurrentOptions.DisableWindowsInk = false;
                    CurrentOptions.DisableSpellingTyping = false;
                    CurrentOptions.DisableXboxLive = false;
                    CurrentOptions.DisableGameBar = false;
                    CurrentOptions.DisableInsiderService = false;
                    CurrentOptions.DisableStoreUpdates = false;
                    CurrentOptions.DisableCloudClipboard = false;
                    CurrentOptions.EnableLongPaths = false;
                    CurrentOptions.RemoveCastToDevice = false;
                    CurrentOptions.DisableHibernation = false;
                    CurrentOptions.DisableSMB1 = false;
                    CurrentOptions.DisableSMB2 = false;
                    CurrentOptions.DisableNTFSTimeStamp = false;
                    CurrentOptions.DisableSearch = false;
                    CurrentOptions.RestoreClassicPhotoViewer = false;

                    CurrentOptions.DisableVisualStudioTelemetry = false;
                    CurrentOptions.DisableFirefoxTemeletry = false;
                    CurrentOptions.DisableChromeTelemetry = false;
                    CurrentOptions.DisableNVIDIATelemetry = false;

                    CurrentOptions.DisableEdgeDiscoverBar = false;
                    CurrentOptions.DisableEdgeTelemetry = false;

                    CurrentOptions.DisableOneDrive = false;

                    CurrentOptions.TaskbarToLeft = false;
                    CurrentOptions.DisableSnapAssist = false;
                    CurrentOptions.DisableWidgets = false;
                    CurrentOptions.DisableChat = false;
                    CurrentOptions.ClassicMenu = false;
                    CurrentOptions.DisableTPMCheck = false;
                    CurrentOptions.CompactMode = false;
                    CurrentOptions.DisableStickers = false;
                    CurrentOptions.DisableVBS = false;
                    CurrentOptions.DisableCoPilotAI = false;

                    CurrentOptions.DisableHPET = false;
                    CurrentOptions.EnableRegistryBackups = false;
                    CurrentOptions.EnableLoginVerbose = false;

                    CurrentOptions.BlockedExtensions = new List<string>();
                    CurrentOptions.BlockedInterpreters = new List<string>();
                    CurrentOptions.BlockedLOLBins = new List<string>();
                    CurrentOptions.BlockExtensionAction = "OpenWithNotepad";

                    CurrentOptions.RemoveMenusDelay = false;
                    CurrentOptions.ShowAllTrayIcons = false;
                    CurrentOptions.DisableModernStandby = false;
                    CurrentOptions.EnableUtcTime = false;
                    CurrentOptions.DisableNewsInterests = false;
                    CurrentOptions.HideTaskbarSearch = false;
                    CurrentOptions.HideTaskbarWeather = false;

                    SaveSettings();
                }
            }
            else
            {
                CurrentOptions = JsonConvert.DeserializeObject<Options>(File.ReadAllText(SettingsFile));
            }

            if (CurrentOptions.BlockedExtensions == null) CurrentOptions.BlockedExtensions = new List<string>();
            if (CurrentOptions.BlockedInterpreters == null) CurrentOptions.BlockedInterpreters = new List<string>();
            if (CurrentOptions.BlockedLOLBins == null) CurrentOptions.BlockedLOLBins = new List<string>();
            if (string.IsNullOrEmpty(CurrentOptions.BlockExtensionAction)) CurrentOptions.BlockExtensionAction = "OpenWithNotepad";

            // One-time light-default migration (owner 2026-12-19):
            // settings written before this change carry ThemeMode=Dark
            // as the old enum default. Switch to Light once, stamp the
            // marker, and never override the user's later choice.
            if (CurrentOptions.ThemeDefaultVersion < 2)
            {
                if (CurrentOptions.ThemeDefaultVersion < 1)
                    CurrentOptions.ThemeMode = ThemeMode.Light;
                CurrentOptions.Theme = Palette.DefaultAccent;
                CurrentOptions.ThemeDefaultVersion = 2;
                try { SaveSettings(); } catch (Exception exCaught) { Logger.LogError("catch", exCaught.Message, exCaught.StackTrace); }
                AppLog.Info("theme", "unified Royal Blue accent migration applied");
            }

            // prevent options from corruption
            if (CurrentOptions.Theme == Color.Empty || CurrentOptions.Theme == Color.FromArgb(0, 0, 0, 0))
            {
                CurrentOptions.Theme = Palette.DefaultAccent;
            }
            // generate random telemetry ID if not present
            //if (string.IsNullOrEmpty(CurrentOptions.TelemetryClientID))
            //{
            //    CurrentOptions.TelemetryClientID = Guid.NewGuid().ToString().ToUpperInvariant();
            //    SaveSettings();
            //}

            LoadTranslation();
        }

        internal static JObject DisplayStrings(LanguageCode language)
        {
            language = Options.EffectiveLanguage(language);
            lock (_displayStringsLock)
            {
                JObject cached;
                if (_displayStringsCache.TryGetValue(language, out cached))
                    return (JObject)cached.DeepClone();
            }
            JObject strings = JObject.Parse(Properties.Resources.EN);
            if (language != LanguageCode.EN)
            {
                JObject localized = JObject.Parse(language == LanguageCode.VN
                    ? Properties.Resources.VN : Properties.Resources.CN);
                foreach (JProperty item in localized.Properties())
                    if (item.Value.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)item.Value))
                        strings[item.Name] = (string)item.Value;
            }
            lock (_displayStringsLock)
                _displayStringsCache[language] = strings;
            return (JObject)strings.DeepClone();
        }

        internal static void LoadTranslation()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            LanguageCode language = Options.EffectiveLanguage(CurrentOptions.LanguageCode);
            bool cacheHit;
            lock (_displayStringsLock)
                cacheHit = _displayStringsCache.ContainsKey(language);
            try { TranslationList = DisplayStrings(CurrentOptions.LanguageCode); }
            catch (Exception ex)
            {
                Logger.LogError("Options.LoadTranslation", ex.Message, ex.StackTrace);
                TranslationList = JObject.Parse(Properties.Resources.EN);
            }
            int cachedLanguages;
            lock (_displayStringsLock)
                cachedLanguages = _displayStringsCache.Count;
            // Breakdown inside the [Switch] language uiMs total:
            // cache=miss is the one-time JSON parse+merge.
            AppLog.Info("Switch", "translation lang=" + language +
                " cache=" + (cacheHit ? "hit" : "miss") +
                " ms=" + sw.ElapsedMilliseconds +
                " cachedLanguages=" + cachedLanguages);
        }
    }
}
