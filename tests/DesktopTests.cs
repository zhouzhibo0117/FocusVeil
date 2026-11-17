#if DESKTOP_TESTS
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Xml;
using System.Text.RegularExpressions;
using System.Reflection;
using Point = System.Drawing.Point;
#if DESKTOP_TESTS
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
#endif

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void DesktopTests()
        {
            Run("Renderer failure disables the enable control and keeps an accurate status", delegate
            {
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { });
                model.SetRendererFailed();
                False(model.RendererAvailable); False(model.Enabled);
                model.Enabled = true; False(model.Enabled);
                model.IsEnglish = true; Equal(model.Status, "Dimming stopped");
            });
            Run("Recovering a save error cannot clear a renderer failure notice", delegate
            {
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { });
                model.ShowNotice("RendererError"); model.ShowNotice("SettingsSaveError");
                Equal(model.Notice, TextCatalog.Get("zh-CN", "RendererError"));
                model.ClearNotice("SettingsSaveError");
                Equal(model.Notice, TextCatalog.Get("zh-CN", "RendererError"));
                model.ClearNotice("RendererError"); Equal(model.Notice, "");
            });
            Run("Save status reflects failures and translates when the language changes", delegate
            {
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { });
                model.SetSaveState("SaveFailed"); Equal(model.SaveStatus, "保存失败");
                model.IsEnglish = true; Equal(model.SaveStatus, "Save failed");
                model.SetSaveState("SaveSaved"); Equal(model.SaveStatus, "Saved");
            });
            Run("Native overlay leaves the foreground hole clear, dims outside it, and updates the hole", CheckNativeOverlay);
            Run("Window application IDs keep shared-process web apps separate without changing the browser identity", CheckWindowApplicationIds);
            Run("Native feather overlays are click-through and reuse cached surfaces while moving", CheckNativeFeather);
            Run("Native feather components reuse separate surfaces when one of two windows moves", delegate
            {
                using (FeatherLayer layer = new FeatherLayer(new Rectangle(20, 20, 700, 300)))
                {
                    layer.SetGeometry(new[] { new Rectangle(50, 50, 180, 150), new Rectangle(420, 50, 180, 150) }, new Rectangle[0], 12);
                    layer.SetAlpha(140); Equal(layer.SurfaceBuildCount, 2);
                    layer.SetGeometry(new[] { new Rectangle(70, 70, 180, 150), new Rectangle(420, 50, 180, 150) }, new Rectangle[0], 12);
                    layer.SetAlpha(140); Equal(layer.SurfaceBuildCount, 2);
                    layer.SetGeometry(new Rectangle[0], new Rectangle[0], 12);
                    foreach (IntPtr handle in layer.Handles) False(NativeMethods.IsWindowVisible(handle));
                }
            });
            Run("App rule editing persists choices and translates without changing rule values", delegate
            {
                int changes = 0; AppSettings settings = new AppSettings();
                SettingsViewModel model = new SettingsViewModel(settings, delegate { changes++; });
                ApplicationIdentity editor = App(11, @"C:\Apps\Editor.exe");
                model.SetAvailableApplications(new[] { new ApplicationChoice(editor) }); True(model.CanAddApplication);
                model.AddSelectedApplication(); Equal(model.ApplicationRules.Count, 1); False(model.CanAddApplication); False(model.RulesEmpty);
                False(model.AddApplicationRule(editor));
                model.ApplicationRules[0].Mode = ApplicationRuleMode.Highlight; Equal(settings.ApplicationRules[0].Mode, ApplicationRuleMode.Highlight);
                model.SetPage(3); model.IsEnglish = true; Equal(model.PageTitle, "App rules");
                Equal(model.ApplicationRules[0].Mode, ApplicationRuleMode.Highlight); Equal(model.ApplicationRules[0].Options[3].Label, "Always clear");
                model.EdgeSoftness = 0; Equal(model.EdgeSoftnessLabel, "Off");
                model.RemoveApplicationRule(model.ApplicationRules[0]); True(model.RulesEmpty); True(model.CanAddApplication);
                Equal(settings.ApplicationRules.Count, 0); True(changes >= 5);
            });
            Run("View model keeps radio choices and preview synchronized", delegate
            {
                int changes = 0;
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { changes++; });
                model.OnlyCurrentMonitor = true; False(model.DimAllMonitors);
                model.DimAllMonitors = true; False(model.OnlyCurrentMonitor);
                model.DimPercent = 200; Equal(model.DimPercent, 90); Equal(model.PreviewOpacity, 0.9);
                model.Enabled = false; Equal(model.PreviewOpacity, 0.0); Equal(changes, 4);
            });
            Run("Highlight mode choices update the same setting and preview", delegate
            {
                int changes = 0;
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { changes++; });
                True(model.OnlyActiveWindow);
                model.HighlightAllAppWindows = true; False(model.OnlyActiveWindow); Equal(model.RelatedWindowPreviewZIndex, 2);
                model.OnlyActiveWindow = true; False(model.HighlightAllAppWindows); Equal(model.RelatedWindowPreviewZIndex, 0);
                Equal(changes, 2);
            });
            Run("Language changes also translate status, notices and the current page", delegate
            {
                SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { });
                model.SetStatus("StatusActive"); model.SetPage(2); model.ShowNotice("SettingsSaveError");
                model.SetHotkeyConflicts(new[] { "Ctrl+Alt+D" }); model.IsEnglish = true;
                Equal(model.Status, "Active"); Equal(model.PageTitle, "Shortcuts");
                True(model.Notice.StartsWith("Settings could not")); True(model.HotkeyNotice.StartsWith("Shortcuts unavailable"));
                True(model.IsEnglish); False(model.IsChinese);
                model.IsChinese = true; Equal(model.Status, "运行中"); Equal(model.PageTitle, "快捷键");
            });
            Run("Theme choices follow system changes and preserve the selected page", delegate
            {
                int changes = 0; SettingsViewModel model = new SettingsViewModel(new AppSettings(), delegate { changes++; });
                model.SetPage(1); model.SetSystemAppearance(true); True(model.IsDarkAppearance); Equal(changes, 0);
                model.IsLightTheme = true; False(model.IsDarkAppearance); model.SetSystemAppearance(true); False(model.IsDarkAppearance);
                model.IsDarkTheme = true; model.SetSystemAppearance(false); True(model.IsDarkAppearance);
                model.IsSystemTheme = true; False(model.IsDarkAppearance); Equal(changes, 3); Equal(model.PageTitle, "偏好设置");
            });
            Run("Typography follows the installed Windows sans-serif font stack", delegate
            {
                string[] installed = { "DengXian", "Microsoft YaHei UI", "Segoe UI", "Segoe UI Variable", "Segoe UI Variable Text", "Noto Sans SC" };
                Equal(WindowAppearance.SelectInstalledTypographyFamily(installed), "Segoe UI Variable Text");
                Equal(WindowAppearance.SelectInstalledTypographyFamily(new[] { "DengXian", "Microsoft YaHei UI", "Segoe UI" }), "Segoe UI");
                Equal(WindowAppearance.SelectInstalledTypographyFamily(new[] { "DengXian" }), System.Windows.SystemFonts.MessageFontFamily.Source);
                True(WindowAppearance.FontStack.IndexOf("Segoe UI Variable Text, Segoe UI Variable, Segoe UI, Microsoft YaHei UI", StringComparison.Ordinal) >= 0);
            });
            Run("The native outline reader preserves app-defined rounded window regions", CheckNativeOutline);
            Run("The actual embedded WPF view loads and creates its controls", delegate
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FocusVeil.MainView.xaml"))
                {
                    FrameworkElement view = (FrameworkElement)XamlReader.Load(stream);
                    True(view.FindName("FocusPage") is StackPanel);
                    True(view.FindName("SettingsPage") is StackPanel);
                    True(view.FindName("ShortcutsPage") is StackPanel);
                    True(view.FindName("RulesPage") is StackPanel);
                    True(view.FindName("QuitButton") is Button);
                    True(view.FindName("ThemeButton") is Button);
                    view.DataContext = new SettingsViewModel(new AppSettings(), delegate { });
                    SettingsViewModel model = (SettingsViewModel)view.DataContext;
                    model.AddApplicationRule(App(11, @"C:\Apps\Editor.exe"));
                    model.ApplicationRules[0].Mode = ApplicationRuleMode.AllWindows;
                    foreach (bool english in new[] { false, true })
                    {
                        model.IsEnglish = english; if (!english) model.IsChinese = true;
                        WindowAppearance.ApplyTypography(view, model.Language);
                        Equal(System.Windows.Documents.TextElement.GetFontFamily(view).Source, WindowAppearance.FontStack);
                        foreach (bool dark in new[] { false, true })
                        foreach (int width in new[] { 780, 1120 })
                        foreach (int height in new[] { 560, 810 })
                        foreach (string page in new[] { "FocusPage", "SettingsPage", "ShortcutsPage", "RulesPage" })
                        {
                            foreach (var paint in ThemePalette.Colors(dark)) view.Resources[paint.Key] = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(paint.Value));
                            foreach (string name in new[] { "FocusPage", "SettingsPage", "ShortcutsPage", "RulesPage" })
                                ((StackPanel)view.FindName(name)).Visibility = name == page ? Visibility.Visible : Visibility.Collapsed;
                            view.Measure(new System.Windows.Size(width, height));
                            view.Arrange(new System.Windows.Rect(0, 0, width, height)); view.UpdateLayout();
                            Equal(((System.Windows.Media.SolidColorBrush)System.Windows.Documents.TextElement.GetForeground(view)).Color,
                                ((System.Windows.Media.SolidColorBrush)view.Resources["PrimaryText"]).Color);
                        }
                        Equal(model.ApplicationRules[0].Mode, ApplicationRuleMode.AllWindows);
                    }
                    True(((RadioButton)view.FindName("SingleWindowOption")).IsChecked == true);
                    ((RadioButton)view.FindName("WholeAppOption")).IsChecked = true;
                    True(model.HighlightAllAppWindows);
                    ((RadioButton)view.FindName("DarkThemeOption")).IsChecked = true; True(model.IsDarkTheme);
                    ((RadioButton)view.FindName("LightThemeOption")).IsChecked = true; True(model.IsLightTheme);
                }
            });
        }
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] private static extern bool PtInRegion(IntPtr region, int x, int y);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern int GetWindowRgn(IntPtr window, IntPtr region);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct WindowPropertyKey { internal Guid Format; internal uint Id; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct WindowPropertyValue
        {
            internal ushort Type, Reserved1, Reserved2, Reserved3;
            internal IntPtr Pointer, Padding;
        }
        [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        [System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
        private interface IWindowPropertyStore
        {
            [System.Runtime.InteropServices.PreserveSig] int GetCount(out uint count);
            [System.Runtime.InteropServices.PreserveSig] int GetAt(uint index, out WindowPropertyKey key);
            [System.Runtime.InteropServices.PreserveSig] int GetValue(ref WindowPropertyKey key, out WindowPropertyValue value);
            [System.Runtime.InteropServices.PreserveSig] int SetValue(ref WindowPropertyKey key, ref WindowPropertyValue value);
            [System.Runtime.InteropServices.PreserveSig] int Commit();
        }
        [System.Runtime.InteropServices.DllImport("shell32.dll")]
        private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid iid, out IWindowPropertyStore store);

        private static void SetWindowApplicationId(IntPtr window, string appId)
        {
            IWindowPropertyStore store;
            Guid iid = typeof(IWindowPropertyStore).GUID;
            Equal(SHGetPropertyStoreForWindow(window, ref iid, out store), 0);
            IntPtr text = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUni(appId);
            try
            {
                WindowPropertyKey key = new WindowPropertyKey { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
                WindowPropertyValue value = new WindowPropertyValue { Type = 31, Pointer = text };
                Equal(store.SetValue(ref key, ref value), 0);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FreeCoTaskMem(text);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(store);
            }
        }

        private static void CheckWindowApplicationIds()
        {
            using (System.Windows.Forms.Form browser = new System.Windows.Forms.Form())
            using (System.Windows.Forms.Form first = new System.Windows.Forms.Form())
            using (System.Windows.Forms.Form second = new System.Windows.Forms.Form())
            using (System.Windows.Forms.Form sibling = new System.Windows.Forms.Form())
            {
                SetWindowApplicationId(first.Handle, "FocusVeil.Tests.WebApp.First");
                SetWindowApplicationId(second.Handle, "FocusVeil.Tests.WebApp.Second");
                SetWindowApplicationId(sibling.Handle, "FocusVeil.Tests.WebApp.First");
                ApplicationIdentityReader reader = new ApplicationIdentityReader();
                ApplicationIdentity browserIdentity = reader.ForWindow(browser.Handle);
                ApplicationIdentity firstIdentity = reader.ForWindow(first.Handle);
                ApplicationIdentity secondIdentity = reader.ForWindow(second.Handle);
                Equal(firstIdentity.AppUserModelId, "FocusVeil.Tests.WebApp.First");
                Equal(secondIdentity.AppUserModelId, "FocusVeil.Tests.WebApp.Second");
                Equal(browserIdentity.ProcessId, firstIdentity.ProcessId);
                False(firstIdentity.Matches(browserIdentity)); False(firstIdentity.Matches(secondIdentity));
                True(firstIdentity.Matches(reader.ForWindow(sibling.Handle)));
                Equal(reader.ForWindow(browser.Handle).AppUserModelId, browserIdentity.AppUserModelId);
            }
        }

        private static void CheckNativeOverlay()
        {
            Rectangle screen = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            MonitorArea monitor = new MonitorArea("test", new Rectangle(screen.Left + 20, screen.Top + 20, 240, 160));
            Rectangle active = new Rectangle(monitor.Bounds.Left + 60, monitor.Bounds.Top + 40, 80, 80);
            MonitorPlan plan = FocusRules.PlanWindows(new List<MonitorArea> { monitor }, active,
                new List<HighlightWindow> { new HighlightWindow(monitor.Bounds, false), new HighlightWindow(active, true) },
                new AppSettings(), true)[0];
            IntPtr previousForeground = NativeMethods.GetForegroundWindow();
            IntPtr region = CreateRectRgn(0, 0, 0, 0);
            True(region != IntPtr.Zero);
            try
            {
                using (OverlayWindow overlay = new OverlayWindow(monitor))
                {
                    overlay.Apply(plan, 55, false, 0);
                    True(GetWindowRgn(overlay.Handle, region) != 0);
                    False(PtInRegion(region, 100, 80));
                    True(PtInRegion(region, 10, 10));
                    Equal(NativeMethods.GetForegroundWindow(), previousForeground);
                    uint key, flags; byte alpha;
                    True(NativeMethods.GetLayeredWindowAttributes(overlay.Handle, out key, out alpha, out flags));
                    Equal((int)alpha, 140);
                    True((flags & 2) != 0);
                    plan.Cutouts.Clear();
                    plan.Cutouts.Add(new Rectangle(10, 10, 30, 30));
                    overlay.Apply(plan, 55, false, 200);
                    True(GetWindowRgn(overlay.Handle, region) != 0);
                    True(PtInRegion(region, 100, 80));
                    False(PtInRegion(region, 20, 20));
                    MonitorPlan rounded = FocusRules.PlanWindows(new List<MonitorArea> { monitor }, active, null,
                        new AppSettings(), true, new WindowOutline(12))[0];
                    overlay.Apply(rounded, 55, false, 400);
                    True(GetWindowRgn(overlay.Handle, region) != 0);
                    True(PtInRegion(region, 61, 41));
                    False(PtInRegion(region, 100, 40));
                    False(PtInRegion(region, 100, 80));
                    True(PtInRegion(region, 20, 20));
                    overlay.HideImmediately();
                }
            }
            finally { DeleteObject(region); }
        }

        private static void CheckNativeFeather()
        {
            Rectangle screen = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            MonitorArea monitor = new MonitorArea("feather", new Rectangle(screen.Left + 20, screen.Top + 20, 300, 220));
            Rectangle active = new Rectangle(monitor.Bounds.Left + 60, monitor.Bounds.Top + 40, 100, 100);
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            using (OverlayWindow overlay = new OverlayWindow(monitor))
            {
                MonitorPlan plan = FocusRules.PlanWindows(new List<MonitorArea> { monitor }, active, null, new AppSettings(), true, new WindowOutline(8))[0];
                overlay.Apply(plan, 55, false, 0, true, 12);
                IntPtr edge = IntPtr.Zero; foreach (IntPtr handle in overlay.EdgeHandles) edge = handle;
                Equal(overlay.EdgeSurfaceBuildCount, 1); True(NativeMethods.IsWindowVisible(edge));
                long style = NativeMethods.ExtendedStyle(edge);
                True((style & NativeMethods.WS_EX_TRANSPARENT) != 0 && (style & NativeMethods.WS_EX_NOACTIVATE) != 0);
                active.Offset(20, 10);
                plan = FocusRules.PlanWindows(new List<MonitorArea> { monitor }, active, null, new AppSettings(), true, new WindowOutline(8))[0];
                overlay.Apply(plan, 55, false, 100, false, 12);
                Equal(overlay.EdgeSurfaceBuildCount, 1); Equal(NativeMethods.GetForegroundWindow(), foreground);
                overlay.Apply(plan, 60, true, 200, false, 12); overlay.Animate(true, 400);
                overlay.Apply(plan, 55, false, 500, false, 0); False(NativeMethods.IsWindowVisible(edge));
                overlay.HideImmediately(); False(NativeMethods.IsWindowVisible(overlay.Handle));
            }
        }
        private static void CheckNativeOutline()
        {
            using (System.Windows.Forms.Form form = new System.Windows.Forms.Form())
            using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                form.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
                form.StartPosition = System.Windows.Forms.FormStartPosition.Manual; form.Bounds = new Rectangle(40, 40, 160, 120);
                path.AddArc(0, 0, 32, 32, 180, 90); path.AddArc(128, 0, 32, 32, 270, 90);
                path.AddArc(128, 88, 32, 32, 0, 90); path.AddArc(0, 88, 32, 32, 90, 90); path.CloseFigure();
                using (Region region = new Region(path))
                {
                    form.Region = region;
                    WindowOutline outline = NativeMethods.ReadOutline(form.Handle, form.Bounds, form.Bounds);
                    True(outline != null); List<Rectangle> areas = outline.Areas(form.Bounds);
                    False(Contains(areas, 40, 40)); False(Contains(areas, 199, 159));
                    True(Contains(areas, 120, 40)); True(Contains(areas, 120, 100));
                    form.Region = null;
                }
            }
        }
    }
}
#endif
