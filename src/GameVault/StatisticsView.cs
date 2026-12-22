using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class StatisticsView : UserControl
    {
        private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        private readonly Label summary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly DataGridView platforms = MainForm.CreateGrid();
        private readonly DataGridView duplicates = MainForm.CreateGrid();
        private readonly Label duplicateLabel = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

        public StatisticsView()
        {
            Dock = DockStyle.Fill;
            platforms.Name = "statistics-platforms";
            duplicates.Name = "statistics-duplicates";
            MainForm.AddColumn(platforms, "Platforma", 155);
            MainForm.AddColumn(platforms, "Liczba gier", 85);
            MainForm.AddColumn(duplicates, "Tytuł", 305);
            MainForm.AddColumn(duplicates, "Platformy", 175);
            MainForm.AddColumn(duplicates, "Kopie", 60);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            layout.Controls.Add(summary, 0, 0);
            layout.SetColumnSpan(summary, 2);
            layout.Controls.Add(new Label { Text = "Gry według platform", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            layout.Controls.Add(duplicateLabel, 1, 1);
            layout.Controls.Add(platforms, 0, 2);
            layout.Controls.Add(duplicates, 1, 2);
            Controls.Add(layout);
        }

        public void RefreshStatistics(IEnumerable<GameEntry> games, IEnumerable<Platform> libraryPlatforms)
        {
            var statistics = new LibraryStatistics(games);
            summary.Text = $"Unikalne tytuły: {statistics.TitleCount}   •   Kopie: {statistics.CopyCount}   •   Łącznie godzin: {statistics.TotalHours.ToString("G15", Polish)}";
            duplicateLabel.Text = $"Tytuły na kilku platformach: {statistics.Duplicates.Count}";

            platforms.Rows.Clear();
            foreach (var platform in libraryPlatforms)
                platforms.Rows.Add(platform.Name, statistics.CopiesByPlatform[platform].Count());

            duplicates.Rows.Clear();
            foreach (var group in statistics.Duplicates)
                duplicates.Rows.Add(group.First().Title, TitleMatching.PlatformNames(group), group.Count());
        }
    }
}
