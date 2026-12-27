using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>What the desktop looks like: its picture, laid out on the primary screen the way Windows does it.</summary>
    public sealed class DesktopPicture
    {
        public enum Layout
        {
            Center,
            Tile,
            Stretch,
            Fit,
            Fill,
            Span
        }

        static readonly Guid DesktopWallpaper = new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD");

        readonly string path;
        readonly Layout layout;
        readonly Color background;

        public DesktopPicture(string path, Layout layout, Color background)
        {
            this.path = path;
            this.layout = layout;
            this.background = background;
        }

        /// <summary>The picture Windows shows now on the primary screen.</summary>
        public static DesktopPicture Current()
        {
            object service = null;
            try
            {
                service = Activator.CreateInstance(Type.GetTypeFromCLSID(DesktopWallpaper, true));
                var desktop = (IDesktopWallpaper)service;
                uint color = desktop.GetBackgroundColor();
                return new DesktopPicture(PathOnPrimary(desktop), (Layout)desktop.GetPosition(),
                    Color.FromArgb((int)(color & 255), (int)(color >> 8 & 255), (int)(color >> 16 & 255)));
            }
            catch (COMException) { return new DesktopPicture(null, Layout.Fill, SystemColors.Desktop); }
            catch (InvalidCastException) { return new DesktopPicture(null, Layout.Fill, SystemColors.Desktop); }
            finally
            {
                if (service != null) Marshal.ReleaseComObject(service);
            }
        }

        static string PathOnPrimary(IDesktopWallpaper desktop)
        {
            Rectangle primary = Screen.PrimaryScreen.Bounds;
            for (uint i = 0; i < desktop.GetMonitorDevicePathCount(); i++)
            {
                try
                {
                    string monitor = desktop.GetMonitorDevicePathAt(i);
                    if (desktop.GetMonitorRECT(monitor).ToRectangle().Location == primary.Location) return desktop.GetWallpaper(monitor);
                }
                catch (COMException) { } // screens that are not connected are listed too
            }
            return null;
        }

        /// <summary>A part of the desktop. Both rectangles are in screen coordinates.</summary>
        public Bitmap Cut(Rectangle screen, Rectangle area)
        {
            var part = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(part))
            using (Image picture = Load(path) ?? Load(Transcoded))
            {
                g.Clear(background);
                if (picture == null) return part;

                RectangleF place = PlaceOf(layout, picture.Size, screen.Size);
                place.Offset(screen.X - area.X, screen.Y - area.Y);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(picture, place, new RectangleF(PointF.Empty, picture.Size), GraphicsUnit.Pixel);
            }
            return part;
        }

        /// <summary>Where Windows puts a picture on a screen. Tiles count as a centered picture; blurred, nobody can tell.</summary>
        public static RectangleF PlaceOf(Layout layout, Size picture, Size screen)
        {
            float x = screen.Width / (float)picture.Width, y = screen.Height / (float)picture.Height;
            float zoom = layout == Layout.Fit ? Math.Min(x, y) : layout == Layout.Fill || layout == Layout.Span ? Math.Max(x, y) : 1;
            SizeF size = layout == Layout.Stretch ? (SizeF)screen : new SizeF(picture.Width * zoom, picture.Height * zoom);
            return new RectangleF((screen.Width - size.Width) / 2, (screen.Height - size.Height) / 2, size.Width, size.Height);
        }

        /// <summary>The copy Windows itself keeps: a JPEG, whatever the format of the original.</summary>
        static string Transcoded
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper"); }
        }

        static Image Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try { return Image.FromStream(new MemoryStream(File.ReadAllBytes(path)), false, false); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; } // not a picture, or one that GDI+ cannot read
        }

        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor, [MarshalAs(UnmanagedType.LPWStr)] string path);

            [return: MarshalAs(UnmanagedType.LPWStr)]
            string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitor);

            [return: MarshalAs(UnmanagedType.LPWStr)]
            string GetMonitorDevicePathAt(uint index);

            uint GetMonitorDevicePathCount();

            Native.RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitor);

            void SetBackgroundColor(uint color);

            uint GetBackgroundColor();

            void SetPosition(int position);

            int GetPosition();
        }
    }
}
