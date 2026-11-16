using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace FocusVeil
{
    public static class TextCatalog
    {
        private static readonly Dictionary<string, string[]> entries = new Dictionary<string, string[]>
        {
            { "AppTitle", new[] { "轻幕 · FocusVeil", "FocusVeil" } },
            { "AppName", new[] { "轻幕", "FocusVeil" } },
            { "NavFocus", new[] { "专注", "Focus" } },
            { "NavPreferences", new[] { "偏好设置", "Preferences" } },
            { "NavShortcuts", new[] { "快捷键", "Shortcuts" } },
            { "FocusMode", new[] { "启用遮罩", "Enable dimming" } },
            { "PreviewLabel", new[] { "预览", "Preview" } },
            { "PreviewActive", new[] { "当前窗口", "Active window" } },
            { "PreviewRelated", new[] { "同一应用", "Same app" } },
            { "PreviewOther", new[] { "其他应用", "Other app" } },
            { "Intensity", new[] { "调暗强度", "Dim intensity" } },
            { "FocusScope", new[] { "高亮范围", "Highlight scope" } },
            { "SingleWindow", new[] { "仅当前窗口", "Active window" } },
            { "WholeApp", new[] { "同应用全部窗口", "All app windows" } },
            { "FocusScopeHelp", new[] { "同应用模式按程序路径或应用 ID 匹配窗口。被其他窗口遮挡的区域仍会调暗。", "App windows are matched by executable path or app ID. Areas covered by other windows remain dimmed." } },
            { "Displays", new[] { "显示器", "Displays" } },
            { "AllDisplays", new[] { "所有显示器", "All displays" } },
            { "CurrentDisplay", new[] { "仅当前显示器", "Current display" } },
            { "DisplaysHelp", new[] { "当前显示器指活动窗口占用面积最大的显示器。", "The current display is the one containing the largest part of the active window." } },
            { "MonitorCount", new[] { "已连接 {0} 个显示器", "Connected displays: {0}" } },
            { "Appearance", new[] { "外观", "Appearance" } },
            { "Theme", new[] { "主题", "Theme" } },
            { "ThemeSystem", new[] { "跟随系统", "System" } },
            { "ThemeLight", new[] { "浅色", "Light" } },
            { "ThemeDark", new[] { "深色", "Dark" } },
            { "ToggleTheme", new[] { "切换主题", "Toggle theme" } },
            { "Language", new[] { "语言", "Language" } },
            { "General", new[] { "常规", "General" } },
            { "Startup", new[] { "登录时启动", "Launch at sign-in" } },
            { "StartupHelp", new[] { "登录 Windows 后在系统托盘运行。", "Run in the system tray after signing in to Windows." } },
            { "Behavior", new[] { "遮罩行为", "Dimming behavior" } },
            { "Fullscreen", new[] { "全屏时暂停", "Pause in fullscreen" } },
            { "FullscreenHelp", new[] { "活动窗口覆盖整个显示器时暂停遮罩；最大化窗口不受影响。", "Pause when the active window fills a display. Maximized windows are excluded." } },
            { "Smooth", new[] { "渐变过渡", "Fade transitions" } },
            { "SmoothHelp", new[] { "仅对亮度变化使用渐变。窗口位置立即更新。", "Fade brightness changes. Window positions update immediately." } },
            { "Taskbar", new[] { "保持任务栏明亮", "Keep taskbar clear" } },
            { "TaskbarHelp", new[] { "任务栏不调暗。打开系统托盘或系统面板时，遮罩会暂时隐藏。", "Exclude the taskbar from dimming. Dimming pauses while the system tray or a system panel is open." } },
            { "About", new[] { "关于", "About" } },
            { "AboutDescription", new[] { "Windows 窗口调暗工具 · MIT 许可", "Window dimmer for Windows · MIT license" } },
            { "Version", new[] { "版本 {0}", "Version {0}" } },
            { "GlobalShortcuts", new[] { "全局快捷键", "Global shortcuts" } },
            { "ShortcutToggle", new[] { "启用 / 暂停", "Enable / pause" } },
            { "ShortcutDarker", new[] { "调暗强度 +5%", "Increase intensity by 5%" } },
            { "ShortcutLighter", new[] { "调暗强度 −5%", "Decrease intensity by 5%" } },
            { "TrayControls", new[] { "托盘操作", "Tray controls" } },
            { "TrayHelp", new[] { "左键：设置；中键：启用或暂停；右键：菜单。关闭设置窗口后，程序继续在托盘运行。", "Left-click: settings. Middle-click: enable or pause. Right-click: menu. Closing settings keeps the app in the tray." } },
            { "SaveSaved", new[] { "已保存", "Saved" } },
            { "SavePending", new[] { "保存中…", "Saving…" } },
            { "SaveFailed", new[] { "保存失败", "Save failed" } },
            { "SaveReadOnly", new[] { "设置只读", "Settings read-only" } },
            { "SaveDefaults", new[] { "默认设置", "Defaults" } },
            { "StatusActive", new[] { "运行中", "Active" } },
            { "StatusPaused", new[] { "已暂停", "Paused" } },
            { "StatusFullscreen", new[] { "全屏暂停", "Paused: fullscreen" } },
            { "StatusWaiting", new[] { "等待活动窗口", "Waiting for a window" } },
            { "StatusSystem", new[] { "系统面板暂停", "Paused: system panel" } },
            { "StatusFailed", new[] { "遮罩已停止", "Dimming stopped" } },
            { "Minimize", new[] { "最小化", "Minimize" } },
            { "Maximize", new[] { "最大化 / 还原", "Maximize / restore" } },
            { "HideToTray", new[] { "隐藏到托盘", "Hide to tray" } },
            { "TrayOpen", new[] { "打开设置", "Open settings" } },
            { "TrayPause", new[] { "暂停", "Pause" } },
            { "TrayResume", new[] { "启用", "Enable" } },
            { "Quit", new[] { "退出", "Quit" } },
            { "SettingsReadError", new[] { "设置读取失败，已使用默认值。", "Settings could not be read. Defaults are in use." } },
            { "SettingsSaveError", new[] { "设置保存失败，本次更改仅在当前会话有效。", "Settings could not be saved. Changes apply to this session only." } },
            { "SettingsVersionError", new[] { "设置来自较新版本，已保留原文件。请升级应用。", "Settings belong to a newer version. The original file is preserved. Update the app." } },
            { "StartupError", new[] { "登录启动设置失败。请检查账户权限。", "The sign-in setting could not be updated. Check account permissions." } },
            { "HotkeyConflict", new[] { "快捷键已被占用：{0}", "Shortcuts unavailable: {0}" } },
            { "RendererError", new[] { "遮罩已停止，请重启应用。", "Dimming stopped. Restart the app." } },
            { "FatalError", new[] { "应用已退出。\n\n{0}\n\n日志：%LOCALAPPDATA%\\FocusVeil\\error.log", "The app has closed.\n\n{0}\n\nLog: %LOCALAPPDATA%\\FocusVeil\\error.log" } }
        };

        public static IEnumerable<string> Keys { get { return entries.Keys; } }
        public static string NormalizeLanguage(string language)
        {
            return string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(language, "en-US", StringComparison.OrdinalIgnoreCase) ? "en-US" : "zh-CN";
        }
        public static string Get(string language, string key)
        {
            string[] values;
            if (!entries.TryGetValue(key, out values)) throw new ArgumentException("Unknown translation key: " + key);
            return values[NormalizeLanguage(language) == "en-US" ? 1 : 0];
        }
        public static string Format(string language, string key, params object[] args)
        {
            return string.Format(CultureInfo.GetCultureInfo(NormalizeLanguage(language)), Get(language, key), args);
        }
    }

    public sealed class UiText : INotifyPropertyChanged
    {
        private string language;
        public event PropertyChangedEventHandler PropertyChanged;
        public UiText(string language) { this.language = TextCatalog.NormalizeLanguage(language); }
        public string this[string key] { get { return TextCatalog.Get(language, key); } }
        public string Format(string key, params object[] args) { return TextCatalog.Format(language, key, args); }
        public void SetLanguage(string value)
        {
            language = TextCatalog.NormalizeLanguage(value);
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Item[]"));
        }
    }
}
