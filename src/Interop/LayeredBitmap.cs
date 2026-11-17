using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace FocusVeil
{
    internal sealed class LayeredBitmap : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PointValue { internal int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct SizeValue { internal int Width, Height; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend { internal byte Operation, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            internal uint Size;
            internal int Width, Height;
            internal ushort Planes, BitCount;
            internal uint Compression, ImageSize;
            internal int XPixels, YPixels;
            internal uint ColorsUsed, ImportantColors;
        }
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll", SetLastError = true)] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr value);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destination,
            ref PointValue position, ref SizeValue size, IntPtr source, ref PointValue origin, uint colorKey, ref Blend blend, uint flags);

        private IntPtr dc, bitmap, previous;
        private readonly Size size;

        internal LayeredBitmap(Size size, int[] pixels)
        {
            this.size = size;
            if (size.Width <= 0 || size.Height <= 0 || pixels.Length != checked(size.Width * size.Height)) throw new ArgumentException("Invalid alpha surface.");
            try
            {
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) Fail();
                BitmapInfo info = new BitmapInfo { Size = (uint)Marshal.SizeOf(typeof(BitmapInfo)), Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32 };
                IntPtr bits;
                bitmap = CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
                if (bitmap == IntPtr.Zero || bits == IntPtr.Zero) Fail();
                previous = SelectObject(dc, bitmap);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1)) Fail();
                Marshal.Copy(pixels, 0, bits, pixels.Length);
            }
            catch { Dispose(); throw; }
        }

        internal void Publish(IntPtr window, Point location, byte alpha)
        {
            PointValue position = new PointValue { X = location.X, Y = location.Y }, origin = new PointValue();
            SizeValue dimensions = new SizeValue { Width = size.Width, Height = size.Height };
            Blend blend = new Blend { Alpha = alpha, Format = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, ref position, ref dimensions, dc, ref origin, 0, ref blend, 2)) Fail();
        }

        private static void Fail() { throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()); }
        public void Dispose()
        {
            if (dc != IntPtr.Zero && previous != IntPtr.Zero && previous != new IntPtr(-1)) SelectObject(dc, previous);
            if (bitmap != IntPtr.Zero) { DeleteObject(bitmap); bitmap = IntPtr.Zero; }
            if (dc != IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; }
            previous = IntPtr.Zero;
        }
    }
}
