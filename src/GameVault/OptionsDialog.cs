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

        public OptionsDialog(IReadOnlyDictionary<Platform, bool> current)
        {
            Text = "Opcje";
            Font = SystemFonts.MessageBoxFont;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(480, 390);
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

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel };
            var save = new Button { Text = "Zapisz", AutoSize = true, DialogResult = DialogResult.OK };
            actions.Controls.AddRange(new Control[] { cancel, save });
            CancelButton = cancel;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(help, 0, 0);
            layout.Controls.Add(platforms, 0, 1);
            layout.Controls.Add(create, 0, 2);
            layout.Controls.Add(actions, 0, 3);
            Controls.Add(layout);
        }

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
            name.Clear();
        }
    }
}
