using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Drawing surface whose alpha channel reaches the screen intact (WinForms double buffering drops it).
    /// </summary>
    public sealed class Canvas : IDisposable
    {
        const uint SRCCOPY = 0x00CC0020;

        public readonly Size Size;
        public readonly Bitmap Image;
        public readonly Graphics Graphics;
        public readonly IntPtr Context;
        readonly IntPtr bits;
        readonly IntPtr section;
        readonly IntPtr previous;

        public Canvas(Size size)
        {
            Size = size;
            var info = new BITMAPINFOHEADER
            {
                biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER)),
                biWidth = size.Width,
                biHeight = -size.Height, // negative: the first row is the top one
                biPlanes = 1,
                biBitCount = 32
            };
            Context = CreateCompatibleDC(IntPtr.Zero);
            section = CreateDIBSection(Context, ref info, 0, out bits, IntPtr.Zero, 0);
            if (section == IntPtr.Zero) throw new OutOfMemoryException("CreateDIBSection");
            previous = SelectObject(Context, section);
            Image = new Bitmap(size.Width, size.Height, size.Width * 4, PixelFormat.Format32bppPArgb, bits);
            Graphics = Graphics.FromImage(Image);
            Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Graphics.PixelOffsetMode = PixelOffsetMode.Half;
        }

        /// <summary>Replaces the whole content with premultiplied ARGB pixels.</summary>
        public void Load(int[] pixels)
        {
            Graphics.Flush(FlushIntention.Sync);
            Marshal.Copy(pixels, 0, bits, Size.Width * Size.Height);
        }

        public void Fill(Color color, RectangleF r)
        {
            using (var brush = new SolidBrush(color)) Graphics.FillRectangle(brush, r);
        }

        public void FillRounded(Color color, RectangleF r, float radius)
        {
            float d = Math.Min(2 * radius, Math.Min(r.Width, r.Height));
            using (var brush = new SolidBrush(color))
            using (var path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                Graphics.FillPath(brush, path);
            }
        }

        public void CopyTo(IntPtr target)
        {
            Flush();
            BitBlt(target, 0, 0, Size.Width, Size.Height, Context, 0, 0, SRCCOPY);
        }

        public void Flush()
        {
            Graphics.Flush(FlushIntention.Sync);
        }

        public void Dispose()
        {
            Graphics.Dispose();
            Image.Dispose();
            SelectObject(Context, previous);
            DeleteObject(section);
            DeleteDC(Context);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER info, uint usage, out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr hdc, IntPtr item);

        [DllImport("gdi32.dll")]
        static extern int DeleteObject(IntPtr item);

        [DllImport("gdi32.dll")]
        static extern int DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        static extern int BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, uint operation);
    }
}
