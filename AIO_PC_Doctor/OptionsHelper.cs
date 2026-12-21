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

namespace AIO_PC_Doctor
{
    // Owns the live Options object, its JSON file, the UI palette
    // fields older screens read, and the merged translation table.
    internal static class OptionsHelper
    {
        internal static Color ForegroundColor = Color.FromArgb(37, 99, 235);
        internal static Color ForegroundAccentColor = Color.FromArgb(29, 78, 216);
        internal static Color BackgroundColor = Color.FromArgb(10, 10, 10);
        internal static Color BackAccentColor = Color.FromArgb(40, 40, 40);
        internal static Color TextColor;

        internal static readonly string SettingsFile =
            CoreHelper.CoreFolder + @"\AIO_PC_Doctor.json";

        internal static Options CurrentOptions = new Options();
        internal static dynamic TranslationList;

        internal static Color GetContrastColor(Color c)
        {
            double brightness = c.R * 0.299 + c.G * 0.587 + c.B * 0.114;
            return brightness > Constants.CONTRAST_THRESHOLD ? Color.Black : Color.White;
        }

        internal static void ApplyTheme(Form form)
        {
            SyncPalette();
            ThemeManager.Apply(form);
        }

        // Rebuilds the palette from the saved options and mirrors it
        // into the legacy colour fields.
        internal static void SyncPalette()
        {
            ThemeManager.SetTheme(CurrentOptions.ThemeMode, CurrentOptions.Theme);
            Palette palette = ThemeManager.Current;
            ForegroundColor = palette.Accent;
            ForegroundAccentColor = palette.AccentPressed;
            BackgroundColor = palette.WindowBg;
            BackAccentColor = palette.ControlFill;
            TextColor = palette.OnAccent;
        }

        // ---- PerMonitorV2 DPI opt-in in the .exe.config -----------

        const string DpiSectionName = "System.Windows.Forms.ApplicationConfigurationSection";

        internal static bool IsPerMonitorV2DpiEnabled()
        {
            string configPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
                return false;

            XDocument config = XDocument.Load(configPath);
            XElement section = config.Root == null
                ? null : config.Root.Element(DpiSectionName);
            return section != null && section.Elements("add").Any(item =>
                IsDpiSetting(item) &&
                string.Equals((string)item.Attribute("value"), "PerMonitorV2",
                    StringComparison.OrdinalIgnoreCase));
        }

        internal static void SetPerMonitorV2DpiEnabled(bool enabled)
        {
            string configPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            if (string.IsNullOrWhiteSpace(configPath))
                throw new InvalidOperationException(
                    "The application configuration file path is unavailable.");

            bool exists = File.Exists(configPath);
            if (!enabled && !exists) return;

            XDocument config = exists
                ? XDocument.Load(configPath)
                : new XDocument(new XDeclaration("1.0", "utf-8", null),
                                new XElement("configuration"));
            XElement root = config.Element("configuration");
            if (root == null)
                throw new InvalidDataException(
                    "The application configuration file has no configuration root element.");

            XElement section = root.Element(DpiSectionName);
            bool changed = false;

            if (enabled)
            {
                if (section == null)
                {
                    section = new XElement(DpiSectionName);
                    root.AddFirst(section);
                }
                foreach (XElement old in section.Elements("add").Where(IsDpiSetting).ToArray())
                    old.Remove();
                section.Add(new XElement("add",
                    new XAttribute("key", "DpiAwareness"),
                    new XAttribute("value", "PerMonitorV2")));
                changed = true;
            }
            else if (section != null)
            {
                XElement[] old = section.Elements("add").Where(IsDpiSetting).ToArray();
                foreach (XElement item in old) item.Remove();
                changed = old.Length > 0;
                if (!section.HasElements && !section.Nodes().Any())
                {
                    section.Remove();
                    changed = true;
                }
            }

            if (changed) WriteXmlAtomically(configPath, config);
        }

        static bool IsDpiSetting(XElement element)
        {
            return string.Equals((string)element.Attribute("key"), "DpiAwareness",
                StringComparison.OrdinalIgnoreCase);
        }

        static void WriteXmlAtomically(string path, XDocument document)
        {
            string directory = Path.GetDirectoryName(path);
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException(
                    "The application configuration directory is unavailable.");

            string temporary = TemporarySibling(path);
            try
            {
                XmlWriterSettings settings = new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true,
                    IndentChars = "    "
                };
                using (XmlWriter writer = XmlWriter.Create(temporary, settings))
                    document.Save(writer);
                ReplaceFile(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        // ---- settings file ----------------------------------------

        // Settings files from the first-run era are discarded.
        internal static void LegacyCheck()
        {
            if (File.Exists(SettingsFile) &&
                File.ReadAllText(SettingsFile).Contains("FirstRun"))
                File.Delete(SettingsFile);
        }

        internal static void SaveSettings()
        {
            string json = JsonConvert.SerializeObject(
                CurrentOptions, Newtonsoft.Json.Formatting.Indented);

            if (File.Exists(SettingsFile))
            {
                string onDisk = File.ReadAllText(SettingsFile);
                try
                {
                    if (JToken.DeepEquals(JObject.Parse(onDisk), JObject.Parse(json)))
                        return;
                }
                catch { /* unreadable file: overwrite it below */ }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
            string temporary = TemporarySibling(SettingsFile);
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                ReplaceFile(temporary, SettingsFile);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        static string TemporarySibling(string path)
        {
            return Path.Combine(Path.GetDirectoryName(path),
                Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        }

        static void ReplaceFile(string temporary, string destination)
        {
            if (File.Exists(destination)) File.Replace(temporary, destination, null);
            else File.Move(temporary, destination);
        }

        static Options DefaultOptions()
        {
            // Light modern theme and English by default; dark remains
            // selectable in Options. Every tweak flag starts off.
            return new Options
            {
                Theme = Palette.DefaultAccent,
                ThemeMode = ThemeMode.Light,
                ThemeDefaultVersion = 1,
                AppsFolder = string.Empty,
                InternalDNS = Constants.INTERNAL_DNS,
                UpdateOnLaunch = true,
                LanguageCode = LanguageCode.EN,
                BlockedExtensions = new List<string>(),
                BlockedInterpreters = new List<string>(),
                BlockedLOLBins = new List<string>(),
                BlockExtensionAction = "OpenWithNotepad"
            };
        }

        internal static void LoadSettings()
        {
            string text = File.Exists(SettingsFile)
                ? File.ReadAllText(SettingsFile) : null;

            if (text == null)
            {
                CurrentOptions = DefaultOptions();
                SaveSettings();
            }
            else
            {
                try
                {
                    CurrentOptions = JsonConvert.DeserializeObject<Options>(text)
                                     ?? DefaultOptions();
                    // Old colour-picker format: keep the settings,
                    // reset only the accent colour.
                    if (text.Contains("\"Color\":"))
                        CurrentOptions.Theme = Palette.DefaultAccent;
                }
                catch (Exception ex)
                {
                    // Never lose the user's file silently: keep a copy
                    // beside it, then start from defaults.
                    Logger.LogError("OptionsHelper.LoadSettings", ex.Message, ex.StackTrace);
                    try
                    {
                        File.Copy(SettingsFile, SettingsFile + ".corrupt-" +
                            DateTime.Now.ToString("yyyyMMdd-HHmmss"), false);
                    }
                    catch { }
                    CurrentOptions = DefaultOptions();
                    SaveSettings();
                }
            }

            if (CurrentOptions.BlockedExtensions == null)
                CurrentOptions.BlockedExtensions = new List<string>();
            if (CurrentOptions.BlockedInterpreters == null)
                CurrentOptions.BlockedInterpreters = new List<string>();
            if (CurrentOptions.BlockedLOLBins == null)
                CurrentOptions.BlockedLOLBins = new List<string>();
            if (string.IsNullOrEmpty(CurrentOptions.BlockExtensionAction))
                CurrentOptions.BlockExtensionAction = "OpenWithNotepad";

            // One-time migrations: settings written before the light
            // default carry ThemeMode=Dark as the old enum default, so
            // switch to Light once; then unify the accent colour.
            // After stamping version 2 the user's choice is respected.
            if (CurrentOptions.ThemeDefaultVersion < 2)
            {
                if (CurrentOptions.ThemeDefaultVersion < 1)
                    CurrentOptions.ThemeMode = ThemeMode.Light;
                CurrentOptions.Theme = Palette.DefaultAccent;
                CurrentOptions.ThemeDefaultVersion = 2;
                try { SaveSettings(); } catch { }
                AppLog.Info("theme", "unified Royal Blue accent migration applied");
            }

            if (CurrentOptions.Theme == Color.Empty ||
                CurrentOptions.Theme == Color.FromArgb(0, 0, 0, 0))
                CurrentOptions.Theme = Palette.DefaultAccent;

            LoadTranslation();
        }

        internal static void LoadTranslation()
        {
            // Supported UI languages: English, Vietnamese, Simplified
            // Chinese. Anything else saved/imported falls back to
            // English so old settings keep working.
            try
            {
                if (CurrentOptions.LanguageCode != LanguageCode.EN &&
                    CurrentOptions.LanguageCode != LanguageCode.VN &&
                    CurrentOptions.LanguageCode != LanguageCode.CN)
                {
                    CurrentOptions.LanguageCode = LanguageCode.EN;
                    try { SaveSettings(); } catch { }
                }

                // English is the base table; the selected language is
                // merged over it, so a missing key can never blank a
                // label.
                JObject table = JObject.Parse(Properties.Resources.EN);
                string selected = null;
                if (CurrentOptions.LanguageCode == LanguageCode.VN)
                    selected = Properties.Resources.VN;
                else if (CurrentOptions.LanguageCode == LanguageCode.CN)
                    selected = Properties.Resources.CN;
                if (selected != null)
                {
                    table.Merge(JObject.Parse(selected),
                        new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace });
                }
                TranslationList = table;
            }
            catch (Exception ex)
            {
                Logger.LogError("Options.LoadTranslation", ex.Message, ex.StackTrace);
                TranslationList = JObject.Parse(Properties.Resources.EN);
            }
        }
    }
}
