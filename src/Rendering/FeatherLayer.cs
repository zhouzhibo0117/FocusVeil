using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil
{
    internal sealed class FeatherLayer : IDisposable
    {
        private readonly Rectangle monitor;
        private readonly List<FeatherWindow> windows = new List<FeatherWindow>();
        private readonly List<FeatherWindow> active = new List<FeatherWindow>();
        internal FeatherLayer(Rectangle monitor) { this.monitor = monitor; }
        internal IEnumerable<IntPtr> Handles { get { foreach (FeatherWindow window in windows) yield return window.Handle; } }
        internal int SurfaceBuildCount
        { get { int count = 0; foreach (FeatherWindow window in windows) count += window.SurfaceBuildCount; return count; } }

        internal void SetGeometry(IList<Rectangle> cutouts, IList<Rectangle> hardCutouts, int radius)
        {
            List<FeatherMask> masks = FeatherMask.Split(monitor.Size, cutouts, radius);
            FeatherWindow[] selected = new FeatherWindow[masks.Count];
            HashSet<FeatherWindow> used = new HashSet<FeatherWindow>();
            // Reserve matching surfaces before recycling any changed component.
            for (int i = 0; i < masks.Count; i++)
            {
                FeatherWindow closest = null; long distance = long.MaxValue;
                foreach (FeatherWindow candidate in windows)
                {
                    if (used.Contains(candidate) || !masks[i].SameShape(candidate.Mask)) continue;
                    long dx = masks[i].Bounds.Left - (long)candidate.Mask.Bounds.Left;
                    long dy = masks[i].Bounds.Top - (long)candidate.Mask.Bounds.Top;
                    long nextDistance = dx * dx + dy * dy;
                    if (nextDistance < distance) { closest = candidate; distance = nextDistance; }
                }
                if (closest != null) { selected[i] = closest; used.Add(closest); }
            }
            active.Clear();
            for (int i = 0; i < masks.Count; i++)
            {
                if (selected[i] == null)
                {
                    foreach (FeatherWindow candidate in windows)
                        if (!used.Contains(candidate)) { selected[i] = candidate; break; }
                    if (selected[i] == null) { selected[i] = new FeatherWindow(monitor); windows.Add(selected[i]); }
                    used.Add(selected[i]);
                }
                selected[i].SetGeometry(masks[i], hardCutouts); active.Add(selected[i]);
            }
            foreach (FeatherWindow window in windows) if (!used.Contains(window)) window.ReleaseSurface();
        }

        internal void SetAlpha(int alpha) { foreach (FeatherWindow window in active) window.SetAlpha(alpha); }
        internal void ShowEdge(bool raise) { foreach (FeatherWindow window in active) window.ShowEdge(raise); }
        internal void HideEdge() { foreach (FeatherWindow window in windows) window.HideEdge(); }
        public void Dispose() { foreach (FeatherWindow window in windows) window.Dispose(); windows.Clear(); active.Clear(); }
    }
}
