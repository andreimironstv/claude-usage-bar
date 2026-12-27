using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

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

    /// <summary>
    /// Writes with Inter, the closest free match for SF Pro (which is licensed for Apple platforms only).
    /// Glyphs are filled as shapes, without the pixel fitting Windows applies, at fractional positions, as in macOS.
    /// </summary>
    public static class Typeface
    {
        const int Em = 1000;
        const float CapHeight = 0.727f;

        sealed class Face
        {
            public FontFamily Family;
            public IntPtr Measuring;
            public float Ascent;
        }

        static readonly PrivateFontCollection Fonts = new PrivateFontCollection();
        static readonly IntPtr Screen = CreateCompatibleDC(IntPtr.Zero);
        static readonly Face[] Faces =
        {
            Load("Inter-Regular.ttf", "Inter", 400),
            Load("Inter-Medium.ttf", "Inter Medium", 500),
            Load("Inter-SemiBold.ttf", "Inter SemiBold", 600)
        };

        static Face Load(string resource, string family, int weight)
        {
            byte[] data;
            using (Stream stream = typeof(Typeface).Assembly.GetManifestResourceStream(resource))
            using (var copy = new MemoryStream())
            {
                stream.CopyTo(copy);
                data = copy.ToArray();
            }
            // Never freed: GDI+ reads from this memory for as long as the font lives.
            IntPtr memory = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, memory, data.Length);
            uint count;
            AddFontMemResourceEx(memory, (uint)data.Length, IntPtr.Zero, out count);
            Fonts.AddMemoryFont(memory, data.Length);

            FontFamily loaded = Fonts.Families.First(f => f.Name == family);
            return new Face
            {
                Family = loaded,
                Measuring = CreateFont(-Em, 0, 0, 0, weight, 0, 0, 0, 1, 0, 0, 0, 0, family),
                Ascent = loaded.GetCellAscent(FontStyle.Regular) / (float)loaded.GetEmHeight(FontStyle.Regular)
            };
        }

        /// <summary>
        /// Inter is slightly wider than SF Pro. The correction was measured on a real macOS 27 menu, at 13 pt;
        /// at 11 pt SF Pro spaces its own letters wider, so no correction is needed.
        /// </summary>
        static float Tracking(float points)
        {
            return -0.0058f * Math.Max(0, Math.Min(2, points - 11));
        }

        /// <summary>Where each letter starts, kerning included; the last value is the width of the text.</summary>
        static float[] Positions(string text, float points, Weight weight, float scale)
        {
            var positions = new float[text.Length + 1];
            if (text.Length == 0) return positions;

            var widths = new int[text.Length];
            IntPtr old = SelectObject(Screen, Faces[(int)weight].Measuring);
            IntPtr analysis;
            const uint Glyphs = 0x80, Fallback = 0x20;
            if (ScriptStringAnalyse(Screen, text, text.Length, text.Length * 2 + 16, -1, Glyphs | Fallback, 0,
                IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out analysis) == 0)
            {
                ScriptStringGetLogicalWidths(analysis, widths);
                ScriptStringFree(ref analysis);
            }
            SelectObject(Screen, old);

            for (int i = 0; i < text.Length; i++)
                positions[i + 1] = positions[i] + (widths[i] / (float)Em + Tracking(points)) * points * scale;
            return positions;
        }

        public static float Measure(string text, float points, Weight weight, float scale)
        {
            return Positions(text, points, weight, scale)[text.Length];
        }

        /// <summary>One line of text, centered in the rectangle by cap height.</summary>
        public static void Draw(Canvas canvas, string text, RectangleF row, float points, Weight weight, Color color, float scale, TextAlign align)
        {
            if (string.IsNullOrEmpty(text)) return;
            Face face = Faces[(int)weight];
            float size = points * scale;
            float[] positions = Positions(text, points, weight, scale);
            float left = align == TextAlign.Right ? row.Right - positions[text.Length] : row.Left;
            // The baseline lands on a whole pixel, or the letters get blurry at 100% scaling.
            float baseline = (float)Math.Round(row.Top + (row.Height + CapHeight * size) / 2);

            using (var path = new GraphicsPath(FillMode.Winding))
            using (var brush = new SolidBrush(color))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    if (char.IsWhiteSpace(text[i])) continue;
                    path.AddString(text[i].ToString(), face.Family, (int)FontStyle.Regular, size,
                        new PointF(left + positions[i], baseline - face.Ascent * size), StringFormat.GenericTypographic);
                }
                canvas.Graphics.FillPath(brush, path);
            }
        }

        public static List<string> Wrap(string text, float points, Weight weight, float scale, float width)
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

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr hdc, IntPtr item);

        [DllImport("gdi32.dll")]
        static extern IntPtr AddFontMemResourceEx(IntPtr font, uint size, IntPtr reserved, out uint count);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFont(int height, int width, int escapement, int orientation, int weight, int italic,
            int underline, int strikeOut, int charset, int outPrecision, int clipPrecision, int quality, int pitch, string face);

        [DllImport("usp10.dll", CharSet = CharSet.Unicode)]
        static extern int ScriptStringAnalyse(IntPtr hdc, string text, int length, int glyphs, int charset, uint flags, int width,
            IntPtr control, IntPtr state, IntPtr dx, IntPtr tabs, IntPtr classes, out IntPtr analysis);

        [DllImport("usp10.dll")]
        static extern int ScriptStringGetLogicalWidths(IntPtr analysis, [Out] int[] widths);

        [DllImport("usp10.dll")]
        static extern int ScriptStringFree(ref IntPtr analysis);
    }
}
