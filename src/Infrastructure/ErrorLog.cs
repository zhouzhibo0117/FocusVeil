using System;
using System.IO;

namespace FocusVeil
{
    internal static class ErrorLog
    {
        private static readonly object gate = new object();
        internal static void Write(Exception error)
        {
            try
            {
                lock (gate)
                {
                    Directory.CreateDirectory(AppPaths.DataDirectory);
                    string path = Path.Combine(AppPaths.DataDirectory, "error.log");
                    if (File.Exists(path) && new FileInfo(path).Length > 1024 * 1024)
                    {
                        string previous = path + ".1";
                        if (File.Exists(previous)) File.Delete(previous);
                        File.Move(path, previous);
                    }
                    File.AppendAllText(path, DateTime.Now.ToString("s") + "\r\n" + error + "\r\n\r\n");
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
        }
    }
}
