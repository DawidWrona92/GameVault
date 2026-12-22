#if NET48
using System;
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
            var directory = Path.Combine(Path.GetTempPath(), "GameVaultTabs-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var storage = new CsvLibrary(directory))
                using (var window = new MainForm(storage, storage.LoadGames(), storage.LoadWishlist(), storage.LoadPlatformTabs()))
                {
                    var layout = window.Controls.OfType<TableLayoutPanel>().Single();
                    var tabs = layout.Controls.OfType<TabControl>().Single();
                    var expected = new[] { "Wszystkie gry" }
                        .Concat(Platform.All.Select(platform => platform.Name))
                        .Concat(new[] { "Wishlist", "Statystyki" }).ToArray();

                    CollectionAssert.AreEqual(expected, tabs.TabPages.Cast<TabPage>().Select(page => page.Text).ToArray());
                    Assert.AreNotEqual(IntPtr.Zero, tabs.Handle);
                    for (int index = 0; index < expected.Length; index++)
                        Assert.IsTrue(tabs.GetTabRect(index).Width > 0, expected[index]);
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
