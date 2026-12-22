using System;
using System.IO;
using System.Linq;
using System.Text;
using GameVault.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GameVault.Tests
{
    [TestClass]
    public sealed class LibraryTests
    {
        private string directory;

        [TestInitialize]
        public void CreateDirectory()
        {
            directory = Path.Combine(Path.GetTempPath(), "GameVaultTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TestCleanup]
        public void DeleteDirectory() => Directory.Delete(directory, true);

        [TestMethod]
        [DataRow("Hades", " hades ", MatchKind.Exact)]
        [DataRow("The   Witcher", "the witcher", MatchKind.Exact)]
        [DataRow("Świat", "S\u0301wiat", MatchKind.Exact)]
        [DataRow("Control", "Control Ultimate Edition", MatchKind.Possible)]
        [DataRow("Portal: 2", "Portal 2", MatchKind.Possible)]
        [DataRow("Hades", "Hades II", MatchKind.None)]
        [DataRow("Hades", "Hades 2", MatchKind.None)]
        public void CompareTitles(string first, string second, MatchKind expected)
        {
            Assert.AreEqual(expected, TitleMatching.Compare(first, second));
            Assert.AreEqual(expected, TitleMatching.Compare(second, first));
        }

        [TestMethod]
        [DataRow("title;target_platform;games", CsvImportKind.Wishlist)]
        [DataRow(" Title ; GAMES ", CsvImportKind.Wishlist)]
        [DataRow("title;platform;hours;completed", CsvImportKind.Library)]
        [DataRow("title;completed", CsvImportKind.Library)]
        [DataRow("title;platform", CsvImportKind.Unspecified)]
        [DataRow("title", CsvImportKind.Unspecified)]
        public void UnifiedImportDetectsDestinationFromTheHeader(string header, CsvImportKind expected)
        {
            Assert.AreEqual(expected, CsvLibrary.DetectImportKind(WriteInput(header + "\n")));
        }

        [TestMethod]
        public void UnifiedImportRejectsMixedDestinationHeaders()
        {
            var path = WriteInput("title;target_platform;hours\n");
            Assert.ThrowsExactly<InvalidDataException>(() => CsvLibrary.DetectImportKind(path));
        }

        [TestMethod]
        [DataRow("title;target_platform\nHades;switch2\n")]
        [DataRow("title;platform;games\nPack;switch2;\"Portal\nPortal 2\"\n")]
        public void WishlistCsvCannotBeImportedAsOwnedGames(string csv)
        {
            var path = WriteInput(csv);
            var platform = Platform.Find("switch2");
            var error = Assert.ThrowsExactly<InvalidDataException>(() =>
                CsvLibrary.PreviewImport(path, platform, Array.Empty<GameEntry>()));

            StringAssert.Contains(error.Message, "To jest plik Wishlist");
            Assert.AreEqual(platform, CsvLibrary.PreviewWishlistImport(path, null, Array.Empty<WishlistEntry>())
                .Single().Entry.TargetPlatform);
        }

        [TestMethod]
        public void WishlistImportKeepsDifferentSourcesAndSkipsRepeats()
        {
            var steam = Platform.Find("steam");
            var epic = Platform.Find("epic");
            var source = WriteInput("title;platform\nHades;steam\nHades;epic\n hades ;EPIC\nCeleste;\nBad;---\n");
            var existing = new[] { new WishlistEntry("Hades", steam) };
            var preview = CsvLibrary.PreviewWishlistImport(source, steam, existing);
            Assert.IsNull(preview[0].Entry);
            Assert.AreEqual(epic, preview[1].Entry.TargetPlatform);
            Assert.IsNull(preview[2].Entry);
            Assert.AreEqual(steam, preview[3].Entry.TargetPlatform);
            Assert.IsNull(preview[4].Entry);

            using (var storage = new CsvLibrary(directory))
            {
                storage.SaveGames(new[] { new GameEntry("Hades", Platform.Find("gog")) });
                storage.SaveWishlist(existing.Concat(preview.Where(row => row.Entry != null).Select(row => row.Entry)));
                var wishes = storage.LoadWishlist();
                Assert.AreEqual(3, wishes.Count);
                Assert.IsTrue(CsvLibrary.PreviewWishlistImport(source, steam, wishes).All(row => row.Entry == null));
                Assert.AreEqual("GOG", TitleMatching.PlatformNames(storage.LoadGames()));
            }
        }

        [TestMethod]
        public void WishlistImportUsesSourceForTitleOnlyFilesAndReadsLegacyHeader()
        {
            var source = WriteInput("title\nHades\n");
            Assert.IsNull(CsvLibrary.PreviewWishlistImport(source, null, Array.Empty<WishlistEntry>()).Single().Entry);
            var custom = Platform.Resolve("Ubisoft Connect");
            Assert.AreEqual(custom, CsvLibrary.PreviewWishlistImport(source, custom, Array.Empty<WishlistEntry>())
                .Single().Entry.TargetPlatform);

            source = WriteInput("title;target_platform\nHades;gog\n");
            Assert.AreEqual(Platform.Find("gog"), CsvLibrary.PreviewWishlistImport(source, custom, Array.Empty<WishlistEntry>())
                .Single().Entry.TargetPlatform);
        }

        [TestMethod]
        public void WishlistBundleKeepsItsAliasAndIndividualGamesAcrossImportAndRestart()
        {
            var source = WriteInput("title;platform;games\nPortal Bundle;steam;\"Portal\r\nPortal 2\r\n portal \"\nPortal 2;gog;\n");
            var entries = CsvLibrary.PreviewWishlistImport(source, null, Array.Empty<WishlistEntry>())
                .Select(row => row.Entry).ToArray();
            Assert.AreEqual(2, entries.Length);
            Assert.AreEqual("Portal Bundle", entries[0].Title);
            CollectionAssert.AreEqual(new[] { "Portal", "Portal 2" }, entries[0].GameTitles.ToArray());
            CollectionAssert.AreEqual(new[] { "Portal 2" }, entries[1].GameTitles.ToArray());

            using (var storage = new CsvLibrary(directory))
                storage.SaveWishlist(entries);

            using (var storage = new CsvLibrary(directory))
            {
                var bundle = storage.LoadWishlist().First();
                CollectionAssert.AreEqual(new[] { "Portal", "Portal 2" }, bundle.BundleGames.ToArray());
                var library = new[] { new GameEntry("Portal", Platform.Find("gog")) };
                Assert.AreEqual(1, TitleMatching.Find(bundle.BundleGames[0], library).Owned.Length);
                Assert.AreEqual(0, TitleMatching.Find(bundle.BundleGames[1], library).Owned.Length);
            }
        }

        [TestMethod]
        public void WishlistFindsAllOwnedPlatformsAndRechecksAfterDeletion()
        {
            var steam = new GameEntry("Control", Platform.Find("steam"));
            var pc = new GameEntry("Control", Platform.Find("pc"));
            var gog = new GameEntry("Control Ultimate Edition", Platform.Find("gog"));
            var wishlist = new WishlistEntry(" control ", Platform.Find("xbox"));

            var matches = TitleMatching.Find(wishlist.Title, new[] { pc, steam, gog });
            CollectionAssert.AreEqual(new[] { pc, steam }, matches.Owned);
            CollectionAssert.AreEqual(new[] { gog }, matches.Possible);
            Assert.AreEqual("PC, Steam", TitleMatching.PlatformNames(matches.Owned));

            var afterDeletion = TitleMatching.Find(wishlist.Title, new[] { gog });
            Assert.AreEqual(0, afterDeletion.Owned.Length);
            CollectionAssert.AreEqual(new[] { gog }, afterDeletion.Possible);
        }

        [TestMethod]
        public void StatisticsDistinguishTitlesFromCopiesAndIncludeEveryPlatform()
        {
            var steam = Platform.Find("steam");
            var epic = Platform.Find("epic");
            var xbox = Platform.Find("xbox");
            var entries = new[]
            {
                new GameEntry("Shadowrun Returns", steam, 2.5m),
                new GameEntry(" shadowrun  returns ", epic, 4m),
                new GameEntry("Shadowrun: Dragonfall - Director's Cut", epic, 1.25m)
            };

            var statistics = new LibraryStatistics(entries);
            Assert.AreEqual(2, statistics.TitleCount);
            Assert.AreEqual(3, statistics.CopyCount);
            Assert.AreEqual(7.75, statistics.TotalHours);
            Assert.AreEqual(1, statistics.CopiesByPlatform[steam].Count());
            Assert.AreEqual(2, statistics.CopiesByPlatform[epic].Count());
            Assert.AreEqual(0, statistics.CopiesByPlatform[xbox].Count());
            CollectionAssert.AreEqual(entries.Take(2).ToArray(), statistics.Duplicates.Single().ToArray());

            var afterDeletion = new LibraryStatistics(entries.Skip(1));
            Assert.AreEqual(0, afterDeletion.Duplicates.Count);
            Assert.AreEqual(5.25, afterDeletion.TotalHours);
        }

        [TestMethod]
        public void LibraryAndWishlistRoundTripAcrossSessions()
        {
            var steam = Platform.Find("steam");
            var switch2 = Platform.Find("switch2");
            using (var storage = new CsvLibrary(directory))
            {
                Assert.AreEqual(0, storage.LoadGames().Count);
                Assert.AreEqual(0, storage.LoadWishlist().Count);
                storage.SaveGames(new[]
                {
                    new GameEntry("Żółć; \"edycja\"\r\n\r\nSpecjalna", steam, 42.5m, true),
                    new GameEntry("Żółć; \"edycja\"\r\n\r\nSpecjalna", switch2, 3m)
                });
                storage.SaveWishlist(new[] { new WishlistEntry("Gra; 2", switch2), new WishlistEntry("Gra 3") });
            }

            using (var storage = new CsvLibrary(directory))
            {
                var games = storage.LoadGames();
                Assert.AreEqual(2, games.Count);
                Assert.AreEqual("Żółć; \"edycja\"\r\n\r\nSpecjalna", games[0].Title);
                Assert.AreEqual(steam, games[0].Platform);
                Assert.AreEqual(42.5m, games[0].Hours);
                Assert.IsTrue(games[0].Completed);
                Assert.AreEqual(switch2, games[1].Platform);
                Assert.AreEqual(3m, games[1].Hours);
                Assert.IsFalse(games[1].Completed);

                var wishes = storage.LoadWishlist();
                Assert.AreEqual("Gra; 2", wishes[0].Title);
                Assert.AreEqual(switch2, wishes[0].TargetPlatform);
                Assert.IsNull(wishes[1].TargetPlatform);
            }
        }

        [TestMethod]
        public void ImportDistinguishesCopiesAndRepeatedRowsWithoutOverwritingProgress()
        {
            var source = WriteInput("title;platform;hours;completed\n" +
                " hades ;steam;0;false\nHades;switch2;3;false\nHADES;switch2;4;true\nHades II;steam;1;false\n");
            var existing = new GameEntry("Hades", Platform.Find("steam"), 42.5m, true);
            var preview = CsvLibrary.PreviewImport(source, null, new[] { existing });
            Assert.IsNull(preview[0].Entry);
            Assert.AreEqual("Nowa kopia. Już masz na Steam", preview[1].Message);
            Assert.IsNull(preview[2].Entry);
            Assert.AreEqual("Nowy wpis", preview[3].Message);

            var combined = new[] { existing }.Concat(preview.Where(row => row.Entry != null).Select(row => row.Entry)).ToList();
            var repeat = CsvLibrary.PreviewImport(source, null, combined);
            Assert.IsTrue(repeat.All(row => row.Entry == null));
            Assert.AreEqual(42.5m, combined[0].Hours);
            Assert.IsTrue(combined[0].Completed);
        }

        [TestMethod]
        public void TitleOnlyImportUsesSelectedPlatformAndDefaults()
        {
            var source = WriteInput("title\nHades\n");
            var steam = Platform.Find("steam");
            var entry = CsvLibrary.PreviewImport(source, steam, Array.Empty<GameEntry>()).Single().Entry;
            Assert.AreEqual(steam, entry.Platform);
            Assert.AreEqual(0m, entry.Hours);
            Assert.IsFalse(entry.Completed);
            var withoutPlatform = CsvLibrary.PreviewImport(source, null, Array.Empty<GameEntry>()).Single();
            Assert.IsNull(withoutPlatform.Entry);
            Assert.AreEqual("Brak platformy.", withoutPlatform.Message);
        }

        [TestMethod]
        public void ExplicitImportPlatformTakesPrecedenceOverOpenTab()
        {
            var steam = Platform.Find("steam");
            var gog = Platform.Find("gog");
            var source = WriteInput("title;platform\nGOG game;gog\nNo platform;\nInvalid;---\n");
            var rows = CsvLibrary.PreviewImport(source, steam, Array.Empty<GameEntry>());
            Assert.AreEqual(gog, rows[0].Entry.Platform);
            Assert.AreEqual(steam, rows[1].Entry.Platform);
            Assert.IsNull(rows[2].Entry);
        }

        [TestMethod]
        public void ExportCanBeImportedOnAnotherPlatformTabWithoutLosingProgress()
        {
            using (var storage = new CsvLibrary(directory))
            {
                var steam = Platform.Find("steam");
                var gog = Platform.Find("gog");
                var entries = new[]
                {
                    new GameEntry("Żółć; \"edycja\"", steam, 42.5m, true),
                    new GameEntry("Żółć; \"edycja\"", gog, 7m)
                };
                var exportPath = Path.Combine(directory, "export.csv");
                storage.ExportGames(exportPath, entries);
                var rows = CsvLibrary.PreviewImport(exportPath, Platform.Find("xbox"), Array.Empty<GameEntry>());
                Assert.AreEqual(entries.Length, rows.Count);
                for (int i = 0; i < entries.Length; i++)
                {
                    Assert.AreEqual(entries[i].Title, rows[i].Entry.Title);
                    Assert.AreEqual(entries[i].Platform, rows[i].Entry.Platform);
                    Assert.AreEqual(entries[i].Hours, rows[i].Entry.Hours);
                    Assert.AreEqual(entries[i].Completed, rows[i].Entry.Completed);
                }

                Assert.IsTrue(CsvLibrary.PreviewImport(exportPath, null, entries).All(row => row.Entry == null));
                Assert.ThrowsExactly<IOException>(() => storage.ExportGames(storage.WishlistPath, entries));
            }
        }

        [TestMethod]
        public void NewPlatformImportsAndRoundTripsWithoutBeingConfiguredFirst()
        {
            var source = WriteInput("title;platform;hours;completed\nGame;Nintendo Wii U;5;true\nGAME;nintendo wii u;0;false\n");
            var rows = CsvLibrary.PreviewImport(source, null, Array.Empty<GameEntry>());
            var platform = Platform.Resolve("Nintendo Wii U");
            Assert.AreEqual(platform, rows[0].Entry.Platform);
            Assert.IsTrue(rows[1].IsDuplicate);

            using (var storage = new CsvLibrary(directory))
            {
                storage.SaveGames(new[] { rows[0].Entry });
                storage.SaveWishlist(new[] { new WishlistEntry("Another", platform) });
                Assert.AreEqual(platform, storage.LoadWishlist().Single().TargetPlatform);
                var game = storage.LoadGames().Single();
                Assert.AreEqual(platform, game.Platform);
                Assert.AreEqual(5m, game.Hours);
                Assert.IsTrue(game.Completed);
                Assert.AreEqual(1, new LibraryStatistics(new[] { game }).CopiesByPlatform[platform].Count());
                Assert.IsTrue(CsvLibrary.PreviewImport(source, null, new[] { game }).All(row => row.IsDuplicate));
            }
        }

        [TestMethod]
        public void PlatformTabsKeepEmptyCustomPlatformsAndHiddenGamesAcrossSessions()
        {
            var amiga = Platform.Resolve("Amiga");
            var steam = Platform.Find("steam");
            Assert.AreEqual(Platform.Find("epic"), Platform.Resolve("Epic Games"));

            using (var storage = new CsvLibrary(directory))
            {
                var layout = storage.LoadPlatformTabs();
                layout.Add(amiga, true);
                layout[steam] = false;
                storage.SavePlatformTabs(layout);
                storage.SaveGames(new[] { new GameEntry("Hades", steam, 42.5m) });
            }
            using (var storage = new CsvLibrary(directory))
            {
                var layout = storage.LoadPlatformTabs();
                Assert.IsTrue(layout[Platform.Resolve("amiga")]);
                Assert.IsFalse(layout[steam]);
                Assert.AreEqual(42.5m, storage.LoadGames().Single().Hours);
            }
        }

        [TestMethod]
        public void ImportReportsPhysicalLinesAndKeepsValidRows()
        {
            var source = WriteInput("title;platform;hours;completed\r\n\r\n" +
                "Hades;xbox;-1;false\r\nHades;---;1;false\n" +
                "\"Bully\nScholarship Edition\";pc;1.25;false\n" +
                "\"Bad\"x;steam;1;false\nHades;steam;2;true");
            var preview = CsvLibrary.PreviewImport(source, null, Array.Empty<GameEntry>());
            CollectionAssert.AreEqual(new long[] { 3, 4, 5, 7, 8 }, preview.Select(row => row.Line).ToArray());
            Assert.IsNull(preview[0].Entry);
            Assert.IsNull(preview[1].Entry);
            Assert.AreEqual("Bully\nScholarship Edition", preview[2].Entry.Title);
            Assert.IsNull(preview[3].Entry);
            Assert.AreEqual("Hades", preview[4].Entry.Title);
        }

        [TestMethod]
        public void FailedWritePreservesExistingLibraryAndCleansUpTemporaryFile()
        {
            using (var storage = new CsvLibrary(directory))
            {
                var steam = Platform.Find("steam");
                storage.SaveGames(new[] { new GameEntry("Hades", steam, 12.5m) });
                var original = File.ReadAllBytes(storage.LibraryPath);

                Assert.ThrowsExactly<EncoderFallbackException>(() =>
                    storage.SaveGames(new[] { new GameEntry("Hades", steam), new GameEntry("\ud800", steam) }));
                CollectionAssert.AreEqual(original, File.ReadAllBytes(storage.LibraryPath));
                Assert.AreEqual(0, Directory.GetFiles(directory, "*.tmp").Length);

                storage.SaveGames(new[] { new GameEntry("Hades", steam, 15m, true) });
                Assert.AreEqual(15m, storage.LoadGames().Single().Hours);
            }
        }

        [TestMethod]
        public void CorruptLibraryStaysAvailableForRecovery()
        {
            using (var storage = new CsvLibrary(directory))
            {
                const string corrupt = "title;platform;hours;completed\nHades;steam;8;maybe\n";
                File.WriteAllText(storage.LibraryPath, corrupt);
                Assert.ThrowsExactly<InvalidDataException>(() => storage.LoadGames());
                Assert.AreEqual(corrupt, File.ReadAllText(storage.LibraryPath));
            }
        }

        [TestMethod]
        public void DirectoryLockPreventsConcurrentWriters()
        {
            using (var storage = new CsvLibrary(directory))
            {
                Assert.ThrowsExactly<IOException>(() =>
                {
                    using (new CsvLibrary(directory)) { }
                });
            }

            using (var reopened = new CsvLibrary(directory))
                Assert.AreEqual(0, reopened.LoadGames().Count);
        }

        private string WriteInput(string contents)
        {
            var file = Path.Combine(directory, "import.csv");
            File.WriteAllText(file, contents);
            return file;
        }
    }
}
