using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Globalization;
using System.Linq;
using GameVault.Core;

namespace GameVault
{
    internal sealed class AppearancePalette
    {
        public const string Header = "header";
        public const string Background = "background";
        public const string Accent = "accent";

        private static readonly Dictionary<string, int> Defaults = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [Header] = 0x18263D,
            [Background] = 0xEDF2F8,
            [Accent] = 0x315CA8,
            ["tab:pc"] = 0x526581,
            ["tab:xbox"] = 0x107C10,
            ["tab:switch2"] = 0xD9142C,
            ["tab:playstation"] = 0x1746AC,
            ["tab:steam"] = 0x1B567A,
            ["tab:epic"] = 0x323640,
            ["tab:gog"] = 0x71349A,
            ["tab:Ubisoft Connect"] = 0x375DDD
        };

        private readonly Dictionary<string, Color> colors = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);

        public bool IsDark { get; set; }
        public Color Surface => IsDark ? Color.FromArgb(29, 35, 46) : Color.White;
        public Color Foreground => IsDark ? Color.FromArgb(239, 243, 250) : Color.FromArgb(30, 43, 61);

        public static string TabKey(Platform platform) => "tab:" + platform.Id;

        public Color Get(string key)
        {
            if (colors.TryGetValue(key, out var custom))
                return custom;
            if (IsDark && key == Background)
                return Color.FromArgb(19, 24, 33);
            if (IsDark && key == Header)
                return Color.FromArgb(23, 30, 45);
            if (Defaults.TryGetValue(key, out int rgb))
                return FromRgb(rgb);
            return Get(Accent);
        }

        public void Set(string key, Color color) => colors[key] = Color.FromArgb(color.R, color.G, color.B);
        public void Reset() => colors.Clear();

        public static string Hex(Color color) => (color.ToArgb() & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);

        private static Color FromRgb(int rgb) => Color.FromArgb(255, Color.FromArgb(rgb));

        public string Serialize() => string.Join("\n", colors.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Hex(pair.Value))
            .Concat(IsDark ? new[] { "mode=dark" } : Array.Empty<string>()));

        public static AppearancePalette Parse(string settings)
        {
            var palette = new AppearancePalette();
            foreach (var line in (settings ?? "").Split('\n'))
            {
                if (line == "mode=dark")
                {
                    palette.IsDark = true;
                    continue;
                }

                var parts = line.Split('=');
                if (parts.Length == 2 && parts[0].Length > 0 && parts[1].Length == 6 &&
                    int.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
                    palette.Set(Uri.UnescapeDataString(parts[0]), FromRgb(rgb));
            }
            return palette;
        }

        public static Color Mix(Color first, Color second, int percent)
        {
            return Color.FromArgb(
                (first.R * (100 - percent) + second.R * percent) / 100,
                (first.G * (100 - percent) + second.G * percent) / 100,
                (first.B * (100 - percent) + second.B * percent) / 100);
        }

        public static Color TextOn(Color color)
        {
            double luminance = 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
            return luminance > 0.179 ? Color.Black : Color.White;
        }

        private static double Linear(byte channel)
        {
            double fraction = channel / 255.0;
            return fraction <= 0.04045 ? fraction / 12.92 : Math.Pow((fraction + 0.055) / 1.055, 2.4);
        }
    }

    internal sealed class AppearanceSettings : ApplicationSettingsBase
    {
        [UserScopedSetting]
        [DefaultSettingValue("")]
        public string Colors
        {
            get => (string)this[nameof(Colors)];
            set => this[nameof(Colors)] = value;
        }

        public static AppearancePalette LoadPalette()
        {
            try
            {
                return AppearancePalette.Parse(new AppearanceSettings().Colors);
            }
            catch (ConfigurationErrorsException)
            {
                return new AppearancePalette();
            }
        }

        public static void SavePalette(AppearancePalette palette)
        {
            var settings = new AppearanceSettings { Colors = palette.Serialize() };
            settings.Save();
        }
    }
}
