using System;
using System.ComponentModel;

namespace FocusVeil
{
    internal sealed class RuleModeOption
    {
        public string Value { get; private set; }
        public string Label { get; private set; }
        internal RuleModeOption(string value, string label) { Value = value; Label = label; }
    }

    internal sealed class ApplicationChoice
    {
        internal readonly ApplicationIdentity Identity;
        public string Name { get { return ApplicationRuleItem.DisplayName(Identity.ExecutablePath, Identity.AppUserModelId); } }
        public string Target { get { return string.IsNullOrEmpty(Identity.AppUserModelId) ? Identity.ExecutablePath : Identity.AppUserModelId; } }
        internal ApplicationChoice(ApplicationIdentity identity) { Identity = identity; }
    }

    internal sealed class ApplicationRuleItem : INotifyPropertyChanged
    {
        internal readonly ApplicationRule Rule;
        private readonly Action changed;
        public UiText Text { get; private set; }
        public event PropertyChangedEventHandler PropertyChanged;
        public string Name { get { return DisplayName(Rule.ExecutablePath, Rule.AppUserModelId); } }
        public string Target { get { return string.IsNullOrEmpty(Rule.AppUserModelId) ? Rule.ExecutablePath : Rule.AppUserModelId; } }
        internal ApplicationRuleItem(ApplicationRule rule, UiText text, Action changed)
        { Rule = rule; Text = text; this.changed = changed; }
        public string Mode
        {
            get { return Rule.Mode; }
            set
            {
                if (value == null) return;
                string mode = ApplicationRuleMode.Normalize(value);
                if (Rule.Mode == mode) return;
                Rule.Mode = mode; Notify("Mode"); changed();
            }
        }
        public RuleModeOption[] Options
        {
            get
            {
                return new[] {
                    new RuleModeOption(ApplicationRuleMode.Follow, Text["RuleFollow"]),
                    new RuleModeOption(ApplicationRuleMode.ActiveWindow, Text["RuleActive"]),
                    new RuleModeOption(ApplicationRuleMode.AllWindows, Text["RuleAll"]),
                    new RuleModeOption(ApplicationRuleMode.Highlight, Text["RuleHighlight"]),
                    new RuleModeOption(ApplicationRuleMode.Pause, Text["RulePause"])
                };
            }
        }
        internal void RefreshLanguage() { Notify("Options"); Notify("Mode"); }
        private void Notify(string property)
        { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(property)); }
        internal static string DisplayName(string path, string appId)
        {
            if (!string.IsNullOrEmpty(appId)) return appId.Split('_', '!')[0];
            if (string.IsNullOrEmpty(path)) return "";
            int separator = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            string name = path.Substring(separator + 1);
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
        }
    }
}
