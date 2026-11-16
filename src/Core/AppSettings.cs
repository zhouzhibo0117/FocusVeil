using System;
using System.Runtime.Serialization;

namespace FocusVeil
{
    [DataContract]
    public sealed class AppSettings
    {
        public const int SchemaVersion = 1;
        [DataMember] public int Version = SchemaVersion;
        [DataMember] public bool Enabled = true;
        [DataMember] public int DimPercent = 55;
        [DataMember] public bool DimAllMonitors = true;
        [DataMember] public bool PauseInFullscreen = true;
        [DataMember] public bool SmoothTransitions = true;
        [DataMember] public bool KeepTaskbarClear = true;
        [DataMember] public bool HighlightAllAppWindows = false;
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
            Language = "zh-CN";
            Theme = "system";
        }

        public void Normalize()
        {
            if (Version <= SchemaVersion) Version = SchemaVersion;
            DimPercent = Math.Max(10, Math.Min(90, DimPercent));
            Language = TextCatalog.NormalizeLanguage(Language);
            Theme = ThemePalette.Normalize(Theme);
        }

        public AppSettings Copy() { return (AppSettings)MemberwiseClone(); }
    }
}
