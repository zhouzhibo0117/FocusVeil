using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FocusVeil
{
    internal static class RunningApplications
    {
        internal static List<ApplicationChoice> Read()
        {
            List<ApplicationChoice> result = new List<ApplicationChoice>();
            ApplicationIdentityReader reader = new ApplicationIdentityReader();
            uint ownProcess;
            using (Process process = Process.GetCurrentProcess()) ownProcess = (uint)process.Id;
            NativeMethods.EnumWindows(delegate(IntPtr window, IntPtr parameter)
            {
                if (!NativeMethods.IsWindowVisible(window)) return true;
                string className = NativeMethods.ClassName(window);
                long style = NativeMethods.ExtendedStyle(window);
                if (!WindowHighlighting.IsApplicationWindow(className, (style & NativeMethods.WS_EX_TRANSPARENT) != 0,
                    (style & NativeMethods.WS_EX_NOACTIVATE) != 0) || (style & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;
                ApplicationIdentity identity = reader.ForWindow(window);
                if (identity.ProcessId == ownProcess || (string.IsNullOrEmpty(identity.ExecutablePath) && string.IsNullOrEmpty(identity.AppUserModelId)) ||
                    ShellSurfaces.IsShellProcess(identity.ExecutablePath)) return true;
                foreach (ApplicationChoice prior in result) if (prior.Identity.Matches(identity)) return true;
                result.Add(new ApplicationChoice(identity));
                return true;
            }, IntPtr.Zero);
            result.Sort(delegate(ApplicationChoice first, ApplicationChoice second) { return string.Compare(first.Name, second.Name, StringComparison.CurrentCultureIgnoreCase); });
            return result;
        }
    }
}
