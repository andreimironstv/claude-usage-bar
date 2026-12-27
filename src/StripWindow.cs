using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Borderless window made of the same material as the taskbar, which never takes the focus.
    /// The content is drawn with transparency and Windows puts the acrylic backdrop underneath.
    /// </summary>
    abstract class StripWindow : Form
    {
        Canvas canvas;

        protected StripWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        }

        protected Theme Theme { get; private set; }

        protected abstract void Render(Canvas canvas);

        protected float ScaleFactor
        {
            get { return Native.GetDpiForWindow(Handle) / 96f; }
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
                return p;
            }
        }

        protected void ApplyTheme(Theme theme)
        {
            Theme = theme;
            Native.SetMaterial(Handle, theme.Transparency, theme.StripTint);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null || Width <= 0 || Height <= 0) return;
            if (canvas == null || canvas.Size != Size)
            {
                if (canvas != null) canvas.Dispose();
                canvas = new Canvas(Size);
            }

            canvas.Graphics.Clear(Theme.Transparency ? Color.Transparent : Theme.StripTint);
            Render(canvas);
            IntPtr target = e.Graphics.GetHdc();
            try { canvas.CopyTo(target); }
            finally { e.Graphics.ReleaseHdc(target); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && canvas != null) canvas.Dispose();
            base.Dispose(disposing);
        }
    }
}
