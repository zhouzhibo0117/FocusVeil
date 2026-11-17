using System;
using System.Runtime.Serialization;

namespace FocusVeil
{
    public static class ApplicationRuleMode
    {
        public const string Follow = "follow";
        public const string Highlight = "highlight";
        public const string ActiveWindow = "active";
        public const string AllWindows = "all";
        public const string Pause = "pause";

        public static string Normalize(string value)
        {
            if (string.Equals(value, Highlight, StringComparison.OrdinalIgnoreCase)) return Highlight;
            if (string.Equals(value, ActiveWindow, StringComparison.OrdinalIgnoreCase)) return ActiveWindow;
            if (string.Equals(value, AllWindows, StringComparison.OrdinalIgnoreCase)) return AllWindows;
            if (string.Equals(value, Pause, StringComparison.OrdinalIgnoreCase)) return Pause;
            return Follow;
        }
    }

    [DataContract]
    public sealed class ApplicationRule
    {
        [DataMember(Order = 1)] public string ExecutablePath;
        [DataMember(Order = 2)] public string AppUserModelId;
        [DataMember(Order = 3)] public string Mode = ApplicationRuleMode.Follow;

        public ApplicationRule Copy()
        {
            return new ApplicationRule { ExecutablePath = ExecutablePath, AppUserModelId = AppUserModelId, Mode = Mode };
        }

        public bool Matches(ApplicationIdentity identity)
        {
            if (identity == null) return false;
            if (!string.IsNullOrEmpty(AppUserModelId))
                return string.Equals(AppUserModelId, identity.AppUserModelId, StringComparison.OrdinalIgnoreCase);
            return !string.IsNullOrEmpty(ExecutablePath) && !string.IsNullOrEmpty(identity.ExecutablePath) &&
                string.Equals(ExecutablePath, identity.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        }

        public static ApplicationRule Find(System.Collections.Generic.IList<ApplicationRule> rules, ApplicationIdentity identity)
        {
            if (rules == null || identity == null) return null;
            // A specific app ID outranks a file-wide rule, regardless of row order.
            foreach (ApplicationRule rule in rules)
                if (rule != null && !string.IsNullOrEmpty(rule.AppUserModelId) && rule.Matches(identity)) return rule;
            foreach (ApplicationRule rule in rules)
                if (rule != null && rule.Matches(identity)) return rule;
            return null;
        }

        public static bool SameTarget(ApplicationRule first, ApplicationRule second)
        {
            if (!string.IsNullOrEmpty(first.AppUserModelId) || !string.IsNullOrEmpty(second.AppUserModelId))
                return !string.IsNullOrEmpty(first.AppUserModelId) &&
                    string.Equals(first.AppUserModelId, second.AppUserModelId, StringComparison.OrdinalIgnoreCase);
            return string.Equals(first.ExecutablePath, second.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        }

        public static bool SameRules(System.Collections.Generic.IList<ApplicationRule> first, System.Collections.Generic.IList<ApplicationRule> second)
        {
            if (first == null || second == null) return first == second;
            if (first.Count != second.Count) return false;
            for (int i = 0; i < first.Count; i++)
                if (!SameTarget(first[i], second[i]) || first[i].Mode != second[i].Mode) return false;
            return true;
        }
    }
}
