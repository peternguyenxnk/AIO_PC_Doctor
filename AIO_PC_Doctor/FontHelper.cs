using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;

namespace AIO_PC_Doctor
{
    // Installed-font listing plus the system-wide UI font substitution
    // (Segoe UI replaced through the FontSubstitutes registry key).
    internal static class FontHelper
    {
        const string FontsKeyPath =
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";
        const string SubstitutesKeyPath =
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes";

        // Registry value name -> font file for the stock Segoe family.
        static readonly KeyValuePair<string, string>[] SegoeFonts =
        {
            Pair("Segoe UI (TrueType)", "segoeui.ttf"),
            Pair("Segoe UI Black (TrueType)", "seguibl.ttf"),
            Pair("Segoe UI Black Italic (TrueType)", "seguibli.ttf"),
            Pair("Segoe UI Bold (TrueType)", "segoeuib.ttf"),
            Pair("Segoe UI Bold Italic (TrueType)", "segoeuiz.ttf"),
            Pair("Segoe UI Emoji (TrueType)", "seguiemj.ttf"),
            Pair("Segoe UI Historic (TrueType)", "seguihis.ttf"),
            Pair("Segoe UI Italic (TrueType)", "segoeuii.ttf"),
            Pair("Segoe UI Light (TrueType)", "segoeuil.ttf"),
            Pair("Segoe UI Light Italic (TrueType)", "seguili.ttf"),
            Pair("Segoe UI Semibold (TrueType)", "seguisb.ttf"),
            Pair("Segoe UI Semibold Italic (TrueType)", "seguisbi.ttf"),
            Pair("Segoe UI Semilight (TrueType)", "segoeuisl.ttf"),
            Pair("Segoe UI Semilight Italic (TrueType)", "seguisli.ttf"),
            Pair("Segoe UI Symbol (TrueType)", "seguisym.ttf"),
            Pair("Segoe MDL2 Assets (TrueType)", "segmdl2.ttf"),
            Pair("Segoe Print (TrueType)", "segoepr.ttf"),
            Pair("Segoe Print Bold (TrueType)", "segoeprb.ttf"),
            Pair("Segoe Script (TrueType)", "segoesc.ttf"),
            Pair("Segoe Script Bold (TrueType)", "segoescb.ttf")
        };

        // The faces blanked out while a substitute font is active.
        static readonly string[] BlankedFaces =
        {
            "Segoe UI (TrueType)", "Segoe UI Bold (TrueType)",
            "Segoe UI Bold Italic (TrueType)", "Segoe UI Italic (TrueType)",
            "Segoe UI Light (TrueType)", "Segoe UI Semibold (TrueType)",
            "Segoe UI Symbol (TrueType)"
        };

        static KeyValuePair<string, string> Pair(string name, string file)
        {
            return new KeyValuePair<string, string>(name, file);
        }

        internal static string[] GetAvailableFonts()
        {
            using (InstalledFontCollection collection = new InstalledFontCollection())
            {
                FontFamily[] families = collection.Families;
                try
                {
                    string[] names = new string[families.Length];
                    for (int i = 0; i < families.Length; i++) names[i] = families[i].Name;
                    return names;
                }
                finally
                {
                    foreach (FontFamily family in families)
                        if (family != null) family.Dispose();
                }
            }
        }

        internal static void ChangeGlobalFont(string fontName)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(FontsKeyPath, true))
                {
                    if (key == null) return;
                    foreach (string face in BlankedFaces) key.SetValue(face, string.Empty);
                }
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(SubstitutesKeyPath, true))
                {
                    if (key != null) key.SetValue("Segoe UI", fontName);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("FontHelper.ChangeGlobalFont", ex.Message, ex.StackTrace);
            }
        }

        internal static string GetCurrentGlobalFont()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(SubstitutesKeyPath, false))
                {
                    return key == null
                        ? string.Empty
                        : key.GetValue("Segoe UI", string.Empty) as string ?? string.Empty;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("FontHelper.GetCurrentGlobalFont", ex.Message, ex.StackTrace);
                return string.Empty;
            }
        }

        internal static void RestoreDefaultGlobalFont()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(FontsKeyPath, true))
                {
                    if (key != null)
                        foreach (KeyValuePair<string, string> font in SegoeFonts)
                            key.SetValue(font.Key, font.Value);
                }
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(SubstitutesKeyPath, true))
                {
                    if (key != null) key.DeleteValue("Segoe UI", false);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("FontHelper.RestoreDefaultGlobalFont", ex.Message, ex.StackTrace);
            }
        }
    }
}
