using System.Drawing;
using System.Windows.Forms;

namespace GameVault
{
    internal static class WindowAppearance
    {
        public static Icon AppIcon { get; } = LoadIcon();
        public static Font InterfaceFont { get; } = new Font("Segoe UI", 9F);

        private static Icon LoadIcon()
        {
            using (var stream = typeof(WindowAppearance).Assembly.GetManifestResourceStream("GameVault.AppIcon"))
            using (var icon = new Icon(stream))
                return (Icon)icon.Clone();
        }

        public static void StyleDialog(Form dialog, Button primary = null)
        {
            dialog.Icon = AppIcon;
            if (SystemInformation.HighContrast)
                return;

            var palette = AppearanceSettings.LoadPalette();
            var accent = palette.Get(AppearancePalette.Accent);
            dialog.BackColor = AppearancePalette.Mix(Color.White, palette.Get(AppearancePalette.Background), 50);
            dialog.ForeColor = AppearancePalette.TextOn(dialog.BackColor);

            StyleControls(dialog);

            void StyleControls(Control root)
            {
                foreach (Control control in root.Controls)
                {
                    if (control is DataGridView grid)
                        StyleGrid(grid, palette);
                    else if (control is Button button && (button == primary || button.UseVisualStyleBackColor))
                        StyleButton(button, accent, button == primary);
                    else if (control is TabPage tab)
                    {
                        tab.UseVisualStyleBackColor = false;
                        tab.BackColor = dialog.BackColor;
                    }
                    StyleControls(control);
                }
            }
        }

        public static void StyleButton(Button button, Color accent, bool primary)
        {
            if (SystemInformation.HighContrast)
                return;

            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = AppearancePalette.Mix(Color.White, accent, 27);
            button.BackColor = primary ? accent : Color.White;
            button.ForeColor = AppearancePalette.TextOn(button.BackColor);
            // Keep the label legible on hover even with a very light or dark custom accent.
            var foreground = button.ForeColor;
            button.FlatAppearance.MouseOverBackColor = AppearancePalette.Mix(button.BackColor,
                foreground == Color.Black ? Color.White : Color.Black, 12);
            button.FlatAppearance.MouseDownBackColor = AppearancePalette.Mix(button.BackColor,
                foreground == Color.Black ? Color.White : Color.Black, 20);
            button.Padding = new Padding(6, 1, 6, 1);
            button.MinimumSize = new Size(button.MinimumSize.Width, 29);
        }

        public static void StyleGrid(DataGridView grid, AppearancePalette palette)
        {
            bool highContrast = SystemInformation.HighContrast;
            var accent = palette.Get(AppearancePalette.Accent);
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = highContrast ? SystemColors.Window : Color.White;
            grid.GridColor = highContrast ? SystemColors.ControlDark : AppearancePalette.Mix(Color.White, accent, 15);
            grid.DefaultCellStyle.BackColor = grid.BackgroundColor;
            grid.DefaultCellStyle.ForeColor = highContrast ? SystemColors.WindowText : Color.FromArgb(30, 43, 61);
            grid.DefaultCellStyle.SelectionBackColor = highContrast ? SystemColors.Highlight : accent;
            grid.DefaultCellStyle.SelectionForeColor = highContrast ? SystemColors.HighlightText : AppearancePalette.TextOn(accent);
            grid.AlternatingRowsDefaultCellStyle.BackColor = highContrast ? SystemColors.Window : AppearancePalette.Mix(Color.White, accent, 6);
            grid.ColumnHeadersDefaultCellStyle.BackColor = highContrast ? SystemColors.Control : AppearancePalette.Mix(Color.White, accent, 14);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = highContrast ? SystemColors.ControlText
                : AppearancePalette.TextOn(grid.ColumnHeadersDefaultCellStyle.BackColor);
        }
    }
}
