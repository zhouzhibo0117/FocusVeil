using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void FocusTests()
        {
            Run("Negative monitor coordinates are translated to local cutouts", delegate
            {
                List<MonitorPlan> plans = Plan(new Rectangle(-1800, 100, 1000, 700), new AppSettings());
                Equal(plans[0].Cutouts[0], new Rectangle(120, 100, 1000, 700));
                True(plans[0].Visible && plans[1].Visible);
                Equal(plans[1].Cutouts.Count, 0);
            });
            Run("A spanning window remains clear on both monitors", delegate
            {
                List<MonitorPlan> plans = Plan(new Rectangle(-300, 80, 800, 600), new AppSettings());
                Equal(plans[0].Cutouts[0], new Rectangle(1620, 80, 300, 600));
                Equal(plans[1].Cutouts[0], new Rectangle(0, 80, 500, 600));
            });
            Run("Current-monitor mode leaves other monitors untouched", delegate
            {
                List<MonitorPlan> plans = Plan(new Rectangle(-1500, 20, 500, 700), new AppSettings { DimAllMonitors = false });
                True(plans[0].Visible); False(plans[1].Visible);
            });
            Run("Largest intersection determines the current monitor", delegate
            {
                List<MonitorPlan> plans = Plan(new Rectangle(-100, 50, 800, 600), new AppSettings { DimAllMonitors = false });
                False(plans[0].Visible); True(plans[1].Visible);
            });
            Run("A monitor above the primary supports negative vertical coordinates", delegate
            {
                List<MonitorArea> monitors = new List<MonitorArea> { new MonitorArea("above", new Rectangle(0, -1200, 1920, 1200)), Primary };
                List<MonitorPlan> plans = FocusRules.Plan(monitors, new Rectangle(100, -1100, 800, 700), null, new AppSettings(), true);
                Equal(plans[0].Cutouts[0], new Rectangle(100, 100, 800, 700));
            });
            Run("Fullscreen pauses dimming on every monitor", delegate
            {
                foreach (MonitorPlan plan in Plan(Primary.Bounds, new AppSettings())) False(plan.Visible);
            });
            Run("Fullscreen can keep secondary monitors dimmed when pause is disabled", delegate
            {
                List<MonitorPlan> plans = Plan(Primary.Bounds, new AppSettings { PauseInFullscreen = false });
                True(plans[0].Visible); True(plans[1].Visible);
                Equal(plans[1].Cutouts[0], Primary.Bounds);
            });
            Run("A maximized work-area window does not count as fullscreen", delegate
            {
                False(FocusRules.CoversMonitor(new Rectangle(0, 0, 2560, 1392), Primary.Bounds));
                True(Plan(new Rectangle(0, 0, 2560, 1392), new AppSettings())[1].Visible);
            });
            Run("Fullscreen tolerates a two-pixel frame difference", delegate
            { True(FocusRules.CoversMonitor(new Rectangle(2, 2, 2556, 1436), Primary.Bounds)); });
            Run("Paused mode hides all overlays", delegate
            {
                foreach (MonitorPlan plan in Plan(new Rectangle(20, 20, 500, 500), new AppSettings { Enabled = false })) False(plan.Visible);
            });
            Run("Invalid foreground and offscreen windows never darken the desktop", delegate
            {
                foreach (MonitorPlan plan in FocusRules.Plan(Monitors(), new Rectangle(20, 20, 500, 500), null, new AppSettings(), false)) False(plan.Visible);
                foreach (MonitorPlan plan in Plan(new Rectangle(5000, 5000, 600, 600), new AppSettings())) False(plan.Visible);
            });
            Run("Missing monitors and empty windows are safe", delegate
            {
                Equal(FocusRules.Plan(new List<MonitorArea>(), Rectangle.Empty, null, new AppSettings(), true).Count, 0);
                foreach (MonitorPlan plan in Plan(Rectangle.Empty, new AppSettings())) False(plan.Visible);
            });
            Run("Taskbars and dialogs produce clipped, deduplicated cutouts", delegate
            {
                Rectangle taskbar = new Rectangle(-1920, 1040, 4480, 40);
                Rectangle dialog = new Rectangle(100, 100, 200, 200);
                List<MonitorPlan> plans = FocusRules.Plan(Monitors(), new Rectangle(20, 20, 500, 500),
                    new List<Rectangle> { taskbar, dialog, dialog, new Rectangle(6000, 0, 20, 20) }, new AppSettings(), true);
                Equal(plans[0].Cutouts.Count, 1);
                Equal(plans[0].Cutouts[0], new Rectangle(0, 1040, 1920, 40));
                Equal(plans[1].Cutouts.Count, 3);
            });
            Run("Separate processes running the same executable belong to one app", delegate
            {
                ApplicationIdentity active = App(11, @"C:\Apps\Editor.exe");
                ApplicationIdentity second = App(22, @"c:\apps\editor.EXE");
                True(active.Matches(second));
                True(WindowHighlighting.ShouldHighlight(true, false, false, active, second));
            });
            Run("Chrome web apps keep their window app identity separate from browser windows", delegate
            {
                string chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
                ApplicationIdentity browser = App(11, chrome);
                ApplicationIdentity process = App(11, chrome);
                ApplicationIdentity webApp = process.ForWindow("Chrome.App.0123456789ABCDEF");
                ApplicationIdentity secondWebApp = App(22, chrome).ForWindow("Chrome.App.FEDCBA9876543210");
                ApplicationIdentity sameWebApp = App(33, chrome).ForWindow("chrome.app.0123456789abcdef");
                False(browser.Matches(webApp));
                False(webApp.Matches(secondWebApp));
                True(webApp.Matches(sameWebApp));
                False(WindowHighlighting.ShouldHighlight(true, false, false, browser, webApp));
                ApplicationRule rule = new ApplicationRule { ExecutablePath = chrome, AppUserModelId = webApp.AppUserModelId };
                True(rule.Matches(webApp)); False(rule.Matches(browser));
                True(string.IsNullOrEmpty(process.AppUserModelId));
                Equal(webApp.AppUserModelId, "Chrome.App.0123456789ABCDEF");
            });
            Run("Single-window mode dims independent windows even in the same process", delegate
            {
                ApplicationIdentity active = App(11, @"C:\Apps\Editor.exe");
                False(WindowHighlighting.ShouldHighlight(false, false, false, active, active));
                True(WindowHighlighting.ShouldHighlight(false, true, false, active, active));
                True(WindowHighlighting.ShouldHighlight(false, false, true, active, active));
            });
            Run("The same file name in a different install folder is a different app", delegate
            {
                False(App(11, @"C:\First\Editor.exe").Matches(App(22, @"C:\Second\Editor.exe")));
                False(WindowHighlighting.ShouldHighlight(true, false, false,
                    App(11, @"C:\Apps\Editor.exe"), App(22, @"C:\Apps\Browser.exe")));
            });
            Run("Store app IDs distinguish applications using a common host", delegate
            {
                ApplicationIdentity first = App(11, @"C:\Windows\ApplicationFrameHost.exe"); first.AppUserModelId = "Package!First";
                ApplicationIdentity second = App(11, @"C:\Windows\ApplicationFrameHost.exe"); second.AppUserModelId = "Package!Second";
                False(first.Matches(second));
                second.AppUserModelId = first.AppUserModelId; True(first.Matches(second));
                second.AppUserModelId = null; False(first.Matches(second));
            });
            Run("An inaccessible process does not group unrelated apps by an empty path", delegate
            {
                False(App(11, null).Matches(App(22, null)));
                True(App(11, null).Matches(App(11, null)));
            });
            Run("A background app window does not brighten an unrelated window above it", delegate
            {
                List<Rectangle> areas = WindowHighlighting.VisibleAreas(new List<HighlightWindow>
                {
                    new HighlightWindow(new Rectangle(40, 40, 20, 20), false),
                    new HighlightWindow(new Rectangle(0, 0, 100, 100), true)
                });
                Equal(Area(areas), 9600L);
                foreach (Rectangle area in areas) False(area.Contains(50, 50));
            });
            Run("Occlusion handles several selected windows and negative screen coordinates", delegate
            {
                List<Rectangle> areas = WindowHighlighting.VisibleAreas(new List<HighlightWindow>
                {
                    new HighlightWindow(new Rectangle(-100, 0, 40, 100), true),
                    new HighlightWindow(new Rectangle(-60, 0, 20, 100), false),
                    new HighlightWindow(new Rectangle(-100, 0, 100, 100), true)
                });
                Equal(Area(areas), 8000L);
                foreach (Rectangle area in areas) False(area.Contains(-50, 50));
            });
            Run("Fully covered windows add no clear regions", delegate
            {
                Equal(WindowHighlighting.VisibleAreas(new List<HighlightWindow>
                {
                    new HighlightWindow(new Rectangle(0, 0, 100, 100), false),
                    new HighlightWindow(new Rectangle(10, 10, 40, 40), true)
                }).Count, 0);
            });
            Run("Additional clipped regions cannot disable foreground protection", delegate
            {
                List<MonitorPlan> plans = FocusRules.Plan(Monitors(), new Rectangle(0, 0, 100, 100),
                    new List<Rectangle> { new Rectangle(0, 0, 40, 100) }, new AppSettings(), true);
                True(ClearAt(plans[1], 90, 90));
                False(ClearAt(plans[1], 120, 120));
            });
            Run("A full-screen system host cannot erase the foreground window's clear region", delegate
            {
                Rectangle active = new Rectangle(200, 200, 700, 500);
                List<MonitorPlan> plans = FocusRules.PlanWindows(Monitors(), active, new List<HighlightWindow>
                {
                    new HighlightWindow(Primary.Bounds, false),
                    new HighlightWindow(active, true)
                }, new AppSettings(), true);
                True(ClearAt(plans[1], 300, 300));
                False(ClearAt(plans[1], 1200, 800));
            });
            Run("Foreground protection works when EnumWindows omits its handle", delegate
            {
                Rectangle active = new Rectangle(200, 200, 700, 500);
                List<MonitorPlan> plans = FocusRules.PlanWindows(Monitors(), active, new List<HighlightWindow>(), new AppSettings(), true);
                True(ClearAt(plans[1], 300, 300));
                False(ClearAt(plans[1], 1200, 800));
            });
            Run("All-app mode protects the foreground even when extra windows are fully occluded", delegate
            {
                Rectangle active = new Rectangle(200, 200, 700, 500);
                List<MonitorPlan> plans = FocusRules.PlanWindows(Monitors(), active, new List<HighlightWindow>
                {
                    new HighlightWindow(Primary.Bounds, false),
                    new HighlightWindow(new Rectangle(1000, 200, 700, 500), true)
                }, new AppSettings { HighlightAllAppWindows = true }, true);
                True(ClearAt(plans[1], 300, 300));
                False(ClearAt(plans[1], 1100, 300));
            });
            Run("The active window stays clear on both sides of a monitor boundary", delegate
            {
                Rectangle active = new Rectangle(-200, 100, 500, 500);
                List<MonitorPlan> plans = FocusRules.PlanWindows(Monitors(), active, new List<HighlightWindow>(), new AppSettings(), true);
                True(ClearAt(plans[0], 1820, 200));
                True(ClearAt(plans[1], 100, 200));
                False(ClearAt(plans[1], 700, 200));
            });
            Run("Single-window and all-app plans differ only in additional selected windows", delegate
            {
                Rectangle active = new Rectangle(100, 100, 400, 400);
                Rectangle other = new Rectangle(800, 100, 400, 400);
                AppSettings settings = new AppSettings();
                List<HighlightWindow> singleScene = new List<HighlightWindow> { new HighlightWindow(active, true), new HighlightWindow(other, false) };
                List<MonitorPlan> single = FocusRules.PlanWindows(Monitors(), active, singleScene, settings, true);
                True(ClearAt(single[1], 200, 200)); False(ClearAt(single[1], 900, 200));
                settings.HighlightAllAppWindows = true;
                List<HighlightWindow> appScene = new List<HighlightWindow> { new HighlightWindow(active, true), new HighlightWindow(other, true) };
                List<MonitorPlan> all = FocusRules.PlanWindows(Monitors(), active, appScene, settings, true);
                True(ClearAt(all[1], 200, 200)); True(ClearAt(all[1], 900, 200));
                False(ClearAt(all[1], 1500, 900));
            });
            Run("Desktop and shell composition surfaces cannot be grouped as app windows", delegate
            {
                foreach (string className in new string[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "XamlExplorerHostIslandWindow" })
                    False(WindowHighlighting.IsApplicationWindow(className, false, false));
                True(WindowHighlighting.IsApplicationWindow("CabinetWClass", false, false));
                True(WindowHighlighting.IsApplicationWindow("Chrome_WidgetWin_1", false, false));
            });
            Run("Click-through and non-activating host windows do not occlude app windows", delegate
            {
                False(WindowHighlighting.IsApplicationWindow("Host", true, false));
                False(WindowHighlighting.IsApplicationWindow("Host", false, true));
                True(WindowHighlighting.IsApplicationWindow("ApplicationFrameWindow", false, false));
            });
            Run("A full-screen taskbar host cannot make the whole display clear", delegate
            { Equal(WindowHighlighting.TaskbarArea(Primary.Bounds, Primary.Bounds), Rectangle.Empty); });
            Run("Real taskbar edge bands remain clear with negative monitor coordinates", delegate
            {
                Equal(WindowHighlighting.TaskbarArea(new Rectangle(-1920, 1032, 4480, 48), Left.Bounds), new Rectangle(-1920, 1032, 1920, 48));
                Equal(WindowHighlighting.TaskbarArea(new Rectangle(0, 0, 60, 1440), Primary.Bounds), new Rectangle(0, 0, 60, 1440));
            });
        }
    }
}
