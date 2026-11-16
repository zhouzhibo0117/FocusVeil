using System;
using System.IO;
using System.Text;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void SettingsTests()
        {
            Run("Settings clamp unsupported intensity values", delegate
            {
                AppSettings settings = new AppSettings { DimPercent = 300 }; settings.Normalize(); Equal(settings.DimPercent, 90);
                settings.DimPercent = -1; settings.Normalize(); Equal(settings.DimPercent, 10);
            });
            Run("Settings survive atomic replacement and preserve Unicode paths", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    True(store.Save(new AppSettings { DimPercent = 73, Enabled = false, DimAllMonitors = false, HighlightAllAppWindows = true }));
                    AppSettings loaded = store.Load(); Equal(loaded.DimPercent, 73); False(loaded.Enabled); False(loaded.DimAllMonitors);
                    True(loaded.HighlightAllAppWindows);
                    loaded.DimPercent = 29; True(store.Save(loaded)); Equal(store.Load().DimPercent, 29);
                    Equal(Directory.GetFiles(Path.GetDirectoryName(store.FilePath), "*.tmp").Length, 0);
                });
            });
            Run("Older partial settings retain sensible defaults", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    File.WriteAllText(store.FilePath, "{\"DimPercent\":42}");
                    AppSettings loaded = store.Load(); Equal(loaded.DimPercent, 42);
                    True(loaded.Enabled && loaded.DimAllMonitors && loaded.PauseInFullscreen && loaded.KeepTaskbarClear && loaded.SmoothTransitions);
                    False(loaded.HighlightAllAppWindows);
                });
            });
            Run("Corrupt settings fall back with a visible diagnostic", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    File.WriteAllText(store.FilePath, "{bad");
                    Equal(store.Load().DimPercent, 55); True(!string.IsNullOrEmpty(store.LastError));
                });
            });
        }
    }
}
