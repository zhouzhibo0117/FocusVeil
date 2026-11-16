using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("FocusVeil · 轻幕")]
[assembly: AssemblyDescription("Desktop window dimmer for Windows")]
[assembly: AssemblyCompany("FocusVeil")]
[assembly: AssemblyProduct("FocusVeil")]
[assembly: AssemblyCopyright("Copyright © 2026 FocusVeil contributors")]
[assembly: AssemblyVersion(FocusVeil.AppVersion.AssemblyVersion)]
[assembly: AssemblyFileVersion(FocusVeil.AppVersion.AssemblyVersion)]
[assembly: ComVisible(false)]

namespace FocusVeil
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            try { Run(args); }
            catch (Exception error)
            {
                ErrorLog.Write(error);
                string language = "zh-CN";
                try { language = new SettingsStore(AppPaths.SettingsFile).Load().Language; }
                catch (Exception readError) { ErrorLog.Write(readError); }
                MessageBox.Show(TextCatalog.Format(language, "FatalError", error.Message), TextCatalog.Get(language, "AppTitle"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private static void Run(string[] args)
        {
            NativeMethods.EnableDpiAwareness();
            using (Mutex instance = new Mutex(false, @"Local\FocusVeil.Instance.v1"))
            using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\FocusVeil.Show.v1"))
            {
                bool ownsMutex;
                try { ownsMutex = instance.WaitOne(0); }
                catch (AbandonedMutexException) { ownsMutex = true; }
                if (!ownsMutex) { signal.Set(); return; }
                FocusApplication context = null;
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    bool background = Array.IndexOf(args, "--background") >= 0;
                    context = new FocusApplication(background, signal);
                    Application.Run(context);
                }
                finally
                {
                    try { if (context != null) context.Dispose(); }
                    finally { instance.ReleaseMutex(); }
                }
            }
        }
    }
}
