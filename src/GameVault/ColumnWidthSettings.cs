using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GameVault
{
    internal sealed class ColumnWidthSettings : ApplicationSettingsBase
    {
        [UserScopedSetting]
        [DefaultSettingValue("")]
        public string Widths
        {
            get => (string)this[nameof(Widths)];
            set => this[nameof(Widths)] = value;
        }

        public static void Restore(Control root)
        {
            string saved;
            try
            {
                saved = new ColumnWidthSettings().Widths;
            }
            catch (ConfigurationErrorsException)
            {
                return;
            }

            var widths = new Dictionary<string, int>();
            foreach (var line in (saved ?? "").Split('\n'))
            {
                var parts = line.Split('=');
                if (parts.Length == 2 && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int width))
                    widths[parts[0]] = width;
            }

            foreach (var grid in Grids(root))
            {
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    if (widths.TryGetValue(Key(column), out int width) && width >= column.MinimumWidth && width <= 65536)
                        grid.SetPreferredWidth(column, width);
                }
                grid.FitColumns();
            }
        }

        public static void Save(Control root)
        {
            try
            {
                var saved = string.Join("\n", Grids(root).SelectMany(grid => grid.Columns.Cast<DataGridViewColumn>()
                    .Select(column => Key(column) + "=" + grid.PreferredWidth(column).ToString(CultureInfo.InvariantCulture))));
                var settings = new ColumnWidthSettings();
                if (settings.Widths == saved)
                    return;
                settings.Widths = saved;
                settings.Save();
            }
            catch (ConfigurationErrorsException)
            {
                // User interface preferences are optional.
            }
        }

        private static string Key(DataGridViewColumn column) => column.DataGridView.Name + "/" + column.Name;

        private static IEnumerable<FittedGrid> Grids(Control control)
        {
            if (control is FittedGrid grid && !string.IsNullOrEmpty(grid.Name))
                return new[] { grid };

            return control.Controls.Cast<Control>().SelectMany(Grids);
        }
    }
}
