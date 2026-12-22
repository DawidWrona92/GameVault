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

            foreach (var column in Columns(root))
            {
                if (widths.TryGetValue(Key(column), out int width) && width >= column.MinimumWidth && width <= 65536)
                    column.Width = width;
            }
        }

        public static void Save(Control root)
        {
            try
            {
                var saved = string.Join("\n", Columns(root)
                    .Select(column => Key(column) + "=" + column.Width.ToString(CultureInfo.InvariantCulture)));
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

        private static IEnumerable<DataGridViewColumn> Columns(Control control)
        {
            if (control is DataGridView grid)
                return string.IsNullOrEmpty(grid.Name)
                    ? Enumerable.Empty<DataGridViewColumn>()
                    : grid.Columns.Cast<DataGridViewColumn>();

            return control.Controls.Cast<Control>().SelectMany(Columns);
        }
    }
}
