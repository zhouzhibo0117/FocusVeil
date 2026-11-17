using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FocusVeil
{
    // Kept separate from the solid overlay: SetLayeredWindowAttributes and
    // UpdateLayeredWindow cannot be mixed on the same layered window.
    internal sealed class FeatherWindow : Form
    {
        private readonly Rectangle monitor;
        private FeatherMask mask;
        private LayeredBitmap surface;
        private Point location;
        private int alpha = -1;
        private bool dirty, displayed;
        internal int SurfaceBuildCount { get; private set; }
        internal FeatherMask Mask { get { return mask; } }

        internal FeatherWindow(Rectangle monitor)
        {
            this.monitor = monitor;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "FocusVeil Edge";
            SetStyle(ControlStyles.Selectable, false);
            IntPtr created = Handle;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE |
                    NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOPMOST;
                return parameters;
            }
        }

        internal void SetGeometry(FeatherMask next, IList<Rectangle> hardCutouts)
        {
            if (next.Bounds.IsEmpty) { mask = null; HideEdge(); return; }
            if (!next.SameShape(mask) || surface == null)
            {
                LayeredBitmap replacement = new LayeredBitmap(next.Bounds.Size, next.Pixels());
                if (surface != null) surface.Dispose();
                surface = replacement; dirty = true; SurfaceBuildCount++;
            }
            mask = next;
            location = new Point(monitor.Left + next.Bounds.Left, monitor.Top + next.Bounds.Top);
            using (GraphicsPath envelope = new GraphicsPath(FillMode.Winding))
            {
                foreach (Rectangle area in next.Areas) { Rectangle expanded = area; expanded.Inflate(next.Radius, next.Radius); envelope.AddRectangle(expanded); }
                Region region = new Region(envelope);
                foreach (Rectangle hard in hardCutouts) { Rectangle local = hard; local.Offset(-next.Bounds.Left, -next.Bounds.Top); region.Exclude(local); }
                Region previous = Region; Region = region; if (previous != null) previous.Dispose();
            }
            Ensure(NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, location.X, location.Y, next.Bounds.Width, next.Bounds.Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER));
        }

        internal void SetAlpha(int value)
        {
            if (mask == null || surface == null) return;
            if (dirty || alpha != value) { surface.Publish(Handle, location, (byte)value); alpha = value; dirty = false; }
        }

        internal void ShowEdge(bool raise)
        {
            if (mask == null || surface == null) return;
            bool justShown = !displayed;
            if (justShown) { NativeMethods.ShowWindow(Handle, 4); displayed = true; }
            if (raise || justShown) Ensure(NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER));
        }

        internal void HideEdge()
        { NativeMethods.ShowWindow(Handle, 0); displayed = false; }

        internal void ReleaseSurface()
        {
            HideEdge(); mask = null; dirty = false; alpha = -1;
            if (surface != null) { surface.Dispose(); surface = null; }
        }

        private static void Ensure(bool success)
        { if (!success) throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error()); }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WM_NCHITTEST) { message.Result = new IntPtr(-1); return; }
            if (message.Msg == NativeMethods.WM_MOUSEACTIVATE) { message.Result = new IntPtr(3); return; }
            if (message.Msg == NativeMethods.WM_DPICHANGED) { message.Result = IntPtr.Zero; return; }
            base.WndProc(ref message);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && surface != null) { surface.Dispose(); surface = null; }
            base.Dispose(disposing);
        }
    }
}
