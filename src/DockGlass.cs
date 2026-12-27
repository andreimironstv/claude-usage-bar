using System;
using System.Drawing;

namespace ClaudeUsageBar
{
    /// <summary>
    /// The glass of the Metamorf dock, with the same numbers, so that the two plates look cut from one piece. Only the desktop
    /// is ever behind them, because windows leave their place free: the glass is computed once, from the desktop picture.
    /// </summary>
    public static class DockGlass
    {
        /// <summary>How much of the desktop around the window is needed for the blur, in points.</summary>
        public const int Surroundings = 54;

        const float SoftBlur = 17, ClearBlur = 3;
        const float Bevel = 13, Bend = 26;
        const float Saturation = 1.55f;
        const float MinimumBrightness = 0.66f, MinimumLift = 0.44f;

        /// <param name="window">Window in screen coordinates.</param>
        /// <param name="plate">The plate inside the window; its ends are round.</param>
        /// <param name="desktop">The desktop around the window, starting at the given origin.</param>
        /// <returns>Premultiplied ARGB pixels: the plate and its shadow.</returns>
        public static int[] Render(Rectangle window, Rectangle plate, Bitmap desktop, Point origin, float scale)
        {
            var soft = new Backdrop(desktop, origin, scale, SoftBlur);
            var clear = new Backdrop(desktop, origin, scale, ClearBlur);
            float lift = Lift(soft, window);
            float halfWidth = plate.Width / 2f, halfHeight = plate.Height / 2f;
            float centerX = plate.X + halfWidth, centerY = plate.Y + halfHeight;
            var pixels = new int[window.Width * window.Height];

            for (int row = 0; row < window.Height; row++)
            {
                float y = row + 0.5f - centerY;
                // The dock begins where the window ends, so the shadow has to fade out by then.
                float fade = Math.Min(1, (window.Height - row - 0.5f) / Math.Max(1, window.Height - plate.Bottom));
                for (int column = 0; column < window.Width; column++)
                {
                    float x = column + 0.5f - centerX, nx, ny;
                    float distance = Glass.Distance(x, y, halfWidth, halfHeight, halfHeight, out nx, out ny);
                    float cover = Math.Max(0, Math.Min(1, 0.5f - distance));
                    float shadow = cover < 1 ? Shadow(x, y, halfWidth, halfHeight, scale) * fade : 0;
                    float red = 0, green = 0, blue = 0;
                    if (cover > 0)
                        Shade(window.X + column, window.Y + row, (row + 0.5f - plate.Y) / plate.Height, distance / scale, nx, ny, soft, clear, lift, scale,
                            out red, out green, out blue);

                    pixels[row * window.Width + column] = Level(255 * (cover + (1 - cover) * shadow)) << 24
                        | Level(red * cover) << 16 | Level(green * cover) << 8 | Level(blue * cover);
                }
            }
            return pixels;
        }

        static void Shade(int x, int y, float down, float distance, float nx, float ny, Backdrop soft, Backdrop clear, float lift, float scale,
            out float red, out float green, out float blue)
        {
            // Near its edge the plate bends the light and is less frosted.
            float depth = Math.Max(0, 1 + Math.Min(0, distance) / Bevel);
            float bend = (float)Math.Pow(depth, 2.4) * Bend * scale, rim = depth * depth * 0.55f;
            float r, g, b, r2, g2, b2;
            soft.Sample(x - nx * bend, y - ny * bend, out r, out g, out b);
            clear.Sample(x - nx * bend, y - ny * bend, out r2, out g2, out b2);
            r += (r2 - r) * rim;
            g += (g2 - g) * rim;
            b += (b2 - b) * rim;

            // Light falls from above: the top is brighter, and the rim shines where it faces up or down.
            float line = Math.Max(0, 1 - Math.Abs(distance + 0.9f)) * (0.34f + 0.56f * Math.Abs(ny) - (ny > 0 ? 0.16f : 0));
            float glow = depth * depth * depth * (ny < 0 ? 0.16f : 0.10f);
            float dark = (1 - (lift + 0.10f * (1 - down) - 0.03f)) * (1 - line) * (1 - glow);
            float gray = 0.299f * r + 0.587f * g + 0.114f * b;
            red = Lighten(gray + (r - gray) * Saturation, dark);
            green = Lighten(gray + (g - gray) * Saturation, dark);
            blue = Lighten(gray + (b - gray) * Saturation, dark);
        }

        static float Lighten(float value, float dark)
        {
            return 255 - (255 - Math.Max(0, Math.Min(255, value))) * dark;
        }

        static float Shadow(float x, float y, float halfWidth, float halfHeight, float scale)
        {
            float wide = Falloff(x, y - 2.2f * scale, halfWidth, halfHeight, 3.4f * scale);
            float close = Falloff(x, y - 0.3f * scale, halfWidth, halfHeight, 0.8f * scale);
            return 1 - (1 - 0.20f * wide) * (1 - 0.20f * close);
        }

        static float Falloff(float x, float y, float halfWidth, float halfHeight, float sigma)
        {
            float nx, ny;
            return Glass.Falloff(Glass.Distance(x, y, halfWidth, halfHeight, halfHeight, out nx, out ny) / sigma);
        }

        /// <summary>How much white the plate needs to stay light, whatever the desktop picture.</summary>
        static float Lift(Backdrop soft, Rectangle window)
        {
            float sum = 0;
            int count = 0;
            for (int y = window.Y; y < window.Bottom; y += 4)
                for (int x = window.X; x < window.Right; x += 8, count++)
                {
                    float r, g, b;
                    soft.Sample(x, y, out r, out g, out b);
                    sum += 0.299f * r + 0.587f * g + 0.114f * b;
                }
            float brightness = sum / Math.Max(1, count) / 255;
            return Math.Max(MinimumLift, (MinimumBrightness - brightness) / Math.Max(0.01f, 1 - brightness));
        }

        static int Level(float value)
        {
            return (int)(value + 0.5f);
        }
    }
}
