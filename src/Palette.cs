using System.Drawing;

namespace ClaudeUsageBar
{
    /// <summary>What a panel is made of. Sizes are in points.</summary>
    public sealed class Surface
    {
        public float Corner;

        public Color Tint;
        /// <summary>The tint at the lower edge, if it is not the same everywhere.</summary>
        public Color? LowerTint;
        /// <summary>1 for a solid panel; otherwise what is under it shows through, blurred.</summary>
        public float TintOpacity = 1;
        /// <summary>How vivid the colors under a translucent panel get; 1 leaves them as they are.</summary>
        public float Saturation = 1;
        /// <summary>How much of the brightness comes from the tint, so that only a hint of color is left of what is under the panel.</summary>
        public float Luminosity;

        /// <summary>A line just inside the edge.</summary>
        public Color Border;
        /// <summary>A hairline just outside the edge, and the light that catches the rim.</summary>
        public float Outline, Highlight;

        public float Shadow, ShadowBlur, ShadowDrop;
        /// <summary>The panel stands on the bar, so it casts no shadow on it.</summary>
        public bool StandsOnBar;

        public bool IsSolid
        {
            get { return TintOpacity >= 1; }
        }
    }

    /// <summary>Colors of the three styles, in dark and light where the system has both.</summary>
    public sealed class Palette
    {
        public Color Text;
        public Color SecondaryText;
        public Color SelectedText;
        public Color Selection;
        public Color Separator;
        public Color MenuSeparator;
        public Color Track;
        public Color Marker;
        public Color MarkerEdge;

        public Color Session;
        public Color Week;
        public Color Warning;
        public Color Critical;
        /// <summary>Fill of the bars when the numbers are out of date.</summary>
        public Color Stale;

        public Surface Card;
        public Surface Menu;

        /// <summary>Orange from 80%, red from 95%.</summary>
        public Color ColorFor(double percent, Color normal)
        {
            if (percent >= 95) return Critical;
            if (percent >= 80) return Warning;
            return normal;
        }

        /// <summary>The Metamorf dock with its panels and menus. They are light and solid, whatever the Windows settings.</summary>
        public static readonly Palette Dock = new Palette
        {
            Text = Color.FromArgb(31, 35, 38),
            SecondaryText = Color.FromArgb(75, 80, 84),
            SelectedText = Color.White,
            Selection = Color.FromArgb(79, 155, 230),
            Separator = Color.FromArgb(34, 0, 0, 0),
            MenuSeparator = Color.FromArgb(34, 0, 0, 0),
            Track = Color.FromArgb(38, 0, 20, 40),
            Marker = Color.FromArgb(22, 36, 46),
            MarkerEdge = Color.FromArgb(170, 255, 255, 255),
            Session = Color.FromArgb(203, 48, 224),
            Week = Color.FromArgb(10, 116, 214),
            Warning = Color.FromArgb(255, 141, 40),
            Critical = Color.FromArgb(255, 56, 60),
            Stale = Color.FromArgb(142, 142, 147),
            Card = DockPanel(18),
            Menu = DockPanel(13)
        };

        static Surface DockPanel(float corner)
        {
            return new Surface
            {
                Corner = corner, Tint = Color.FromArgb(246, 250, 253), LowerTint = Color.FromArgb(233, 241, 247),
                Highlight = 2.4f, Outline = 0.2f, Shadow = 0.28f, ShadowBlur = 13, ShadowDrop = 9
            };
        }

        // Windows 10: the menu has the colors of the taskbar menu, read from the system theme; the card is made of the acrylic
        // of the tray flyouts. The bars use colors that Windows offers in Settings > Colors.

        public static readonly Palette Windows10Dark = new Palette
        {
            Text = Color.White,
            SecondaryText = Color.FromArgb(166, 255, 255, 255),
            SelectedText = Color.White,
            Selection = Color.FromArgb(65, 65, 65),
            Separator = Color.FromArgb(51, 255, 255, 255),
            MenuSeparator = Color.FromArgb(128, 128, 128),
            Track = Color.FromArgb(51, 255, 255, 255),
            Marker = Color.White,
            MarkerEdge = Color.FromArgb(150, 0, 0, 0),
            Session = Color.FromArgb(194, 57, 179),
            Week = Color.FromArgb(0, 120, 215),
            Warning = Color.FromArgb(255, 140, 0),
            Critical = Color.FromArgb(232, 17, 35),
            Stale = Color.FromArgb(138, 138, 138),
            Card = Windows10Card(31, Color.FromArgb(38, 255, 255, 255), 0.4f),
            Menu = Windows10Menu(43, 128, 0.4f)
        };

        public static readonly Palette Windows10Light = new Palette
        {
            Text = Color.Black,
            SecondaryText = Color.FromArgb(166, 0, 0, 0),
            SelectedText = Color.Black,
            Selection = Color.White,
            Separator = Color.FromArgb(41, 0, 0, 0),
            MenuSeparator = Color.FromArgb(215, 215, 215),
            Track = Color.FromArgb(51, 0, 0, 0),
            Marker = Color.Black,
            MarkerEdge = Color.FromArgb(170, 255, 255, 255),
            Session = Color.FromArgb(177, 70, 194),
            Week = Color.FromArgb(0, 120, 215),
            Warning = Color.FromArgb(202, 80, 16),
            Critical = Color.FromArgb(232, 17, 35),
            Stale = Color.FromArgb(122, 122, 122),
            Card = Windows10Card(230, Color.FromArgb(36, 0, 0, 0), 0.2f),
            Menu = Windows10Menu(238, 204, 0.2f)
        };

        static Surface Windows10Card(int tint, Color border, float shadow)
        {
            return new Surface
            {
                Tint = Gray(tint), TintOpacity = 0.8f, Saturation = 1.25f, Border = border,
                Shadow = shadow, ShadowBlur = 7, ShadowDrop = 3, StandsOnBar = true
            };
        }

        static Surface Windows10Menu(int tint, int border, float shadow)
        {
            return new Surface { Tint = Gray(tint), Border = Gray(border), Shadow = shadow, ShadowBlur = 4, ShadowDrop = 2, StandsOnBar = true };
        }

        // Windows 11: the colors of WinUI. The card is made of "Acrylic Base", like the tray flyouts, and the menu of "Acrylic Default".

        public static readonly Palette Windows11Dark = new Palette
        {
            Text = Color.White,
            SecondaryText = Color.FromArgb(197, 255, 255, 255),
            SelectedText = Color.White,
            Selection = Color.FromArgb(15, 255, 255, 255),
            Separator = Color.FromArgb(21, 255, 255, 255),
            MenuSeparator = Color.FromArgb(21, 255, 255, 255),
            Track = Color.FromArgb(139, 255, 255, 255),
            Marker = Color.White,
            MarkerEdge = Color.FromArgb(150, 0, 0, 0),
            Session = Color.FromArgb(216, 134, 231),
            Week = Color.FromArgb(76, 194, 255),
            Warning = Color.FromArgb(255, 170, 68),
            Critical = Color.FromArgb(255, 92, 92),
            Stale = Color.FromArgb(154, 154, 154),
            Card = Windows11Panel(Gray(32), 0.5f, 0.96f, Color.FromArgb(102, 117, 117, 117), 0.3f),
            Menu = Windows11Panel(Gray(44), 0.15f, 0.96f, Color.FromArgb(102, 117, 117, 117), 0.26f)
        };

        public static readonly Palette Windows11Light = new Palette
        {
            Text = Color.FromArgb(228, 0, 0, 0),
            SecondaryText = Color.FromArgb(158, 0, 0, 0),
            SelectedText = Color.FromArgb(228, 0, 0, 0),
            Selection = Color.FromArgb(9, 0, 0, 0),
            Separator = Color.FromArgb(15, 0, 0, 0),
            MenuSeparator = Color.FromArgb(15, 0, 0, 0),
            Track = Color.FromArgb(114, 0, 0, 0),
            Marker = Color.FromArgb(228, 0, 0, 0),
            MarkerEdge = Color.FromArgb(170, 255, 255, 255),
            Session = Color.FromArgb(154, 50, 172),
            Week = Color.FromArgb(0, 95, 184),
            Warning = Color.FromArgb(202, 80, 16),
            Critical = Color.FromArgb(196, 43, 28),
            Stale = Color.FromArgb(134, 134, 134),
            Card = Windows11Panel(Gray(243), 0, 0.9f, Color.FromArgb(102, 117, 117, 117), 0.17f),
            Menu = Windows11Panel(Gray(252), 0, 0.85f, Color.FromArgb(30, 0, 0, 0), 0.14f)
        };

        static Surface Windows11Panel(Color tint, float opacity, float luminosity, Color border, float shadow)
        {
            return new Surface
            {
                Corner = 8, Tint = tint, TintOpacity = opacity, Saturation = 0.5f, Luminosity = luminosity, Border = border,
                Shadow = shadow, ShadowBlur = 8, ShadowDrop = 8
            };
        }

        static Color Gray(int level)
        {
            return Color.FromArgb(level, level, level);
        }
    }
}
