using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GameVault.Core
{
    public enum CsvImportKind
    {
        Unspecified,
        Library,
        Wishlist
    }

    public sealed class ImportRow
    {
        internal ImportRow(long line, string title, Platform platform, GameEntry entry, string message, bool duplicate = false)
        {
            Line = line;
            Title = title;
            Platform = platform;
            Entry = entry;
            Message = message;
            IsDuplicate = duplicate;
        }

        public long Line { get; }
        public string Title { get; }
        public Platform Platform { get; }
        public GameEntry Entry { get; }
        public string Message { get; }
        public bool IsDuplicate { get; }
    }

    public sealed class WishlistImportRow
    {
        internal WishlistImportRow(long line, string title, Platform platform, WishlistEntry entry, string message)
        {
            Line = line;
            Title = title;
            Platform = platform;
            Entry = entry;
            Message = message;
        }

        public long Line { get; }
        public string Title { get; }
        public Platform Platform { get; }
        public WishlistEntry Entry { get; }
        public string Message { get; }
    }

    public sealed class CsvLibrary : IDisposable
    {
        private const string LibraryHeader = "title;platform;hours;completed";
        private const string PlatformsHeader = "platform;visible";
        private const string WishlistHeader = "title;target_platform;games";
        private static readonly Encoding Utf8 = new UTF8Encoding(true, true);
        private const NumberStyles HoursStyle = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        private readonly FileStream sessionLock;

        public CsvLibrary(string directory)
        {
            Directory.CreateDirectory(directory);
            LibraryPath = Path.Combine(directory, "library.csv");
            WishlistPath = Path.Combine(directory, "wishlist.csv");
            PlatformsPath = Path.Combine(directory, "platforms.csv");

            // Hold the lock throughout the read–edit–write session.
            try
            {
                sessionLock = new FileStream(Path.Combine(directory, "gamevault.lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex)
            {
                throw new IOException("Nie można zablokować katalogu danych. Sprawdź, czy GameVault jest już otwarty.", ex);
            }
        }

        public string LibraryPath { get; }
        public string WishlistPath { get; }
        private string PlatformsPath { get; }

        public Dictionary<Platform, bool> LoadPlatformTabs()
        {
            var platforms = Platform.All.ToDictionary(platform => platform, _ => true);
            if (!File.Exists(PlatformsPath))
                return platforms;

            using (var csv = new CsvReader(PlatformsPath, Utf8))
            {
                var columns = ReadHeader(csv, PlatformsPath, "platform", "visible");
                while (csv.TryRead(out var fields, out long line, out string error))
                {
                    if (error != null || fields.Length != columns.Count)
                        throw InvalidRow(PlatformsPath, line, error ?? "Niepoprawna liczba kolumn.");
                    var platform = Platform.Resolve(fields[columns["platform"]]);
                    if (platform == null || !bool.TryParse(fields[columns["visible"]], out bool visible))
                        throw InvalidRow(PlatformsPath, line, "Niepoprawne ustawienia platformy.");
                    platforms[platform] = visible;
                }
            }

            return platforms;
        }

        public void SavePlatformTabs(IReadOnlyDictionary<Platform, bool> platforms)
        {
            Write(PlatformsPath, PlatformsHeader, platforms.Select(pair => new[]
            {
                pair.Key.Id, pair.Value ? "true" : "false"
            }));
        }

        public List<GameEntry> LoadGames()
        {
            if (!File.Exists(LibraryPath))
                return new List<GameEntry>();
            var rows = ReadGames(LibraryPath, null, Enumerable.Empty<GameEntry>(), true);
            var failure = rows.FirstOrDefault(row => row.Entry == null);
            if (failure != null)
                throw InvalidRow(LibraryPath, failure.Line, failure.Message);
            return rows.Select(row => row.Entry).ToList();
        }

        public List<WishlistEntry> LoadWishlist()
        {
            return File.Exists(WishlistPath)
                ? ReadWishlist(WishlistPath, null, null).Select(row => row.Entry).ToList()
                : new List<WishlistEntry>();
        }

        public static CsvImportKind DetectImportKind(string path)
        {
            using (var csv = new CsvReader(path, Utf8))
                return ClassifyHeader(ReadHeader(csv, path, "title"));
        }

        private static CsvImportKind ClassifyHeader(Dictionary<string, int> columns)
        {
            bool wishlist = columns.ContainsKey("target_platform") || columns.ContainsKey("games");
            bool library = columns.ContainsKey("hours") || columns.ContainsKey("completed");
            if (wishlist && library)
                throw new InvalidDataException("Nagłówek CSV zawiera jednocześnie kolumny biblioteki i Wishlist.");
            if (wishlist)
                return CsvImportKind.Wishlist;
            return library ? CsvImportKind.Library : CsvImportKind.Unspecified;
        }

        public static IReadOnlyList<WishlistImportRow> PreviewWishlistImport(string path, Platform fallbackPlatform,
            IEnumerable<WishlistEntry> existing)
        {
            return ReadWishlist(path, fallbackPlatform, existing);
        }

        private static List<WishlistImportRow> ReadWishlist(string path, Platform fallbackPlatform,
            IEnumerable<WishlistEntry> existing)
        {
            bool loading = existing == null;
            var rows = new List<WishlistImportRow>();
            var known = new HashSet<(string, Platform)>((existing ?? Enumerable.Empty<WishlistEntry>())
                .Select(wish => (TitleMatching.Key(wish.Title), wish.TargetPlatform)));

            using (var csv = new CsvReader(path, Utf8))
            {
                var columns = ReadHeader(csv, path, loading ? new[] { "title", "target_platform" } : new[] { "title" });
                if (!loading && ClassifyHeader(columns) == CsvImportKind.Library)
                    throw new InvalidDataException("To jest plik biblioteki. Otwórz ponownie „Importuj CSV…”.");
                while (csv.TryRead(out var fields, out long line, out string error))
                {
                    if (error != null || fields.Length != columns.Count)
                    {
                        error = error ?? "Niepoprawna liczba kolumn.";
                        if (loading)
                            throw InvalidRow(path, line, error);
                        rows.Add(new WishlistImportRow(line, "", null, null, error));
                        continue;
                    }

                    var title = fields[columns["title"]];
                    var id = GetField(fields, columns, "target_platform");
                    if (!loading && string.IsNullOrWhiteSpace(id))
                        id = GetField(fields, columns, "platform");
                    var platform = string.IsNullOrWhiteSpace(id) ? fallbackPlatform : Platform.Resolve(id);
                    if (string.IsNullOrWhiteSpace(title))
                        error = "Brak tytułu.";
                    else if (!string.IsNullOrWhiteSpace(id) && platform == null)
                        error = "Niepoprawna platforma.";
                    else if (!loading && platform == null)
                        error = "Wybierz platformę źródłową.";
                    else if (!loading && !known.Add((TitleMatching.Key(title), platform)))
                        error = "Ta pozycja jest już na Wishliście z tej platformy.";

                    if (loading && error != null)
                        throw InvalidRow(path, line, error);
                    var games = GetField(fields, columns, "games").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    var entry = error == null ? new WishlistEntry(title, platform, games) : null;
                    rows.Add(new WishlistImportRow(line, title, platform, entry, error ?? "Do dodania"));
                }
            }

            return rows;
        }

        public void SaveGames(IEnumerable<GameEntry> entries)
        {
            WriteGames(LibraryPath, entries);
        }

        public void ExportGames(string path, IEnumerable<GameEntry> entries)
        {
            var destination = Path.GetFullPath(path);
            if (new[] { LibraryPath, WishlistPath, PlatformsPath, sessionLock.Name }.Any(source =>
                string.Equals(destination, Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase)))
                throw new IOException("Wybierz inny plik. GameVault używa tego pliku do przechowywania danych.");

            WriteGames(destination, entries);
        }

        private static void WriteGames(string path, IEnumerable<GameEntry> entries)
        {
            Write(path, LibraryHeader, entries.Select(entry => new[]
            {
                entry.Title, entry.Platform.Id, entry.Hours.ToString(CultureInfo.InvariantCulture),
                entry.Completed ? "true" : "false"
            }));
        }

        public void SaveWishlist(IEnumerable<WishlistEntry> entries)
        {
            Write(WishlistPath, WishlistHeader, entries.Select(entry => new[]
            {
                entry.Title, entry.TargetPlatform?.Id ?? "", string.Join("\n", entry.BundleGames)
            }));
        }

        public static IReadOnlyList<ImportRow> PreviewImport(string path, Platform fallbackPlatform,
            IEnumerable<GameEntry> existing)
        {
            return ReadGames(path, fallbackPlatform, existing, false);
        }

        private static List<ImportRow> ReadGames(string path, Platform fallbackPlatform,
            IEnumerable<GameEntry> existing, bool strict)
        {
            var rows = new List<ImportRow>();
            var titles = existing.ToLookup(entry => TitleMatching.Key(entry.Title))
                .ToDictionary(group => group.Key, group => group.ToList());

            using (var csv = new CsvReader(path, Utf8))
            {
                var required = strict ? new[] { "title", "platform", "hours", "completed" }
                    : new[] { "title" };
                var columns = ReadHeader(csv, path, required);
                if (!strict && ClassifyHeader(columns) == CsvImportKind.Wishlist)
                    throw new InvalidDataException("To jest plik Wishlist. Otwórz ponownie „Importuj CSV…”.");
                while (csv.TryRead(out var fields, out long line, out string error))
                {
                    if (error != null || fields.Length != columns.Count)
                    {
                        rows.Add(new ImportRow(line, "", null, null, error ?? "Niepoprawna liczba kolumn."));
                        continue;
                    }

                    var title = fields[columns["title"]];
                    var id = GetField(fields, columns, "platform");
                    var platform = string.IsNullOrWhiteSpace(id) ? fallbackPlatform : Platform.Resolve(id);
                    var hours = GetField(fields, columns, "hours");
                    var completed = GetField(fields, columns, "completed");
                    var played = 0m;
                    var finished = false;

                    if (string.IsNullOrWhiteSpace(title))
                        error = "Brak tytułu.";
                    else if (platform == null)
                        error = string.IsNullOrWhiteSpace(id) ? "Brak platformy." : "Nieznana platforma: " + id;
                    else if ((strict || !string.IsNullOrWhiteSpace(hours))
                        && (!decimal.TryParse(hours.Trim(), HoursStyle, CultureInfo.InvariantCulture, out played) || played < 0))
                        error = "Niepoprawna liczba godzin.";
                    else if ((strict || !string.IsNullOrWhiteSpace(completed)) && !bool.TryParse(completed, out finished))
                        error = "Status ukończenia musi mieć wartość true albo false.";

                    GameEntry entry = null;
                    bool duplicate = false;
                    if (error == null)
                    {
                        var key = TitleMatching.Key(title);
                        if (!titles.TryGetValue(key, out var matches))
                        {
                            matches = new List<GameEntry>();
                            titles.Add(key, matches);
                        }

                        duplicate = matches.Any(match => match.Platform.Equals(platform));
                        if (duplicate)
                            error = "Pominięto duplikat na tej platformie.";
                        else
                        {
                            entry = new GameEntry(title, platform, played, finished);
                            error = matches.Count == 0 ? "Nowy wpis" : "Nowa kopia. Już masz na " + TitleMatching.PlatformNames(matches);
                            matches.Add(entry);
                        }
                    }

                    rows.Add(new ImportRow(line, title, platform, entry, error, duplicate));
                }
            }
            return rows;
        }

        private static string GetField(string[] fields, Dictionary<string, int> columns, string name)
        {
            return columns.TryGetValue(name, out int index) ? fields[index] : "";
        }

        private static Dictionary<string, int> ReadHeader(CsvReader csv, string path, params string[] required)
        {
            if (!csv.TryRead(out var header, out long line, out string error) || error != null)
                throw InvalidRow(path, line, error ?? "Brak nagłówka CSV.");
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < header.Length; i++)
            {
                var name = header[i].Trim();
                if (name.Length == 0 || columns.ContainsKey(name))
                    throw InvalidRow(path, line, "Pusta lub powtarzająca się nazwa kolumny.");
                columns.Add(name, i);
            }
            if (required.Any(name => !columns.ContainsKey(name)))
                throw InvalidRow(path, line, "Wymagane kolumny: " + string.Join(", ", required));
            return columns;
        }

        private static InvalidDataException InvalidRow(string path, long line, string error)
        {
            return new InvalidDataException($"{Path.GetFileName(path)}, wiersz {Math.Max(1, line)}. {error}");
        }

        private static void Write(string path, string header, IEnumerable<string[]> rows)
        {
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, Utf8))
                {
                    writer.WriteLine(header);
                    foreach (var row in rows)
                        writer.WriteLine(string.Join(";", row.Select(Quote)));
                    writer.Flush();
                    stream.Flush(true);
                }

                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static string Quote(string value)
        {
            return value.IndexOfAny(new[] { ';', '"', '\r', '\n' }) < 0
                ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public void Dispose() => sessionLock.Dispose();
    }
}
