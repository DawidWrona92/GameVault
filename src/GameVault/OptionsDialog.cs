using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class OptionsDialog : Form
    {
        private readonly CheckedListBox platforms = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
        private readonly TextBox name = new TextBox { Width = 225, AccessibleName = "Nazwa platformy" };

        private readonly AppearancePanel appearance;

        public OptionsDialog(IReadOnlyDictionary<Platform, bool> current, AppearancePalette palette)
        {
            Text = "Opcje";
            Font = WindowAppearance.InterfaceFont;
            AutoScaleMode = AutoScaleMode.Font;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(520, 425);
            MinimumSize = new Size(480, 340);
            foreach (var item in current)
                platforms.Items.Add(item.Key, item.Value);

            var help = new Label
            {
                Text = "Zaznacz zakładki, które chcesz widzieć. Ukrycie zakładki zachowuje gry.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var create = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            var add = new Button { Text = "Dodaj platformę", AutoSize = true };
            create.Controls.AddRange(new Control[] { name, add });
            add.Click += (_, __) => AddPlatform();

            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true,
                Padding = new Padding(8, 4, 8, 6), FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel };
            var save = new Button { Text = "Zapisz", AutoSize = true, DialogResult = DialogResult.OK };
            actions.Controls.AddRange(new Control[] { cancel, save });
            CancelButton = cancel;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(help, 0, 0);
            layout.Controls.Add(platforms, 0, 1);
            layout.Controls.Add(create, 0, 2);
            appearance = new AppearancePanel(palette);
            appearance.SetPlatforms(platforms.Items.Cast<Platform>());
            var pages = new TabControl { Dock = DockStyle.Fill };
            var platformsPage = new TabPage("Platformy");
            platformsPage.Controls.Add(layout);
            var appearancePage = new TabPage("Wygląd") { Padding = new Padding(12) };
            appearancePage.Controls.Add(appearance);
            pages.TabPages.Add(platformsPage);
            pages.TabPages.Add(appearancePage);
            Controls.Add(pages);
            Controls.Add(actions);
            WindowAppearance.StyleDialog(this, save);
        }

        public AppearancePalette Palette => appearance.Palette;

        public Dictionary<Platform, bool> PlatformTabs => platforms.Items.Cast<Platform>()
            .ToDictionary(platform => platform, platform => platforms.CheckedItems.Contains(platform));

        private void AddPlatform()
        {
            var platform = Platform.Resolve(name.Text);
            if (platform == null)
            {
                MessageBox.Show(this, "Podaj nazwę platformy (maksymalnie 80 znaków).", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int index = platforms.Items.IndexOf(platform);
            if (index < 0)
                index = platforms.Items.Add(platform, true);
            else
                platforms.SetItemChecked(index, true);
            platforms.SelectedIndex = index;
            appearance.SetPlatforms(platforms.Items.Cast<Platform>());
            name.Clear();
        }
    }
}
