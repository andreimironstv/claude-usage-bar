using System;
using System.Collections.Generic;
using System.Drawing;

namespace ClaudeUsageBar
{
    public enum Weight
    {
        Regular,
        Medium,
        SemiBold
    }

    public enum TextAlign
    {
        Left,
        Right
    }

    /// <summary>A way to write single lines of text. Sizes are in points.</summary>
    public abstract class Typeface
    {
        public abstract float Measure(string text, float points, Weight weight, float scale);

        /// <summary>One line of text, centered in the rectangle by cap height.</summary>
        public abstract void Draw(Canvas canvas, string text, RectangleF row, float points, Weight weight, Color color, float scale, TextAlign align);

        public List<string> Wrap(string text, float points, Weight weight, float scale, float width)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in text.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string longer = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Measure(longer, points, weight, scale) > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else line = longer;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
