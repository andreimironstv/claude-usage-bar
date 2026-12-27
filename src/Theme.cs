using System.Drawing;
using Microsoft.Win32;

namespace ClaudeUsageBar
{
    /// <summary>Apple system colors, for dark and light mode.</summary>
    public sealed class Palette
    {
        public Color Text;
        public Color SecondaryText;
        public Color Separator;
        public Color Selection;
        public Color Track;
        public Color Marker;
        public Color MarkerEdge;

        public Color Session;
        public Color Week;
        public Color Warning;
        public Color Critical;
        /// <summary>Fill of the bars when the numbers are out of date.</summary>
        public Color Stale;

        // Glass
        public Color Tint;
        public float TintOpacity;
        /// <summary>How much opacity is added over a backdrop that would hurt legibility (white under white text and vice versa).</summary>
        public float TintAdaptation;
        public float Highlight;
        public float Outline;
        public float Shadow;

        /// <summary>Orange from 80%, red from 95%.</summary>
        public Color ColorFor(double percent, Color normal)
        {
            if (percent >= 95) return Critical;
            if (percent >= 80) return Warning;
            return normal;
        }

        public static readonly Palette Dark = new Palette
        {
            Text = Color.FromArgb(217, 255, 255, 255),
            SecondaryText = Color.FromArgb(150, 255, 255, 255),
            Separator = Color.FromArgb(37, 255, 255, 255),
            Selection = Color.FromArgb(10, 108, 255),
            Track = Color.FromArgb(40, 255, 255, 255),
            Marker = Color.White,
            MarkerEdge = Color.FromArgb(110, 0, 0, 0),
            Session = Color.FromArgb(219, 52, 242),
            Week = Color.FromArgb(0, 145, 255),
            Warning = Color.FromArgb(255, 146, 48),
            Critical = Color.FromArgb(255, 66, 69),
            Stale = Color.FromArgb(142, 142, 147),
            Tint = Color.FromArgb(36, 36, 38), TintOpacity = 0.48f, TintAdaptation = 0.34f, Highlight = 1, Outline = 0.6f, Shadow = 0.42f
        };

        public static readonly Palette Light = new Palette
        {
            Text = Color.FromArgb(217, 0, 0, 0),
            SecondaryText = Color.FromArgb(150, 0, 0, 0),
            Separator = Color.FromArgb(28, 0, 0, 0),
            Selection = Color.FromArgb(10, 108, 255),
            Track = Color.FromArgb(28, 0, 0, 0),
            Marker = Color.FromArgb(200, 0, 0, 0),
            MarkerEdge = Color.FromArgb(170, 255, 255, 255),
            Session = Color.FromArgb(203, 48, 224),
            Week = Color.FromArgb(0, 136, 255),
            Warning = Color.FromArgb(255, 141, 40),
            Critical = Color.FromArgb(255, 56, 60),
            Stale = Color.FromArgb(142, 142, 147),
            Tint = Color.FromArgb(248, 248, 250), TintOpacity = 0.66f, TintAdaptation = 0.16f, Highlight = 2.4f, Outline = 0.2f, Shadow = 0.24f
        };
    }

    /// <summary>Look derived from the Windows settings: theme, transparency and taskbar material.</summary>
    public sealed class Theme
    {
        const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

        /// <summary>The card and the menu.</summary>
        public Palette Panel;
        /// <summary>The bar; it can be dark in the light theme too, if the taskbar shows the accent color.</summary>
        public Palette Strip;
        public Color StripTint;
        /// <summary>When turned off in Settings, backgrounds become solid, like "Reduce transparency" in macOS.</summary>
        public bool Transparency;

        public static Theme FromWindows()
        {
            bool light = ReadFlag("SystemUsesLightTheme", false);
            bool accent = ReadFlag("ColorPrevalence", false);
            bool transparency = ReadFlag("EnableTransparency", true);
            return Create(Native.IsWindows11, !light, transparency, accent ? AccentShade(transparency ? 4 : 5) : null);
        }

        public static Theme Create(bool windows11, bool dark, bool transparency, Color? accent)
        {
            // The bar continues the taskbar. Windows 10: values measured on 22H2; Windows 11: "Acrylic Base" from WinUI.
            Color strip = accent ?? (windows11 ? Gray(dark ? 32 : 243) : Gray(dark ? 16 : 228));
            return new Theme
            {
                Panel = dark ? Palette.Dark : Palette.Light,
                Strip = dark || accent != null ? Palette.Dark : Palette.Light,
                StripTint = Color.FromArgb(!transparency ? 255 : windows11 ? 0xE0 : 0xCC, strip),
                Transparency = transparency
            };
        }

        static Color Gray(int level)
        {
            return Color.FromArgb(level, level, level);
        }

        static bool ReadFlag(string name, bool fallback)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeKey))
            {
                object value = key == null ? null : key.GetValue(name);
                return value is int ? (int)value != 0 : fallback;
            }
        }

        /// <summary>The accent palette has 8 RGBA shades: 0-2 light, 3 base, 4-6 dark.</summary>
        static Color? AccentShade(int index)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AccentKey))
            {
                byte[] palette = key == null ? null : key.GetValue("AccentPalette") as byte[];
                if (palette == null || palette.Length < (index + 1) * 4) return null;
                return Color.FromArgb(palette[index * 4], palette[index * 4 + 1], palette[index * 4 + 2]);
            }
        }
    }
}
