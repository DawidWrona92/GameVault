using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class ImportDialog : Form
    {
        public ImportDialog(IReadOnlyList<ImportRow> rows)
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
            foreach (var row in rows)
            {
                var game = row.Entry;
                grid.Rows.Add(row.Line, row.Title, row.Platform?.Name, game?.Hours,
                    game == null ? "" : game.Completed ? "Tak" : "Nie", row.Message);
            }

            int count = rows.Count(row => row.Entry != null);
            var summary = new Label
            {
                Text = $"Do dodania: {count}   •   Pominięte: {rows.Count - count}",
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(8, 8, 0, 0)
            };

            var add = new Button { Text = "Dodaj poprawne wpisy", AutoSize = true, Enabled = count > 0, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = count > 0 ? "Anuluj" : "Zamknij", AutoSize = true, DialogResult = DialogResult.Cancel };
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
        }
    }
}
