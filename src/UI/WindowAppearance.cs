using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Documents;
using System.Windows.Markup;
using Microsoft.Win32;

namespace FocusVeil
{
    internal static class WindowAppearance
    {
        internal const string FontStack = "Segoe UI Variable Text, Segoe UI Variable, Segoe UI, " +
            "Microsoft YaHei UI, Microsoft YaHei, Roboto, Helvetica Neue, Arial, system-ui, sans-serif";

        internal static bool SystemUsesDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                { return key != null && object.Equals(key.GetValue("AppsUseLightTheme", 1), 0); }
            }
            catch (System.Security.SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (System.IO.IOException) { return false; }
        }
        internal static void Apply(FrameworkElement view, Window window, bool dark)
        {
            foreach (var entry in ThemePalette.Colors(dark))
            {
                SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(entry.Value));
                brush.Freeze(); view.Resources[entry.Key] = brush;
            }
            window.Background = (Brush)view.Resources["AppBackground"];
            window.Foreground = (Brush)view.Resources["PrimaryText"];
        }
        internal static void ApplyTypography(FrameworkElement view, string language)
        {
            view.Language = XmlLanguage.GetLanguage(TextCatalog.NormalizeLanguage(language));
            TextElement.SetFontFamily(view, new FontFamily(FontStack));
        }

        internal static string SelectInstalledTypographyFamily(IEnumerable<string> installedFamilyNames)
        {
            string[] preferred = { "Segoe UI Variable Text", "Segoe UI Variable", "Segoe UI", "Microsoft YaHei UI", "Microsoft YaHei", "Roboto", "Helvetica Neue", "Arial" };
            foreach (string candidate in preferred)
                foreach (string installed in installedFamilyNames)
                    if (string.Equals(candidate, installed, StringComparison.OrdinalIgnoreCase)) return installed;
            return SystemFonts.MessageFontFamily.Source;
        }
    }
}
