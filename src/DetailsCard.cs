using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>Card with the exact numbers, shown above the bar while the mouse is over it.</summary>
    sealed class DetailsCard : GlassPanel
    {
        public const int Gap = 8;

        readonly Form bar;
        CardModel model = new CardModel();
        Rectangle place;

        public DetailsCard(Form bar)
        {
            this.bar = bar;
            Text = "Claude Usage Details";
        }

        protected override int Rise
        {
            get { return 6; }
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
                p.ExStyle |= Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT; // the mouse goes through the card
                return p;
            }
        }

        public void SetModel(CardModel value)
        {
            model = value;
            if (!IsOpen) return;
            Size size = CardRenderer.Measure(model, Zoom);
            if (size == place.Size) Repaint();
            else
            {
                place = new Rectangle(place.X, place.Bottom - size.Height, size.Width, size.Height);
                Reshape(place);
            }
        }

        public void ShowAbove(int mouseX, float scale)
        {
            if (IsOpen) return;
            Size size = CardRenderer.Measure(model, scale);
            int gap = MenuMetrics.Px(Gap, scale);
            int x = Math.Max(bar.Left + gap, Math.Min(bar.Right - gap - size.Width, mouseX - size.Width / 2));
            place = new Rectangle(new Point(x, bar.Top - gap - size.Height), size);
            Open(place, scale);
        }

        protected override void Render(Canvas canvas, Rectangle panel)
        {
            CardRenderer.Paint(canvas, panel, model, Theme.Panel, Zoom);
        }
    }
}
