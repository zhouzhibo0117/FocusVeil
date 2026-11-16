using System.Drawing;
using Forms = System.Windows.Forms;

namespace FocusVeil
{
    internal sealed class TrayColors : Forms.ProfessionalColorTable
    {
        private readonly Color background, hover, border, line;
        internal TrayColors(bool dark)
        {
            var colors = ThemePalette.Colors(dark);
            background = ColorTranslator.FromHtml(colors["Surface"]); hover = ColorTranslator.FromHtml(colors["AccentSoft"]);
            border = ColorTranslator.FromHtml(colors["Line"]); line = ColorTranslator.FromHtml(colors["Separator"]);
            UseSystemColors = false;
        }
        public override Color ToolStripDropDownBackground { get { return background; } }
        public override Color MenuItemSelected { get { return hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return hover; } }
        public override Color MenuItemPressedGradientBegin { get { return hover; } }
        public override Color MenuItemPressedGradientMiddle { get { return hover; } }
        public override Color MenuItemPressedGradientEnd { get { return hover; } }
        public override Color MenuItemBorder { get { return border; } }
        public override Color MenuBorder { get { return border; } }
        public override Color SeparatorDark { get { return line; } }
        public override Color SeparatorLight { get { return line; } }
        public override Color CheckBackground { get { return hover; } }
        public override Color CheckSelectedBackground { get { return hover; } }
        public override Color CheckPressedBackground { get { return hover; } }
        public override Color ImageMarginGradientBegin { get { return background; } }
        public override Color ImageMarginGradientMiddle { get { return background; } }
        public override Color ImageMarginGradientEnd { get { return background; } }
    }
}
