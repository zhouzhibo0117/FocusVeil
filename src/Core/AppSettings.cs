using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace FocusVeil
{
    [DataContract]
    public sealed class AppSettings
    {
        public const int SchemaVersion = 2;
        [DataMember] public int Version = SchemaVersion;
        [DataMember] public bool Enabled = true;
        [DataMember] public int DimPercent = 55;
        [DataMember] public bool DimAllMonitors = true;
        [DataMember] public bool PauseInFullscreen = true;
        [DataMember] public bool SmoothTransitions = true;
        [DataMember] public bool KeepTaskbarClear = true;
        [DataMember] public bool HighlightAllAppWindows = false;
        [DataMember] public int EdgeSoftness = 12;
        [DataMember] public List<ApplicationRule> ApplicationRules = new List<ApplicationRule>();
        [DataMember] public string Language = "zh-CN";
        [DataMember] public string Theme = "system";

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            // DataContractSerializer does not run field initializers when loading.
            Version = SchemaVersion;
            Enabled = true;
            DimPercent = 55;
            DimAllMonitors = true;
            PauseInFullscreen = true;
            SmoothTransitions = true;
            KeepTaskbarClear = true;
            HighlightAllAppWindows = false;
            EdgeSoftness = 12;
            ApplicationRules = new List<ApplicationRule>();
            Language = "zh-CN";
            Theme = "system";
        }

        public void Normalize()
        {
            if (Version <= SchemaVersion) Version = SchemaVersion;
            DimPercent = Math.Max(10, Math.Min(90, DimPercent));
            EdgeSoftness = Math.Max(0, Math.Min(24, EdgeSoftness));
            if (ApplicationRules == null) ApplicationRules = new List<ApplicationRule>();
            List<ApplicationRule> validRules = new List<ApplicationRule>();
            foreach (ApplicationRule rule in ApplicationRules)
            {
                if (rule == null) continue;
                rule.ExecutablePath = string.IsNullOrWhiteSpace(rule.ExecutablePath) ? null : rule.ExecutablePath.Trim();
                rule.AppUserModelId = string.IsNullOrWhiteSpace(rule.AppUserModelId) ? null : rule.AppUserModelId.Trim();
                if (rule.ExecutablePath == null && rule.AppUserModelId == null) continue;
                rule.Mode = ApplicationRuleMode.Normalize(rule.Mode);
                bool duplicate = false;
                foreach (ApplicationRule prior in validRules)
                    if (ApplicationRule.SameTarget(prior, rule))
                    { duplicate = true; break; }
                if (!duplicate) validRules.Add(rule);
            }
            ApplicationRules = validRules;
            Language = TextCatalog.NormalizeLanguage(Language);
            Theme = ThemePalette.Normalize(Theme);
        }

        public AppSettings Copy()
        {
            AppSettings copy = (AppSettings)MemberwiseClone();
            copy.ApplicationRules = new List<ApplicationRule>();
            if (ApplicationRules != null)
                foreach (ApplicationRule rule in ApplicationRules) if (rule != null) copy.ApplicationRules.Add(rule.Copy());
            return copy;
        }
    }
}
