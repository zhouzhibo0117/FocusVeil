using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media;

namespace FocusVeil
{
    internal sealed class SettingsViewModel : INotifyPropertyChanged
    {
        private readonly AppSettings settings;
        private readonly Action changed;
        private string statusKey;
        private readonly Dictionary<string, object[]> notices = new Dictionary<string, object[]>();
        private string[] hotkeyConflicts = new string[0];
        private int page;
        private bool systemDark;
        private bool rendererAvailable = true;
        private string saveState = "SaveSaved";
        private ApplicationChoice selectedApplication;
        public ObservableCollection<ApplicationRuleItem> ApplicationRules { get; private set; }
        public ObservableCollection<ApplicationChoice> AvailableApplications { get; private set; }
        public UiText Text { get; private set; }
        internal event EventHandler NoticeChanged;
        internal event EventHandler LanguageChanged;
        internal event EventHandler AppearanceChanged;
        public event PropertyChangedEventHandler PropertyChanged;

        internal SettingsViewModel(AppSettings settings, Action changed)
        {
            this.settings = settings; this.changed = changed;
            settings.Language = TextCatalog.NormalizeLanguage(settings.Language);
            Text = new UiText(settings.Language);
            ApplicationRules = new ObservableCollection<ApplicationRuleItem>();
            AvailableApplications = new ObservableCollection<ApplicationChoice>();
            foreach (ApplicationRule rule in settings.ApplicationRules) ApplicationRules.Add(new ApplicationRuleItem(rule, Text, changed));
            statusKey = settings.Enabled ? "StatusWaiting" : "StatusPaused";
        }
        private void Notify(string property)
        { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(property)); }
        public string Language
        {
            get { return settings.Language; }
            set
            {
                string normalized = TextCatalog.NormalizeLanguage(value);
                if (settings.Language == normalized) return;
                settings.Language = normalized; Text.SetLanguage(normalized);
                foreach (string property in new[] { "Language", "IsChinese", "IsEnglish", "DisplaySummary", "Status", "ModeSummary", "VersionLabel", "Notice", "HotkeyNotice", "PageTitle", "SaveStatus", "EdgeSoftnessLabel" }) Notify(property);
                foreach (ApplicationRuleItem item in ApplicationRules) item.RefreshLanguage();
                if (NoticeChanged != null) NoticeChanged(this, EventArgs.Empty);
                if (LanguageChanged != null) LanguageChanged(this, EventArgs.Empty);
                changed();
            }
        }
        public bool IsChinese { get { return Language == "zh-CN"; } set { if (value) Language = "zh-CN"; } }
        public bool IsEnglish { get { return Language == "en-US"; } set { if (value) Language = "en-US"; } }
        public string Theme
        {
            get { return ThemePalette.Normalize(settings.Theme); }
            set
            {
                string normalized = ThemePalette.Normalize(value);
                if (settings.Theme == normalized) return;
                settings.Theme = normalized;
                Notify("Theme"); Notify("IsSystemTheme"); Notify("IsLightTheme"); Notify("IsDarkTheme");
                NotifyAppearance(); changed();
            }
        }
        public bool IsSystemTheme { get { return Theme == "system"; } set { if (value) Theme = "system"; } }
        public bool IsLightTheme { get { return Theme == "light"; } set { if (value) Theme = "light"; } }
        public bool IsDarkTheme { get { return Theme == "dark"; } set { if (value) Theme = "dark"; } }
        public bool IsDarkAppearance { get { return ThemePalette.IsDark(Theme, systemDark); } }
        internal void SetSystemAppearance(bool dark)
        { if (systemDark != dark) { systemDark = dark; NotifyAppearance(); } }
        private void NotifyAppearance()
        {
            Notify("IsDarkAppearance"); Notify("StatusBrush");
            if (AppearanceChanged != null) AppearanceChanged(this, EventArgs.Empty);
        }
        public string PageTitle { get { return Text[page == 1 ? "NavPreferences" : page == 2 ? "NavShortcuts" : page == 3 ? "NavRules" : "NavFocus"]; } }
        internal void SetPage(int value) { page = value; Notify("PageTitle"); }
        public bool Enabled
        {
            get { return settings.Enabled; }
            set
            {
                if (settings.Enabled == value || (value && !rendererAvailable)) return;
                settings.Enabled = value;
                Notify("Enabled"); Notify("PreviewOpacity"); Notify("StatusBrush"); changed();
            }
        }
        public int DimPercent
        {
            get { return settings.DimPercent; }
            set
            {
                int clamped = Math.Max(10, Math.Min(90, value));
                if (settings.DimPercent == clamped) return;
                settings.DimPercent = clamped;
                Notify("DimPercent"); Notify("PreviewOpacity"); changed();
            }
        }
        public double PreviewOpacity { get { return Enabled ? DimPercent / 100.0 : 0; } }
        public int EdgeSoftness
        {
            get { return settings.EdgeSoftness; }
            set
            {
                int normalized = Math.Max(0, Math.Min(24, value));
                if (settings.EdgeSoftness == normalized) return;
                settings.EdgeSoftness = normalized; Notify("EdgeSoftness"); Notify("EdgeSoftnessLabel"); changed();
            }
        }
        public string EdgeSoftnessLabel { get { return EdgeSoftness == 0 ? Text["Off"] : Text.Format("EdgeWidth", EdgeSoftness); } }
        public bool RulesEmpty { get { return ApplicationRules.Count == 0; } }
        public ApplicationChoice SelectedApplication
        {
            get { return selectedApplication; }
            set { selectedApplication = value; Notify("SelectedApplication"); Notify("CanAddApplication"); }
        }
        public bool CanAddApplication
        { get { return SelectedApplication != null && ApplicationRule.Find(settings.ApplicationRules, SelectedApplication.Identity) == null; } }
        internal void SetAvailableApplications(IEnumerable<ApplicationChoice> choices)
        {
            AvailableApplications.Clear();
            foreach (ApplicationChoice choice in choices) AvailableApplications.Add(choice);
            SelectedApplication = AvailableApplications.Count == 0 ? null : AvailableApplications[0];
        }
        internal void AddSelectedApplication()
        { if (CanAddApplication) AddApplicationRule(SelectedApplication.Identity); }
        internal bool AddApplicationRule(ApplicationIdentity identity)
        {
            if (identity == null || (string.IsNullOrEmpty(identity.ExecutablePath) && string.IsNullOrEmpty(identity.AppUserModelId)) ||
                ApplicationRule.Find(settings.ApplicationRules, identity) != null) return false;
            ApplicationRule rule = new ApplicationRule { ExecutablePath = identity.ExecutablePath, AppUserModelId = identity.AppUserModelId };
            settings.ApplicationRules.Add(rule);
            ApplicationRules.Add(new ApplicationRuleItem(rule, Text, changed));
            Notify("RulesEmpty"); Notify("CanAddApplication"); changed(); return true;
        }
        internal void RemoveApplicationRule(ApplicationRuleItem item)
        {
            if (item == null || !ApplicationRules.Remove(item)) return;
            settings.ApplicationRules.Remove(item.Rule); Notify("RulesEmpty"); Notify("CanAddApplication"); changed();
        }
        public bool HighlightAllAppWindows
        {
            get { return settings.HighlightAllAppWindows; }
            set
            {
                if (settings.HighlightAllAppWindows == value) return;
                settings.HighlightAllAppWindows = value;
                Notify("HighlightAllAppWindows"); Notify("OnlyActiveWindow"); Notify("RelatedWindowPreviewZIndex"); Notify("ModeSummary"); changed();
            }
        }
        public bool OnlyActiveWindow { get { return !settings.HighlightAllAppWindows; } set { if (value) HighlightAllAppWindows = false; } }
        public int RelatedWindowPreviewZIndex { get { return HighlightAllAppWindows ? 2 : 0; } }
        public string ModeSummary { get { return Text[HighlightAllAppWindows ? "WholeApp" : "SingleWindow"]; } }
        public bool DimAllMonitors
        {
            get { return settings.DimAllMonitors; }
            set
            {
                if (settings.DimAllMonitors == value) return;
                settings.DimAllMonitors = value; Notify("DimAllMonitors"); Notify("OnlyCurrentMonitor"); changed();
            }
        }
        public bool OnlyCurrentMonitor { get { return !settings.DimAllMonitors; } set { if (value) DimAllMonitors = false; } }
        public bool PauseInFullscreen
        {
            get { return settings.PauseInFullscreen; }
            set { if (settings.PauseInFullscreen != value) { settings.PauseInFullscreen = value; Notify("PauseInFullscreen"); changed(); } }
        }
        public bool SmoothTransitions
        {
            get { return settings.SmoothTransitions; }
            set { if (settings.SmoothTransitions != value) { settings.SmoothTransitions = value; Notify("SmoothTransitions"); changed(); } }
        }
        public bool KeepTaskbarClear
        {
            get { return settings.KeepTaskbarClear; }
            set { if (settings.KeepTaskbarClear != value) { settings.KeepTaskbarClear = value; Notify("KeepTaskbarClear"); changed(); } }
        }
        public bool RunAtStartup
        {
            get
            {
                try { return StartupRegistration.IsEnabled(); }
                catch (UnauthorizedAccessException) { return false; }
                catch (System.Security.SecurityException) { return false; }
                catch (System.IO.IOException) { return false; }
            }
            set
            {
                try { StartupRegistration.SetEnabled(value); ClearNotice("StartupError"); }
                catch (Exception error)
                {
                    if (!(error is UnauthorizedAccessException) && !(error is System.Security.SecurityException) && !(error is System.IO.IOException)) throw;
                    ShowNotice("StartupError");
                }
                Notify("RunAtStartup");
            }
        }
        public string DisplaySummary { get { return Text.Format("MonitorCount", System.Windows.Forms.Screen.AllScreens.Length); } }
        public string VersionLabel { get { return Text.Format("Version", AppVersion.Version); } }
        public string Status { get { return Text[statusKey]; } }
        public string SaveStatus { get { return Text[saveState]; } }
        public bool RendererAvailable { get { return rendererAvailable; } }
        internal void SetSaveState(string key) { saveState = key; Notify("SaveStatus"); }
        internal void SetRendererFailed()
        {
            rendererAvailable = false; Notify("RendererAvailable");
            Enabled = false; SetStatus("StatusFailed");
        }
        internal void SetStatus(string key)
        {
            if (statusKey == key) return;
            statusKey = key; Notify("Status"); Notify("StatusBrush");
        }
        public Brush StatusBrush
        {
            get { return new SolidColorBrush(!Enabled ? Color.FromRgb(138, 148, 163) : statusKey == "StatusActive" ? (IsDarkAppearance ? Color.FromRgb(88, 204, 159) : Color.FromRgb(25, 154, 103)) : Color.FromRgb(205, 160, 70)); }
        }
        public string Notice
        {
            get
            {
                foreach (string key in new[] { "RendererError", "SettingsVersionError", "SettingsSaveError", "SettingsReadError", "StartupError", "HotkeyConflict" })
                {
                    object[] arguments;
                    if (notices.TryGetValue(key, out arguments)) return Text.Format(key, arguments);
                }
                return "";
            }
        }
        internal void ShowNotice(string key, params object[] arguments)
        {
            if (string.IsNullOrEmpty(key)) return;
            notices[key] = arguments;
            Notify("Notice"); if (NoticeChanged != null) NoticeChanged(this, EventArgs.Empty);
        }
        internal void ClearNotice(string key)
        {
            if (!notices.Remove(key)) return;
            Notify("Notice"); if (NoticeChanged != null) NoticeChanged(this, EventArgs.Empty);
        }
        public string HotkeyNotice { get { return hotkeyConflicts.Length == 0 ? "" : Text.Format("HotkeyConflict", string.Join(" / ", hotkeyConflicts)); } }
        internal void SetHotkeyConflicts(string[] conflicts) { hotkeyConflicts = conflicts; Notify("HotkeyNotice"); }
        internal void RefreshDisplays() { Notify("DisplaySummary"); }
    }
}
