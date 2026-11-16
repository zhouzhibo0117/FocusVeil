using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil
{
    // Areas use physical pixels. Generate the outline before clipping to monitors
    // or occluders so clipping never invents rounded corners along a screen seam.
    public sealed class WindowOutline
    {
        public readonly int Radius;
        private readonly List<Rectangle> localAreas;
        public WindowOutline(int radius) { Radius = Math.Max(0, radius); }
        public WindowOutline(IEnumerable<Rectangle> areas) { localAreas = new List<Rectangle>(areas); }

        public List<Rectangle> Areas(Rectangle bounds)
        {
            List<Rectangle> result = new List<Rectangle>();
            if (bounds.Width <= 0 || bounds.Height <= 0) return result;
            if (localAreas != null)
            {
                foreach (Rectangle local in localAreas)
                {
                    Rectangle area = local; area.Offset(bounds.Location);
                    area = Rectangle.Intersect(bounds, area);
                    if (area.Width > 0 && area.Height > 0) result.Add(area);
                }
                return result;
            }
            int radius = Math.Min(Radius, Math.Min(bounds.Width / 2, bounds.Height / 2));
            if (radius == 0) { result.Add(bounds); return result; }
            for (int row = 0; row < radius; row++)
            {
                double dy = radius - row - 0.5;
                int inset = Math.Max(0, (int)Math.Ceiling(radius - Math.Sqrt(radius * (double)radius - dy * dy) - 0.5));
                AddBand(result, new Rectangle(bounds.Left + inset, bounds.Top + row, bounds.Width - inset * 2, 1));
            }
            AddBand(result, new Rectangle(bounds.Left, bounds.Top + radius, bounds.Width, bounds.Height - radius * 2));
            for (int row = radius - 1; row >= 0; row--)
            {
                double dy = radius - row - 0.5;
                int inset = Math.Max(0, (int)Math.Ceiling(radius - Math.Sqrt(radius * (double)radius - dy * dy) - 0.5));
                AddBand(result, new Rectangle(bounds.Left + inset, bounds.Bottom - row - 1, bounds.Width - inset * 2, 1));
            }
            return result;
        }

        private static void AddBand(List<Rectangle> areas, Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            if (areas.Count > 0)
            {
                Rectangle last = areas[areas.Count - 1];
                if (last.Left == area.Left && last.Width == area.Width && last.Bottom == area.Top)
                { last.Height += area.Height; areas[areas.Count - 1] = last; return; }
            }
            areas.Add(area);
        }

        // A successful DWM corner-preference query identifies Windows 11 support.
        // Explicit regions take precedence in the native reader. Maximized and
        // edge-snapped windows are square regardless of their stored preference.
        public static int CornerRadius(int preference, uint dpi, bool square, bool hasWindowFrame)
        {
            if (square || preference == 1 || (preference == 0 && !hasWindowFrame)) return 0;
            int dips = preference == 3 ? 4 : preference == 0 || preference == 2 ? 8 : 0;
            return (int)Math.Round(dips * (dpi == 0 ? 96 : dpi) / 96.0);
        }
    }
}
