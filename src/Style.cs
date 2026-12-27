using System;
using System.Drawing;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Shapes, sizes and font of the bar, card and menu. There are three, one for each kind of taskbar the bar can sit on, so
    /// that it always looks like a part of it. All sizes are in points: pixels at 100% scaling.
    /// </summary>
    public sealed class Style
    {
        public Typeface Font;
        public Weight Plain, Heading;

        /// <summary>Between the bar and the panels above it.</summary>
        public int Gap;

        // Bars
        public bool RoundBars;
        /// <summary>0 if the empty part is as thick as the filled one.</summary>
        public float TrackHeight;

        // Card
        public int CardWidth, CardSide, CardTop, CardBottom;
        public float CardText, DetailText;
        public int CardRow, DetailRow, CardSeparator;
        public int BarHeight, BarTop, BarBand;

        // Menu
        public float MenuText;
        public int MenuEdge, MenuRow, MenuIndent, MenuTrail;
        public int MenuSeparator, SeparatorLeft, SeparatorRight;
        public int SelectionSide, SelectionTop;
        public float SelectionRadius;
        /// <summary>The three points of the check mark, from the left edge of the menu and the middle of the row.</summary>
        public PointF[] Check;
        public float CheckStroke;
        /// <summary>In macOS the chosen command blinks once before the menu closes.</summary>
        public bool Blinks;

        /// <summary>For the Metamorf dock: a macOS 27 menu, measured on a real 2x screenshot, and a card on the same grid.</summary>
        public static readonly Style Mac = new Style
        {
            Font = new InterFont(), Plain = Weight.Medium, Heading = Weight.SemiBold,
            Gap = 8, RoundBars = true,
            CardWidth = 290, CardSide = 16, CardTop = 5, CardBottom = 8, CardText = 13, DetailText = 11,
            CardRow = 24, DetailRow = 17, CardSeparator = 11, BarHeight = 6, BarTop = 1, BarBand = 10,
            MenuText = 13, MenuEdge = 5, MenuRow = 24, MenuIndent = 32, MenuTrail = 22,
            MenuSeparator = 11, SeparatorLeft = 16, SeparatorRight = 16,
            SelectionSide = 5, SelectionRadius = 7,
            Check = new[] { new PointF(15, 0.6f), new PointF(17.7f, 3.8f), new PointF(22.8f, -4) }, CheckStroke = 1.7f, Blinks = true
        };

        /// <summary>For the Windows 10 taskbar: its own menu, measured on 22H2, and a card like the flyouts of the tray, flush against it.</summary>
        public static readonly Style Windows10 = new Style
        {
            Font = new WindowsFont("Segoe UI", "Segoe UI", "Segoe UI Semibold"), Plain = Weight.Regular, Heading = Weight.SemiBold,
            CardWidth = 320, CardSide = 16, CardTop = 8, CardBottom = 11, CardText = 14, DetailText = 12,
            CardRow = 28, DetailRow = 19, CardSeparator = 17, BarHeight = 4, BarTop = 3, BarBand = 13,
            MenuText = 12, MenuEdge = 3, MenuRow = 22, MenuIndent = 34, MenuTrail = 56,
            MenuSeparator = 7, SeparatorLeft = 31, SeparatorRight = 3,
            SelectionSide = 3,
            Check = new[] { new PointF(9.6f, -0.6f), new PointF(12.6f, 2.2f), new PointF(18.6f, -3.6f) }, CheckStroke = 1.3f
        };

        /// <summary>For the Windows 11 taskbar: the sizes of WinUI, the Windows 11 controls, and panels that float like those of the tray.</summary>
        public static readonly Style Windows11 = new Style
        {
            Font = new WindowsFont("Segoe UI Variable Small", "Segoe UI Variable Text", "Segoe UI Variable Text Semibold"),
            Plain = Weight.Regular, Heading = Weight.SemiBold,
            Gap = 12, RoundBars = true, TrackHeight = 1,
            CardWidth = 328, CardSide = 16, CardTop = 8, CardBottom = 12, CardText = 14, DetailText = 12,
            CardRow = 30, DetailRow = 20, CardSeparator = 17, BarHeight = 4, BarTop = 3, BarBand = 14,
            MenuText = 14, MenuEdge = 2, MenuRow = 32, MenuIndent = 43, MenuTrail = 20,
            MenuSeparator = 3,
            SelectionSide = 4, SelectionTop = 2, SelectionRadius = 4,
            Check = new[] { new PointF(16.5f, 0.2f), new PointF(19.9f, 3.6f), new PointF(27.4f, -3.9f) }, CheckStroke = 1.2f
        };

        public static int Px(float points, float scale)
        {
            return (int)Math.Round(points * scale);
        }
    }
}
