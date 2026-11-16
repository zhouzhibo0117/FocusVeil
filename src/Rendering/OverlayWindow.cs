using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FocusVeil
{
    internal sealed class OverlayWindow : Form
    {
        private readonly Rectangle monitorBounds;
        private List<Rectangle> previousCutouts;
        private int currentAlpha;
        private int targetAlpha;
        private int startAlpha;
        private long transitionStart;
        private bool displayed;
        internal readonly string MonitorId;
        internal bool IsAnimating { get { return currentAlpha != targetAlpha; } }

        internal OverlayWindow(MonitorArea monitor)
        {
            try
            {
                MonitorId = monitor.Id;
                monitorBounds = monitor.Bounds;
                AutoScaleMode = AutoScaleMode.None;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = Color.Black;
                Text = "FocusVeil Overlay";
                SetStyle(ControlStyles.Selectable, false);
                // Accessing Handle creates a hidden window without activating it.
                Ensure(NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST,
                    monitorBounds.X, monitorBounds.Y, monitorBounds.Width, monitorBounds.Height,
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER));
                Ensure(NativeMethods.SetLayeredWindowAttributes(Handle, 0, 0, 2));
            }
            catch { Dispose(); throw; }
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

        internal void Apply(MonitorPlan plan, int dimPercent, bool smooth, long now, bool raise = true)
        {
            if (plan.Visible && !SameCutouts(previousCutouts, plan.Cutouts))
            {
                Region newRegion = new Region(new Rectangle(Point.Empty, monitorBounds.Size));
                if (plan.Cutouts.Count != 0)
                    using (GraphicsPath holes = new GraphicsPath(FillMode.Winding))
                    {
                        // Union all outline bands in one native operation. Winding
                        // fill preserves overlapping holes without cancelling them.
                        holes.AddRectangles(plan.Cutouts.ToArray()); newRegion.Exclude(holes);
                    }
                Region previousRegion = Region;
                Region = newRegion;
                if (previousRegion != null) previousRegion.Dispose();
                previousCutouts = new List<Rectangle>(plan.Cutouts);
            }
            int nextAlpha = plan.Visible ? (int)Math.Round(dimPercent * 255.0 / 100) : 0;
            if (targetAlpha != nextAlpha)
            {
                startAlpha = currentAlpha;
                targetAlpha = nextAlpha;
                transitionStart = now;
            }
            bool justShown = plan.Visible && !displayed;
            if (justShown)
            {
                NativeMethods.ShowWindow(Handle, 4); // SW_SHOWNOACTIVATE
                displayed = true;
            }
            if (plan.Visible && (raise || justShown))
                Ensure(NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER));
            Animate(smooth, now);
        }

        internal void Animate(bool smooth, long now)
        {
            double progress = smooth ? Math.Min(1, Math.Max(0, (now - transitionStart) / 150.0)) : 1;
            double eased = progress * progress * (3 - 2 * progress);
            int alpha = (int)Math.Round(startAlpha + (targetAlpha - startAlpha) * eased);
            if (alpha != currentAlpha)
            {
                Ensure(NativeMethods.SetLayeredWindowAttributes(Handle, 0, (byte)alpha, 2));
                currentAlpha = alpha;
            }
            if (targetAlpha == 0 && currentAlpha == 0 && displayed) HideImmediately();
        }

        internal void HideImmediately()
        {
            NativeMethods.ShowWindow(Handle, 0);
            displayed = false;
            targetAlpha = currentAlpha = startAlpha = 0;
            NativeMethods.SetLayeredWindowAttributes(Handle, 0, 0, 2);
        }

        private static bool SameCutouts(IList<Rectangle> left, IList<Rectangle> right)
        {
            if (left == null || left.Count != right.Count) return false;
            for (int index = 0; index < left.Count; index++) if (left[index] != right[index]) return false;
            return true;
        }

        private static void Ensure(bool succeeded)
        {
            if (!succeeded) throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WM_NCHITTEST) { message.Result = new IntPtr(-1); return; }
            if (message.Msg == NativeMethods.WM_MOUSEACTIVATE) { message.Result = new IntPtr(3); return; }
            // The display manager owns physical monitor bounds, not WinForms' suggested DPI rectangle.
            if (message.Msg == NativeMethods.WM_DPICHANGED) { message.Result = IntPtr.Zero; return; }
            base.WndProc(ref message);
        }
    }
}
