using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class MainForm : Form
    {
        private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        private readonly CsvLibrary storage;
        private List<GameEntry> games;
        private List<WishlistEntry> wishlist;
        private Dictionary<Platform, bool> platformTabs;
        private readonly Dictionary<Platform, TabPage> platformPages = new Dictionary<Platform, TabPage>();
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill, DrawMode = TabDrawMode.OwnerDrawFixed };
        private readonly Label header;
        private AppearancePalette palette = AppearanceSettings.LoadPalette();
        private readonly TextBox search = new TextBox { Width = 200, AccessibleName = "Szukaj po tytule" };
        private readonly ComboBox platformFilter = Filter("Wszystkie platformy");
        private readonly ComboBox completionFilter = Filter("Dowolny postęp", "Ukończone", "Nieukończone");
        private readonly CheckBox copiesFilter = new CheckBox { Text = "Tylko kopie na kilku platformach", AutoSize = true };
        private readonly Button add = ActionButton("Dodaj grę");
        private readonly Button edit = ActionButton("Edytuj");
        private readonly Button remove = ActionButton("Usuń");
        private readonly Button import = ActionButton("Importuj CSV…");
        private readonly Button export = ActionButton("Eksportuj bibliotekę…");
        private readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
        private TabPage all;
        private TabPage wishlistPage;
        private TabPage statisticsPage;
        private readonly StatisticsView statistics = new StatisticsView();
        private readonly HashSet<string> expandedTitles = new HashSet<string>();
        private int overviewSortColumn;
        private bool overviewDescending;

        public MainForm(CsvLibrary storage, List<GameEntry> games, List<WishlistEntry> wishlist,
            Dictionary<Platform, bool> platformTabs)
        {
            this.storage = storage;
            this.games = games;
            this.wishlist = wishlist;
            this.platformTabs = platformTabs;
            foreach (var platform in games.Select(game => game.Platform).Distinct())
            {
                if (!platformTabs.ContainsKey(platform))
                    platformTabs.Add(platform, true);
            }
            RegisterWishlistSources();

            Text = "GameVault";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1080, 670);
            MinimumSize = new Size(880, 450);
            BackColor = Color.FromArgb(245, 247, 251);

            header = new Label
            {
                Text = "GameVault",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(27, 38, 59),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Dock = DockStyle.Top,
                Height = 62
            };

            var actions = CreateToolbar(45);
            var options = ActionButton("Opcje…");
            actions.Controls.AddRange(new Control[] { add, edit, remove, import, export, options });

            var filters = CreateToolbar(37);
            var searchLabel = new Label { Text = "Szukaj", AutoSize = true, Margin = new Padding(4, 6, 3, 0) };
            filters.Controls.AddRange(new Control[] { searchLabel, search, platformFilter, completionFilter, copiesFilter });

            all = AddPage("Wszystkie gry", null, false, grouped: true);
            var overview = (DataGridView)all.Controls[0];
            overview.ColumnHeaderMouseClick += (_, e) =>
            {
                if (e.Button != MouseButtons.Left)
                    return;
                overviewDescending = overviewSortColumn == e.ColumnIndex && !overviewDescending;
                overviewSortColumn = e.ColumnIndex;
                RefreshView();
            };
            overview.CellClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == 0)
                    ToggleGroup(overview.Rows[e.RowIndex].Tag);
            };
            overview.KeyDown += (_, e) =>
            {
                if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && SelectedEntry is string)
                {
                    e.SuppressKeyPress = true;
                    ToggleGroup(SelectedEntry);
                }
            };
            tabs.Multiline = true;
            tabs.Padding = new Point(12, 7);
            tabs.DrawItem += DrawTab;
            RefreshPlatformTabs();
            wishlistPage = AddPage("Wishlist", null, true);
            statisticsPage = new TabPage("Statystyki");
            statisticsPage.Controls.Add(statistics);
            tabs.TabPages.Add(statisticsPage);

            var footer = new StatusStrip { SizingGrip = false };
            footer.Items.Add(status);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var sections = new Control[] { header, actions, filters, tabs, footer };
            for (int row = 0; row < sections.Length; row++)
            {
                sections[row].Margin = Padding.Empty;
                layout.Controls.Add(sections[row], 0, row);
            }
            Controls.Add(layout);
            ApplyAppearance();

            tabs.SelectedIndexChanged += (_, __) =>
            {
                tabs.Invalidate();
                RefreshView();
            };
            search.TextChanged += (_, __) => RefreshView();
            platformFilter.SelectedIndexChanged += (_, __) => RefreshView();
            completionFilter.SelectedIndexChanged += (_, __) => RefreshView();
            copiesFilter.CheckedChanged += (_, __) => RefreshView();
            add.Click += (_, __) => EditEntry(false);
            edit.Click += (_, __) => EditEntry(true);
            remove.Click += (_, __) => RemoveEntry();
            import.Click += (_, __) => ImportCsv();
            export.Click += (_, __) => ExportGames();
            options.Click += (_, __) => ShowOptions();
            Load += (_, __) =>
            {
                ColumnWidthSettings.Restore(this);
                if (tabs.SelectedTab == null)
                    tabs.SelectedTab = all;
                RefreshView();
            };
            FormClosed += (_, __) => ColumnWidthSettings.Save(this);
        }

        private bool IsWishlist => tabs.SelectedTab == wishlistPage;
        private Platform ActivePlatform => tabs.SelectedTab?.Tag as Platform;
        private DataGridView ActiveGrid => tabs.SelectedTab?.Controls[0] as DataGridView;
        private object SelectedEntry => ActiveGrid?.CurrentRow?.Tag;

        private TabPage AddPage(string title, Platform platform, bool isWishlist, bool grouped = false)
        {
            var page = new TabPage(title) { Tag = platform, Padding = new Padding(5) };
            var grid = CreateGrid();
            grid.Name = isWishlist ? "wishlist" : platform == null ? "overview"
                : Platform.Find(platform.Id) != null ? platform.Id : "custom-" + Uri.EscapeDataString(platform.Id.ToUpperInvariant());
            AddColumn(grid, "Tytuł", 460);
            if (isWishlist)
            {
                AddColumn(grid, "Platforma źródłowa", 145);
                AddColumn(grid, "Powtórzenia na Wishliście", 220);
                AddColumn(grid, "W bibliotece", 250);
            }
            else
            {
                AddColumn(grid, "Platforma", grouped ? 225 : 130);
                var hours = AddColumn(grid, "Godziny", 85);
                hours.ValueType = typeof(decimal);
                hours.DefaultCellStyle.FormatProvider = Polish;
                hours.DefaultCellStyle.Format = "G";
                hours.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                AddColumn(grid, "Ukończona", 85);
                if (!grouped)
                    AddColumn(grid, "Inne platformy", 230);
            }
            if (grouped)
            {
                foreach (DataGridViewColumn column in grid.Columns)
                    column.SortMode = DataGridViewColumnSortMode.Programmatic;
            }
            grid.SelectionChanged += (_, __) => UpdateSelection();
            grid.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0)
                    EditEntry(true);
            };

            page.Controls.Add(grid);
            ApplyColors(page);
            if (platform == null)
                tabs.TabPages.Add(page);
            return page;
        }

        internal static DataGridView CreateGrid()
        {
            var grid = new FittedGrid
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToResizeColumns = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                GridColor = Color.FromArgb(225, 230, 239),
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells
            };
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.DefaultCellStyle.Padding = new Padding(5, 4, 5, 4);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(41, 79, 136);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(243, 246, 252);
            return grid;
        }

        internal static DataGridViewTextBoxColumn AddColumn(DataGridView grid, string header, int width)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = header,
                HeaderText = header,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Resizable = DataGridViewTriState.True,
                MinimumWidth = 40,
                Width = width,
                SortMode = DataGridViewColumnSortMode.Automatic
            };
            grid.Columns.Add(column);
            return column;
        }

        private static FlowLayoutPanel CreateToolbar(int height)
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                MinimumSize = new Size(0, height),
                Padding = new Padding(10, 4, 10, 2)
            };
        }

        private static Button ActionButton(string text)
        {
            return new Button { Text = text, AutoSize = true, MinimumSize = new Size(76, 29) };
        }

        private static ComboBox Filter(params string[] labels)
        {
            var menu = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 132 };
            menu.Items.AddRange(labels);
            menu.SelectedIndex = 0;
            return menu;
        }

        private void RefreshView()
        {
            var grid = ActiveGrid;
            bool showStatistics = tabs.SelectedTab == statisticsPage;
            add.Visible = !showStatistics;
            edit.Visible = !showStatistics;
            remove.Visible = !showStatistics;
            search.Parent.Visible = !showStatistics;
            if (showStatistics)
                statistics.RefreshStatistics(games, platformTabs.Keys);
            add.Enabled = grid != null;
            if (grid == null)
            {
                UpdateSelection();
                status.Text = "";
                return;
            }

            var selected = grid.CurrentRow?.Tag;
            var sortColumn = grid.SortedColumn;
            var direction = grid.SortOrder == SortOrder.Descending
                ? ListSortDirection.Descending : ListSortDirection.Ascending;
            bool showAll = tabs.SelectedTab == all;
            platformFilter.Visible = showAll;
            completionFilter.Visible = !IsWishlist;
            copiesFilter.Visible = !IsWishlist;
            add.Text = IsWishlist ? "Dodaj do Wishlist" : "Dodaj grę";

            var groups = games.ToLookup(game => TitleMatching.Key(game.Title));
            var query = TitleMatching.Key(search.Text);
            grid.SuspendLayout();
            try
            {
                grid.Rows.Clear();
                if (IsWishlist)
                {
                    var wishesByTitle = wishlist.SelectMany(wish => wish.GameTitles
                            .Select(TitleMatching.Key).Distinct().Select(key => (Key: key, Wish: wish)))
                        .ToLookup(item => item.Key, item => item.Wish);
                    var listingsByTitle = wishlist.ToLookup(wish => TitleMatching.Key(wish.Title));
                    foreach (var wish in wishlist.Where(entry => TitleMatching.Key(entry.Title).Contains(query)
                        || entry.GameTitles.Any(title => TitleMatching.Key(title).Contains(query))))
                    {
                        var ownership = new List<string>();
                        var repeats = new List<string>();
                        foreach (var title in wish.GameTitles)
                        {
                            var prefix = wish.BundleGames.Count > 0 ? title + " — " : "";
                            var matches = TitleMatching.Find(title, games);
                            if (matches.Owned.Length > 0)
                                ownership.Add(prefix + "Masz już: " + TitleMatching.PlatformNames(matches.Owned));
                            if (matches.Possible.Length > 0)
                                ownership.Add(prefix + "Możliwe dopasowanie: " + Describe(matches.Possible));

                            var others = wishesByTitle[TitleMatching.Key(title)];
                            var sources = string.Join(", ", others.Where(other => other != wish)
                                .Select(other => other.TargetPlatform).Distinct()
                                .Select(source => source?.Name ?? "Nieokreślona").OrderBy(source => source));
                            if (sources.Length > 0)
                                repeats.Add(prefix + "Jest też na: " + sources);
                        }

                        if (wish.BundleGames.Count > 0)
                        {
                            var sameListing = listingsByTitle[TitleMatching.Key(wish.Title)]
                                .Where(other => other != wish)
                                .Select(other => other.TargetPlatform).Distinct()
                                .Select(source => source?.Name ?? "Nieokreślona").OrderBy(source => source);
                            var listingSources = string.Join(", ", sameListing);
                            if (listingSources.Length > 0)
                                repeats.Add("Nazwa zestawu powtarza się na: " + listingSources);
                        }

                        var titleText = wish.BundleGames.Count > 0
                            ? wish.Title + Environment.NewLine + string.Join(" • ", wish.BundleGames)
                            : wish.Title;
                        var index = grid.Rows.Add(titleText, wish.TargetPlatform?.Name ?? "Nieokreślona",
                            string.Join(Environment.NewLine, repeats),
                            string.Join(Environment.NewLine, ownership));
                        grid.Rows[index].Tag = wish;
                    }
                }
                else if (showAll)
                {
                    RenderGroupedGames(grid, groups, query);
                }
                else
                {
                    var platform = ActivePlatform;
                    foreach (var game in games)
                    {
                        var key = TitleMatching.Key(game.Title);
                        if (!(platform == null || game.Platform.Equals(platform)) || !key.Contains(query))
                            continue;
                        if (completionFilter.SelectedIndex != 0 && game.Completed != (completionFilter.SelectedIndex == 1))
                            continue;
                        var otherPlatforms = TitleMatching.PlatformNames(groups[key].Where(other => !other.Platform.Equals(game.Platform)));
                        if (copiesFilter.Checked && otherPlatforms.Length == 0)
                            continue;
                        var index = grid.Rows.Add(game.Title, game.Platform.Name, game.Hours, game.Completed ? "Tak" : "Nie", otherPlatforms);
                        grid.Rows[index].Tag = game;
                    }
                }

                if (!showAll)
                    grid.Sort(sortColumn ?? grid.Columns[0], direction);
                if (selected != null)
                {
                    var row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(candidate => Equals(candidate.Tag, selected));
                    if (row != null)
                        grid.CurrentCell = row.Cells[0];
                }
            }
            finally
            {
                grid.ResumeLayout();
            }
            UpdateSelection();
            status.Text = grid.RowCount == 0 ? "Brak wpisów w tym widoku" : $"Widoczne wpisy: {grid.RowCount}";
        }

        private void ToggleGroup(object entry)
        {
            if (!(entry is string key))
                return;
            if (!expandedTitles.Remove(key))
                expandedTitles.Add(key);
            var grid = ActiveGrid;
            int firstVisibleRow = grid.FirstDisplayedScrollingRowIndex;
            RefreshView();
            if (firstVisibleRow >= 0 && firstVisibleRow < grid.RowCount)
                grid.FirstDisplayedScrollingRowIndex = firstVisibleRow;
        }

        private void RenderGroupedGames(DataGridView grid, ILookup<string, GameEntry> groups, string query)
        {
            var platform = platformFilter.SelectedItem as Platform;
            var visible = groups.Where(group => group.Key.Contains(query) && (!copiesFilter.Checked || group.Count() > 1))
                .Select(group => new
                {
                    Group = group,
                    Copies = group.Where(game => (platform == null || game.Platform.Equals(platform))
                        && (completionFilter.SelectedIndex == 0 || game.Completed == (completionFilter.SelectedIndex == 1)))
                        .OrderBy(game => game.Platform.Name).ToList()
                })
                .Where(group => group.Copies.Count > 0)
                .OrderBy(group => group.Group.First().Title)
                .ToList();

            switch (overviewSortColumn)
            {
                case 1:
                    visible = visible.OrderBy(group => TitleMatching.PlatformNames(group.Group)).ToList();
                    break;
                case 2:
                    visible = visible.OrderBy(group => group.Group.Count() == 1 ? group.Group.First().Hours : (decimal?)null).ToList();
                    break;
                case 3:
                    visible = visible.OrderBy(group => group.Group.Count() == 1 ? group.Group.First().Completed : (bool?)null).ToList();
                    break;
            }
            if (overviewDescending)
                visible.Reverse();

            foreach (DataGridViewColumn column in grid.Columns)
                column.HeaderCell.SortGlyphDirection = column.Index != overviewSortColumn ? SortOrder.None
                    : overviewDescending ? SortOrder.Descending : SortOrder.Ascending;

            foreach (var item in visible)
            {
                bool grouped = item.Group.Count() > 1;
                if (grouped)
                {
                    bool expanded = expandedTitles.Contains(item.Group.Key);
                    var index = grid.Rows.Add((expanded ? "▼ " : "▶ ") + item.Group.First().Title,
                        TitleMatching.PlatformNames(item.Group), null, null);
                    var row = grid.Rows[index];
                    row.Tag = item.Group.Key;
                    if (!SystemInformation.HighContrast)
                        row.DefaultCellStyle.BackColor = AppearancePalette.Mix(Color.White, palette.Get(AppearancePalette.Accent), 13);
                    row.Cells[0].ToolTipText = "Kliknij lub naciśnij Enter, aby rozwinąć lub zwinąć kopie.";
                    if (!expanded)
                        continue;
                }

                foreach (var game in item.Copies)
                {
                    var index = grid.Rows.Add(game.Title, game.Platform.Name, game.Hours, game.Completed ? "Tak" : "Nie");
                    var row = grid.Rows[index];
                    row.Tag = game;
                    if (grouped)
                        row.Cells[0].Style.Padding = new Padding(25, 4, 5, 4);
                }
            }
        }

        private void UpdateSelection()
        {
            edit.Enabled = SelectedEntry is GameEntry || SelectedEntry is WishlistEntry;
            remove.Enabled = edit.Enabled;
        }

        private void EditEntry(bool editing)
        {
            if (editing && !(SelectedEntry is GameEntry || SelectedEntry is WishlistEntry))
                return;

            if (IsWishlist)
            {
                var old = editing ? SelectedEntry as WishlistEntry : null;
                using (var dialog = new EntryDialog(old, platformTabs.Keys))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return;
                    var edited = dialog.Wish;
                    var key = TitleMatching.Key(edited.Title);
                    if (wishlist.Any(wish => wish != old && Equals(wish.TargetPlatform, edited.TargetPlatform)
                        && TitleMatching.Key(wish.Title) == key))
                    {
                        MessageBox.Show(this, "Ten tytuł jest już na Wishliście z tej platformy.", "Wishlist",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    var changed = new List<WishlistEntry>(wishlist);
                    if (old == null)
                        changed.Add(dialog.Wish);
                    else
                        changed[changed.IndexOf(old)] = dialog.Wish;
                    SaveWishlist(changed);
                }
                return;
            }

            var previous = editing ? SelectedEntry as GameEntry : null;
            using (var dialog = new EntryDialog(previous, ActivePlatform, platformTabs.Keys))
            {
                while (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    var game = dialog.Game;
                    if (!CanSave(game, previous))
                    {
                        dialog.DialogResult = DialogResult.None;
                        continue;
                    }
                    var changed = new List<GameEntry>(games);
                    if (previous == null)
                        changed.Add(game);
                    else
                        changed[changed.IndexOf(previous)] = game;
                    if (SaveGames(changed))
                        break;
                    dialog.DialogResult = DialogResult.None;
                }
            }
        }

        private bool CanSave(GameEntry game, GameEntry previous)
        {
            var key = TitleMatching.Key(game.Title);
            if (previous != null && previous.Platform.Equals(game.Platform) && TitleMatching.Key(previous.Title) == key)
                return true;

            var matches = TitleMatching.Find(game.Title, games.Where(other => other != previous));
            var duplicate = matches.Owned.FirstOrDefault(other => other.Platform.Equals(game.Platform));
            if (duplicate != null)
            {
                MessageBox.Show(this, $"W zakładce {game.Platform.Name} istnieje już „{duplicate.Title}”.\n" +
                    "Aby zmienić postęp, wybierz ten wpis i kliknij Edytuj.", "Duplikat",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            string warning;
            if (matches.Owned.Length > 0)
                warning = $"„{game.Title}” jest już w bibliotece na {TitleMatching.PlatformNames(matches.Owned)}.";
            else if (matches.Possible.Length > 0)
                warning = "Możliwe dopasowanie: " + Describe(matches.Possible);
            else
                return true;

            return MessageBox.Show(this, $"{warning}\n\nZapisać osobną kopię na {game.Platform.Name}?",
                "Sprawdź dopasowanie", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private static string Describe(IEnumerable<GameEntry> entries)
        {
            return string.Join(", ", entries.Select(game => $"{game.Title} ({game.Platform.Name})").Distinct());
        }

        private void RemoveEntry()
        {
            var item = SelectedEntry;
            var game = item as GameEntry;
            var wish = item as WishlistEntry;
            if (game == null && wish == null)
                return;
            var label = game == null ? wish.Title : $"{game.Title} ({game.Platform.Name})";
            if (MessageBox.Show(this, $"Usunąć „{label}”?", "Usuń wpis", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            if (game != null)
                SaveGames(games.Where(entry => entry != game).ToList());
            else
                SaveWishlist(wishlist.Where(entry => entry != wish).ToList());
        }

        private void ApplyAppearance()
        {
            bool highContrast = SystemInformation.HighContrast;
            BackColor = highContrast ? SystemColors.Control : palette.Get(AppearancePalette.Background);
            ForeColor = highContrast ? SystemColors.ControlText : AppearancePalette.TextOn(BackColor);
            header.BackColor = highContrast ? SystemColors.Control : palette.Get(AppearancePalette.Header);
            header.ForeColor = highContrast ? SystemColors.ControlText : AppearancePalette.TextOn(header.BackColor);
            add.UseVisualStyleBackColor = highContrast;
            add.BackColor = highContrast ? SystemColors.Control : palette.Get(AppearancePalette.Accent);
            add.ForeColor = highContrast ? SystemColors.ControlText : AppearancePalette.TextOn(add.BackColor);
            foreach (TabPage page in tabs.TabPages)
                ApplyColors(page);
            foreach (var page in platformPages.Values.Where(page => page.Parent == null))
                ApplyColors(page);
            tabs.Invalidate();
        }

        private void ApplyColors(Control control)
        {
            bool highContrast = SystemInformation.HighContrast;
            var accent = palette.Get(AppearancePalette.Accent);
            if (control is TabPage page)
            {
                page.UseVisualStyleBackColor = false;
                page.BackColor = highContrast ? SystemColors.Control : AppearancePalette.Mix(Color.White, palette.Get(AppearancePalette.Background), 50);
                page.ForeColor = highContrast ? SystemColors.ControlText : AppearancePalette.TextOn(page.BackColor);
            }
            if (control is DataGridView grid)
            {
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

            foreach (Control child in control.Controls)
                ApplyColors(child);
        }

        private void DrawTab(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= tabs.TabCount)
                return;
            var page = tabs.TabPages[e.Index];
            bool selected = e.Index == tabs.SelectedIndex;
            bool highContrast = SystemInformation.HighContrast;
            var color = palette.Get(page.Tag is Platform platform ? AppearancePalette.TabKey(platform) : AppearancePalette.Accent);
            var background = selected ? color : AppearancePalette.Mix(Color.White, color, 19);
            if (highContrast)
                background = selected ? SystemColors.Highlight : SystemColors.Control;
            var foreground = highContrast ? (selected ? SystemColors.HighlightText : SystemColors.ControlText)
                : AppearancePalette.TextOn(background);
            using (var brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.Bounds);
            if (!highContrast)
            {
                using (var brush = new SolidBrush(color))
                    e.Graphics.FillRectangle(brush, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
            }
            TextRenderer.DrawText(e.Graphics, page.Text, tabs.Font, Rectangle.Inflate(e.Bounds, -3, 0), foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (selected && tabs.Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(e.Bounds, -2, -2), foreground, background);
        }

        private void ShowOptions()
        {
            using (var dialog = new OptionsDialog(platformTabs, palette))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                var changed = dialog.PlatformTabs;
                if (changed.Count != platformTabs.Count || changed.Any(pair =>
                    !platformTabs.TryGetValue(pair.Key, out bool visible) || visible != pair.Value))
                    SavePlatformTabs(changed);
                if (dialog.Palette.Serialize() != palette.Serialize() &&
                    TrySave(() => AppearanceSettings.SavePalette(dialog.Palette)))
                {
                    palette = dialog.Palette;
                    ApplyAppearance();
                    RefreshView();
                }
            }
        }

        private bool SavePlatformTabs(Dictionary<Platform, bool> changed)
        {
            if (!TrySave(() => storage.SavePlatformTabs(changed)))
                return false;
            platformTabs = changed;
            RefreshPlatformTabs();
            RefreshView();
            return true;
        }

        private void RefreshPlatformTabs()
        {
            if (ActivePlatform != null && !platformTabs[ActivePlatform])
                tabs.SelectedTab = all;

            foreach (var pair in platformTabs)
            {
                bool created = !platformPages.TryGetValue(pair.Key, out var page);
                if (created)
                {
                    if (!pair.Value)
                        continue;
                    page = AddPage(pair.Key.Name, pair.Key, false);
                    platformPages.Add(pair.Key, page);
                }

                bool attached = tabs.TabPages.Contains(page);
                if (pair.Value && !attached)
                {
                    // Use Add during construction so WinForms can register every page before creating its handle.
                    if (wishlistPage == null)
                        tabs.TabPages.Add(page);
                    else
                        tabs.TabPages.Insert(tabs.TabPages.IndexOf(wishlistPage), page);
                    if (created && IsHandleCreated)
                        ColumnWidthSettings.Restore(page);
                }
                else if (!pair.Value && attached)
                {
                    tabs.TabPages.Remove(page);
                }
            }

            var selected = platformFilter.SelectedItem as Platform;
            while (platformFilter.Items.Count > 1)
                platformFilter.Items.RemoveAt(platformFilter.Items.Count - 1);
            foreach (var platform in platformTabs.Keys)
                platformFilter.Items.Add(platform);
            platformFilter.SelectedIndex = selected == null ? 0 : Math.Max(0, platformFilter.Items.IndexOf(selected));
        }

        private void ImportCsv()
        {
            using (var file = new OpenFileDialog { Filter = "Pliki CSV (*.csv)|*.csv", Title = "Importuj CSV" })
            {
                if (file.ShowDialog(this) != DialogResult.OK)
                    return;

                CsvImportKind? kind;
                try
                {
                    kind = CsvLibrary.DetectImportKind(file.FileName);
                }
                catch (Exception ex) when (Program.IsFileError(ex))
                {
                    MessageBox.Show(this, ex.Message, "Błąd importu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (kind == CsvImportKind.Unspecified)
                    kind = ChooseImportDestination();
                if (kind == CsvImportKind.Wishlist)
                    ImportWishlist(file.FileName);
                else if (kind == CsvImportKind.Library)
                    ImportGames(file.FileName);
            }
        }

        private CsvImportKind? ChooseImportDestination()
        {
            using (var dialog = new Form
            {
                Text = "Wybierz cel importu",
                Font = SystemFonts.MessageBoxFont,
                AutoScaleMode = AutoScaleMode.Font,
                ClientSize = new Size(425, 126),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            })
            {
                var instructions = new Label
                {
                    Text = "Nagłówek CSV nie pozwala ustalić celu. Gdzie zapisać pozycje?",
                    Dock = DockStyle.Fill,
                    Padding = new Padding(12, 12, 12, 8)
                };
                var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8) };
                var library = new Button { Text = "Biblioteka", DialogResult = DialogResult.Yes, AutoSize = true };
                var wishlistButton = new Button { Text = "Wishlist", DialogResult = DialogResult.No, AutoSize = true };
                var cancel = new Button { Text = "Anuluj", DialogResult = DialogResult.Cancel, AutoSize = true };
                buttons.Controls.AddRange(new Control[] { library, wishlistButton, cancel });
                dialog.CancelButton = cancel;
                dialog.Controls.Add(instructions);
                dialog.Controls.Add(buttons);

                var result = dialog.ShowDialog(this);
                if (result == DialogResult.Yes)
                    return CsvImportKind.Library;
                if (result == DialogResult.No)
                    return CsvImportKind.Wishlist;
                return null;
            }
        }

        private void ImportGames(string path)
        {
            using (var preview = new ImportDialog(
                fallback => CsvLibrary.PreviewImport(path, fallback, games), ActivePlatform, platformTabs))
            {
                if (preview.ShowDialog(this) != DialogResult.OK)
                    return;
                if (preview.Entries.Count > 0 && !SaveGames(games.Concat(preview.Entries).ToList()))
                    return;

                var changed = new Dictionary<Platform, bool>(platformTabs);
                foreach (var platform in preview.TargetPlatforms)
                    changed[platform] = true;
                if (preview.TargetPlatforms.Any(platform => !platformTabs.TryGetValue(platform, out bool visible) || !visible)
                    && !SavePlatformTabs(changed))
                    return;

                tabs.SelectedTab = preview.TargetPlatforms.Count == 1
                    ? platformPages[preview.TargetPlatforms[0]]
                    : all;
            }
        }

        private void ExportGames()
        {
            using (var file = new SaveFileDialog
            {
                Filter = "Pliki CSV (*.csv)|*.csv",
                Title = "Eksportuj całą bibliotekę",
                FileName = "GameVault-Biblioteka.csv",
                DefaultExt = "csv"
            })
            {
                if (file.ShowDialog(this) == DialogResult.OK &&
                    TrySave(() => storage.ExportGames(file.FileName, games)))
                    status.Text = $"Wyeksportowano wpisy: {games.Count}";
            }
        }

        private bool SaveGames(List<GameEntry> changed)
        {
            if (!TrySave(() => storage.SaveGames(changed)))
                return false;
            games = changed;
            RefreshView();
            return true;
        }

        private void ImportWishlist(string path)
        {
            using (var preview = new WishlistImportDialog(path, platformTabs.Keys, wishlist))
            {
                if (preview.ShowDialog(this) == DialogResult.OK &&
                    SaveWishlist(wishlist.Concat(preview.Entries).ToList()))
                    tabs.SelectedTab = wishlistPage;
            }
        }

        private void RegisterWishlistSources()
        {
            foreach (var source in wishlist.Select(wish => wish.TargetPlatform).Where(source => source != null).Distinct())
            {
                if (!platformTabs.ContainsKey(source))
                    platformTabs.Add(source, false);
            }
        }

        private bool SaveWishlist(List<WishlistEntry> changed)
        {
            if (!TrySave(() => storage.SaveWishlist(changed)))
                return false;

            wishlist = changed;
            int platformCount = platformTabs.Count;
            RegisterWishlistSources();
            if (platformTabs.Count != platformCount)
                RefreshPlatformTabs();
            RefreshView();
            return true;
        }

        private bool TrySave(Action write)
        {
            try
            {
                write();
                return true;
            }
            catch (Exception ex) when (Program.IsFileError(ex) || ex is System.Text.EncoderFallbackException || ex is ConfigurationErrorsException)
            {
                MessageBox.Show(this, ex.Message, "Błąd zapisu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
