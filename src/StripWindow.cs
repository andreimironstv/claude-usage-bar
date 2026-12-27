using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Borderless window that belongs to the taskbar and never takes the focus. Above the Windows taskbar it is made of the
    /// same acrylic, which Windows puts underneath the content. Above the Metamorf dock it is a floating plate of the same
    /// glass, which the window draws itself, with per-pixel transparency.
    /// </summary>
    abstract class StripWindow : Form
    {
        // Windows announces a new desktop picture a moment before it is there.
        readonly Timer pictureDelay = new Timer { Interval = 700 };
        Canvas canvas;
        int[] glass; // the empty plate; null when it has to be drawn again
        Rectangle glassPlace;

        protected StripWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
            pictureDelay.Tick += delegate
            {
                pictureDelay.Stop();
                glass = null;
                Redraw();
            };
        }

        protected Theme Theme { get; private set; }

        protected abstract void Render(Canvas canvas);

        protected bool IsFloating
        {
            get { return Theme != null && Theme.Layout.IsFloating; }
        }

        protected float ScaleFactor
        {
            get { return Native.GetDpiForWindow(Handle) / 96f; }
        }

        /// <summary>The visible part of the window, in screen coordinates.</summary>
        protected Rectangle Plate
        {
            get
            {
                Rectangle plate = Theme.Layout.PlateOf(Size, ScaleFactor);
                plate.Offset(Location);
                return plate;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                if (IsFloating) p.ExStyle |= Native.WS_EX_LAYERED;
                return p;
            }
        }

        protected void ApplyTheme(Theme theme)
        {
            Theme = theme;
            glass = null;
            Native.SetLayered(Handle, IsFloating);
            Native.SetMaterial(Handle, theme.Transparency && !IsFloating, theme.StripTint);
            Redraw();
        }

        protected void Redraw()
        {
            if (IsFloating) PresentGlass();
            else Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null || IsFloating || Width <= 0 || Height <= 0) return;
            FitCanvas();
            canvas.Graphics.Clear(Theme.Transparency ? Color.Transparent : Theme.StripTint);
            Render(canvas);
            IntPtr target = e.Graphics.GetHdc();
            try { canvas.CopyTo(target); }
            finally { e.Graphics.ReleaseHdc(target); }
        }

        void PresentGlass()
        {
            float scale = ScaleFactor;
            if (Width <= 0 || Height != Theme.Layout.HeightFor(scale)) return; // about to be resized
            if (glass == null || glassPlace != Bounds)
            {
                glass = DrawGlass(scale);
                glassPlace = Bounds;
                if (glass == null) return;
            }
            FitCanvas();
            canvas.Load(glass);
            Render(canvas);
            canvas.Flush();
            Native.PresentLayered(Handle, canvas.Context, Location, Size, 255);
        }

        /// <returns>null while the window is off the screen, which can happen for a moment when screens change.</returns>
        int[] DrawGlass(float scale)
        {
            Rectangle screen = Screen.FromRectangle(Bounds).Bounds, area = Bounds;
            if (!screen.IntersectsWith(area)) return null;
            int around = Style.Px(DockGlass.Surroundings, scale);
            area.Inflate(around, around);
            area.Intersect(screen);
            using (Bitmap desktop = DesktopPicture.Current().Cut(screen, area))
                return DockGlass.Render(Bounds, Theme.Layout.PlateOf(Size, scale), desktop, area.Location, scale);
        }

        void FitCanvas()
        {
            if (canvas != null && canvas.Size == Size) return;
            if (canvas != null) canvas.Dispose();
            canvas = new Canvas(Size);
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (IsFloating) PresentGlass();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (IsFloating) PresentGlass();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != Native.WM_SETTINGCHANGE || (int)(long)m.WParam != Native.SPI_SETDESKWALLPAPER || !IsFloating) return;
            pictureDelay.Stop();
            pictureDelay.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pictureDelay.Dispose();
                if (canvas != null) canvas.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
