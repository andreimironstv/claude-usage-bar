using System;
using System.Drawing;

namespace ClaudeUsageBar
{
    public enum Limit
    {
        Session,
        Week
    }

    /// <summary>What one row shows.</summary>
    public struct BarRow
    {
        public Limit Limit;
        public double Percent;
        /// <summary>How much of the time window has passed, in percent; null if unknown.</summary>
        public double? Pace;
        /// <summary>The numbers are out of date, so the bar loses its color.</summary>
        public bool Stale;
    }

    /// <summary>Where the two rows are in the window of the bar, in points.</summary>
    public sealed class BarLayout
    {
        int height, side;
        float firstCenter, secondCenter;
        int plateSide, plateTop, plateHeight;

        /// <summary>A strip across the whole screen, flush against the taskbar.</summary>
        public static readonly BarLayout Attached = new BarLayout { height = 19, side = 8, firstCenter = 5.5f, secondCenter = 13.5f, plateHeight = 19 };

        /// <summary>
        /// A plate with round ends, as far from the sides of the screen as the Metamorf dock and as far from the dock as that
        /// is from the edge: 8 points, 4 of which are part of the window of the dock.
        /// </summary>
        public static readonly BarLayout Floating = new BarLayout
        {
            height = 30, side = 20, firstCenter = 11, secondCenter = 19, plateSide = 8, plateTop = 4, plateHeight = 22
        };

        public bool IsFloating
        {
            get { return this == Floating; }
        }

        public int HeightFor(float scale)
        {
            return Style.Px(height, scale);
        }

        /// <summary>The visible part of a window of the given size.</summary>
        public Rectangle PlateOf(Size window, float scale)
        {
            int inset = Style.Px(plateSide, scale);
            return new Rectangle(inset, Style.Px(plateTop, scale), window.Width - 2 * inset, Style.Px(plateHeight, scale));
        }

        public RectangleF RowOf(bool upper, int width, float thickness, float scale)
        {
            return new RectangleF(side * scale, ((upper ? firstCenter : secondCenter) - thickness / 2) * scale, width - 2 * side * scale, thickness * scale);
        }
    }

    /// <summary>Draws the bars as progress indicators, with a marker for the elapsed time.</summary>
    public static class BarRenderer
    {
        const float Thin = 4;
        const float Thick = 5;
        const float MarkerWidth = 3;
        const float MarkerOverhang = 2;

        /// <summary>Marker position, so the bar is redrawn only when the marker actually moves.</summary>
        public static int MarkerX(double pace, float width)
        {
            return (int)Math.Round(width * Clamp(pace) / 100.0);
        }

        /// <param name="hover">0 at rest, 1 under the mouse: the bars get slightly thicker.</param>
        public static void Paint(Canvas canvas, BarRow first, BarRow second, Theme theme, float scale, float hover)
        {
            foreach (bool upper in new[] { true, false })
            {
                RectangleF row = theme.Layout.RowOf(upper, canvas.Size.Width, Thin + (Thick - Thin) * hover, scale);
                if (hover == 0) row.Y = (float)Math.Round(row.Y); // at rest, edges land exactly on pixels
                PaintRow(canvas, row, upper ? first : second, theme.Style, theme.Strip, scale);
            }
        }

        public static void PaintRow(Canvas canvas, RectangleF r, BarRow row, Style style, Palette palette, float scale)
        {
            float round = style.RoundBars ? 0.5f : 0; // of the thickness
            RectangleF track = r;
            if (style.TrackHeight > 0)
            {
                track.Height = Math.Max(1, (float)Math.Round(style.TrackHeight * scale));
                track.Y = (float)Math.Floor(r.Y + (r.Height - track.Height) / 2);
            }
            canvas.FillRounded(palette.Track, track, track.Height * round);
            if (row.Percent > 0)
            {
                Color color = row.Stale ? palette.Stale : palette.ColorFor(row.Percent, row.Limit == Limit.Session ? palette.Session : palette.Week);
                float filled = Math.Max(style.RoundBars ? r.Height : scale, (float)(r.Width * Clamp(row.Percent) / 100.0));
                canvas.FillRounded(color, new RectangleF(r.X, r.Y, filled, r.Height), r.Height * round);
            }
            if (row.Pace == null) return;

            float width = (float)Math.Round(MarkerWidth * scale), overhang = MarkerOverhang * scale, edge = Math.Max(1, scale);
            float x = (float)Math.Round(r.X + MarkerX(row.Pace.Value, r.Width) - width / 2);
            x = Math.Max(r.X, Math.Min(r.Right - width, x));
            var marker = new RectangleF(x, r.Y - overhang, width, r.Height + 2 * overhang);
            canvas.FillRounded(palette.MarkerEdge, RectangleF.Inflate(marker, edge, edge / 2), 2 * width * round);
            canvas.FillRounded(palette.Marker, marker, width * round);
        }

        static double Clamp(double percent)
        {
            return Math.Max(0, Math.Min(100, percent));
        }
    }
}
