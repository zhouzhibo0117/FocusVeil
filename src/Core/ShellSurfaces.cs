using System;

namespace FocusVeil
{
    public static class ShellSurfaces
    {
        public static bool IsDesktopOrTaskbar(string className)
        {
            return className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd" ||
                className == "Shell_SecondaryTrayWnd" || className == "XamlExplorerHostIslandWindow";
        }
        public static bool IsFlyoutClass(string className)
        {
            return className == "NotifyIconOverflowWindow" || className == "TopLevelWindowForOverflowXamlIsland" ||
                className == "ControlCenterWindow" || className == "TaskListThumbnailWnd" ||
                className == "TaskListOverlayWnd" || className == "MultitaskingViewFrame" || className == "TaskSwitcherWnd";
        }
        public static bool IsTaskbarHoverSurface(string className, string ownerClassName, int width, int height, bool noActivate)
        {
            bool taskbarOwned = ownerClassName == "Shell_TrayWnd" || ownerClassName == "Shell_SecondaryTrayWnd" ||
                ownerClassName == "NotifyIconOverflowWindow" || ownerClassName == "TopLevelWindowForOverflowXamlIsland";
            if (!taskbarOwned || width <= 0 || height <= 0) return false;
            if (className == "tooltips_class32") return true;
            bool smallPopup = className == "Xaml_WindowedPopupClass" || className == "Windows.UI.Core.CoreWindow" ||
                className == "NativeHWNDHost" || className == "TopLevelWindowForOverflowXamlIsland";
            return smallPopup && noActivate && width <= 480 && height <= 200;
        }
        public static bool IsShellProcess(string executable)
        {
            string name = FileName(executable);
            return name == "startmenuexperiencehost.exe" || name == "searchhost.exe" || name == "searchapp.exe" ||
                name == "shellexperiencehost.exe" || name == "sihost.exe" || name == "lockapp.exe";
        }
        public static bool IsFlyout(string className, string executable)
        {
            if (IsFlyoutClass(className)) return true;
            if (IsDesktopOrTaskbar(className)) return false;
            // Shell hosts also create background/input infrastructure windows.
            // A visible infrastructure HWND alone must not suspend dimming.
            if (IsShellProcess(executable))
                return className == "Windows.UI.Core.CoreWindow" || className == "NativeHWNDHost" || className == "Xaml_WindowedPopupClass";
            // XAML popup classes are also used by ordinary applications. Only
            // Explorer's instances represent system flyouts and tray menus.
            return FileName(executable) == "explorer.exe" &&
                (className == "Xaml_WindowedPopupClass" || className == "Windows.UI.Core.CoreWindow" || className == "#32768");
        }
        private static string FileName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int slash = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            return path.Substring(slash + 1).ToLowerInvariant();
        }
    }
}
