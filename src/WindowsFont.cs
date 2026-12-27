using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Writes with a font of Windows, the way Windows does: small letters are fitted to the pixel grid, large ones are filled as
    /// shapes. GDI draws both, because it also knows the weights inside a variable font, such as Segoe UI Variable.
    /// </summary>
    public sealed class WindowsFont : Typeface
    {
        const string Fallback = "Segoe UI", SemiBoldFallback = "Segoe UI Semibold";
        const int Em = 2048;
        /// <summary>From this size on, in pixels, the letters are filled as shapes.</summary>
        const int LargeSize = 20;
        /// <summary>Up to this size, in points, the face for small text is used.</summary>
        const float SmallText = 12;
        const float CapHeight = 0.7f;

        /// <summary>For measuring. It has to be a color surface like the ones written on: on a plain one, letters get other widths.</summary>
        static readonly Canvas Sheet = new Canvas(new Size(1, 1));
        static readonly IntPtr Screen = Sheet.Context;
        static readonly Dictionary<string, IntPtr> Fonts = new Dictionary<string, IntPtr>(); // never freed: there are only a few

        readonly string small, text, semiBold;

        public WindowsFont(string small, string text, string semiBold)
        {
            this.small = small;
            this.text = text;
            this.semiBold = semiBold;
        }

        /// <param name="size">In pixels.</param>
        IntPtr FontOf(float points, Weight weight, int size)
        {
            bool bold = weight == Weight.SemiBold;
            string name = bold ? semiBold : points <= SmallText ? small : text, key = name + "/" + size;
            IntPtr font;
            if (Fonts.TryGetValue(key, out font)) return font;

            font = Create(name, bold, size);
            if (!IsInstalled(font, name)) font = Create(bold ? SemiBoldFallback : Fallback, bold, size);
            Fonts.Add(key, font);
            return font;
        }

        static IntPtr Create(string name, bool bold, int size)
        {
            const int DefaultCharset = 1, ClearTypeNatural = 6;
            return CreateFont(-size, 0, 0, 0, bold ? 600 : 400, 0, 0, 0, DefaultCharset, 0, 0, ClearTypeNatural, 0, name);
        }

        /// <summary>Asked for a font it does not have, Windows quietly gives another one.</summary>
        static bool IsInstalled(IntPtr font, string name)
        {
            var actual = new StringBuilder(64);
            IntPtr old = SelectObject(Screen, font);
            GetTextFace(Screen, actual.Capacity, actual);
            SelectObject(Screen, old);
            return string.Equals(actual.ToString(), name, StringComparison.OrdinalIgnoreCase);
        }

        public override float Measure(string value, float points, Weight weight, float scale)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            int size = Style.Px(points, scale);
            return size < LargeSize ? WidthOf(value, FontOf(points, weight, size)) : WidthOf(value, FontOf(points, weight, Em)) * points * scale / Em;
        }

        static int WidthOf(string value, IntPtr font)
        {
            SIZE size;
            IntPtr old = SelectObject(Screen, font);
            GetTextExtentPoint32(Screen, value, value.Length, out size);
            SelectObject(Screen, old);
            return size.Width;
        }

        public override void Draw(Canvas canvas, string value, RectangleF row, float points, Weight weight, Color color, float scale, TextAlign align)
        {
            if (string.IsNullOrEmpty(value)) return;
            float left = align == TextAlign.Right ? row.Right - Measure(value, points, weight, scale) : row.Left;
            int baseline = (int)Math.Round(row.Top + (row.Height + CapHeight * points * scale) / 2);
            int size = Style.Px(points, scale);
            if (size < LargeSize) DrawFitted(canvas, value, (int)Math.Round(left), baseline, FontOf(points, weight, size), color);
            else DrawShapes(canvas, value, left, baseline, FontOf(points, weight, Em), points * scale / Em, color);
        }

        /// <summary>
        /// GDI cannot write on a transparent surface, so it writes on a plain one, from which the coverage of each pixel is read.
        /// Letters are drawn differently in light and in dark, hence the two backgrounds.
        /// </summary>
        static void DrawFitted(Canvas canvas, string value, int left, int baseline, IntPtr font, Color color)
        {
            const int Room = 4; // letters can reach a little out of their own width
            bool lightText = color.GetBrightness() > 0.5f;
            int ascent, height;
            MetricsOf(font, out ascent, out height);
            var size = new Size(WidthOf(value, font) + 2 * Room, height);
            using (var page = new Canvas(size))
            {
                page.Graphics.Clear(lightText ? Color.Black : Color.White);
                page.Flush();
                Write(page.Context, value, Room, 0, font, lightText ? 0xFFFFFF : 0);
                GdiFlush();
                int[] pixels = page.Read();
                var coverage = new byte[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    int level = ((pixels[i] >> 16 & 255) + (pixels[i] >> 8 & 255) + (pixels[i] & 255)) / 3;
                    coverage[i] = (byte)(lightText ? level : 255 - level);
                }
                canvas.Blend(color, coverage, new Rectangle(new Point(left - Room, baseline - ascent), size));
            }
        }

        static void DrawShapes(Canvas canvas, string value, float left, int baseline, IntPtr font, float zoom, Color color)
        {
            int ascent, height;
            MetricsOf(font, out ascent, out height);
            BeginPath(Screen);
            Write(Screen, value, 0, 0, font, 0);
            EndPath(Screen);
            int count = GetPath(Screen, null, null, 0);
            if (count <= 0) return;
            var points = new Point[count];
            var types = new byte[count];
            GetPath(Screen, points, types, count);
            AbortPath(Screen);

            const int CloseFigure = 1, Line = 2, Bezier = 4;
            var shape = new PointF[count];
            for (int i = 0; i < count; i++)
            {
                shape[i] = new PointF(left + points[i].X * zoom, baseline + (points[i].Y - ascent) * zoom);
                int type = types[i] & ~CloseFigure;
                PathPointType converted = type == Line ? PathPointType.Line : type == Bezier ? PathPointType.Bezier3 : PathPointType.Start;
                if ((types[i] & CloseFigure) != 0) converted |= PathPointType.CloseSubpath;
                types[i] = (byte)converted;
            }
            using (var path = new GraphicsPath(shape, types, FillMode.Winding))
            using (var brush = new SolidBrush(color))
                canvas.Graphics.FillPath(brush, path);
        }

        static void Write(IntPtr target, string value, int x, int y, IntPtr font, int color)
        {
            const int Transparent = 1;
            IntPtr old = SelectObject(target, font);
            SetBkMode(target, Transparent);
            SetTextColor(target, color);
            TextOut(target, x, y, value, value.Length);
            SelectObject(target, old);
        }

        static void MetricsOf(IntPtr font, out int ascent, out int height)
        {
            TEXTMETRIC metrics;
            IntPtr old = SelectObject(Screen, font);
            GetTextMetrics(Screen, out metrics);
            SelectObject(Screen, old);
            ascent = metrics.Ascent;
            height = metrics.Height;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SIZE
        {
            public int Width, Height;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TEXTMETRIC
        {
            public int Height, Ascent, Descent, InternalLeading, ExternalLeading, AverageWidth, MaximumWidth, Weight, Overhang, AspectX, AspectY;
            public char First, Last, Default, Break;
            public byte Italic, Underlined, StruckOut, PitchAndFamily, Script;
        }

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr hdc, IntPtr item);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFont(int height, int width, int escapement, int orientation, int weight, int italic,
            int underline, int strikeOut, int charset, int outPrecision, int clipPrecision, int quality, int pitch, string face);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern int GetTextFace(IntPtr hdc, int capacity, StringBuilder name);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern int GetTextMetrics(IntPtr hdc, out TEXTMETRIC metrics);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern int GetTextExtentPoint32(IntPtr hdc, string text, int length, out SIZE size);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern int TextOut(IntPtr hdc, int x, int y, string text, int length);

        [DllImport("gdi32.dll")]
        static extern int SetBkMode(IntPtr hdc, int mode);

        [DllImport("gdi32.dll")]
        static extern int SetTextColor(IntPtr hdc, int color);

        [DllImport("gdi32.dll")]
        static extern int GdiFlush();

        [DllImport("gdi32.dll")]
        static extern int BeginPath(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern int EndPath(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern int AbortPath(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern int GetPath(IntPtr hdc, [Out] Point[] points, [Out] byte[] types, int capacity);
    }
}
