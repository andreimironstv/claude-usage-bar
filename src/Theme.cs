using System.Drawing;
using Microsoft.Win32;

namespace ClaudeUsageBar
{
    /// <summary>Look derived from what the bar sits on: the Metamorf dock, or the taskbar with the Windows settings for it.</summary>
    public sealed class Theme
    {
        const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

        public Style Style;
        /// <summary>The card and the menu.</summary>
        public Palette Panel;
        /// <summary>The bar; it can be dark in the light theme too, if the taskbar shows the accent color.</summary>
        public Palette Strip;
        public Color StripTint;
        /// <summary>When turned off in Settings, backgrounds become solid.</summary>
        public bool Transparency;
        public BarLayout Layout = BarLayout.Attached;

        public static readonly Theme Dock = new Theme { Style = Style.Mac, Panel = Palette.Dock, Strip = Palette.Dock, Layout = BarLayout.Floating };

        public static Theme Current()
        {
            return Metamorf.IsDockShown ? Dock : FromWindows();
        }

        static Theme FromWindows()
        {
            bool light = ReadFlag("SystemUsesLightTheme", false);
            bool accent = ReadFlag("ColorPrevalence", false);
            bool transparency = ReadFlag("EnableTransparency", true);
            return Create(Native.IsWindows11, !light, transparency, accent ? AccentShade(transparency ? 4 : 5) : null);
        }

        public static Theme Create(bool windows11, bool dark, bool transparency, Color? accent)
        {
            // The bar continues the taskbar. Windows 10: values measured on 22H2; Windows 11: "Acrylic Base" from WinUI.
            Palette darkPalette = windows11 ? Palette.Windows11Dark : Palette.Windows10Dark;
            Palette lightPalette = windows11 ? Palette.Windows11Light : Palette.Windows10Light;
            Color strip = accent ?? (windows11 ? Gray(dark ? 32 : 243) : Gray(dark ? 16 : 228));
            return new Theme
            {
                Style = windows11 ? Style.Windows11 : Style.Windows10,
                Panel = dark ? darkPalette : lightPalette,
                Strip = dark || accent != null ? darkPalette : lightPalette,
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
