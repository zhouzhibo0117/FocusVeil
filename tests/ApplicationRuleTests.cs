using System;
using System.Collections.Generic;
using System.IO;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void ApplicationRuleTests()
        {
            Run("App rules match full executable paths without matching same-named apps", delegate
            {
                ApplicationRule rule = new ApplicationRule { ExecutablePath = @"C:\Apps\Editor.exe", Mode = ApplicationRuleMode.Highlight };
                True(rule.Matches(App(11, @"c:\apps\EDITOR.EXE")));
                False(rule.Matches(App(11, @"C:\Other\Editor.exe")));
                False(rule.Matches(App(11, null)));
            });
            Run("Packaged app rules never fall back to a shared host path", delegate
            {
                ApplicationRule rule = new ApplicationRule { ExecutablePath = @"C:\Windows\ApplicationFrameHost.exe", AppUserModelId = "Package!First" };
                ApplicationIdentity app = App(11, rule.ExecutablePath); app.AppUserModelId = "package!first";
                True(rule.Matches(app)); app.AppUserModelId = "Package!Second"; False(rule.Matches(app));
                app.AppUserModelId = null; False(rule.Matches(app));
            });
            Run("App rules override global scope without dimming the active window or its menu", delegate
            {
                ApplicationIdentity editor = App(11, @"C:\Apps\Editor.exe"), browser = App(22, @"C:\Apps\Browser.exe");
                ApplicationRule activeOnly = new ApplicationRule { Mode = ApplicationRuleMode.ActiveWindow };
                ApplicationRule always = new ApplicationRule { Mode = ApplicationRuleMode.Highlight };
                False(WindowHighlighting.UseAllAppWindows(true, activeOnly));
                True(WindowHighlighting.UseAllAppWindows(false, new ApplicationRule { Mode = ApplicationRuleMode.AllWindows }));
                False(WindowHighlighting.ShouldHighlight(true, false, false, editor, editor, activeOnly));
                True(WindowHighlighting.ShouldHighlight(false, true, false, editor, editor, activeOnly));
                True(WindowHighlighting.ShouldHighlight(false, false, true, editor, editor, activeOnly));
                False(WindowHighlighting.ShouldHighlight(false, false, true, editor, browser, null));
                True(WindowHighlighting.ShouldHighlight(false, false, false, editor, browser, always));
            });
            Run("Rule snapshots and save normalization cannot mutate live rules", delegate
            {
                AppSettings live = new AppSettings();
                live.ApplicationRules.Add(new ApplicationRule { ExecutablePath = "  C:\\Apps\\Editor.exe  ", Mode = "HIGHLIGHT" });
                AppSettings snapshot = live.Copy(); snapshot.Normalize();
                Equal(live.ApplicationRules[0].Mode, "HIGHLIGHT"); True(live.ApplicationRules[0].ExecutablePath.StartsWith("  "));
                snapshot.ApplicationRules[0].Mode = ApplicationRuleMode.ActiveWindow; snapshot.ApplicationRules.Clear();
                Equal(live.ApplicationRules.Count, 1);
                WithStore(delegate(SettingsStore store)
                {
                    True(store.Save(live)); Equal(live.ApplicationRules[0].Mode, "HIGHLIGHT");
                    AppSettings loaded = store.Load(); Equal(loaded.ApplicationRules.Count, 1);
                    Equal(loaded.ApplicationRules[0].Mode, ApplicationRuleMode.Highlight);
                    Equal(loaded.ApplicationRules[0].ExecutablePath, @"C:\Apps\Editor.exe");
                });
            });
            Run("App ID rules take priority over file-wide rules", delegate
            {
                ApplicationIdentity app = App(11, @"C:\Apps\Host.exe"); app.AppUserModelId = "Package!One";
                List<ApplicationRule> rules = new List<ApplicationRule> {
                    new ApplicationRule { ExecutablePath = app.ExecutablePath, Mode = ApplicationRuleMode.Highlight },
                    new ApplicationRule { ExecutablePath = app.ExecutablePath, AppUserModelId = app.AppUserModelId, Mode = ApplicationRuleMode.ActiveWindow }
                };
                Equal(ApplicationRule.Find(rules, app).Mode, ApplicationRuleMode.ActiveWindow);
                app.AppUserModelId = "Package!Two"; Equal(ApplicationRule.Find(rules, app).Mode, ApplicationRuleMode.Highlight);
            });
            Run("Old settings migrate and new edge settings survive saving", delegate
            {
                WithStore(delegate(SettingsStore store)
                {
                    File.WriteAllText(store.FilePath, "{\"Version\":1,\"DimPercent\":42}");
                    AppSettings old = store.Load(); Equal(old.Version, 2); Equal(old.DimPercent, 42);
                    Equal(old.ApplicationRules.Count, 0); Equal(old.EdgeSoftness, 12); False(store.IsReadOnly);
                    old.EdgeSoftness = 19; old.ApplicationRules.Add(new ApplicationRule { AppUserModelId = "Package!App", Mode = ApplicationRuleMode.Pause });
                    True(store.Save(old)); AppSettings loaded = store.Load(); Equal(loaded.EdgeSoftness, 19);
                    Equal(loaded.ApplicationRules[0].Mode, ApplicationRuleMode.Pause);
                });
            });
            Run("Rule normalization removes duplicates but preserves distinct packaged apps", delegate
            {
                AppSettings settings = new AppSettings { EdgeSoftness = 100, ApplicationRules = new List<ApplicationRule> {
                    null, new ApplicationRule(),
                    new ApplicationRule { ExecutablePath = @"C:\Apps\Editor.exe", Mode = "unknown" },
                    new ApplicationRule { ExecutablePath = @"c:\apps\EDITOR.EXE", Mode = ApplicationRuleMode.Highlight },
                    new ApplicationRule { ExecutablePath = "host", AppUserModelId = "Package!One" },
                    new ApplicationRule { ExecutablePath = "host", AppUserModelId = "Package!Two" }
                } };
                settings.Normalize(); Equal(settings.ApplicationRules.Count, 3); Equal(settings.EdgeSoftness, 24);
                Equal(settings.ApplicationRules[0].Mode, ApplicationRuleMode.Follow);
                settings.EdgeSoftness = -1; settings.Normalize(); Equal(settings.EdgeSoftness, 0);
            });
            Run("Always-clear rules respect occlusion even in the global single-window mode", delegate
            {
                System.Drawing.Rectangle active = new System.Drawing.Rectangle(200, 20, 20, 20);
                List<HighlightWindow> scene = new List<HighlightWindow> {
                    new HighlightWindow(new System.Drawing.Rectangle(0, 0, 50, 50), false),
                    new HighlightWindow(new System.Drawing.Rectangle(0, 0, 100, 100), true)
                };
                MonitorPlan plan = FocusRules.PlanWindows(new List<MonitorArea> { Primary }, active, scene, new AppSettings(), true)[0];
                False(ClearAt(plan, 20, 20)); True(ClearAt(plan, 70, 70)); True(ClearAt(plan, 210, 30));
            });
        }
    }
}
