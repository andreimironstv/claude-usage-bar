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

    /// <summary>Lays out the details card.</summary>
    public sealed class CardRenderer
    {
        readonly CardModel model;
        readonly float scale;
        readonly Canvas canvas; // null when only measuring
        readonly Style style;
        readonly Palette palette;
        readonly Rectangle panel;
        int y;

        CardRenderer(CardModel model, Theme theme, float scale, Canvas canvas, Rectangle panel)
        {
            this.model = model;
            this.scale = scale;
            this.canvas = canvas;
            this.panel = panel;
            style = theme.Style;
            palette = theme.Panel;
            y = panel.Y;
        }

        public static Size Measure(CardModel model, Theme theme, float scale)
        {
            var renderer = new CardRenderer(model, theme, scale, null, new Rectangle(0, 0, Style.Px(theme.Style.CardWidth, scale), 0));
            renderer.Layout();
            return new Size(renderer.panel.Width, renderer.y);
        }

        public static void Paint(Canvas canvas, Rectangle panel, CardModel model, Theme theme, float scale)
        {
            new CardRenderer(model, theme, scale, canvas, panel).Layout();
        }

        void Layout()
        {
            y += Px(style.CardTop);
            if (canvas != null)
            {
                Write(L.T("Claude Usage", "Limite Claude"), style.CardRow, style.CardText, style.Heading, palette.Text, TextAlign.Left);
                Write(model.Status, style.CardRow, style.DetailText, style.Plain, palette.SecondaryText, TextAlign.Right);
            }
            y += Px(style.CardRow);

            foreach (CardSection section in model.Sections)
            {
                Divide();
                if (canvas != null)
                {
                    Write(section.Name, style.CardRow, style.CardText, style.Plain, palette.Text, TextAlign.Left);
                    Write(section.Used, style.CardRow, style.CardText, style.Plain, palette.Text, TextAlign.Right);
                }
                y += Px(style.CardRow);

                if (canvas != null)
                    BarRenderer.PaintRow(canvas, new RectangleF(panel.X + Side, y + Px(style.BarTop), panel.Width - 2 * Side, Px(style.BarHeight)), section.Bar, style, palette, scale);
                y += Px(style.BarBand);

                Detail(L.T("Time Elapsed", "Timp scurs"), section.Elapsed);
                Detail(L.T("On Pace", "În ritm"), section.OnPace);
                Detail(L.T("Budget", "Buget"), section.Budget);
                Detail(L.T("Resets", "Se resetează"), section.Reset);
            }

            if (!string.IsNullOrEmpty(model.Message))
            {
                Divide();
                foreach (string line in style.Font.Wrap(model.Message, style.DetailText, style.Plain, scale, panel.Width - 2 * Side))
                {
                    if (canvas != null) Write(line, style.DetailRow, style.DetailText, style.Plain, palette.Text, TextAlign.Left);
                    y += Px(style.DetailRow);
                }
            }
            y += Px(style.CardBottom);
        }

        void Detail(string label, string value)
        {
            if (value.Length == 0) return;
            if (canvas != null)
            {
                Write(label, style.DetailRow, style.DetailText, style.Plain, palette.SecondaryText, TextAlign.Left);
                Write(value, style.DetailRow, style.DetailText, style.Plain, palette.SecondaryText, TextAlign.Right);
            }
            y += Px(style.DetailRow);
        }

        void Divide()
        {
            int line = Px(1);
            if (canvas != null) canvas.Fill(palette.Separator, new Rectangle(panel.X + Side, y + (Px(style.CardSeparator) - line) / 2, panel.Width - 2 * Side, line));
            y += Px(style.CardSeparator);
        }

        void Write(string text, int height, float points, Weight weight, Color color, TextAlign align)
        {
            style.Font.Draw(canvas, text, new RectangleF(panel.X + Side, y, panel.Width - 2 * Side, Px(height)), points, weight, color, scale, align);
        }

        int Side
        {
            get { return Px(style.CardSide); }
        }

        int Px(float points)
        {
            return Style.Px(points, scale);
        }
    }
}
