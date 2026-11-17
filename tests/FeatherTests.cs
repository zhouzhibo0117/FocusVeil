using System;
using System.Collections.Generic;
using System.Drawing;

namespace FocusVeil.Tests
{
    internal static partial class Suite
    {
        private static void FeatherTests()
        {
            Run("Soft edges leave window contents fully clear and darken smoothly outward", delegate
            {
                FeatherMask mask = new FeatherMask(new Size(100, 100), new[] { new Rectangle(30, 30, 40, 40) }, 12);
                int[] pixels = mask.Pixels();
                for (int y = 30; y < 70; y++) for (int x = 30; x < 70; x++) Equal(MaskAlpha(mask, pixels, x, y), 0);
                int previous = 0;
                for (int x = 70; x <= 82; x++)
                {
                    int alpha = MaskAlpha(mask, pixels, x, 50); True(alpha >= previous); previous = alpha;
                }
                Equal(previous, 255); True(MaskAlpha(mask, pixels, 70, 50) < 15);
                Equal(MaskAlpha(mask, pixels, 29, 50), MaskAlpha(mask, pixels, 70, 50));
                True(MaskAlpha(mask, pixels, 29, 29) >= MaskAlpha(mask, pixels, 29, 50));
            });
            Run("Overlapping clear windows never create a dark feather seam", delegate
            {
                FeatherMask mask = new FeatherMask(new Size(120, 90), new[] { new Rectangle(20, 20, 40, 40), new Rectangle(50, 20, 40, 40) }, 12);
                int[] pixels = mask.Pixels();
                for (int x = 20; x < 90; x++) Equal(MaskAlpha(mask, pixels, x, 40), 0);
                True(MaskAlpha(mask, pixels, 90, 40) < 20);
            });
            Run("Rounded cutouts retain transparent contents and continuous corner falloff", delegate
            {
                Rectangle bounds = new Rectangle(30, 30, 50, 50);
                FeatherMask mask = new FeatherMask(new Size(120, 120), new WindowOutline(8).Areas(bounds), 12);
                int[] pixels = mask.Pixels();
                foreach (Rectangle band in new WindowOutline(8).Areas(bounds))
                    for (int y = band.Top; y < band.Bottom; y++) for (int x = band.Left; x < band.Right; x++) Equal(MaskAlpha(mask, pixels, x, y), 0);
                True(MaskAlpha(mask, pixels, 30, 30) > 0); True(MaskAlpha(mask, pixels, 30, 30) < 120);
            });
            Run("Feather geometry remains continuous at monitor boundaries", delegate
            {
                List<MonitorArea> monitors = new List<MonitorArea> { new MonitorArea("left", new Rectangle(0, 0, 100, 100)), new MonitorArea("right", new Rectangle(100, 0, 100, 100)) };
                List<MonitorPlan> plans = FocusRules.PlanWindows(monitors, new Rectangle(60, 20, 38, 60), null, new AppSettings(), true);
                FeatherMask left = new FeatherMask(new Size(100, 100), plans[0].FeatherCutouts, 12);
                FeatherMask right = new FeatherMask(new Size(100, 100), plans[1].FeatherCutouts, 12);
                int[] a = left.Pixels(), b = right.Pixels();
                True(MaskAlpha(left, a, 99, 50) < MaskAlpha(right, b, 0, 50));
                True(MaskAlpha(right, b, 0, 50) < 100); Equal(plans[1].Cutouts.Count, 0);
            });
            Run("Plain window motion reuses the same feather surface geometry", delegate
            {
                FeatherMask first = new FeatherMask(new Size(3840, 2160), new WindowOutline(8).Areas(new Rectangle(100, 100, 1200, 800)), 18);
                FeatherMask moved = new FeatherMask(new Size(3840, 2160), new WindowOutline(8).Areas(new Rectangle(700, 500, 1200, 800)), 18);
                True(first.SameShape(moved)); False(first.Bounds.Location == moved.Bounds.Location);
                False(first.SameShape(new FeatherMask(new Size(3840, 2160), new[] { new Rectangle(100, 100, 1000, 800) }, 18)));
            });
            Run("Taskbar exclusions remain hard while window edges are feathered", delegate
            {
                MonitorPlan plan = FocusRules.PlanWindows(new List<MonitorArea> { Primary }, new Rectangle(100, 100, 500, 400), null,
                    new AppSettings(), true, null, new[] { new Rectangle(0, 1400, 2560, 40) })[0];
                True(ClearAt(plan, 50, 1420)); Equal(plan.HardCutouts.Count, 1);
                False(Contains(plan.FeatherCutouts, 50, 1420)); True(Contains(plan.FeatherCutouts, 150, 150));
            });
            Run("Distant clear windows have independent feather surfaces while overlaps merge", delegate
            {
                List<FeatherMask> first = FeatherMask.Split(new Size(3840, 2160), new[] { new Rectangle(100, 100, 800, 600), new Rectangle(2400, 100, 800, 600) }, 12);
                Equal(first.Count, 2);
                List<FeatherMask> moved = FeatherMask.Split(new Size(3840, 2160), new[] { new Rectangle(150, 120, 800, 600), new Rectangle(2400, 100, 800, 600) }, 12);
                Equal(moved.Count, 2); True(first[0].SameShape(moved[0])); True(first[1].SameShape(moved[1]));
                List<FeatherMask> merged = FeatherMask.Split(new Size(3840, 2160), new[] { new Rectangle(100, 100, 800, 600), new Rectangle(900, 100, 800, 600) }, 12);
                Equal(merged.Count, 1);
            });
            Run("Many disconnected window regions have bounded edge windows without losing cutouts", delegate
            {
                List<Rectangle> islands = new List<Rectangle>();
                for (int y = 0; y < 5; y++) for (int x = 0; x < 8; x++) islands.Add(new Rectangle(20 + x * 50, 20 + y * 50, 10, 10));
                List<FeatherMask> masks = FeatherMask.Split(new Size(500, 350), islands, 8);
                True(masks.Count <= FeatherMask.MaximumComponents);
                List<int[]> pixels = new List<int[]>(); foreach (FeatherMask mask in masks) pixels.Add(mask.Pixels());
                foreach (Rectangle island in islands)
                {
                    int alpha = 255;
                    for (int i = 0; i < masks.Count; i++) alpha = Math.Min(alpha, MaskAlpha(masks[i], pixels[i], island.Left + 5, island.Top + 5));
                    Equal(alpha, 0);
                }
                for (int i = 0; i < masks.Count; i++) for (int j = i + 1; j < masks.Count; j++) False(masks[i].Bounds.IntersectsWith(masks[j].Bounds));
            });
            Run("Clipped and split feather surfaces preserve composite alpha across varied layouts", delegate
            {
                Random random = new Random(9201); Size screen = new Size(80, 60);
                for (int layout = 0; layout < 60; layout++)
                {
                    List<Rectangle> areas = new List<Rectangle>();
                    for (int i = 0; i < 6; i++) areas.Add(new Rectangle(random.Next(-30, 100), random.Next(-30, 80), random.Next(1, 45), random.Next(1, 40)));
                    FeatherMask composite = new FeatherMask(screen, areas, 8); int[] expected = composite.Pixels();
                    List<FeatherMask> masks = FeatherMask.Split(screen, areas, 8);
                    List<int[]> surfaces = new List<int[]>(); foreach (FeatherMask mask in masks) surfaces.Add(mask.Pixels());
                    for (int y = 0; y < screen.Height; y++) for (int x = 0; x < screen.Width; x++)
                    {
                        int alpha = 255;
                        for (int i = 0; i < masks.Count; i++) alpha = Math.Min(alpha, MaskAlpha(masks[i], surfaces[i], x, y));
                        Equal(alpha, MaskAlpha(composite, expected, x, y));
                    }
                }
            });
        }
        private static int MaskAlpha(FeatherMask mask, int[] pixels, int x, int y)
        {
            if (!mask.Bounds.Contains(x, y)) return 255;
            return (int)((uint)pixels[(y - mask.Bounds.Top) * mask.Bounds.Width + x - mask.Bounds.Left] >> 24);
        }
    }
}
