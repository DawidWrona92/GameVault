using System;
using System.Collections.Generic;
using System.Linq;

namespace GameVault.Core
{
    public sealed class Platform : IEquatable<Platform>
    {
        public static IReadOnlyList<Platform> All { get; } = Array.AsReadOnly(new[]
        {
            new Platform("pc", "PC"),
            new Platform("xbox", "Xbox"),
            new Platform("switch2", "Nintendo Switch 2"),
            new Platform("playstation", "PlayStation"),
            new Platform("steam", "Steam"),
            new Platform("epic", "Epic Games"),
            new Platform("gog", "GOG")
        });

        private Platform(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }
        public string Name { get; }

        public static Platform Find(string id)
        {
            return All.FirstOrDefault(platform =>
                string.Equals(platform.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static Platform Resolve(string value)
        {
            var name = value?.Trim().Normalize();
            if (string.IsNullOrEmpty(name) || name.Length > 80 || name.Any(char.IsControl) || !name.Any(char.IsLetterOrDigit))
                return null;

            return Find(name) ?? All.FirstOrDefault(platform =>
                string.Equals(platform.Name, name, StringComparison.OrdinalIgnoreCase)) ?? new Platform(name, name);
        }

        public bool Equals(Platform other) => other != null && StringComparer.OrdinalIgnoreCase.Equals(Id, other.Id);
        public override bool Equals(object obj) => Equals(obj as Platform);
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Id);
        public override string ToString() => Name;
    }

    public sealed class GameEntry
    {
        public GameEntry(string title, Platform platform, decimal hours = 0, bool completed = false)
        {
            Title = TitleMatching.RequireTitle(title);
            Platform = platform ?? throw new ArgumentNullException(nameof(platform));
            if (hours < 0)
                throw new ArgumentOutOfRangeException(nameof(hours));
            Hours = hours;
            Completed = completed;
        }

        public string Title { get; }
        public Platform Platform { get; }
        public decimal Hours { get; }
        public bool Completed { get; }
    }

    public sealed class WishlistEntry
    {
        public WishlistEntry(string title, Platform targetPlatform = null, IEnumerable<string> bundleGames = null)
        {
            Title = TitleMatching.RequireTitle(title);
            TargetPlatform = targetPlatform;
            BundleGames = Array.AsReadOnly((bundleGames ?? Enumerable.Empty<string>())
                .Where(game => !string.IsNullOrWhiteSpace(game))
                .Select(game => game.Trim())
                .GroupBy(TitleMatching.Key)
                .Select(group => group.First()).ToArray());
        }

        public string Title { get; }
        public Platform TargetPlatform { get; }
        public IReadOnlyList<string> BundleGames { get; }
        public IEnumerable<string> GameTitles => BundleGames.Count > 0 ? BundleGames : new[] { Title };
    }
}
