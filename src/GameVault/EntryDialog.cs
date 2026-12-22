using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal sealed class EntryDialog : Form
    {
        private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        private const NumberStyles HoursStyle = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        private readonly TextBox titleBox = new TextBox { Dock = DockStyle.Fill };
        private readonly ComboBox platformBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        private readonly TextBox hoursBox = new TextBox { Dock = DockStyle.Fill };
        private readonly CheckBox completedBox = new CheckBox { Text = "Ukończona", AutoSize = true };
        private readonly bool wishlist;

        private EntryDialog(bool wishlist, bool editing, string title, Platform platform, bool fixedPlatform, IEnumerable<Platform> platforms)
        {
            this.wishlist = wishlist;
            Text = editing ? "Edytuj wpis" : wishlist ? "Dodaj do Wishlist" : "Dodaj grę";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, wishlist ? 153 : 220);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 2,
                RowCount = wishlist ? 3 : 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            titleBox.Text = title ?? "";
            AddField(layout, 0, "Tytuł", titleBox);

            if (wishlist)
                platformBox.Items.Add("Nieokreślona");
            foreach (var item in platforms)
                platformBox.Items.Add(item);
            platformBox.SelectedIndex = platform == null ? (wishlist ? 0 : -1) : platformBox.Items.IndexOf(platform);
            platformBox.Enabled = !fixedPlatform;
            AddField(layout, 1, wishlist ? "Platforma źródłowa" : "Platforma", platformBox);

            if (!wishlist)
            {
                AddField(layout, 2, "Godziny", hoursBox);
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
                layout.Controls.Add(completedBox, 1, 3);
            }

            var save = new Button { Text = "Zapisz", AutoSize = true };
            var cancel = new Button { Text = "Anuluj", AutoSize = true, DialogResult = DialogResult.Cancel };
            save.Click += SaveClick;
            AcceptButton = save;
            CancelButton = cancel;

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            var buttonRow = wishlist ? 2 : 4;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(buttons, 0, buttonRow);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
            ActiveControl = titleBox;
        }

        public EntryDialog(GameEntry entry, Platform fixedPlatform, IEnumerable<Platform> platforms)
            : this(false, entry != null, entry?.Title, entry?.Platform ?? fixedPlatform, fixedPlatform != null, platforms)
        {
            hoursBox.Text = (entry?.Hours ?? 0m).ToString(Polish);
            completedBox.Checked = entry?.Completed ?? false;
        }

        public EntryDialog(WishlistEntry entry, IEnumerable<Platform> platforms)
            : this(true, entry != null, entry?.Title, entry?.TargetPlatform, false, platforms)
        {
        }

        public GameEntry Game { get; private set; }
        public WishlistEntry Wish { get; private set; }

        private static void AddField(TableLayoutPanel layout, int row, string label, Control input)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            layout.Controls.Add(input, 1, row);
        }

        private void SaveClick(object sender, EventArgs e)
        {
            var title = titleBox.Text.Trim();
            if (title.Length == 0)
            {
                ShowError("Podaj tytuł.", titleBox);
                return;
            }

            var platform = platformBox.SelectedItem as Platform;
            if (wishlist)
            {
                Wish = new WishlistEntry(title, platform);
            }
            else
            {
                if (platform == null)
                {
                    ShowError("Wybierz platformę.", platformBox);
                    return;
                }

                var input = hoursBox.Text.Trim();
                if ((!decimal.TryParse(input, HoursStyle, Polish, out var hours)
                    && !decimal.TryParse(input, HoursStyle, CultureInfo.InvariantCulture, out hours)) || hours < 0)
                {
                    ShowError("Podaj nieujemną liczbę godzin, np. 12,5.", hoursBox);
                    return;
                }
                Game = new GameEntry(title, platform, hours, completedBox.Checked);
            }

            DialogResult = DialogResult.OK;
        }

        private void ShowError(string message, Control input)
        {
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            input.Focus();
        }
    }
}
