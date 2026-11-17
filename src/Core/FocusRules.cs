using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil
{
    public sealed class MonitorArea
    {
        public string Id;
        public Rectangle Bounds;
        public MonitorArea(string id, Rectangle bounds) { Id = id; Bounds = bounds; }
    }

    public sealed class MonitorPlan
    {
        public MonitorArea Monitor;
        public readonly List<Rectangle> Cutouts = new List<Rectangle>();
        public readonly List<Rectangle> FeatherCutouts = new List<Rectangle>();
        public readonly List<Rectangle> HardCutouts = new List<Rectangle>();
        public bool Visible;
    }

    public static class FocusRules
    {
        public static List<MonitorPlan> PlanWindows(IList<MonitorArea> monitors, Rectangle active,
            IList<HighlightWindow> windows, AppSettings settings, bool eligible, WindowOutline outline = null,
            IList<Rectangle> hardCutouts = null)
        {
            if (!eligible || !settings.Enabled)
                return PlanAreas(monitors, active, new List<Rectangle>(), null, null, settings, false);
            List<Rectangle> additional = new List<Rectangle>();
            if (windows != null) additional = WindowHighlighting.VisibleAreas(windows);
            // GetForegroundWindow is authoritative. Shell composition hosts and incomplete
            // EnumWindows snapshots must never remove its clear region.
            List<Rectangle> foregroundAreas = outline == null ? new List<Rectangle> { active } : outline.Areas(active);
            return PlanAreas(monitors, active, foregroundAreas, additional, hardCutouts, settings, eligible);
        }

        public static bool CoversMonitor(Rectangle window, Rectangle monitor)
        {
            return window.Width > 0 && window.Height > 0 && monitor.Width > 0 && monitor.Height > 0 &&
                window.Left <= (long)monitor.Left + 2 && window.Top <= (long)monitor.Top + 2 &&
                (long)window.Right >= (long)monitor.Right - 2 && (long)window.Bottom >= (long)monitor.Bottom - 2;
        }

        public static int FindActiveMonitor(IList<MonitorArea> monitors, Rectangle active)
        {
            long largest = 0;
            int selected = -1;
            for (int index = 0; index < monitors.Count; index++)
            {
                Rectangle intersection = Rectangle.Intersect(monitors[index].Bounds, active);
                long area = Math.Max(0, intersection.Width) * (long)Math.Max(0, intersection.Height);
                if (area > largest) { largest = area; selected = index; }
            }
            return selected;
        }

        public static List<MonitorPlan> Plan(IList<MonitorArea> monitors, Rectangle active,
            IList<Rectangle> cutouts, AppSettings settings, bool eligible)
        { return PlanAreas(monitors, active, new List<Rectangle> { active }, cutouts, null, settings, eligible); }

        private static List<MonitorPlan> PlanAreas(IList<MonitorArea> monitors, Rectangle active,
            IList<Rectangle> foregroundAreas, IList<Rectangle> cutouts, IList<Rectangle> hardCutouts,
            AppSettings settings, bool eligible)
        {
            List<MonitorPlan> plans = new List<MonitorPlan>();
            int activeMonitor = FindActiveMonitor(monitors, active);
            bool paused = !eligible || !settings.Enabled || activeMonitor < 0;
            if (!paused && settings.PauseInFullscreen && CoversMonitor(active, monitors[activeMonitor].Bounds)) paused = true;

            for (int index = 0; index < monitors.Count; index++)
            {
                MonitorPlan plan = new MonitorPlan { Monitor = monitors[index],
                    Visible = !paused && (settings.DimAllMonitors || index == activeMonitor) };
                if (plan.Visible)
                {
                    foreach (Rectangle area in foregroundAreas)
                    { AddCutout(plan, area); AddFeatherCutout(plan, area); }
                    if (cutouts != null)
                        foreach (Rectangle cutout in cutouts)
                        { AddCutout(plan, cutout); AddFeatherCutout(plan, cutout); }
                    if (hardCutouts != null)
                        foreach (Rectangle cutout in hardCutouts)
                        { AddCutout(plan, cutout); AddLocal(plan, cutout, plan.HardCutouts); }
                }
                plans.Add(plan);
            }
            return plans;
        }

        private static void AddCutout(MonitorPlan plan, Rectangle window)
        {
            AddLocal(plan, window, plan.Cutouts);
        }

        private static void AddFeatherCutout(MonitorPlan plan, Rectangle window)
        {
            if (window.Width <= 0 || window.Height <= 0) return;
            // Retain off-monitor geometry: the feather can cross a screen seam
            // even where the window's solid silhouette does not.
            window.Offset(-plan.Monitor.Bounds.Left, -plan.Monitor.Bounds.Top);
            if (!plan.FeatherCutouts.Contains(window)) plan.FeatherCutouts.Add(window);
        }

        private static void AddLocal(MonitorPlan plan, Rectangle window, List<Rectangle> destination)
        {
            Rectangle clipped = Rectangle.Intersect(plan.Monitor.Bounds, window);
            if (clipped.Width <= 0 || clipped.Height <= 0) return;
            clipped.Offset(-plan.Monitor.Bounds.Left, -plan.Monitor.Bounds.Top);
            if (!destination.Contains(clipped)) destination.Add(clipped);
        }
    }
}
