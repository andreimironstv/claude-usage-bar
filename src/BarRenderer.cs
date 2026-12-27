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

    /// <summary>Draws the bars like macOS progress indicators: solid capsules, with a marker for the elapsed time.</summary>
    public static class BarRenderer
    {
        const int Height = 19;
        const float Side = 8;
        const float FirstCenter = 5.5f;
        const float SecondCenter = 13.5f;
        const float Thin = 4;
        const float Thick = 5;
        const float MarkerWidth = 3;
        const float MarkerOverhang = 2;

        public static int HeightFor(float scale)
        {
            return (int)Math.Round(Height * scale);
        }

        /// <summary>Marker position, so the bar is redrawn only when the marker actually moves.</summary>
        public static int MarkerX(double pace, float width)
        {
            return (int)Math.Round(width * Clamp(pace) / 100.0);
        }

        /// <param name="hover">0 at rest, 1 under the mouse: the capsules get slightly thicker.</param>
        public static void Paint(Canvas canvas, BarRow first, BarRow second, Palette palette, float scale, float hover)
        {
            float height = (Thin + (Thick - Thin) * hover) * scale, side = Side * scale;
            foreach (bool upper in new[] { true, false })
            {
                float top = (upper ? FirstCenter : SecondCenter) * scale - height / 2;
                if (hover == 0) top = (float)Math.Round(top); // at rest, edges land exactly on pixels
                PaintCapsule(canvas, new RectangleF(side, top, canvas.Size.Width - 2 * side, height), upper ? first : second, palette, scale);
            }
        }

        public static void PaintCapsule(Canvas canvas, RectangleF r, BarRow row, Palette palette, float scale)
        {
            canvas.FillRounded(palette.Track, r, r.Height / 2);
            if (row.Percent > 0)
            {
                Color color = row.Stale ? palette.Stale : palette.ColorFor(row.Percent, row.Limit == Limit.Session ? palette.Session : palette.Week);
                float filled = Math.Max(r.Height, (float)(r.Width * Clamp(row.Percent) / 100.0));
                canvas.FillRounded(color, new RectangleF(r.X, r.Y, filled, r.Height), r.Height / 2);
            }
            if (row.Pace == null) return;

            float width = (float)Math.Round(MarkerWidth * scale), overhang = MarkerOverhang * scale, edge = Math.Max(1, scale);
            float x = (float)Math.Round(r.X + MarkerX(row.Pace.Value, r.Width) - width / 2);
            x = Math.Max(r.X, Math.Min(r.Right - width, x));
            var marker = new RectangleF(x, r.Y - overhang, width, r.Height + 2 * overhang);
            canvas.FillRounded(palette.MarkerEdge, RectangleF.Inflate(marker, edge, edge / 2), width);
            canvas.FillRounded(palette.Marker, marker, width / 2);
        }

        static double Clamp(double percent)
        {
            return Math.Max(0, Math.Min(100, percent));
        }
    }
}
