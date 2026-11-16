using System;
using System.IO;
using System.Text;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void ReliabilityTests()
        {
            Run("A newer settings schema is preserved instead of overwritten", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    string original = "{\"Version\":99,\"UnknownFutureSetting\":true}";
                    File.WriteAllText(store.FilePath, original, Encoding.UTF8);
                    AppSettings defaults = store.Load();
                    Equal(defaults.Version, AppSettings.SchemaVersion);
                    True(store.IsReadOnly); Equal(store.LastError, "SettingsVersionError");
                    False(store.Save(defaults)); Equal(File.ReadAllText(store.FilePath), original);
                });
            });
            Run("Replacing settings retains the previous valid version as a backup", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    True(store.Save(new AppSettings { DimPercent = 40 }));
                    True(store.Save(new AppSettings { DimPercent = 70 }));
                    Equal(store.Load().DimPercent, 70);
                    Equal(new SettingsStore(store.FilePath + ".bak").Load().DimPercent, 40);
                    True(store.Save(new AppSettings { DimPercent = 80 }));
                    Equal(new SettingsStore(store.FilePath + ".bak").Load().DimPercent, 70);
                });
            });
            Run("Failed settings writes report failure without leaving temporary files", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    Directory.CreateDirectory(store.FilePath);
                    False(store.Save(new AppSettings())); Equal(store.LastError, "SettingsSaveError");
                    Equal(Directory.GetFiles(Path.GetDirectoryName(store.FilePath), "*.tmp").Length, 0);
                    Directory.Delete(store.FilePath);
                    True(store.Save(new AppSettings())); Equal(store.LastError, null);
                });
            });
            Run("Saving normalizes a snapshot without changing live preferences", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    AppSettings live = new AppSettings { DimPercent = 500, Theme = "unknown" };
                    True(store.Save(live)); Equal(live.DimPercent, 500); Equal(live.Theme, "unknown");
                    Equal(store.Load().DimPercent, 90); Equal(store.Load().Theme, "system");
                });
            });
            Run("Missing settings files use defaults without a false warning", delegate
            {
                WithStore(delegate(SettingsStore store)
                { True(store.Load().Enabled); Equal(store.LastError, null); False(store.IsReadOnly); });
            });
            Run("Null or oversized JSON produces a visible read error", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    File.WriteAllText(store.FilePath, "null");
                    True(store.Load().Enabled); Equal(store.LastError, "SettingsReadError");
                    File.WriteAllText(store.FilePath, new string(' ', 1024 * 1024 + 1));
                    True(store.Load().Enabled); Equal(store.LastError, "SettingsReadError");
                });
            });
            Run("A future schema cannot be silently downgraded by normalization", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    AppSettings future = new AppSettings { Version = 99 }; future.Normalize();
                    Equal(future.Version, 99); False(store.Save(future)); False(File.Exists(store.FilePath));
                });
            });
            Run("An aborted render post allows a subsequent update to be queued", delegate
            {
                RenderWork work = new RenderWork();
                True(work.TryQueue()); False(work.TryQueue()); work.BeginUpdate();
                True(work.TryQueue()); work.BeginUpdate(); True(work.TryQueue());
            });
        }
    }
}
