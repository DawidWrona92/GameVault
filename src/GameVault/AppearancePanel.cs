using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class AppearancePanel : UserControl
    {
        private readonly ListBox targets = new ListBox { Dock = DockStyle.Fill, AccessibleName = "Element do zmiany koloru" };
        private readonly Button color = new Button { AutoSize = true, UseVisualStyleBackColor = false };
        public AppearancePalette Palette { get; }

        public AppearancePanel(AppearancePalette current)
        {
            Dock = DockStyle.Fill;
            Palette = AppearancePalette.Parse(current.Serialize());
            var reset = new Button { Text = "Przywróć domyślne", AutoSize = true };
            reset.Click += (_, __) =>
            {
                Palette.Reset();
                UpdateSwatch();
            };
            color.Click += (_, __) => ChooseColor();
            targets.SelectedIndexChanged += (_, __) => UpdateSwatch();

            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 5, 0, 0) };
            actions.Controls.AddRange(new Control[] { color, reset });
            Controls.Add(targets);
            Controls.Add(actions);
        }

        public void SetPlatforms(IEnumerable<Platform> platforms)
        {
            var previous = targets.SelectedItem as Target;
            targets.BeginUpdate();
            try
            {
                targets.Items.Clear();
                targets.Items.Add(new Target(AppearancePalette.Header, "Nagłówek okna"));
                targets.Items.Add(new Target(AppearancePalette.Background, "Tło okna"));
                targets.Items.Add(new Target(AppearancePalette.Accent, "Akcent i zaznaczenie"));
                foreach (var platform in platforms)
                    targets.Items.Add(new Target(AppearancePalette.TabKey(platform), "Zakładka „" + platform.Name + "”"));
                targets.SelectedItem = targets.Items.Cast<Target>().FirstOrDefault(item => item.Key == previous?.Key)
                    ?? targets.Items[0];
            }
            finally
            {
                targets.EndUpdate();
            }
        }

        private void UpdateSwatch()
        {
            if (!(targets.SelectedItem is Target target))
                return;
            var selected = Palette.Get(target.Key);
            color.BackColor = selected;
            color.ForeColor = AppearancePalette.TextOn(selected);
            color.Text = "Zmień kolor #" + AppearancePalette.Hex(selected);
        }

        private void ChooseColor()
        {
            if (!(targets.SelectedItem is Target target))
                return;
            using (var dialog = new ColorDialog { Color = Palette.Get(target.Key), FullOpen = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                Palette.Set(target.Key, dialog.Color);
                UpdateSwatch();
            }
        }

        private sealed class Target
        {
            public Target(string key, string label)
            {
                Key = key;
                Label = label;
            }
            public string Key { get; }
            private string Label { get; }
            public override string ToString() => Label;
        }
    }
}
