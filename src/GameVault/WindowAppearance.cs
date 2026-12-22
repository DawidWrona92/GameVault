using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GameVault
{
    internal static class WindowAppearance
    {
        private const int UseImmersiveDarkMode = 20;
        private const int WindowCornerPreference = 33;
        private const int RoundCorners = 2;

        public static Icon AppIcon { get; } = LoadIcon();
        public static Font InterfaceFont { get; } = new Font("Segoe UI", 9F);

        private static Icon LoadIcon()
        {
            using (var stream = typeof(WindowAppearance).Assembly.GetManifestResourceStream("GameVault.AppIcon"))
            using (var icon = new Icon(stream))
                return (Icon)icon.Clone();
        }

        [DllImport("dwmapi.dll", ExactSpelling = true)]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int bytes);

        public static void StyleFrame(Form window, AppearancePalette palette)
        {
            if (!window.IsHandleCreated)
                return;

            int dark = palette.IsDark && !SystemInformation.HighContrast ? 1 : 0;
            int corners = RoundCorners;
            // Windows versions without these attributes keep the system window frame.
            DwmSetWindowAttribute(window.Handle, UseImmersiveDarkMode, ref dark, sizeof(int));
            DwmSetWindowAttribute(window.Handle, WindowCornerPreference, ref corners, sizeof(int));
        }

        public static void StyleDialog(Form dialog, Button primary = null)
        {
            dialog.Icon = AppIcon;
            var palette = AppearanceSettings.LoadPalette();
            dialog.HandleCreated += (_, __) => StyleFrame(dialog, palette);
            StyleFrame(dialog, palette);
            if (SystemInformation.HighContrast)
                return;

            dialog.BackColor = palette.Get(AppearancePalette.Background);
            dialog.ForeColor = AppearancePalette.TextOn(dialog.BackColor);

            StyleControls(dialog);

            void StyleControls(Control root)
            {
                foreach (Control control in root.Controls)
                {
                    StyleControl(control, palette, primary);
                    if (control is TabControl tabs)
                    {
                        tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                        tabs.Padding = new Point(12, 6);
                        tabs.DrawItem += (_, e) => DrawTab(tabs, e, palette, page => palette.Get(AppearancePalette.Accent));
                        tabs.SelectedIndexChanged += (_, __) => tabs.Invalidate();
                    }
                    StyleControls(control);
                }
            }
        }

        public static void StyleControl(Control control, AppearancePalette palette, Button primary)
        {
            if (control is DataGridView grid)
                StyleGrid(grid, palette);
            else if (control is Button button && (button == primary || button.UseVisualStyleBackColor || button.FlatStyle == FlatStyle.Flat))
                StyleButton(button, palette, button == primary);
            else if (control is TabPage page)
            {
                page.UseVisualStyleBackColor = false;
                page.BackColor = SystemInformation.HighContrast ? SystemColors.Control : palette.Surface;
                page.ForeColor = SystemInformation.HighContrast ? SystemColors.ControlText : palette.Foreground;
            }
            else if (!SystemInformation.HighContrast && (control is TextBoxBase || control is ComboBox || control is ListBox))
            {
                control.BackColor = palette.Surface;
                control.ForeColor = palette.Foreground;
                if (control is ComboBox combo)
                    combo.FlatStyle = FlatStyle.Flat;
            }
            else if (control is StatusStrip footer)
            {
                footer.BackColor = SystemInformation.HighContrast ? SystemColors.Control : palette.Get(AppearancePalette.Background);
                footer.ForeColor = SystemInformation.HighContrast ? SystemColors.ControlText : AppearancePalette.TextOn(footer.BackColor);
                footer.RenderMode = ToolStripRenderMode.System;
            }
        }

        private static void StyleButton(Button button, AppearancePalette palette, bool primary)
        {
            if (SystemInformation.HighContrast)
            {
                button.FlatStyle = FlatStyle.Standard;
                button.ResetBackColor();
                button.ResetForeColor();
                button.UseVisualStyleBackColor = true;
                return;
            }

            var accent = palette.Get(AppearancePalette.Accent);
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = AppearancePalette.Mix(palette.Surface, palette.Foreground, 25);
            button.BackColor = primary ? accent : palette.Surface;
            button.ForeColor = AppearancePalette.TextOn(button.BackColor);
            var hoverTint = button.ForeColor == Color.Black ? Color.White : Color.Black;
            button.FlatAppearance.MouseOverBackColor = AppearancePalette.Mix(button.BackColor, hoverTint, 12);
            button.FlatAppearance.MouseDownBackColor = AppearancePalette.Mix(button.BackColor, hoverTint, 20);
            button.Padding = new Padding(6, 1, 6, 1);
            button.MinimumSize = new Size(button.MinimumSize.Width, 29);
        }

        private static void StyleGrid(DataGridView grid, AppearancePalette palette)
        {
            bool highContrast = SystemInformation.HighContrast;
            var accent = palette.Get(AppearancePalette.Accent);
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = highContrast ? SystemColors.Window : palette.Surface;
            grid.GridColor = highContrast ? SystemColors.ControlDark : AppearancePalette.Mix(palette.Surface, palette.Foreground, 15);
            grid.DefaultCellStyle.BackColor = grid.BackgroundColor;
            grid.DefaultCellStyle.ForeColor = highContrast ? SystemColors.WindowText : palette.Foreground;
            grid.DefaultCellStyle.SelectionBackColor = highContrast ? SystemColors.Highlight : accent;
            grid.DefaultCellStyle.SelectionForeColor = highContrast ? SystemColors.HighlightText : AppearancePalette.TextOn(accent);
            grid.AlternatingRowsDefaultCellStyle.BackColor = highContrast ? SystemColors.Window : AppearancePalette.Mix(palette.Surface, palette.Foreground, 4);
            var header = grid.ColumnHeadersDefaultCellStyle;
            header.BackColor = highContrast ? SystemColors.Control : AppearancePalette.Mix(palette.Surface, accent, 20);
            header.ForeColor = highContrast ? SystemColors.ControlText : AppearancePalette.TextOn(header.BackColor);
        }

        public static void DrawTab(TabControl tabs, DrawItemEventArgs e, AppearancePalette palette, Func<TabPage, Color> getColor)
        {
            if (e.Index < 0 || e.Index >= tabs.TabCount || e.Bounds.Width < 8 || e.Bounds.Height < 8)
                return;

            var page = tabs.TabPages[e.Index];
            bool selected = e.Index == tabs.SelectedIndex;
            bool highContrast = SystemInformation.HighContrast;
            var color = getColor(page);
            var background = selected ? color : AppearancePalette.Mix(palette.Surface, color, 19);
            if (highContrast)
                background = selected ? SystemColors.Highlight : SystemColors.Control;
            var foreground = highContrast ? (selected ? SystemColors.HighlightText : SystemColors.ControlText)
                : AppearancePalette.TextOn(background);

            using (var brush = new SolidBrush(highContrast ? SystemColors.Control : palette.Get(AppearancePalette.Background)))
                e.Graphics.FillRectangle(brush, e.Bounds);

            var bounds = Rectangle.Inflate(e.Bounds, -2, -2);
            using (var brush = new SolidBrush(background))
            {
                if (highContrast)
                    e.Graphics.FillRectangle(brush, bounds);
                else
                {
                    const int diameter = 8;
                    var state = e.Graphics.Save();
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = new GraphicsPath())
                    {
                        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
                        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
                        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                        path.CloseFigure();
                        e.Graphics.FillPath(brush, path);
                    }
                    e.Graphics.Restore(state);

                    using (var indicator = new SolidBrush(selected ? AppearancePalette.TextOn(background) : color))
                        e.Graphics.FillRectangle(indicator, bounds.Left + bounds.Width / 4, bounds.Bottom - 3, bounds.Width / 2, 2);
                }
            }
            TextRenderer.DrawText(e.Graphics, page.Text, tabs.Font, Rectangle.Inflate(bounds, -3, 0), foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (selected && tabs.Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3), foreground, background);
        }
    }
}
