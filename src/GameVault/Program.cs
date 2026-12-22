using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GameVault.Core;

namespace GameVault
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GameVault");

            CsvLibrary storage;
            List<GameEntry> games;
            List<WishlistEntry> wishlist;
            Dictionary<Platform, bool> platforms;
            try
            {
                storage = new CsvLibrary(directory);
                try
                {
                    games = storage.LoadGames();
                    wishlist = storage.LoadWishlist();
                    platforms = storage.LoadPlatformTabs();
                }
                catch
                {
                    storage.Dispose();
                    throw;
                }
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                MessageBox.Show($"Nie udało się otworzyć biblioteki.\n\n{ex.Message}\n\nKatalog danych: {directory}",
                    "GameVault", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (storage)
            using (var window = new MainForm(storage, games, wishlist, platforms))
                Application.Run(window);
        }

        internal static bool IsFileError(Exception ex)
        {
            return ex is IOException || ex is InvalidDataException
                || ex is UnauthorizedAccessException || ex is DecoderFallbackException;
        }
    }
}
