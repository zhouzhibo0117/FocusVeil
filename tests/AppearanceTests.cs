using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void AppearanceTests()
        {
            Run("Every text entry is available in Chinese and English", delegate
            {
                foreach (string key in TextCatalog.Keys)
                {
                    True(!string.IsNullOrWhiteSpace(TextCatalog.Get("zh-CN", key)));
                    True(!string.IsNullOrWhiteSpace(TextCatalog.Get("en-US", key)));
                }
                Equal(TextCatalog.Format("en-US", "MonitorCount", 2), "Connected displays: 2");
                Equal(TextCatalog.Format("zh-CN", "Version", "1.1.0"), "版本 1.1.0");
            });
            Run("Language switching refreshes indexer bindings immediately", delegate
            {
                UiText text = new UiText("zh-CN"); string notified = "";
                text.PropertyChanged += delegate(object sender, System.ComponentModel.PropertyChangedEventArgs eventArgs) { notified = eventArgs.PropertyName; };
                Equal(text["NavFocus"], "专注"); text.SetLanguage("en-US");
                Equal(text["NavFocus"], "Focus"); Equal(notified, "Item[]");
            });
            Run("Language preference persists and old settings default to Chinese", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    True(store.Save(new AppSettings { Language = "en-US", DimPercent = 63, HighlightAllAppWindows = true }));
                    AppSettings loaded = store.Load(); Equal(loaded.Language, "en-US"); Equal(loaded.DimPercent, 63); True(loaded.HighlightAllAppWindows);
                    File.WriteAllText(store.FilePath, "{\"DimPercent\":42}"); Equal(store.Load().Language, "zh-CN");
                });
            });
            Run("Unknown language settings normalize safely", delegate
            {
                foreach (string language in new[] { "EN", "en-us", "en-US" }) Equal(TextCatalog.NormalizeLanguage(language), "en-US");
                foreach (string language in new[] { "zh", "zh-CN", "fr", "", null }) Equal(TextCatalog.NormalizeLanguage(language), "zh-CN");
            });
            Run("Theme choices normalize and resolve independently of system appearance", delegate
            {
                Equal(ThemePalette.Normalize("DARK"), "dark"); Equal(ThemePalette.Normalize("LIGHT"), "light");
                Equal(ThemePalette.Normalize(null), "system"); Equal(ThemePalette.Normalize("unknown"), "system");
                True(ThemePalette.IsDark("system", true)); False(ThemePalette.IsDark("system", false));
                False(ThemePalette.IsDark("light", true)); True(ThemePalette.IsDark("dark", false));
            });
            Run("Theme and language persist without resetting focus preferences", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    True(store.Save(new AppSettings { Theme = "dark", Language = "en-US", DimPercent = 77, HighlightAllAppWindows = true }));
                    AppSettings loaded = store.Load(); Equal(loaded.Theme, "dark"); Equal(loaded.Language, "en-US"); Equal(loaded.DimPercent, 77); True(loaded.HighlightAllAppWindows);
                    File.WriteAllText(store.FilePath, "{\"DimPercent\":42}"); Equal(store.Load().Theme, "system");
                });
            });
            Run("Both palettes cover every view paint and keep text legible", delegate
            {
                Dictionary<string, string> light = ThemePalette.Colors(false), dark = ThemePalette.Colors(true);
                foreach (string key in light.Keys) True(dark.ContainsKey(key)); Equal(light.Count, dark.Count);
                foreach (Dictionary<string, string> palette in new[] { light, dark })
                {
                    True(Contrast(palette["PrimaryText"], palette["Surface"]) >= 7);
                    True(Contrast(palette["SecondaryText"], palette["Surface"]) >= 4.5);
                    True(Contrast(palette["Muted"], palette["Surface"]) >= 4.5);
                    foreach (string color in palette.Values) True(Regex.IsMatch(color, "^#[0-9A-F]{6}$"));
                }
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FocusVeil.MainView.xaml"))
                using (StreamReader reader = new StreamReader(stream))
                    foreach (Match match in Regex.Matches(reader.ReadToEnd(), @"DynamicResource (\w+)")) True(dark.ContainsKey(match.Groups[1].Value));
            });
            Run("The shipped view has translations and all three page controls", CheckViewStructure);
        }
    }
}
