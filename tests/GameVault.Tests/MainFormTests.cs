#if NET48
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GameVault.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GameVault.Tests
{
    [TestClass]
    public sealed class MainFormTests
    {
        [STATestMethod]
        public void StartupShowsAllDefaultPlatformTabsWithoutSavedPreferences()
        {
            WithWindow((window, tabs) =>
            {
                var expected = new[] { "Wszystkie gry" }
                    .Concat(Platform.All.Select(platform => platform.Name))
                    .Concat(new[] { "Wishlist", "Statystyki" }).ToArray();

                CollectionAssert.AreEqual(expected, tabs.TabPages.Cast<TabPage>().Select(page => page.Text).ToArray());
                Assert.AreNotEqual(IntPtr.Zero, tabs.Handle);
                for (int index = 0; index < expected.Length; index++)
                    Assert.IsTrue(tabs.GetTabRect(index).Width > 0, expected[index]);
            });
        }

        [STATestMethod]
        public void StatisticsKeepsTabAreaVisibleWhenFiltersAreHidden()
        {
            WithWindow((window, tabs) =>
            {
                window.Show();
                int libraryHeight = tabs.Height;
                var statistics = tabs.TabPages.Cast<TabPage>().Single(page => page.Text == "Statystyki");

                tabs.SelectedTab = statistics;
                var layout = (TableLayoutPanel)tabs.Parent;
                Assert.AreEqual(3, layout.GetPositionFromControl(tabs).Row);
                Assert.IsTrue(tabs.Height >= libraryHeight);
                Assert.IsTrue(statistics.Visible);
                Assert.IsTrue(statistics.Controls.OfType<StatisticsView>().Single().Height > 100);

                tabs.SelectedIndex = 0;
                Assert.AreEqual(libraryHeight, tabs.Height);
                Assert.IsTrue(tabs.TabPages[0].Visible);
            });
        }

        [TestMethod]
        public void AppearancePreservesOverridesForCustomPlatformsAndCanReset()
        {
            var key = AppearancePalette.TabKey(Platform.Resolve("Sklep = Łódź"));
            var palette = new AppearancePalette();
            palette.Set(AppearancePalette.Accent, Color.White);
            palette.Set(key, Color.DarkMagenta);

            var restored = AppearancePalette.Parse(palette.Serialize());
            Assert.AreEqual("8B008B", AppearancePalette.Hex(restored.Get(key)));
            Assert.AreEqual(Color.White, AppearancePalette.TextOn(restored.Get(key)));
            Assert.AreEqual(Color.Black, AppearancePalette.TextOn(restored.Get(AppearancePalette.Accent)));

            restored.Reset();
            Assert.AreEqual(new AppearancePalette().Get(key), restored.Get(key));
        }

        [TestMethod]
        public void ThemeModePersistsAlongsideColorOverrides()
        {
            var defaults = AppearancePalette.Parse("");
            Assert.IsFalse(defaults.IsDark);
            var dark = new AppearancePalette { IsDark = true };
            Assert.AreNotEqual(defaults.Surface, dark.Surface);
            dark.Set(AppearancePalette.TabKey(Platform.Find("steam")), Color.Orange);
            var restored = AppearancePalette.Parse(dark.Serialize());
            Assert.IsTrue(restored.IsDark);
            Assert.AreEqual("FFA500", AppearancePalette.Hex(restored.Get("tab:steam")));
        }

        private static void WithWindow(Action<MainForm, TabControl> test)
        {
            var directory = Path.Combine(Path.GetTempPath(), "GameVaultTabs-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var storage = new CsvLibrary(directory))
                using (var window = new MainForm(storage, storage.LoadGames(), storage.LoadWishlist(), storage.LoadPlatformTabs()))
                {
                    var layout = window.Controls.OfType<TableLayoutPanel>().Single();
                    test(window, layout.Controls.OfType<TabControl>().Single());
                }
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
#endif
