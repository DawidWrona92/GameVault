using System;
using System.Collections.Generic;
using System.Linq;

namespace GameVault.Core
{
    public sealed class Platform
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
        public WishlistEntry(string title, Platform targetPlatform = null)
        {
            Title = TitleMatching.RequireTitle(title);
            TargetPlatform = targetPlatform;
        }

        public string Title { get; }
        public Platform TargetPlatform { get; }
    }
}
