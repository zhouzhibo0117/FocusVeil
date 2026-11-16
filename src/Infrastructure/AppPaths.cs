using System;
using System.IO;

namespace FocusVeil
{
    internal static class AppPaths
    {
        internal static string DataDirectory
        { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FocusVeil"); } }
        internal static string SettingsFile { get { return Path.Combine(DataDirectory, "settings.json"); } }
    }
}
