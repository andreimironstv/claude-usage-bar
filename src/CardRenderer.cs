using System;
using System.Collections.Generic;
using System.Drawing;

namespace ClaudeUsageBar
{
    public sealed class CardSection
    {
        public string Name;
        public string Used;
        public string Elapsed;
        public string OnPace;
        public string Budget;
        public string Reset;
        public BarRow Bar;
    }

    /// <summary>What the details card shows.</summary>
    public sealed class CardModel
    {
        /// <summary>Empty while the numbers are fresh.</summary>
        public string Status = "";
        public string Message;
        public readonly List<CardSection> Sections = new List<CardSection>();

        public static CardSection Section(Limit limit, UsageWindow window, bool stale, DateTime now)
        {
            double? elapsed = Pace.Elapsed(window, limit, now);
            // Nothing left to plan once the limit is used up or the time window is over.
            bool plan = elapsed < 100 && window.Percent < 100;
            return new CardSection
            {
                Name = BarText.NameOf(limit),
                Used = BarText.Percent(window.Percent),
                Elapsed = elapsed == null ? "" : BarText.Elapsed(window.Percent, elapsed.Value),
                OnPace = plan ? BarText.OnPace(window.Percent, elapsed.Value, limit) : "",
                Budget = plan ? BarText.Budget(window.Percent, Pace.Until(window.ResetsAt.Value, now), limit) : "",
                Reset = BarText.Reset(window, now),
                Bar = new BarRow { Limit = limit, Percent = window.Percent, Pace = elapsed, Stale = stale }
            };
        }
    }

    /// <summary>Metrics of a macOS 27 menu, in points, measured on a real 2x screenshot.</summary>
    public static class MenuMetrics
    {
        public const float Text = 13;
        public const float SmallText = 11;
        public const int Edge = 5;
        public const int Side = 16;
        public const int Row = 24;
        public const int Separator = 11;

        public static int Px(float points, float scale)
        {
            return (int)Math.Round(points * scale);
        }

        public static void PaintSeparator(Canvas canvas, Rectangle panel, int y, Palette palette, float scale)
        {
            int side = Px(Side, scale), line = Px(1, scale);
            canvas.Fill(palette.Separator, new Rectangle(panel.X + side, y + (Px(Separator, scale) - line) / 2, panel.Width - 2 * side, line));
        }
    }

    /// <summary>Lays out the details card on the grid of a macOS menu.</summary>
    public sealed class CardRenderer
    {
        const int Width = 290;
        const int BarBand = 10;
        const int BarHeight = 6;
        const int SmallRow = 17;

        readonly CardModel model;
        readonly float scale;
        readonly Canvas canvas; // null when only measuring
        readonly Palette palette;
        readonly Rectangle panel;
        int y;

        CardRenderer(CardModel model, float scale, Canvas canvas, Rectangle panel, Palette palette)
        {
            this.model = model;
            this.scale = scale;
            this.canvas = canvas;
            this.panel = panel;
            this.palette = palette;
            y = panel.Y;
        }

        public static Size Measure(CardModel model, float scale)
        {
            var renderer = new CardRenderer(model, scale, null, new Rectangle(0, 0, MenuMetrics.Px(Width, scale), 0), null);
            renderer.Layout();
            return new Size(renderer.panel.Width, renderer.y);
        }

        public static void Paint(Canvas canvas, Rectangle panel, CardModel model, Palette palette, float scale)
        {
            new CardRenderer(model, scale, canvas, panel, palette).Layout();
        }

        void Layout()
        {
            y += Px(MenuMetrics.Edge);
            if (canvas != null)
            {
                Write(L.T("Claude Usage", "Limite Claude"), MenuMetrics.Row, MenuMetrics.Text, Weight.SemiBold, palette.Text, TextAlign.Left);
                Write(model.Status, MenuMetrics.Row, MenuMetrics.SmallText, Weight.Medium, palette.SecondaryText, TextAlign.Right);
            }
            y += Px(MenuMetrics.Row);

            foreach (CardSection section in model.Sections)
            {
                Divide();
                if (canvas != null)
                {
                    Write(section.Name, MenuMetrics.Row, MenuMetrics.Text, Weight.Medium, palette.Text, TextAlign.Left);
                    Write(section.Used, MenuMetrics.Row, MenuMetrics.Text, Weight.Medium, palette.Text, TextAlign.Right);
                }
                y += Px(MenuMetrics.Row);

                if (canvas != null)
                    BarRenderer.PaintCapsule(canvas, new RectangleF(panel.X + Side, y + Px(1), panel.Width - 2 * Side, Px(BarHeight)), section.Bar, palette, scale);
                y += Px(BarBand);

                Detail(L.T("Time Elapsed", "Timp scurs"), section.Elapsed);
                Detail(L.T("On Pace", "În ritm"), section.OnPace);
                Detail(L.T("Budget", "Buget"), section.Budget);
                Detail(L.T("Resets", "Se resetează"), section.Reset);
            }

            if (!string.IsNullOrEmpty(model.Message))
            {
                Divide();
                foreach (string line in Typeface.Wrap(model.Message, MenuMetrics.SmallText, Weight.Medium, scale, panel.Width - 2 * Side))
                {
                    if (canvas != null) Write(line, SmallRow, MenuMetrics.SmallText, Weight.Medium, palette.Text, TextAlign.Left);
                    y += Px(SmallRow);
                }
            }
            y += Px(MenuMetrics.Edge + 3);
        }

        void Detail(string label, string value)
        {
            if (value.Length == 0) return;
            if (canvas != null)
            {
                Write(label, SmallRow, MenuMetrics.SmallText, Weight.Medium, palette.SecondaryText, TextAlign.Left);
                Write(value, SmallRow, MenuMetrics.SmallText, Weight.Medium, palette.SecondaryText, TextAlign.Right);
            }
            y += Px(SmallRow);
        }

        void Divide()
        {
            if (canvas != null) MenuMetrics.PaintSeparator(canvas, panel, y, palette, scale);
            y += Px(MenuMetrics.Separator);
        }

        void Write(string text, int height, float points, Weight weight, Color color, TextAlign align)
        {
            Typeface.Draw(canvas, text, new RectangleF(panel.X + Side, y, panel.Width - 2 * Side, Px(height)), points, weight, color, scale, align);
        }

        int Side
        {
            get { return Px(MenuMetrics.Side); }
        }

        int Px(float points)
        {
            return MenuMetrics.Px(points, scale);
        }
    }
}
