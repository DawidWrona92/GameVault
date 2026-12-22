using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class WishlistImportDialog : Form
    {
        public IReadOnlyList<WishlistEntry> Entries { get; private set; } = Array.Empty<WishlistEntry>();

        public WishlistImportDialog(string path, IEnumerable<Platform> platforms, IEnumerable<WishlistEntry> existing)
        {
            Text = "Podgląd importu Wishlist";
            Font = WindowAppearance.InterfaceFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(850, 430);
            MinimumSize = new Size(620, 300);

            var grid = MainForm.CreateGrid();
            MainForm.AddColumn(grid, "Wiersz", 62);
            MainForm.AddColumn(grid, "Tytuł", 305);
            MainForm.AddColumn(grid, "Platforma źródłowa", 145);
            MainForm.AddColumn(grid, "Wynik", 285);

            var platform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
            platform.Items.Add("Wybierz platformę");
            foreach (var item in platforms)
                platform.Items.Add(item);
            platform.SelectedIndex = 0;
            var header = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
            header.Controls.Add(new Label { Text = "Platforma dla wierszy bez platformy:", AutoSize = true, Margin = new Padding(3, 7, 3, 0) });
            header.Controls.Add(platform);

            var summary = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 6, 8, 6) };
            var add = new Button { Text = "Dodaj do Wishlist", AutoSize = true, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 45, Padding = new Padding(6),
                FlowDirection = FlowDirection.RightToLeft
            };
            buttons.Controls.AddRange(new Control[] { cancel, add });
            CancelButton = cancel;

            Controls.Add(grid);
            Controls.Add(buttons);
            Controls.Add(summary);
            Controls.Add(header);
            WindowAppearance.StyleDialog(this, add);
            platform.SelectedIndexChanged += (_, __) => RefreshPreview();
            RefreshPreview();

            void RefreshPreview()
            {
                grid.Rows.Clear();
                Entries = Array.Empty<WishlistEntry>();
                add.Enabled = false;
                try
                {
                    var rows = CsvLibrary.PreviewWishlistImport(path, platform.SelectedItem as Platform, existing);
                    foreach (var row in rows)
                    {
                        var title = row.Entry?.BundleGames.Count > 0
                            ? row.Title + Environment.NewLine + string.Join(" • ", row.Entry.BundleGames)
                            : row.Title;
                        grid.Rows.Add(row.Line, title, row.Platform?.Name, row.Message);
                    }
                    Entries = rows.Where(row => row.Entry != null).Select(row => row.Entry).ToArray();
                    add.Enabled = Entries.Count > 0;
                    summary.Text = $"Do dodania: {Entries.Count}   •   Pominięte: {rows.Count - Entries.Count}";
                }
                catch (Exception ex) when (Program.IsFileError(ex))
                {
                    summary.Text = ex.Message;
                }
            }
        }
    }
}
