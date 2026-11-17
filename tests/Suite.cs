using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static int passed;
        private static int failed;
        private static readonly MonitorArea Left = new MonitorArea("left", new Rectangle(-1920, 0, 1920, 1080));
        private static readonly MonitorArea Primary = new MonitorArea("main", new Rectangle(0, 0, 2560, 1440));

        [STAThread]
        private static void Main(string[] args)
        {
#if DESKTOP_TESTS
            NativeMethods.EnableDpiAwareness();
            Console.WriteLine("Windows desktop tests ({0}-bit process)", IntPtr.Size * 8);
#endif
            FocusTests();
            GeometryTests();
            SettingsTests();
            AppearanceTests();
            ReliabilityTests();
            ApplicationRuleTests();
            FeatherTests();
#if DESKTOP_TESTS
            DesktopTests();
#endif
            Console.WriteLine("\n{0} passed; {1} failed.", passed, failed);
            Environment.ExitCode = failed == 0 ? 0 : 1;
        }

        private static ApplicationIdentity App(uint process, string path) { return new ApplicationIdentity { ProcessId = process, ExecutablePath = path }; }
        private static bool ClearAt(MonitorPlan plan, int x, int y)
        { foreach (Rectangle cutout in plan.Cutouts) if (cutout.Contains(x, y)) return true; return false; }
        private static bool Contains(IList<Rectangle> areas, int x, int y)
        { foreach (Rectangle area in areas) if (area.Contains(x, y)) return true; return false; }
        private static double Luminance(string hex)
        {
            int rgb = Convert.ToInt32(hex.Substring(1), 16); double result = 0;
            for (int channel = 0; channel < 3; channel++)
            {
                double value = ((rgb >> (16 - channel * 8)) & 255) / 255.0;
                value = value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
                result += value * (channel == 0 ? 0.2126 : channel == 1 ? 0.7152 : 0.0722);
            }
            return result;
        }
        private static double Contrast(string first, string second)
        { double a = Luminance(first), b = Luminance(second); return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05); }
        private static void CheckViewStructure()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FocusVeil.MainView.xaml"))
            {
                True(stream != null); XmlDocument document = new XmlDocument(); document.Load(stream);
                XmlNamespaceManager names = new XmlNamespaceManager(document.NameTable);
                names.AddNamespace("w", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
                names.AddNamespace("x", "http://schemas.microsoft.com/winfx/2006/xaml");
                foreach (string name in new[] { "FocusPage", "SettingsPage", "ShortcutsPage", "RulesPage", "FocusTab", "SettingsTab", "ShortcutsTab", "RulesTab", "CloseButton", "MinimizeButton", "MaximizeButton", "QuitButton", "ContentScroll", "AppRulesList", "RunningAppsChoice", "EdgeSoftnessSlider" })
                    True(document.SelectSingleNode("//*[@x:Name='" + name + "']", names) != null);
                foreach (Match match in Regex.Matches(document.OuterXml, @"Text\[(\w+)\]"))
                {
                    True(!string.IsNullOrWhiteSpace(TextCatalog.Get("zh-CN", match.Groups[1].Value)));
                    True(!string.IsNullOrWhiteSpace(TextCatalog.Get("en-US", match.Groups[1].Value)));
                }
            }
        }
        private static long Area(IList<Rectangle> rectangles)
        { long total = 0; foreach (Rectangle rectangle in rectangles) total += (long)rectangle.Width * rectangle.Height; return total; }
        private static List<MonitorArea> Monitors() { return new List<MonitorArea> { Left, Primary }; }
        private static List<MonitorPlan> Plan(Rectangle active, AppSettings settings)
        { return FocusRules.Plan(Monitors(), active, null, settings, true); }
        private static void WithStore(Action<SettingsStore> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "FocusVeil-tests-" + Guid.NewGuid().ToString("N"), "设置");
            Directory.CreateDirectory(directory);
            try { action(new SettingsStore(Path.Combine(directory, "settings.json"))); }
            finally { Directory.Delete(Path.GetDirectoryName(directory), true); }
        }
        private static void Run(string name, Action test)
        {
            try { test(); passed++; Console.WriteLine("PASS " + name); }
            catch (Exception error) { failed++; Console.WriteLine("FAIL " + name + "\n" + error); }
        }
        private static void True(bool value) { if (!value) throw new Exception("Expected true."); }
        private static void False(bool value) { if (value) throw new Exception("Expected false."); }
        private static void Equal<T>(T actual, T expected)
        { if (!object.Equals(actual, expected)) throw new Exception("Expected " + expected + "; got " + actual); }
    }
}
