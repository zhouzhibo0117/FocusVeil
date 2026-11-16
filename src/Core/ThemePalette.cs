using System;
using System.Collections.Generic;

namespace FocusVeil
{
    public static class ThemePalette
    {
        public static string Normalize(string theme)
        {
            if (string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase)) return "dark";
            return string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "system";
        }
        public static bool IsDark(string theme, bool systemDark)
        { theme = Normalize(theme); return theme == "dark" || (theme == "system" && systemDark); }
        public static Dictionary<string, string> Colors(bool dark)
        {
            return new Dictionary<string, string>
            {
                { "AppBackground", dark ? "#1E1E20" : "#F6F7F9" },
                { "SidebarBackground", dark ? "#171719" : "#FAFAFB" },
                { "Surface", dark ? "#2C2C31" : "#FFFFFF" },
                { "HeaderBackground", dark ? "#1E1E20" : "#F6F7F9" },
                { "PrimaryText", dark ? "#EEEFF3" : "#252831" },
                { "SecondaryText", dark ? "#CCCED6" : "#505765" },
                { "Muted", dark ? "#AAADB8" : "#697383" },
                { "Line", dark ? "#414148" : "#DEE2E9" },
                { "Separator", dark ? "#3C3C43" : "#E7EAF0" },
                { "Accent", dark ? "#5AA9FA" : "#218CE4" },
                { "AccentText", dark ? "#8BC4FF" : "#176FBA" },
                { "AccentSoft", dark ? "#26384F" : "#EAF3FF" },
                { "AccentBorder", dark ? "#476A92" : "#A5CBEE" },
                { "Hover", dark ? "#35353D" : "#ECEFF4" },
                { "Pressed", dark ? "#43434C" : "#E0E6EE" },
                { "SegmentBackground", dark ? "#232327" : "#EDEFF4" },
                { "SegmentSelected", dark ? "#3B3B43" : "#FFFFFF" },
                { "OptionBackground", dark ? "#27272C" : "#F8F9FC" },
                { "SwitchOff", dark ? "#555660" : "#CED6E2" },
                { "Knob", "#FFFFFF" },
                { "ScrollThumb", dark ? "#55555F" : "#B9C2D0" },
                { "WarningBackground", dark ? "#3F3524" : "#FFF7E6" },
                { "WarningBorder", dark ? "#735C33" : "#EFDBAA" },
                { "WarningText", dark ? "#F1D08B" : "#88651F" },
                { "PreviewBackground", dark ? "#202936" : "#ECF2FA" },
                { "PreviewWindow", dark ? "#3A4352" : "#FFFFFF" },
                { "PreviewSecondary", dark ? "#354052" : "#F8FAFD" },
                { "PreviewLine", dark ? "#516276" : "#CDDAEB" },
                { "PreviewSkeleton", dark ? "#536176" : "#DCE5F1" },
                { "PreviewText", dark ? "#E6EDF7" : "#2A4563" },
                { "PreviewMuted", dark ? "#ACBDD3" : "#7187A1" },
                { "PreviewVeil", "#121B29" }
            };
        }
    }
}
