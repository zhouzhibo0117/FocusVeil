using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void GeometryTests()
        {
            Run("Frame compensation follows current geometry without waiting for DWM", delegate
            {
                WindowFrame frame = new WindowFrame(new Rectangle(92, 100, 816, 608), new Rectangle(100, 100, 800, 600), 96);
                Equal(frame.VisibleBounds(new Rectangle(792, 430, 816, 608), 96), new Rectangle(800, 430, 800, 600));
                Equal(frame.VisibleBounds(new Rectangle(-1508, -700, 1016, 808), 96), new Rectangle(-1500, -700, 1000, 800));
            });
            Run("Border compensation scales with the destination monitor DPI", delegate
            {
                WindowFrame frame = new WindowFrame(new Rectangle(92, 100, 816, 608), new Rectangle(100, 100, 800, 600), 96);
                Equal(frame.VisibleBounds(new Rectangle(88, 100, 1224, 912), 144), new Rectangle(100, 100, 1200, 900));
                Equal(frame.VisibleBounds(new Rectangle(92, 100, 816, 608), 0), new Rectangle(100, 100, 800, 600));
            });
            Run("A delayed DWM position cannot be learned as a large window border", delegate
            {
                WindowFrame frame = new WindowFrame(new Rectangle(500, 200, 816, 608), new Rectangle(100, 100, 800, 600), 96);
                Equal(frame.VisibleBounds(new Rectangle(900, 500, 816, 608), 96), new Rectangle(908, 500, 800, 600));
            });
            Run("Borderless and tiny windows never produce negative clear regions", delegate
            {
                WindowFrame borderless = new WindowFrame(new Rectangle(0, 0, 200, 100), new Rectangle(0, 0, 200, 100), 96);
                Equal(borderless.VisibleBounds(new Rectangle(100, 200, 300, 200), 192), new Rectangle(100, 200, 300, 200));
                WindowFrame framed = new WindowFrame(new Rectangle(0, 0, 200, 100), new Rectangle(8, 0, 184, 92), 96);
                Equal(framed.VisibleBounds(new Rectangle(10, 20, 5, 5), 96), new Rectangle(10, 20, 5, 5));
            });
            Run("Ten thousand motion events coalesce without a render backlog", delegate
            {
                RenderWork work = new RenderWork(); int posted = 0;
                for (int i = 0; i < 10000; i++) if (work.TryQueue()) posted++;
                Equal(posted, 1); work.BeginUpdate(); True(work.TryQueue()); False(work.TryQueue());
                work.BeginUpdate(); True(work.TryQueue());
            });
            Run("Rapid geometry updates clear only the latest foreground position", delegate
            {
                foreach (bool allApp in new[] { false, true })
                {
                    AppSettings settings = new AppSettings { HighlightAllAppWindows = allApp };
                    HighlightWindow active = new HighlightWindow(new Rectangle(100, 100, 300, 300), true);
                    HighlightWindow related = new HighlightWindow(new Rectangle(1800, 200, 300, 300), allApp);
                    List<HighlightWindow> cached = new List<HighlightWindow> { active, related };
                    for (int x = 700; x <= 1400; x += 100)
                    {
                        active.Bounds = new Rectangle(x, 100, 300, 300);
                        MonitorPlan plan = FocusRules.PlanWindows(Monitors(), active.Bounds, cached, settings, true)[1];
                        True(ClearAt(plan, x + 50, 150)); False(ClearAt(plan, 150, 150));
                        Equal(ClearAt(plan, 1850, 250), allApp);
                    }
                }
            });
            Run("Render settings are isolated snapshots of interface settings", delegate
            {
                AppSettings settings = new AppSettings { DimPercent = 55, Language = "en-US" };
                AppSettings copy = settings.Copy(); settings.DimPercent = 80; settings.Language = "zh-CN";
                Equal(copy.DimPercent, 55); Equal(copy.Language, "en-US");
                copy.Enabled = false; True(settings.Enabled);
            });
            Run("Tray overflow, quick settings and task previews are shell surfaces", delegate
            {
                foreach (string name in new[] { "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "ControlCenterWindow", "TaskListThumbnailWnd", "TaskListOverlayWnd" })
                { True(ShellSurfaces.IsFlyout(name, null)); False(WindowHighlighting.IsApplicationWindow(name, false, false)); }
                False(ShellSurfaces.IsFlyout("Shell_TrayWnd", @"C:\Windows\explorer.exe"));
            });
            Run("Taskbar hover surfaces do not trigger a shell flyout redraw", delegate
            {
                True(ShellSurfaces.IsTaskbarHoverSurface("tooltips_class32", "Shell_TrayWnd", 180, 48, true));
                True(ShellSurfaces.IsTaskbarHoverSurface("tooltips_class32", "NotifyIconOverflowWindow", 180, 48, true));
                False(ShellSurfaces.IsTaskbarHoverSurface("tooltips_class32", "CabinetWClass", 180, 48, true));
                True(ShellSurfaces.IsTaskbarHoverSurface("Xaml_WindowedPopupClass", "Shell_TrayWnd", 220, 64, true));
                True(ShellSurfaces.IsTaskbarHoverSurface("Windows.UI.Core.CoreWindow", "Shell_TrayWnd", 220, 64, true));
                True(ShellSurfaces.IsTaskbarHoverSurface("TopLevelWindowForOverflowXamlIsland", "Shell_TrayWnd", 400, 180, true));
                False(ShellSurfaces.IsTaskbarHoverSurface("Xaml_WindowedPopupClass", "Shell_TrayWnd", 220, 64, false));
                False(ShellSurfaces.IsTaskbarHoverSurface("Xaml_WindowedPopupClass", "Shell_TrayWnd", 600, 400, true));
                False(ShellSurfaces.IsTaskbarHoverSurface("TopLevelWindowForOverflowXamlIsland", "Shell_TrayWnd", 400, 300, true));
            });
            Run("XAML app popups and File Explorer windows do not pause focus as shell flyouts", delegate
            {
                True(ShellSurfaces.IsFlyout("Xaml_WindowedPopupClass", @"C:\Windows\explorer.exe"));
                False(ShellSurfaces.IsFlyout("Xaml_WindowedPopupClass", @"C:\Apps\Editor.exe"));
                False(ShellSurfaces.IsFlyout("Windows.UI.Core.CoreWindow", @"C:\Apps\Reader.exe"));
                False(ShellSurfaces.IsFlyout("CabinetWClass", @"C:\Windows\explorer.exe"));
                False(ShellSurfaces.IsFlyout("#32768", @"C:\Apps\Editor.exe"));
            });
            Run("System-hosted notification and calendar panels are recognized by identity", delegate
            {
                True(ShellSurfaces.IsFlyout("Windows.UI.Core.CoreWindow", @"C:\Windows\SystemApps\ShellExperienceHost.exe"));
                True(ShellSurfaces.IsFlyout("NativeHWNDHost", @"C:\Windows\SystemApps\SHELLEXPERIENCEHOST.EXE"));
                False(ShellSurfaces.IsFlyout("NativeHWNDHost", @"C:\Apps\Editor.exe"));
                False(ShellSurfaces.IsFlyout("EventHandlerWindow", @"C:\Windows\sihost.exe"));
                False(ShellSurfaces.IsFlyout("MSCTFIME UI", @"C:\Windows\SystemApps\ShellExperienceHost.exe"));
            });
            Run("Restore animation bounds are rejected until the frame catches up", delegate
            {
                Rectangle outer = new Rectangle(100, 100, 816, 608);
                True(WindowFrame.IsSynchronized(outer, new Rectangle(108, 100, 800, 600), 96));
                False(WindowFrame.IsSynchronized(outer, new Rectangle(108, 100, 1200, 900), 96));
                False(WindowFrame.IsSynchronized(outer, new Rectangle(300, 200, 400, 300), 96));
                False(WindowFrame.IsSynchronized(outer, new Rectangle(-32000, -32000, 200, 100), 96));
                True(WindowFrame.IsSynchronized(outer, new Rectangle(100, 99, 816, 609), 144));
            });
            Run("Starting a fast drag can infer the frame from size while DWM position lags", delegate
            {
                Rectangle outer = new Rectangle(1000, 1000, 816, 608), lagging = new Rectangle(108, 100, 800, 600);
                False(WindowFrame.IsSynchronized(outer, lagging, 96)); True(WindowFrame.CanInferMovingFrame(outer, lagging, 96));
                False(WindowFrame.CanInferMovingFrame(outer, new Rectangle(108, 100, 400, 300), 96));
                Equal(new WindowFrame(outer, lagging, 96).VisibleBounds(outer, 96), new Rectangle(1008, 1000, 800, 600));
            });
            Run("All four rounded corners stay dim while the content and straight edges are clear", delegate
            {
                Rectangle bounds = new Rectangle(100, 100, 200, 120);
                WindowOutline outline = new WindowOutline(12);
                List<HighlightWindow> scene = new List<HighlightWindow> { new HighlightWindow(bounds, true, outline) };
                foreach (bool allApp in new[] { false, true })
                {
                    MonitorPlan plan = FocusRules.PlanWindows(Monitors(), bounds, scene, new AppSettings { HighlightAllAppWindows = allApp }, true, outline)[1];
                    foreach (Point point in new[] { new Point(100, 100), new Point(299, 100), new Point(100, 219), new Point(299, 219) }) False(ClearAt(plan, point.X, point.Y));
                    True(ClearAt(plan, 200, 100)); True(ClearAt(plan, 100, 160)); True(ClearAt(plan, 299, 160)); True(ClearAt(plan, 200, 219));
                }
            });
            Run("Clipping a rounded window across screens creates no new rounded seam", delegate
            {
                Rectangle bounds = new Rectangle(-100, 100, 200, 120); WindowOutline outline = new WindowOutline(16);
                List<MonitorPlan> plans = FocusRules.PlanWindows(Monitors(), bounds, null, new AppSettings(), true, outline);
                True(ClearAt(plans[0], 1919, 100)); True(ClearAt(plans[1], 0, 100));
                True(ClearAt(plans[0], 1919, 219)); True(ClearAt(plans[1], 0, 219));
                False(ClearAt(plans[0], 1820, 100)); False(ClearAt(plans[1], 99, 100));
            });
            Run("Occlusion uses the curved silhouette of the covering window", delegate
            {
                Rectangle bounds = new Rectangle(100, 100, 200, 120);
                List<Rectangle> visible = WindowHighlighting.VisibleAreas(new List<HighlightWindow>
                {
                    new HighlightWindow(bounds, false, new WindowOutline(12)), new HighlightWindow(bounds, true)
                });
                True(Contains(visible, 100, 100)); True(Contains(visible, 299, 219));
                False(Contains(visible, 200, 160)); False(Contains(visible, 200, 100));
            });
            Run("Rounded occlusion matches a pixel visibility oracle across many layouts", delegate
            {
                Random random = new Random(7327);
                for (int sample = 0; sample < 100; sample++)
                {
                    List<HighlightWindow> scene = new List<HighlightWindow>(); List<List<Rectangle>> shapes = new List<List<Rectangle>>();
                    for (int i = 0; i < 6; i++)
                    {
                        HighlightWindow window = new HighlightWindow(new Rectangle(random.Next(-8, 18), random.Next(-8, 18), random.Next(4, 24), random.Next(4, 24)), i % 2 == 0, new WindowOutline(random.Next(0, 8)));
                        scene.Add(window); shapes.Add(window.Areas());
                    }
                    List<Rectangle> actual = WindowHighlighting.VisibleAreas(scene);
                    for (int y = -10; y < 42; y++) for (int x = -10; x < 42; x++)
                    {
                        bool expected = false;
                        for (int i = 0; i < scene.Count; i++) if (Contains(shapes[i], x, y)) { expected = scene[i].Highlight; break; }
                        Equal(Contains(actual, x, y), expected);
                    }
                }
            });
            Run("Native custom shapes retain their outline when moved", delegate
            {
                WindowOutline outline = new WindowOutline(new[] { new Rectangle(0, 0, 40, 20), new Rectangle(0, 20, 20, 20) });
                List<Rectangle> areas = outline.Areas(new Rectangle(-100, 200, 40, 40));
                True(Contains(areas, -65, 205)); True(Contains(areas, -95, 235)); False(Contains(areas, -65, 235));
                areas = outline.Areas(new Rectangle(100, 200, 40, 40));
                True(Contains(areas, 135, 205)); False(Contains(areas, 135, 235));
            });
            Run("Corner preferences honor DPI, square windows and small-radius popups", delegate
            {
                Equal(WindowOutline.CornerRadius(0, 96, false, true), 8);
                Equal(WindowOutline.CornerRadius(2, 144, false, false), 12);
                Equal(WindowOutline.CornerRadius(3, 192, false, false), 8);
                Equal(WindowOutline.CornerRadius(2, 96, true, true), 0);
                Equal(WindowOutline.CornerRadius(1, 192, false, true), 0);
                Equal(WindowOutline.CornerRadius(0, 96, false, false), 0);
            });
            Run("Tiny rounded windows never leak out of their bounds", delegate
            {
                foreach (int size in new[] { 0, 1, 2, 8, 17 })
                {
                    Rectangle bounds = new Rectangle(-10, -10, size, size);
                    foreach (Rectangle area in new WindowOutline(80).Areas(bounds)) True(bounds.Contains(area));
                }
            });
        }
    }
}
