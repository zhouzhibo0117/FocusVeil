using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace FocusVeil
{
    internal sealed class ApplicationIdentityReader
    {
        private sealed class Entry
        {
            internal ApplicationIdentity Identity;
            internal long Expires;
        }
        private readonly Dictionary<uint, Entry> cache = new Dictionary<uint, Entry>();
        private readonly Stopwatch clock = Stopwatch.StartNew();

        internal ApplicationIdentity ForWindow(IntPtr window)
        {
            uint processId;
            NativeMethods.GetWindowThreadProcessId(window, out processId);
            ApplicationIdentity identity = ForProcess(processId);
            if (NativeMethods.ClassName(window) != "ApplicationFrameWindow") return identity;

            // Older Store apps expose an ApplicationFrameHost top-level window. Resolve its
            // actual content process rather than grouping unrelated Store apps by the host.
            ApplicationIdentity contentIdentity = null;
            NativeMethods.EnumChildWindows(window, delegate(IntPtr child, IntPtr parameter)
            {
                uint childProcessId;
                NativeMethods.GetWindowThreadProcessId(child, out childProcessId);
                if (childProcessId == 0 || childProcessId == processId || !NativeMethods.IsWindowVisible(child)) return true;
                ApplicationIdentity childIdentity = ForProcess(childProcessId);
                if (string.IsNullOrEmpty(childIdentity.ExecutablePath) && string.IsNullOrEmpty(childIdentity.AppUserModelId)) return true;
                contentIdentity = childIdentity;
                return false;
            }, IntPtr.Zero);
            return contentIdentity ?? identity;
        }

        private ApplicationIdentity ForProcess(uint processId)
        {
            Entry entry;
            long now = clock.ElapsedMilliseconds;
            if (cache.TryGetValue(processId, out entry) && entry.Expires > now) return entry.Identity;
            if (cache.Count > 256) cache.Clear();
            ApplicationIdentity identity = new ApplicationIdentity { ProcessId = processId };
            IntPtr process = NativeMethods.OpenProcess(0x1000, false, processId); // QUERY_LIMITED_INFORMATION
            if (process != IntPtr.Zero)
            {
                try
                {
                    StringBuilder path = new StringBuilder(32768);
                    uint capacity = (uint)path.Capacity;
                    if (NativeMethods.QueryFullProcessImageName(process, 0, path, ref capacity)) identity.ExecutablePath = path.ToString();
                    uint appIdLength = 0;
                    if (NativeMethods.GetApplicationUserModelId(process, ref appIdLength, null) == 122 && appIdLength > 0 && appIdLength < 32768)
                    {
                        StringBuilder appId = new StringBuilder((int)appIdLength);
                        if (NativeMethods.GetApplicationUserModelId(process, ref appIdLength, appId) == 0) identity.AppUserModelId = appId.ToString();
                    }
                }
                finally { NativeMethods.CloseHandle(process); }
            }
            cache[processId] = new Entry { Identity = identity, Expires = now + 2000 };
            return identity;
        }
    }
}
