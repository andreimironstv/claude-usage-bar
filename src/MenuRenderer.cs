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

    /// <summary>Measures and draws a context menu.</summary>
    public static class MenuRenderer
    {
        public static Size Measure(IList<MenuEntry> entries, Style style, float scale)
        {
            float widest = entries.Where(e => !e.IsSeparator).Max(e => style.Font.Measure(e.Text, style.MenuText, style.Plain, scale));
            int width = (int)Math.Ceiling(widest) + Style.Px(style.MenuIndent, scale) + Style.Px(style.MenuTrail, scale);
            return new Size(width, entries.Sum(e => HeightOf(e, style, scale)) + 2 * Style.Px(style.MenuEdge, scale));
        }

        /// <summary>Rectangle of a row, relative to the corner of the panel.</summary>
        public static Rectangle RowOf(IList<MenuEntry> entries, int index, int width, Style style, float scale)
        {
            int y = Style.Px(style.MenuEdge, scale) + entries.Take(index).Sum(e => HeightOf(e, style, scale));
            return new Rectangle(0, y, width, HeightOf(entries[index], style, scale));
        }

        public static void Paint(Canvas canvas, Rectangle panel, IList<MenuEntry> entries, int selected, Theme theme, float scale)
        {
            Style style = theme.Style;
            Palette palette = theme.Panel;
            int indent = Style.Px(style.MenuIndent, scale);
            for (int i = 0; i < entries.Count; i++)
            {
                Rectangle row = RowOf(entries, i, panel.Width, style, scale);
                row.Offset(panel.Location);
                if (entries[i].IsSeparator)
                {
                    int line = Style.Px(1, scale), left = Style.Px(style.SeparatorLeft, scale), right = Style.Px(style.SeparatorRight, scale);
                    canvas.Fill(palette.MenuSeparator, new Rectangle(row.X + left, row.Y + (row.Height - line) / 2, row.Width - left - right, line));
                    continue;
                }

                if (i == selected)
                    canvas.FillRounded(palette.Selection, Rectangle.Inflate(row, -Style.Px(style.SelectionSide, scale), -Style.Px(style.SelectionTop, scale)),
                        style.SelectionRadius * scale);
                Color color = i == selected ? palette.SelectedText : palette.Text;
                if (entries[i].IsChecked != null && entries[i].IsChecked()) PaintCheck(canvas, row, color, style, scale);
                style.Font.Draw(canvas, entries[i].Text, new RectangleF(row.X + indent, row.Y, row.Width - indent, row.Height),
                    style.MenuText, style.Plain, color, scale, TextAlign.Left);
            }
        }

        static void PaintCheck(Canvas canvas, Rectangle row, Color color, Style style, float scale)
        {
            float middle = row.Y + row.Height / 2f;
            using (var pen = new Pen(color, style.CheckStroke * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                canvas.Graphics.DrawLines(pen, Array.ConvertAll(style.Check, p => new PointF(row.X + p.X * scale, middle + p.Y * scale)));
        }

        static int HeightOf(MenuEntry entry, Style style, float scale)
        {
            return Style.Px(entry.IsSeparator ? style.MenuSeparator : style.MenuRow, scale);
        }
    }
}
