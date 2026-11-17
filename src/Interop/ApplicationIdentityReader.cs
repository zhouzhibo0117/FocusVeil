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
        private sealed class WindowEntry
        {
            internal uint ProcessId;
            internal string AppUserModelId;
            internal long Expires;
        }
        private readonly Dictionary<uint, Entry> cache = new Dictionary<uint, Entry>();
        private readonly Dictionary<IntPtr, WindowEntry> windowCache = new Dictionary<IntPtr, WindowEntry>();
        private readonly Stopwatch clock = Stopwatch.StartNew();

        internal ApplicationIdentity ForWindow(IntPtr window)
        {
            uint processId;
            NativeMethods.GetWindowThreadProcessId(window, out processId);
            ApplicationIdentity processIdentity = ForProcess(processId);
            ApplicationIdentity identity = processIdentity.ForWindow(ForWindowAppUserModelId(window, processId));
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

        private string ForWindowAppUserModelId(IntPtr window, uint processId)
        {
            long now = clock.ElapsedMilliseconds;
            WindowEntry entry;
            if (windowCache.TryGetValue(window, out entry) && entry.ProcessId == processId && entry.Expires > now)
                return entry.AppUserModelId;
            if (windowCache.Count > 512) windowCache.Clear();
            string appId = ReadWindowAppUserModelId(window);
            windowCache[window] = new WindowEntry { ProcessId = processId, AppUserModelId = appId, Expires = now + 2000 };
            return appId;
        }

        private static string ReadWindowAppUserModelId(IntPtr window)
        {
            IPropertyStore store = null;
            PropVariant value = new PropVariant();
            try
            {
                Guid iid = typeof(IPropertyStore).GUID;
                if (SHGetPropertyStoreForWindow(window, ref iid, out store) != 0 || store == null) return null;
                PropertyKey key = new PropertyKey
                {
                    FormatId = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
                    PropertyId = 5
                };
                if (store.GetValue(ref key, out value) != 0 || (value.Type != 31 && value.Type != 8) || value.Pointer == IntPtr.Zero)
                    return null;
                return System.Runtime.InteropServices.Marshal.PtrToStringUni(value.Pointer);
            }
            catch (System.Runtime.InteropServices.COMException) { return null; }
            finally
            {
                try { PropVariantClear(ref value); }
                catch (System.Runtime.InteropServices.COMException) { }
                if (store != null && System.Runtime.InteropServices.Marshal.IsComObject(store))
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(store);
            }
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct PropertyKey
        {
            internal Guid FormatId;
            internal uint PropertyId;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit, Size = 24)]
        private struct PropVariant
        {
            [System.Runtime.InteropServices.FieldOffset(0)] internal ushort Type;
            [System.Runtime.InteropServices.FieldOffset(8)] internal IntPtr Pointer;
        }

        [System.Runtime.InteropServices.ComImport]
        [System.Runtime.InteropServices.Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        [System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [System.Runtime.InteropServices.PreserveSig] int GetCount(out uint count);
            [System.Runtime.InteropServices.PreserveSig] int GetAt(uint index, out PropertyKey key);
            [System.Runtime.InteropServices.PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
            [System.Runtime.InteropServices.PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
            [System.Runtime.InteropServices.PreserveSig] int Commit();
        }

        [System.Runtime.InteropServices.DllImport("shell32.dll", PreserveSig = true)]
        private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid iid, out IPropertyStore store);
        [System.Runtime.InteropServices.DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropVariant value);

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
