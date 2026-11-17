using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil
{
    // The mask is a transparent hole with an outward Gaussian falloff. Black
    // premultiplied pixels need only alpha. No desktop pixels are sampled.
    public sealed class FeatherMask
    {
        public const int MaximumComponents = 16;
        private sealed class Group
        {
            internal Rectangle Extent;
            internal readonly List<Rectangle> Areas = new List<Rectangle>();
        }
        public readonly Rectangle Bounds;
        public readonly int Radius;
        public readonly List<Rectangle> Areas = new List<Rectangle>();

        public FeatherMask(Size monitor, IList<Rectangle> cutouts, int radius)
        {
            Radius = Math.Max(0, radius);
            Rectangle screen = new Rectangle(Point.Empty, monitor);
            Rectangle extent = Rectangle.Empty;
            foreach (Rectangle area in cutouts)
            {
                if (area.Width <= 0 || area.Height <= 0) continue;
                Rectangle expanded = area; expanded.Inflate(Radius, Radius);
                Rectangle clipped = Rectangle.Intersect(screen, expanded);
                if (clipped.Width <= 0 || clipped.Height <= 0) continue;
                extent = extent.IsEmpty ? clipped : Rectangle.Union(extent, clipped);
            }
            Bounds = extent;
            if (extent.IsEmpty) return;
            foreach (Rectangle area in cutouts)
            {
                Rectangle expanded = area; expanded.Inflate(Radius, Radius);
                if (!expanded.IntersectsWith(extent)) continue;
                Rectangle local = area; local.Offset(-extent.Left, -extent.Top);
                Areas.Add(local);
            }
        }

        public bool SameShape(FeatherMask other)
        {
            if (other == null || Radius != other.Radius || Bounds.Size != other.Bounds.Size || Areas.Count != other.Areas.Count) return false;
            for (int index = 0; index < Areas.Count; index++) if (Areas[index] != other.Areas[index]) return false;
            return true;
        }

        public static List<FeatherMask> Split(Size monitor, IList<Rectangle> cutouts, int radius)
        {
            List<Group> groups = new List<Group>();
            Rectangle screen = new Rectangle(Point.Empty, monitor);
            foreach (Rectangle area in cutouts)
            {
                if (area.Width <= 0 || area.Height <= 0) continue;
                Rectangle expanded = area; expanded.Inflate(radius, radius);
                expanded = Rectangle.Intersect(expanded, screen);
                if (expanded.Width <= 0 || expanded.Height <= 0) continue;
                Group group = new Group { Extent = expanded }; group.Areas.Add(area);
                // Native regions can contain many disjoint islands. Bound the
                // number of USER windows per monitor without changing pixels.
                if (groups.Count >= MaximumComponents)
                {
                    int nearest = 0; long best = long.MaxValue;
                    for (int i = 0; i < groups.Count; i++)
                    {
                        long dx = group.Extent.Left - (long)groups[i].Extent.Left, dy = group.Extent.Top - (long)groups[i].Extent.Top;
                        long distance = dx * dx + dy * dy;
                        if (distance < best) { nearest = i; best = distance; }
                    }
                    group.Extent = Rectangle.Union(group.Extent, groups[nearest].Extent);
                    group.Areas.AddRange(groups[nearest].Areas); groups.RemoveAt(nearest);
                }
                // Conservatively merge overlapping extents. Components left
                // separate have no overlapping alpha pixels and can move alone.
                for (int i = 0; i < groups.Count; )
                {
                    if (!group.Extent.IntersectsWith(groups[i].Extent)) { i++; continue; }
                    group.Extent = Rectangle.Union(group.Extent, groups[i].Extent);
                    group.Areas.AddRange(groups[i].Areas); groups.RemoveAt(i); i = 0;
                }
                groups.Add(group);
            }
            List<FeatherMask> masks = new List<FeatherMask>();
            foreach (Group group in groups) masks.Add(new FeatherMask(monitor, group.Areas, radius));
            return masks;
        }

        public int[] Pixels()
        {
            int width = Bounds.Width, height = Bounds.Height;
            int[] pixels = new int[checked(width * height)];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = unchecked((int)0xff000000);
            if (Radius == 0)
            {
                foreach (Rectangle area in Areas)
                {
                    Rectangle clipped = Rectangle.Intersect(area, new Rectangle(Point.Empty, Bounds.Size));
                    for (int y = clipped.Top; y < clipped.Bottom; y++) Array.Clear(pixels, y * width + clipped.Left, clipped.Width);
                }
                return pixels;
            }
            int[] falloff = new int[Radius * Radius * 2 + 1];
            for (int squared = 0; squared < falloff.Length; squared++)
            {
                double normalized = squared / (double)(Radius * Radius);
                int alpha = normalized >= 1 ? 255 : (int)Math.Round(255 * (1 - Math.Exp(-4.5 * normalized)) / (1 - Math.Exp(-4.5)));
                falloff[squared] = alpha;
            }
            foreach (Rectangle area in Areas)
            {
                int left = Math.Max(0, area.Left - Radius), right = Math.Min(width, area.Right + Radius);
                int top = Math.Max(0, area.Top - Radius), bottom = Math.Min(height, area.Bottom + Radius);
                for (int y = top; y < bottom; y++)
                {
                    int dy = y < area.Top ? area.Top - y : y >= area.Bottom ? y - area.Bottom + 1 : 0;
                    int row = y * width;
                    int interiorLeft = Math.Max(left, area.Left), interiorRight = Math.Min(right, area.Right);
                    if (dy == 0 && interiorRight > interiorLeft) Array.Clear(pixels, row + interiorLeft, interiorRight - interiorLeft);
                    else
                        for (int x = interiorLeft; x < interiorRight; x++) SetMinimum(pixels, row + x, falloff[dy * dy]);
                    for (int x = left; x < Math.Min(right, area.Left); x++)
                    { int dx = area.Left - x; SetMinimum(pixels, row + x, falloff[dx * dx + dy * dy]); }
                    for (int x = Math.Max(left, area.Right); x < right; x++)
                    { int dx = x - area.Right + 1; SetMinimum(pixels, row + x, falloff[dx * dx + dy * dy]); }
                }
            }
            return pixels;
        }

        private static void SetMinimum(int[] pixels, int index, int alpha)
        {
            if ((uint)pixels[index] >> 24 > alpha) pixels[index] = alpha << 24;
        }
    }
}
