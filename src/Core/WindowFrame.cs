using System;
using System.Drawing;

namespace FocusVeil
{
    // DWM frame bounds can trail a moving window. Learn its invisible border once,
    // then derive the current visible rectangle from immediate GetWindowRect data.
    public sealed class WindowFrame
    {
        private readonly int left, top, right, bottom;
        private readonly uint dpi;
        public WindowFrame(Rectangle outer, Rectangle visible, uint dpi)
        {
            int width = outer.Width - visible.Width, height = outer.Height - visible.Height;
            int l = visible.Left - outer.Left, r = outer.Right - visible.Right;
            int t = visible.Top - outer.Top, b = outer.Bottom - visible.Bottom;
            // If DWM reports an older position, use size differences rather than
            // mistaking the distance travelled for an invisible window border.
            bool horizontalValid = l >= 0 && r >= 0 && l <= 64 && r <= 64 && Math.Abs(l - r) <= 2;
            if (!horizontalValid) { l = width >= 0 && width <= 128 ? width / 2 : 0; r = l; }
            int border = (l + r) / 2;
            if (t < 0 || b < 0 || t > 64 || b > 64 || (border > 0 && Math.Abs(b - border) > 2))
            {
                b = height >= 0 && height <= 128 ? Math.Min(border, height) : 0;
                t = height >= 0 && height <= 128 ? Math.Min(64, height - b) : 0;
            }
            left = l; right = r; top = t; bottom = b;
            this.dpi = dpi == 0 ? 96 : dpi;
        }
        public Rectangle VisibleBounds(Rectangle outer, uint currentDpi)
        {
            double scale = (currentDpi == 0 ? dpi : currentDpi) / (double)dpi;
            int l = (int)Math.Round(left * scale), t = (int)Math.Round(top * scale);
            int r = (int)Math.Round(right * scale), b = (int)Math.Round(bottom * scale);
            if (outer.Width <= l + r || outer.Height <= t + b) return outer;
            return Rectangle.FromLTRB(outer.Left + l, outer.Top + t, outer.Right - r, outer.Bottom - b);
        }
        public static bool IsSynchronized(Rectangle outer, Rectangle visible, uint dpi)
        {
            int maximum = (int)Math.Ceiling(32 * (dpi == 0 ? 96 : dpi) / 96.0);
            return visible.Width > 1 && visible.Height > 1 &&
                visible.Left >= outer.Left - 2 && visible.Top >= outer.Top - 2 && visible.Right <= outer.Right + 2 && visible.Bottom <= outer.Bottom + 2 &&
                visible.Left - outer.Left <= maximum && visible.Top - outer.Top <= maximum &&
                outer.Right - visible.Right <= maximum && outer.Bottom - visible.Bottom <= maximum;
        }
        public static bool CanInferMovingFrame(Rectangle outer, Rectangle visible, uint dpi)
        {
            int maximum = (int)Math.Ceiling(64 * (dpi == 0 ? 96 : dpi) / 96.0);
            return outer.Width > 1 && outer.Height > 1 && visible.Width > 1 && visible.Height > 1 &&
                outer.Width >= visible.Width && outer.Width - visible.Width <= maximum &&
                outer.Height >= visible.Height && outer.Height - visible.Height <= maximum;
        }
    }
}
