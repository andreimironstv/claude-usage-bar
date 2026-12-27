using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>What is on screen under the panel, blurred once, when the panel opens.</summary>
    public sealed class Backdrop
    {
        const float BlurRadius = 13;
        const int Precision = 256;

        readonly int width, height;
        readonly Point origin;
        readonly int[][] channels = new int[3][]; // blue, green, red

        public Backdrop(Bitmap image, Point origin, float scale)
        {
            this.origin = origin;
            width = image.Width;
            height = image.Height;
            var pixels = new int[width * height];
            BitmapData data = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            image.UnlockBits(data);

            int radius = Math.Max(1, (int)Math.Round(BlurRadius * scale));
            for (int c = 0; c < 3; c++)
            {
                var values = new int[pixels.Length];
                for (int i = 0; i < values.Length; i++) values[i] = (pixels[i] >> (8 * c) & 255) * Precision;
                channels[c] = Blur(values, radius);
            }
        }

        /// <summary>null if the screen cannot be read (for example, while it is being locked).</summary>
        public static Backdrop Capture(Rectangle area, float scale)
        {
            area.Intersect(SystemInformation.VirtualScreen);
            if (area.Width <= 0 || area.Height <= 0) return null;
            using (var image = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
            {
                try
                {
                    using (Graphics g = Graphics.FromImage(image)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                }
                catch (Win32Exception) { return null; }
                return new Backdrop(image, area.Location, scale);
            }
        }

        /// <summary>Three box passes in both directions, which is practically a Gaussian blur.</summary>
        int[] Blur(int[] values, int radius)
        {
            var turned = new int[values.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                Average(values, turned, width, height, radius);
                Average(turned, values, height, width, radius);
            }
            return values;
        }

        /// <summary>Averages along rows and writes the result transposed, so that columns are read sequentially from memory too.</summary>
        static void Average(int[] from, int[] to, int width, int height, int radius)
        {
            int size = 2 * radius + 1;
            for (int y = 0; y < height; y++)
            {
                int row = y * width, sum = from[row] * (radius + 1);
                for (int i = 1; i <= radius; i++) sum += from[row + Math.Min(i, width - 1)];
                for (int x = 0; x < width; x++)
                {
                    to[x * height + y] = sum / size;
                    sum += from[row + Math.Min(x + radius + 1, width - 1)] - from[row + Math.Max(x - radius, 0)];
                }
            }
        }

        public void Sample(float x, float y, out float red, out float green, out float blue)
        {
            int column = Math.Max(0, Math.Min(width - 1, (int)x - origin.X));
            int row = Math.Max(0, Math.Min(height - 1, (int)y - origin.Y));
            int i = row * width + column;
            blue = channels[0][i] / (float)Precision;
            green = channels[1][i] / (float)Precision;
            red = channels[2][i] / (float)Precision;
        }
    }

    /// <summary>
    /// Glass of the macOS 27 panels, measured on a real menu at 2x: 12 pt corners, a 0.5 pt black outline,
    /// a 1 pt bright rim (stronger at the top and bottom), a blurred backdrop and a wide shadow.
    /// </summary>
    public static class Glass
    {
        public const float Radius = 12;
        /// <summary>Space around the panel in which the shadow fades out.</summary>
        public const int Margin = 44;

        const float Saturation = 1.5f;
        const float LensWidth = 9, LensShift = 9;
        const float ShadowBlur = 13, ShadowDrop = 9;

        /// <param name="window">Window in screen coordinates; the panel is inset by Margin on every side.</param>
        /// <returns>Premultiplied ARGB pixels.</returns>
        public static int[] Render(Rectangle window, Backdrop backdrop, Palette palette, float scale)
        {
            int margin = (int)Math.Round(Margin * scale);
            float halfWidth = window.Width / 2f - margin, halfHeight = window.Height / 2f - margin;
            float radius = Radius * scale, hairline = 0.5f * scale;
            var pixels = new int[window.Width * window.Height];

            for (int row = 0; row < window.Height; row++)
            {
                float y = row + 0.5f - window.Height / 2f;
                for (int column = 0; column < window.Width; column++)
                {
                    float x = column + 0.5f - window.Width / 2f, nx, ny;
                    float distance = Distance(x, y, halfWidth, halfHeight, radius, out nx, out ny);
                    float cover = Clamp(0.5f - distance);

                    float alpha = 0;
                    if (cover < 1)
                    {
                        float ignoredX, ignoredY;
                        float dropped = Distance(x, y - ShadowDrop * scale, halfWidth, halfHeight, radius, out ignoredX, out ignoredY);
                        alpha = palette.Shadow * Falloff(dropped / (ShadowBlur * scale));
                        alpha = Over(palette.Shadow * 0.4f * Falloff(distance / (1.5f * scale)), alpha);
                        alpha = Over(palette.Outline * Clamp(0.5f - (distance - hairline)), alpha);
                    }

                    float red = 0, green = 0, blue = 0;
                    if (cover > 0)
                    {
                        Shade(window.X + column, window.Y + row, -distance / scale, nx, ny, backdrop, palette, scale, out red, out green, out blue);
                        float lightCover = Clamp(-distance + 0.5f) - Clamp(-distance - scale + 0.5f);
                        float light = Highlight(nx, ny) * palette.Highlight * lightCover
                            + Glow(y + halfHeight, scale) * palette.Highlight + Glow(halfHeight - y, scale) * palette.Highlight;
                        light = Math.Min(1, light);
                        red += (255 - red) * light;
                        green += (255 - green) * light;
                        blue += (255 - blue) * light;
                    }

                    alpha = Over(cover, alpha);
                    float grain = Grain(column, row); // without it, the blurred gradient shows banding
                    pixels[row * window.Width + column] = (int)(alpha * 255 + 0.5f) << 24
                        | Level(red, cover, grain) << 16 | Level(green, cover, grain) << 8 | Level(blue, cover, grain);
                }
            }
            return pixels;
        }

        static void Shade(int x, int y, float depth, float nx, float ny, Backdrop backdrop, Palette palette, float scale,
            out float red, out float green, out float blue)
        {
            red = palette.Tint.R;
            green = palette.Tint.G;
            blue = palette.Tint.B;
            if (backdrop == null) return;

            // The thick edge of the glass refracts: it shows what lies beyond it.
            float bend = Math.Max(0, 1 - depth / LensWidth);
            float shift = bend * bend * LensShift * scale, r, g, b;
            backdrop.Sample(x + nx * shift, y + ny * shift, out r, out g, out b);
            float luma = 0.2126f * r + 0.7152f * g + 0.0722f * b;
            float clash = 1 - Math.Abs(luma - palette.Text.R) / 255; // text is either white or black
            float opacity = palette.TintOpacity + palette.TintAdaptation * clash;
            red = Mix(r, luma, palette.Tint.R, opacity);
            green = Mix(g, luma, palette.Tint.G, opacity);
            blue = Mix(b, luma, palette.Tint.B, opacity);
        }

        static float Mix(float value, float luma, float tint, float opacity)
        {
            float vivid = Math.Max(0, Math.Min(255, luma + (value - luma) * Saturation));
            return vivid + (tint - vivid) * opacity;
        }

        /// <summary>Light comes from the top left: the top rim is the brightest, the right one the dimmest.</summary>
        static float Highlight(float nx, float ny)
        {
            return nx * nx * (nx < 0 ? 0.18f : 0.10f) + ny * ny * (ny < 0 ? 0.35f : 0.27f);
        }

        static float Glow(float depth, float scale)
        {
            float t = Math.Max(0, 1 - Math.Max(0, depth) / (7 * scale));
            return 0.07f * t * t;
        }

        /// <summary>Distance to the edge of the rounded rectangle (negative inside) and its direction.</summary>
        static float Distance(float x, float y, float halfWidth, float halfHeight, float radius, out float nx, out float ny)
        {
            float ax = Math.Abs(x) - halfWidth + radius, ay = Math.Abs(y) - halfHeight + radius;
            float sx = x < 0 ? -1 : 1, sy = y < 0 ? -1 : 1;
            if (ax > 0 && ay > 0)
            {
                float length = (float)Math.Sqrt(ax * ax + ay * ay);
                nx = sx * ax / length;
                ny = sy * ay / length;
                return length - radius;
            }
            bool side = ax > ay;
            nx = side ? sx : 0;
            ny = side ? 0 : sy;
            return Math.Max(ax, ay) - radius;
        }

        /// <summary>Edge of a Gaussian-blurred shadow: 1 deep under the panel, 0 far away from it.</summary>
        static float Falloff(float t)
        {
            return 1 / (1 + (float)Math.Exp(1.7 * t)); // nearly identical to the Gaussian integral, but cheap
        }

        static float Over(float top, float under)
        {
            return top + under * (1 - top);
        }

        static float Clamp(float value)
        {
            return value < 0 ? 0 : value > 1 ? 1 : value;
        }

        static int Level(float value, float cover, float grain)
        {
            return cover <= 0 ? 0 : Math.Max(0, Math.Min((int)(cover * 255 + 0.5f), (int)(value * cover + 0.5f + grain)));
        }

        static float Grain(int x, int y)
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ n >> 13) * 1274126177;
            return ((n ^ n >> 16) & 255) / 255f - 0.5f;
        }
    }
}
