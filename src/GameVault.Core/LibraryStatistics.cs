using System.Collections.Generic;
using System.Linq;

namespace GameVault.Core
{
    public sealed class LibraryStatistics
    {
        public LibraryStatistics(IEnumerable<GameEntry> entries)
        {
            var games = entries.ToList();
            var titles = games.ToLookup(game => TitleMatching.Key(game.Title));
            TitleCount = titles.Count;
            CopyCount = games.Count;
            TotalHours = games.Sum(game => (double)game.Hours);
            CopiesByPlatform = games.ToLookup(game => game.Platform);
            Duplicates = titles.Where(group => group.Select(game => game.Platform).Distinct().Skip(1).Any())
                .OrderBy(group => group.First().Title).ToList().AsReadOnly();
        }

        public int TitleCount { get; }
        public int CopyCount { get; }
        public double TotalHours { get; }
        public ILookup<Platform, GameEntry> CopiesByPlatform { get; }
        public IReadOnlyList<IGrouping<string, GameEntry>> Duplicates { get; }
    }
}
