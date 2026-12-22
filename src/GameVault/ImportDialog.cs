using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class ImportDialog : Form
    {
        public IReadOnlyList<GameEntry> Entries { get; private set; } = Array.Empty<GameEntry>();

        public ImportDialog(Func<Platform, IReadOnlyList<ImportRow>> readRows, Platform defaultPlatform)
        {
            Text = "Podgląd importu CSV";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            Size = new Size(920, 480);
            MinimumSize = new Size(650, 310);

            var grid = MainForm.CreateGrid();
            MainForm.AddColumn(grid, "Wiersz", 62);
            MainForm.AddColumn(grid, "Tytuł", 210);
            MainForm.AddColumn(grid, "Platforma", 115);
            MainForm.AddColumn(grid, "Godziny", 68);
            MainForm.AddColumn(grid, "Ukończona", 80);
            MainForm.AddColumn(grid, "Wynik", 310);
            var platform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            platform.Items.Add("Wybierz platformę");
            foreach (var item in Platform.All)
                platform.Items.Add(item);
            platform.SelectedIndex = defaultPlatform == null ? 0 : platform.Items.IndexOf(defaultPlatform);

            var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
            header.Controls.Add(new Label { Text = "Platforma dla wierszy bez platformy:", AutoSize = true, Margin = new Padding(3, 7, 3, 0) });
            header.Controls.Add(platform);
            var summary = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 6, 8, 6) };
            var add = new Button { Text = "Dodaj poprawne wpisy", AutoSize = true, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 45,
                Padding = new Padding(6),
                FlowDirection = FlowDirection.RightToLeft
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(add);
            CancelButton = cancel;

            Controls.Add(grid);
            Controls.Add(buttons);
            Controls.Add(summary);
            Controls.Add(header);
            platform.SelectedIndexChanged += (_, __) => RefreshPreview();
            RefreshPreview();

            void RefreshPreview()
            {
                grid.Rows.Clear();
                Entries = Array.Empty<GameEntry>();
                add.Enabled = false;
                IReadOnlyList<ImportRow> rows;
                try
                {
                    rows = readRows(platform.SelectedItem as Platform);
                }
                catch (Exception ex) when (Program.IsFileError(ex))
                {
                    summary.Text = ex.Message;
                    return;
                }

                foreach (var row in rows)
                {
                    var game = row.Entry;
                    grid.Rows.Add(row.Line, row.Title, row.Platform?.Name, game?.Hours,
                        game == null ? "" : game.Completed ? "Tak" : "Nie", row.Message);
                }
                Entries = rows.Where(row => row.Entry != null).Select(row => row.Entry).ToArray();
                add.Enabled = Entries.Count > 0;
                summary.Text = $"Do dodania: {Entries.Count}   •   Pominięte: {rows.Count - Entries.Count}";
            }
        }
    }
}
