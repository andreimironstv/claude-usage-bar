using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Panel above the bar. Windows 10 cannot round the corners of a translucent window, so the panel draws its own
    /// background, corners and shadow with per-pixel transparency. The same code runs in every style.
    /// </summary>
    abstract class GlassPanel : Form
    {
        const int OpenMs = 130, CloseMs = 170;

        readonly Timer animation = new Timer { Interval = 10 };
        readonly Stopwatch clock = new Stopwatch();
        Rectangle window;
        Backdrop backdrop;
        int[] pixels; // the panel without its content
        Canvas canvas;
        float opacity, startOpacity;
        bool closing;

        protected GlassPanel()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            animation.Tick += delegate { Animate(); };
        }

        public Theme Theme { get; set; }

        public bool IsOpen
        {
            get { return Visible && !closing; }
        }

        protected float Zoom { get; private set; }

        /// <summary>The panel in window coordinates, without the margin kept for the shadow.</summary>
        protected Rectangle Panel
        {
            get { return Rectangle.Inflate(new Rectangle(Point.Empty, window.Size), -Margin, -Margin); }
        }

        /// <summary>How far the panel rises while it opens, in points.</summary>
        protected virtual int Rise
        {
            get { return 0; }
        }

        protected abstract Surface Surface { get; }

        protected abstract void Render(Canvas canvas, Rectangle panel);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST;
                return p;
            }
        }

        new int Margin
        {
            get { return Style.Px(Glass.Margin, Zoom); }
        }

        protected void Open(Rectangle panel, float scale)
        {
            Zoom = scale;
            HideNow();
            Place(panel);
            backdrop = Theme.Transparency && !Surface.IsSolid ? Backdrop.Capture(window, scale, Glass.Blur) : null;
            pixels = Glass.Render(window, backdrop, Surface, scale);

            closing = false;
            opacity = 0;
            Bounds = window;
            Repaint();
            Show();
            StartAnimation();
        }

        /// <summary>Changes the size of an open panel; the backdrop stays the one captured on opening.</summary>
        protected void Reshape(Rectangle panel)
        {
            Place(panel);
            pixels = Glass.Render(window, backdrop, Surface, Zoom);
            Repaint();
        }

        void Place(Rectangle panel)
        {
            window = Rectangle.Inflate(panel, Margin, Margin);
            if (canvas != null && canvas.Size == window.Size) return;
            if (canvas != null) canvas.Dispose();
            canvas = new Canvas(window.Size);
        }

        protected void Repaint()
        {
            if (pixels == null) return;
            canvas.Load(pixels);
            Render(canvas, Panel);
            Present();
        }

        void Present()
        {
            canvas.Flush();
            int rise = closing ? 0 : (int)Math.Round(Rise * Zoom * (1 - opacity));
            Native.PresentLayered(Handle, canvas.Context, new Point(window.X, window.Y + rise), window.Size, (byte)Math.Round(255 * opacity));
        }

        public virtual void Dismiss()
        {
            if (!IsOpen) return;
            closing = true;
            StartAnimation();
        }

        /// <summary>Disappears at once and waits for the screen to update, so the panel never ends up in its own backdrop.</summary>
        public void HideNow()
        {
            animation.Stop();
            if (!Visible) return;
            Hide();
            Native.WaitForScreen();
        }

        void StartAnimation()
        {
            startOpacity = opacity;
            clock.Restart();
            animation.Start();
            Animate();
        }

        void Animate()
        {
            double t = SystemInformation.UIEffectsEnabled ? Math.Min(1, clock.ElapsedMilliseconds / (double)(closing ? CloseMs : OpenMs)) : 1;
            double eased = 1 - Math.Pow(1 - t, 3);
            opacity = (float)(startOpacity + ((closing ? 0 : 1) - startOpacity) * eased);
            Present();
            if (t < 1) return;
            animation.Stop();
            if (closing) Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animation.Dispose();
                if (canvas != null) canvas.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
