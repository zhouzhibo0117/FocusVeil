using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace FocusVeil
{
    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        private readonly List<int> registered = new List<int>();
        internal event Action<int> HotkeyPressed;
        internal event EventHandler DisplayChanged;

        internal MessageWindow()
        {
            CreateHandle(new CreateParams { Caption = "FocusVeil.MessageHost", ExStyle = NativeMethods.WS_EX_TOOLWINDOW });
        }

        internal bool Register(int id, Keys key)
        {
            // MOD_CONTROL | MOD_ALT | MOD_NOREPEAT
            bool success = NativeMethods.RegisterHotKey(Handle, id, 0x4003, (uint)key);
            if (success) registered.Add(id);
            return success;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WM_HOTKEY)
            { if (HotkeyPressed != null) HotkeyPressed(message.WParam.ToInt32()); return; }
            if (message.Msg == NativeMethods.WM_DISPLAYCHANGE && DisplayChanged != null)
                DisplayChanged(this, EventArgs.Empty);
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            foreach (int id in registered) NativeMethods.UnregisterHotKey(Handle, id);
            registered.Clear();
            DestroyHandle();
        }
    }
}
