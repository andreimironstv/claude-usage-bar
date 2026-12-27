using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace ClaudeUsageBar
{
    public sealed class MenuEntry
    {
        public string Text;
        public Action Action;
        /// <summary>null for commands without a checkmark.</summary>
        public Func<bool> IsChecked;

        public bool IsSeparator
        {
            get { return Text == null; }
        }
    }

    /// <summary>Measures and draws a macOS 27 context menu.</summary>
    public static class MenuRenderer
    {
        const int CheckColumn = 18;
        const float SelectionRadius = 7; // concentric with the panel: 12 - 5

        public static Size Measure(IList<MenuEntry> entries, float scale)
        {
            float widest = entries.Where(e => !e.IsSeparator).Max(e => Typeface.Measure(e.Text, MenuMetrics.Text, Weight.Medium, scale));
            int width = (int)Math.Ceiling(widest) + Indent(entries, scale) + Px(MenuMetrics.Side + 6, scale);
            return new Size(width, entries.Sum(e => HeightOf(e, scale)) + 2 * Px(MenuMetrics.Edge, scale));
        }

        /// <summary>Rectangle of a row, relative to the corner of the panel.</summary>
        public static Rectangle RowOf(IList<MenuEntry> entries, int index, int width, float scale)
        {
            int y = Px(MenuMetrics.Edge, scale) + entries.Take(index).Sum(e => HeightOf(e, scale));
            return new Rectangle(0, y, width, HeightOf(entries[index], scale));
        }

        public static void Paint(Canvas canvas, Rectangle panel, IList<MenuEntry> entries, int selected, Palette palette, float scale)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                Rectangle row = RowOf(entries, i, panel.Width, scale);
                row.Offset(panel.Location);
                if (entries[i].IsSeparator)
                {
                    MenuMetrics.PaintSeparator(canvas, panel, row.Y, palette, scale);
                    continue;
                }

                Color color = palette.Text;
                if (i == selected)
                {
                    color = Color.White;
                    canvas.FillRounded(palette.Selection, Rectangle.Inflate(row, -Px(MenuMetrics.Edge, scale), 0), SelectionRadius * scale);
                }
                if (entries[i].IsChecked != null && entries[i].IsChecked()) PaintCheck(canvas, row, color, scale);
                int indent = Indent(entries, scale);
                Typeface.Draw(canvas, entries[i].Text, new RectangleF(row.X + indent, row.Y, row.Width - indent, row.Height),
                    MenuMetrics.Text, Weight.Medium, color, scale, TextAlign.Left);
            }
        }

        static void PaintCheck(Canvas canvas, Rectangle row, Color color, float scale)
        {
            float x = row.X + (MenuMetrics.Side - 2) * scale, y = row.Y + row.Height / 2f;
            using (var pen = new Pen(color, 1.7f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                canvas.Graphics.DrawLines(pen, new[]
                {
                    new PointF(x + 1 * scale, y + 0.6f * scale), new PointF(x + 3.7f * scale, y + 3.8f * scale), new PointF(x + 8.8f * scale, y - 4 * scale)
                });
        }

        static int Indent(IList<MenuEntry> entries, float scale)
        {
            return Px(MenuMetrics.Side + (entries.Any(e => e.IsChecked != null) ? CheckColumn - 2 : 0), scale);
        }

        static int HeightOf(MenuEntry entry, float scale)
        {
            return Px(entry.IsSeparator ? MenuMetrics.Separator : MenuMetrics.Row, scale);
        }

        static int Px(float points, float scale)
        {
            return MenuMetrics.Px(points, scale);
        }
    }
}
