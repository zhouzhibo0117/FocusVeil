using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil
{
    public sealed class ApplicationIdentity
    {
        public uint ProcessId;
        public string ExecutablePath;
        public string AppUserModelId;

        public bool Matches(ApplicationIdentity other)
        {
            if (other == null) return false;
            bool hasAppId = !string.IsNullOrEmpty(AppUserModelId);
            bool otherHasAppId = !string.IsNullOrEmpty(other.AppUserModelId);
            if (hasAppId || otherHasAppId)
                return hasAppId && otherHasAppId &&
                    string.Equals(AppUserModelId, other.AppUserModelId, StringComparison.OrdinalIgnoreCase);
            // Shared hosts can contain unrelated applications. Be conservative if the app ID is unavailable.
            if (IsSharedHost(ExecutablePath) || IsSharedHost(other.ExecutablePath)) return false;
            if (ProcessId != 0 && ProcessId == other.ProcessId) return true;
            if (string.IsNullOrEmpty(ExecutablePath) || string.IsNullOrEmpty(other.ExecutablePath)) return false;
            return string.Equals(ExecutablePath, other.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        }

        internal ApplicationIdentity ForWindow(string windowAppUserModelId)
        {
            return new ApplicationIdentity
            {
                ProcessId = ProcessId,
                ExecutablePath = ExecutablePath,
                AppUserModelId = string.IsNullOrEmpty(windowAppUserModelId) ? AppUserModelId : windowAppUserModelId
            };
        }

        private static bool IsSharedHost(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            int separator = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            string name = path.Substring(separator + 1);
            return string.Equals(name, "ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "dllhost.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "rundll32.exe", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class HighlightWindow
    {
        public Rectangle Bounds;
        public bool Highlight;
        public WindowOutline Outline;
        public HighlightWindow(Rectangle bounds, bool highlight) { Bounds = bounds; Highlight = highlight; }
        public HighlightWindow(Rectangle bounds, bool highlight, WindowOutline outline)
        { Bounds = bounds; Highlight = highlight; Outline = outline; }
        public List<Rectangle> Areas()
        { return Outline == null ? new List<Rectangle> { Bounds } : Outline.Areas(Bounds); }
    }

    public static class WindowHighlighting
    {
        public static bool IsShellSurface(string className)
        {
            return ShellSurfaces.IsDesktopOrTaskbar(className) || ShellSurfaces.IsFlyoutClass(className);
        }

        public static bool IsApplicationWindow(string className, bool clickThrough, bool noActivate)
        {
            return !IsShellSurface(className) && !clickThrough && !noActivate;
        }

        public static Rectangle TaskbarArea(Rectangle bounds, Rectangle monitor)
        {
            Rectangle clipped = Rectangle.Intersect(bounds, monitor);
            if (clipped.Width <= 0 || clipped.Height <= 0) return Rectangle.Empty;
            bool horizontal = clipped.Width >= monitor.Width / 2 && clipped.Height <= monitor.Height / 4 &&
                (clipped.Top <= monitor.Top + 2 || clipped.Bottom >= monitor.Bottom - 2);
            bool vertical = clipped.Height >= monitor.Height / 2 && clipped.Width <= monitor.Width / 4 &&
                (clipped.Left <= monitor.Left + 2 || clipped.Right >= monitor.Right - 2);
            return horizontal || vertical ? clipped : Rectangle.Empty;
        }

        public static bool ShouldHighlight(bool allAppWindows, bool isForeground, bool isTransient,
            ApplicationIdentity foregroundApp, ApplicationIdentity candidateApp)
        { return ShouldHighlight(allAppWindows, isForeground, isTransient, foregroundApp, candidateApp, null); }

        public static bool ShouldHighlight(bool allAppWindows, bool isForeground, bool isTransient,
            ApplicationIdentity foregroundApp, ApplicationIdentity candidateApp, ApplicationRule rule)
        {
            if (isForeground) return true;
            bool sameApp = foregroundApp != null && foregroundApp.Matches(candidateApp);
            if (isTransient && sameApp) return true;
            if (rule != null && rule.Mode == ApplicationRuleMode.Highlight) return true;
            if (rule != null && rule.Mode == ApplicationRuleMode.ActiveWindow) return false;
            return sameApp && allAppWindows;
        }

        public static bool UseAllAppWindows(bool global, ApplicationRule activeRule)
        {
            if (activeRule != null && activeRule.Mode == ApplicationRuleMode.ActiveWindow) return false;
            if (activeRule != null && activeRule.Mode == ApplicationRuleMode.AllWindows) return true;
            return global;
        }

        // EnumWindows supplies windows from front to back. Protect only visible parts of each
        // selected window, so an unrelated window above a background app window stays dimmed.
        public static List<Rectangle> VisibleAreas(IList<HighlightWindow> frontToBack)
        {
            List<Rectangle> result = new List<Rectangle>();
            List<Rectangle> occluders = new List<Rectangle>();
            foreach (HighlightWindow window in frontToBack)
            {
                if (window.Bounds.Width <= 0 || window.Bounds.Height <= 0) continue;
                List<Rectangle> silhouette = window.Areas();
                if (window.Highlight)
                {
                    List<Rectangle> visible = new List<Rectangle>(silhouette);
                    foreach (Rectangle occluder in occluders)
                    {
                        if (!window.Bounds.IntersectsWith(occluder)) continue;
                        // Process the old entries backwards. New fragments already
                        // lie outside this occluder, so need no second pass.
                        for (int index = visible.Count - 1; index >= 0; index--)
                        {
                            Rectangle area = visible[index];
                            Rectangle overlap = Rectangle.Intersect(area, occluder);
                            if (overlap.Width <= 0 || overlap.Height <= 0) continue;
                            visible[index] = visible[visible.Count - 1]; visible.RemoveAt(visible.Count - 1);
                            Subtract(area, overlap, visible);
                        }
                        if (visible.Count == 0) break;
                    }
                    result.AddRange(visible);
                }
                occluders.AddRange(silhouette);
            }
            return result;
        }

        private static void Subtract(Rectangle area, Rectangle cover, List<Rectangle> result)
        {
            Rectangle intersection = Rectangle.Intersect(area, cover);
            if (intersection.Width <= 0 || intersection.Height <= 0) { result.Add(area); return; }
            Add(result, Rectangle.FromLTRB(area.Left, area.Top, area.Right, intersection.Top));
            Add(result, Rectangle.FromLTRB(area.Left, intersection.Bottom, area.Right, area.Bottom));
            Add(result, Rectangle.FromLTRB(area.Left, intersection.Top, intersection.Left, intersection.Bottom));
            Add(result, Rectangle.FromLTRB(intersection.Right, intersection.Top, area.Right, intersection.Bottom));
        }

        private static void Add(List<Rectangle> result, Rectangle rectangle)
        { if (rectangle.Width > 0 && rectangle.Height > 0) result.Add(rectangle); }
    }
}
