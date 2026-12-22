using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GameVault.Core
{
    public enum MatchKind
    {
        None,
        Possible,
        Exact
    }

    public static class TitleMatching
    {
        private static readonly Regex Whitespace = new Regex(@"\s+");
        private static readonly Regex Punctuation = new Regex(@"[\p{P}\s]+");
        private static readonly Regex Edition = new Regex(
            @"[\s\p{P}]+(?:(?:STANDARD|ULTIMATE|DELUXE|GOLD|COMPLETE|DEFINITIVE|COLLECTOR'?S|GAME OF THE YEAR) EDITION|GOTY EDITION|GOTY)[\s\p{P}]*$",
            RegexOptions.CultureInvariant);

        internal static string RequireTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Podaj tytuł.", nameof(title));
            return title.Trim();
        }

        public static string Key(string title)
        {
            return Whitespace.Replace(title.Normalize(NormalizationForm.FormC).Trim(), " ").ToUpperInvariant();
        }

        public static MatchKind Compare(string first, string second)
        {
            var firstKey = Key(first);
            var secondKey = Key(second);
            if (firstKey == secondKey)
                return MatchKind.Exact;

            var firstSuggestion = SuggestionKey(firstKey);
            return firstSuggestion.Length > 0 && firstSuggestion == SuggestionKey(secondKey)
                ? MatchKind.Possible
                : MatchKind.None;
        }

        private static string SuggestionKey(string key)
        {
            return Punctuation.Replace(Edition.Replace(key, ""), "");
        }

        public static (GameEntry[] Owned, GameEntry[] Possible) Find(string title, IEnumerable<GameEntry> entries)
        {
            var owned = new List<GameEntry>();
            var possible = new List<GameEntry>();
            foreach (var entry in entries)
            {
                switch (Compare(title, entry.Title))
                {
                    case MatchKind.Exact:
                        owned.Add(entry);
                        break;
                    case MatchKind.Possible:
                        possible.Add(entry);
                        break;
                }
            }

            return (owned.ToArray(), possible.ToArray());
        }

        public static string PlatformNames(IEnumerable<GameEntry> entries)
        {
            return string.Join(", ", entries.Select(entry => entry.Platform).Distinct()
                .Select(platform => platform.Name).OrderBy(name => name));
        }
    }
}
