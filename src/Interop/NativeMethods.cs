using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;

namespace FocusVeil
{
    internal static class NativeMethods
    {
        internal const int WM_HOTKEY = 0x0312;
        internal const int WM_NCHITTEST = 0x0084;
        internal const int WM_MOUSEACTIVATE = 0x0021;
        internal const int WM_DISPLAYCHANGE = 0x007E;
        internal const int WM_DPICHANGED = 0x02E0;
        internal const int WS_EX_TRANSPARENT = 0x20;
        internal const int WS_EX_TOOLWINDOW = 0x80;
        internal const int WS_EX_LAYERED = 0x80000;
        internal const int WS_EX_NOACTIVATE = 0x8000000;
        internal const int WS_EX_TOPMOST = 8;
        internal const uint SWP_NOACTIVATE = 0x10;
        internal const uint SWP_NOOWNERZORDER = 0x200;
        internal const uint SWP_SHOWWINDOW = 0x40;
        internal const uint SWP_NOSIZE = 1;
        internal const uint SWP_NOMOVE = 2;
        internal const uint SWP_NOZORDER = 4;
        internal const uint EVENT_SYSTEM_FOREGROUND = 3;
        internal const uint EVENT_SYSTEM_MOVESIZESTART = 10;
        internal const uint EVENT_SYSTEM_MOVESIZEEND = 11;
        internal const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        internal const uint EVENT_OBJECT_SHOW = 0x8002;
        internal const uint EVENT_OBJECT_HIDE = 0x8003;
        internal const uint EVENT_OBJECT_DESTROY = 0x8001;
        internal const uint EVENT_SYSTEM_MINIMIZESTART = 0x16;
        internal const uint EVENT_SYSTEM_MINIMIZEEND = 0x17;
        internal const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        internal const int DWMWA_CLOAKED = 14;
        internal static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int Left, Top, Right, Bottom;
            internal Rectangle ToRectangle() { return Rectangle.FromLTRB(Left, Top, Right, Bottom); }
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct GUITHREADINFO
        {
            internal int Size;
            internal uint Flags;
            internal IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
            internal RECT CaretBounds;
        }
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO info);
        internal static bool TryGetGuiThreadInfo(IntPtr window, out GUITHREADINFO info)
        {
            info = new GUITHREADINFO { Size = Marshal.SizeOf(typeof(GUITHREADINFO)) };
            uint process; uint thread = GetWindowThreadProcessId(window, out process);
            return thread != 0 && GetGUIThreadInfo(thread, ref info);
        }

        internal delegate void WinEventDelegate(IntPtr hook, uint eventType, IntPtr window,
            int objectId, int childId, uint eventThread, uint eventTime);
        internal delegate bool EnumWindowsDelegate(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] private static extern int GetWindowRgn(IntPtr window, IntPtr region);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr window, uint command);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr window, out RECT rectangle);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr64(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong32(IntPtr window, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetClassName(IntPtr window, StringBuilder value, int capacity);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWindowsDelegate callback, IntPtr parameter);
        [DllImport("user32.dll")] internal static extern bool EnumChildWindows(IntPtr parent, EnumWindowsDelegate callback, IntPtr parameter);
        [DllImport("kernel32.dll", SetLastError = true)] internal static extern IntPtr OpenProcess(uint access, bool inheritHandle, uint processId);
        [DllImport("kernel32.dll")] internal static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path, ref uint length);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] internal static extern int GetApplicationUserModelId(IntPtr process, ref uint length, StringBuilder appId);
        [DllImport("user32.dll")] internal static extern bool GetLayeredWindowAttributes(IntPtr window, out uint colorKey, out byte alpha, out uint flags);
        [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetWinEventHook(uint first, uint last,
            IntPtr module, WinEventDelegate callback, uint processId, uint threadId, uint flags);
        [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool SetWindowPos(IntPtr window, IntPtr after,
            int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(IntPtr window, int command);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool SetLayeredWindowAttributes(IntPtr window, uint colorKey, byte alpha, uint flags);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] private static extern int GetFrame(IntPtr window, int attribute, out RECT value, int size);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] private static extern int GetCloaked(IntPtr window, int attribute, out int value, int size);
        [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")] private static extern int SetDwmAttribute(IntPtr window, int attribute, ref int value, int size);
        internal static void SetDarkFrame(IntPtr window, bool dark)
        {
            int value = dark ? 1 : 0;
            SetDwmAttribute(window, 20, ref value, sizeof(int));
        }

        internal static bool TryReadFrame(IntPtr window, out WindowFrame frame, out Rectangle outer, bool moving = false)
        {
            frame = null; outer = Rectangle.Empty;
            RECT nativeOuter; Rectangle visible;
            if (!GetWindowRect(window, out nativeOuter) || !TryGetVisibleBounds(window, out visible)) return false;
            outer = nativeOuter.ToRectangle();
            uint dpi = WindowDpi(window);
            if (!WindowFrame.IsSynchronized(outer, visible, dpi) && !(moving && WindowFrame.CanInferMovingFrame(outer, visible, dpi))) return false;
            frame = new WindowFrame(outer, visible, WindowDpi(window));
            return true;
        }

        internal static WindowOutline ReadOutline(IntPtr window, Rectangle outer, Rectangle visible)
        {
            // App-defined shapes can have different radii or even nonrectangular
            // outlines. GetWindowRgn coordinates include the nonclient frame.
            IntPtr handle = CreateRectRgn(0, 0, 0, 0);
            try
            {
                if (handle != IntPtr.Zero && GetWindowRgn(window, handle) > 1)
                {
                    using (Region region = Region.FromHrgn(handle))
                    using (Matrix transform = new Matrix())
                    {
                        transform.Translate(outer.Left - visible.Left, outer.Top - visible.Top);
                        RectangleF[] scans = region.GetRegionScans(transform);
                        if (scans.Length > 0 && scans.Length <= 1024)
                        {
                            System.Collections.Generic.List<Rectangle> areas = new System.Collections.Generic.List<Rectangle>();
                            foreach (RectangleF scan in scans) areas.Add(Rectangle.Round(scan));
                            return new WindowOutline(areas);
                        }
                    }
                }
            }
            finally { if (handle != IntPtr.Zero) DeleteObject(handle); }
            int preference;
            if (GetCloaked(window, 33, out preference, sizeof(int)) != 0) return null; // DWMWA_WINDOW_CORNER_PREFERENCE
            Rectangle workArea = System.Windows.Forms.Screen.FromHandle(window).WorkingArea;
            long style = IntPtr.Size == 8 ? GetWindowLongPtr64(window, -16).ToInt64() : GetWindowLong32(window, -16);
            bool framed = (style & 0x00C00000L) != 0 || (style & 0x00040000L) != 0;
            bool snapped = visible.Top <= workArea.Top + 1 && visible.Bottom >= workArea.Bottom - 1 &&
                (visible.Left <= workArea.Left + 1 || visible.Right >= workArea.Right - 1);
            int radius = WindowOutline.CornerRadius(preference, WindowDpi(window), IsZoomed(window) || snapped, framed);
            return radius == 0 ? null : new WindowOutline(radius);
        }

        internal static string ClassName(IntPtr window)
        {
            StringBuilder text = new StringBuilder(256);
            GetClassName(window, text, text.Capacity);
            return text.ToString();
        }

        internal static long ExtendedStyle(IntPtr window)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(window, -20).ToInt64() : GetWindowLong32(window, -20);
        }

        internal static uint WindowDpi(IntPtr window)
        {
            try { uint dpi = GetDpiForWindow(window); return dpi == 0 ? 96 : dpi; }
            catch (EntryPointNotFoundException) { return 96; }
        }

        internal static bool TryGetVisibleBounds(IntPtr window, out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            if (window == IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window)) return false;
            uint colorKey, layerFlags;
            byte alpha;
            if (GetLayeredWindowAttributes(window, out colorKey, out alpha, out layerFlags) && (layerFlags & 2) != 0 && alpha == 0) return false;
            int cloaked;
            if (GetCloaked(window, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
            RECT rectangle;
            if (GetFrame(window, DWMWA_EXTENDED_FRAME_BOUNDS, out rectangle, Marshal.SizeOf(typeof(RECT))) != 0 &&
                !GetWindowRect(window, out rectangle)) return false;
            bounds = rectangle.ToRectangle();
            return bounds.Width > 1 && bounds.Height > 1;
        }

        internal static void EnableDpiAwareness()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; }
            catch (EntryPointNotFoundException) { }
            SetProcessDPIAware();
        }
    }
}
