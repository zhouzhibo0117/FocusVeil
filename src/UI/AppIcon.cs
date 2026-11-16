using System.Drawing;
using System.IO;
using System.Reflection;

namespace FocusVeil
{
    internal static class AppIcon
    {
        internal static Icon Load()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FocusVeil.ico"))
            {
                if (stream != null)
                    using (Icon icon = new Icon(stream)) return (Icon)icon.Clone();
            }
            return (Icon)SystemIcons.Application.Clone();
        }
    }
}
