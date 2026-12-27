using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace ClaudeUsageBar
{
    static class Tests
    {
        static int failed;
        static readonly DateTime Now = new DateTime(2026, 12, 27, 13, 55, 0);

        const string Sample =
            "You are currently using your subscription to power your Claude Code usage\r\n\r\n" +
            "Current session: 4% used · 1h 25m of 5h · resets Dec 27, 5:30pm (America/New_York)\r\n" +
            "Current week (all models): 29% used · day 2 of 7 · resets Jan 2, 2027, 8am (America/New_York)\r\n" +
            "Current week (Fable): 50% used · resets Jan 2, 2027, 8am (America/New_York)\r\n\r\n" +
            "What's contributing to your usage?\r\n  58%  See what fills your context · run /context\r\n";

        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            ParsesRealOutput();
            ParsesDates();
            InterpretsCliAnswer();
            WritesTexts();
            FitsCard();
            MeasuresPace();
            PlansUsage();
            FitsWindows();
            if (args.Length == 1) RenderSamples(args[0]);
            Console.WriteLine(failed == 0 ? "All tests passed." : failed + " tests failed.");
            return failed == 0 ? 0 : 1;
        }

        static void ParsesRealOutput()
        {
            UsageSnapshot s = UsageParser.Parse(Sample, Now);
            Equal("session %", 4.0, s.Session.Percent);
            Equal("session reset", new DateTime(2026, 12, 27, 17, 30, 0), s.Session.ResetsAt);
            Equal("week %, not the per-model limit", 29.0, s.Week.Percent);
            Equal("week reset", new DateTime(2027, 1, 2, 8, 0, 0), s.Week.ResetsAt);

            s = UsageParser.Parse("Current session: 0% used\nCurrent week (all models): 12.5% used", Now);
            Equal("no reset time", null, s.Session.ResetsAt);
            Equal("decimals", 12.5, s.Week.Percent);

            Equal("session only", null, UsageParser.Parse("Current session: 4% used", Now));
            Equal("unrelated text", null, UsageParser.Parse("Not logged in · Please run /login", Now));
            Equal("null", null, UsageParser.Parse(null, Now));
        }

        static void ParsesDates()
        {
            Equal("time only, today", new DateTime(2026, 12, 27, 17, 30, 0), UsageParser.ParseWhen("5:30pm", Now));
            Equal("time only, tomorrow", new DateTime(2026, 12, 28, 3, 0, 0), UsageParser.ParseWhen("3am", Now));
            Equal("midnight", new DateTime(2026, 12, 28, 0, 0, 0), UsageParser.ParseWhen("Dec 28, 12am", Now));
            Equal("noon", new DateTime(2026, 12, 28, 12, 15, 0), UsageParser.ParseWhen("Dec 28, 12:15pm", Now));
            Equal("new year without a year", new DateTime(2027, 1, 1, 4, 0, 0), UsageParser.ParseWhen("Jan 1, 4am", Now));
            Equal("with at", new DateTime(2026, 12, 29, 9, 0, 0), UsageParser.ParseWhen("Dec 29 at 9am", Now));
            Equal("impossible day", null, UsageParser.ParseWhen("Feb 30, 9am", Now));
            Equal("impossible hour", null, UsageParser.ParseWhen("13pm", Now));
            Equal("text", null, UsageParser.ParseWhen("soon", Now));
        }

        static void InterpretsCliAnswer()
        {
            string body = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Sample);
            ReadResult ok = UsageReader.Interpret("{\"num_turns\":0,\"total_cost_usd\":0,\"result\":" + body + "}", "", Now);
            Equal("good answer", 29.0, ok.Snapshot.Week.Percent);

            ReadResult paid = UsageReader.Interpret("{\"num_turns\":1,\"total_cost_usd\":0.14,\"result\":" + body + "}", "", Now);
            Equal("command used tokens: stop", true, paid.MustStop);
            Equal("command used tokens: no data", null, paid.Snapshot);

            ReadResult login = UsageReader.Interpret("{\"num_turns\":0,\"result\":\"Not logged in\"}", "", Now);
            Equal("signed out: keep going", false, login.MustStop);
            Equal("signed out: message", true, login.Error.Contains("Not logged in"));

            Equal("empty output", true, UsageReader.Interpret("", "boom", Now).Error.Contains("boom"));
            Equal("not JSON", true, UsageReader.Interpret("fatal error", "", Now).Error != null);
        }

        static void WritesTexts()
        {
            var twelve = System.Globalization.CultureInfo.GetCultureInfo("en-US").DateTimeFormat;
            var twentyFour = System.Globalization.CultureInfo.GetCultureInfo("ro-RO").DateTimeFormat;
            UsageSnapshot s = UsageParser.Parse(Sample, Now);

            L.Romanian = false;
            BarText.Clock = twelve;
            Equal("en hours and minutes", "3 hr 35 min", BarText.Remaining(new TimeSpan(3, 35, 0)));
            Equal("en whole hours", "3 hr", BarText.Remaining(new TimeSpan(3, 0, 0)));
            Equal("en one day", "1 day 2 hr", BarText.Remaining(new TimeSpan(1, 2, 0, 0)));
            Equal("en under a minute", "1 min", BarText.Remaining(TimeSpan.FromSeconds(20)));
            Equal("en rounds up to an hour", "1 hr", BarText.Remaining(new TimeSpan(0, 59, 30)));
            Equal("en tomorrow", "Tomorrow 8:00 AM", BarText.Moment(new DateTime(2026, 12, 28, 8, 0, 0), Now));
            Equal("en session", "5-Hour Limit: 4%, time elapsed 28%, under pace, on pace if you use 24% more, budget 27% per hour, resets 5:30 PM, in 3 hr 35 min", Session(s));
            Equal("en week", "Weekly Limit: 29%, time elapsed 18%, over pace, on pace in 15 hr 27 min, if you pause, budget 12% per day, resets Sat 8:00 AM, in 5 days 18 hr", Week(s));
            Equal("on pace", "31%, on pace", BarText.Elapsed(30, 31));

            L.Romanian = true;
            BarText.Clock = twentyFour;
            Equal("ro session", "Limita de 5 ore: 4%, timp scurs 28%, sub ritm, în ritm dacă mai folosești 24%, buget 27% pe oră, se resetează 17:30, peste 3 h 35 min", Session(s));
            Equal("ro week", "Limita săptămânală: 29%, timp scurs 18%, peste ritm, în ritm peste 15 h 27 min, dacă faci pauză, buget 12% pe zi, se resetează sâm. 08:00, peste 5 zile 18 h", Week(s));
            s.Session.ResetsAt = null;
            Equal("no reset time", "Limita de 5 ore: 4%", Session(s));

            L.Romanian = false;
            BarText.Clock = twelve;
            Palette p = Palette.Dark;
            Equal("normal color", p.Session, p.ColorFor(79.9, p.Session));
            Equal("warning color", p.Warning, p.ColorFor(80, p.Session));
            Equal("critical color", p.Critical, p.ColorFor(95, p.Session));
        }

        /// <summary>Labels and values share a row: even the longest ones must not touch.</summary>
        static void FitsCard()
        {
            foreach (bool romanian in new[] { false, true })
            {
                L.Romanian = romanian;
                BarText.Clock = System.Globalization.CultureInfo.GetCultureInfo(romanian ? "ro-RO" : "en-US").DateTimeFormat;
                var tomorrow = new UsageWindow { Percent = 99.5, ResetsAt = Now.Date.AddDays(1).AddHours(12).AddMinutes(58) };
                var week = new UsageWindow { Percent = 99.5, ResetsAt = Now.Date.AddDays(3).AddHours(11).AddMinutes(58) };
                foreach (UsageWindow window in new[] { tomorrow, week })
                {
                    CardSection s = CardModel.Section(Limit.Week, window, false, Now);
                    FitsRow(L.T("Time Elapsed", "Timp scurs"), s.Elapsed);
                    FitsRow(L.T("Resets", "Se resetează"), s.Reset);
                }
                FitsRow(L.T("On Pace", "În ritm"), BarText.OnPace(99.5, 0, Limit.Week));
                FitsRow(L.T("On Pace", "În ritm"), BarText.OnPace(0.5, 99, Limit.Week));
                FitsRow(L.T("Budget", "Buget"), BarText.Budget(0.5, TimeSpan.FromHours(20), Limit.Week));
            }
            L.Romanian = false;
            BarText.Clock = System.Globalization.CultureInfo.GetCultureInfo("en-US").DateTimeFormat;

            List<string> lines = Typeface.Wrap("Claude Code did not respond within 30 seconds.", 11, Weight.Regular, 1, 120);
            Equal("long text wraps", true, lines.Count > 1 && lines.TrueForAll(l => Typeface.Measure(l, 11, Weight.Regular, 1) <= 120));
            Equal("kerning", true, Typeface.Measure("We", 13, Weight.Regular, 1) < Typeface.Measure("W", 13, Weight.Regular, 1) + Typeface.Measure("e", 13, Weight.Regular, 1));
        }

        static void FitsRow(string label, string value)
        {
            float width = Typeface.Measure(label, MenuMetrics.SmallText, Weight.Medium, 1) + Typeface.Measure(value, MenuMetrics.SmallText, Weight.Medium, 1);
            Equal("fits: " + label + " " + value, true, width + 12 <= CardRenderer.Measure(new CardModel(), 1).Width - 2 * MenuMetrics.Side);
        }

        static string Session(UsageSnapshot s)
        {
            return BarText.Summary(CardModel.Section(Limit.Session, s.Session, false, Now));
        }

        static string Week(UsageSnapshot s)
        {
            return BarText.Summary(CardModel.Section(Limit.Week, s.Week, false, Now));
        }

        static void MeasuresPace()
        {
            // 1 hr 30 min of a 5 hr window is 30%.
            Equal("pace 1h30 of 5h", 30.0, Math.Round(PaceAt(TimeSpan.FromMinutes(210)), 6));
            Equal("pace at the start", 0.0, PaceAt(TimeSpan.FromHours(5)));
            Equal("pace at the end", 100.0, PaceAt(TimeSpan.Zero));
            Equal("pace after the reset", 100.0, PaceAt(TimeSpan.FromMinutes(-10)));
            Equal("pace without a reset", null, Pace.Elapsed(new UsageWindow { Percent = 4 }, Limit.Session, Now));
        }

        static void PlansUsage()
        {
            // 3 hr of the 5 hr are left: 40% of the time has passed.
            Equal("over pace: pause", "in 1 hr 24 min, if you pause", Plan(70, 180).OnPace);
            Equal("over pace: budget", "10% per hour", Plan(70, 180).Budget);
            Equal("under pace: use more", "if you use 15% more", Plan(25, 180).OnPace);
            Equal("under pace: budget", "25% per hour", Plan(25, 180).Budget);
            Equal("on pace: nothing to do", "", Plan(41, 180).OnPace);
            Equal("on pace: budget", "20% per hour", Plan(41, 180).Budget);
            Equal("edge of the tolerance", "", Plan(42, 180).OnPace);
            Equal("small budgets keep a decimal", "1.7% per hour", Plan(95, 180).Budget);

            // The card has to keep its word: on pace right after the announced pause, not before.
            TimeSpan pause = Pace.Pause(70, 40, Limit.Session);
            Equal("still over pace before the end of the pause", "68%, over pace", Plan(70, 180 - pause.TotalMinutes + 1).Elapsed);
            Equal("on pace after the pause", "68%, on pace", Plan(70, 180 - pause.TotalMinutes - 0.01).Elapsed);

            Equal("last hour: what is left", "72% until the reset", Plan(28, 45).Budget);
            Equal("limit used up: no plan", "", Plan(100, 180).OnPace + Plan(100, 180).Budget);
            Equal("after the reset: no plan", "", Plan(28, 0).OnPace + Plan(28, -5).Budget);
            CardSection unknown = CardModel.Section(Limit.Session, new UsageWindow { Percent = 28 }, false, Now);
            Equal("no reset time: no plan", "", unknown.OnPace + unknown.Budget);
        }

        static CardSection Plan(double percent, double minutesLeft)
        {
            return CardModel.Section(Limit.Session, new UsageWindow { Percent = percent, ResetsAt = Now.AddMinutes(minutesLeft) }, false, Now);
        }

        static double PaceAt(TimeSpan left)
        {
            return Pace.Elapsed(new UsageWindow { ResetsAt = Now + left }, Limit.Session, Now).Value;
        }

        static void FitsWindows()
        {
            var work = new Rectangle(0, 0, 1920, 1020);
            Fits("already above", work, 100, 100, 800, 600, false, true, 100, 600);
            Fits("touching the bar", work, 100, 420, 800, 600, false, true, 420, 600);
            Fits("down to the taskbar: shortened", work, 0, 0, 960, 1040, false, true, 0, 1020);
            Fits("bottom right quarter: shortened", work, 960, 520, 960, 520, false, true, 520, 500);
            Fits("dragged down: raised, same size", work, 100, 500, 800, 600, true, true, 420, 600);
            Fits("mostly under the bar: raised", work, 100, 900, 800, 600, false, true, 420, 600);
            Fits("dragged, taller than the screen", work, 100, 50, 800, 1050, true, true, 0, 1020);
            Fits("fixed size: only raised", work, 100, 700, 400, 400, false, false, 620, 400);
            Fits("fixed size, too tall", work, 100, 10, 400, 1100, false, false, 0, 1100);
        }

        static void Fits(string name, Rectangle work, int x, int y, int width, int height, bool keepSize, bool resizable, int top, int newHeight)
        {
            Equal("placement: " + name, new Rectangle(x, top, width, newHeight),
                WindowKeeper.Fit(new Rectangle(x, y, width, height), work, keepSize, resizable));
        }

        /// <summary>Images for checking by eye: the bar, card and menu in various states, themes and scales.</summary>
        static void RenderSamples(string folder)
        {
            Directory.CreateDirectory(folder);
            Theme dark = Theme.Create(false, true, true, null), light = Theme.Create(false, false, true, null);
            RenderBar(folder, "bar-normal", 8, 41, 30, 18, false, dark.Strip, 1f, 0);
            RenderBar(folder, "bar-hover", 8, 41, 30, 18, false, dark.Strip, 1f, 1);
            RenderBar(folder, "bar-warning", 83, 60, 97, 88, false, dark.Strip, 1f, 0);
            RenderBar(folder, "bar-stale", 45, 50, 60, 30, true, dark.Strip, 1f, 0);
            RenderBar(folder, "bar-light", 52, 40, 29, 70, false, light.Strip, 1f, 0);
            RenderBar(folder, "bar-150", 8, 41, 30, 18, false, dark.Strip, 1.5f, 0);

            CardModel normal = Model(8, 30, false, "", null);
            CardModel old = Model(83, 97, true, "Updated 7 min ago", "Claude Code did not respond within 30 seconds.");
            var empty = new CardModel { Status = "Click to retry", Message = "Claude Code was not found. Install it and sign in." };
            RenderCard(folder, "card-normal", normal, dark.Panel, 1f, false);
            RenderCard(folder, "card-stale", old, dark.Panel, 1f, false);
            RenderCard(folder, "card-empty", empty, dark.Panel, 1f, false);
            RenderCard(folder, "card-light", Model(83, 30, false, "", null), light.Panel, 1f, false);
            RenderCard(folder, "card-solid", normal, dark.Panel, 1f, true);
            RenderCard(folder, "card-200", normal, dark.Panel, 2f, false);

            var menu = new List<MenuEntry>
            {
                new MenuEntry { Text = "Refresh" }, new MenuEntry(),
                new MenuEntry { Text = "Keep Windows Above Bar", IsChecked = () => true },
                new MenuEntry { Text = "Open at Login", IsChecked = () => true }, new MenuEntry(),
                new MenuEntry { Text = "Quit Claude Usage Bar" }
            };
            RenderMenu(folder, "menu", menu, 2, dark.Panel, 1f);
            RenderMenu(folder, "menu-light", menu, 2, light.Panel, 1f);
            RenderMenu(folder, "menu-200", menu, 2, dark.Panel, 2f);

            RenderPreview(folder, "preview-dark", menu, dark);
            RenderPreview(folder, "preview-light", menu, light);

            L.Romanian = true;
            BarText.Clock = System.Globalization.CultureInfo.GetCultureInfo("ro-RO").DateTimeFormat;
            RenderCard(folder, "card-romanian", Model(8, 30, false, "Actualizat acum 2 h 59 min", null), dark.Panel, 1f, false);
        }

        static CardModel Model(double session, double week, bool stale, string status, string message)
        {
            var model = new CardModel { Status = status, Message = message };
            model.Sections.Add(CardModel.Section(Limit.Session, new UsageWindow { Percent = session, ResetsAt = Now.AddMinutes(178) }, stale, Now));
            model.Sections.Add(CardModel.Section(Limit.Week, new UsageWindow { Percent = week, ResetsAt = new DateTime(2027, 1, 2, 8, 0, 0) }, stale, Now));
            return model;
        }

        static void RenderBar(string folder, string name, double session, double sessionPace, double week, double weekPace, bool stale, Palette palette, float scale, float hover)
        {
            using (var canvas = new Canvas(new Size(1920, BarRenderer.HeightFor(scale))))
            {
                canvas.Graphics.Clear(palette == Palette.Dark ? Color.FromArgb(38, 30, 54) : Color.FromArgb(230, 226, 236)); // approximates the acrylic
                BarRenderer.Paint(canvas, new BarRow { Limit = Limit.Session, Percent = session, Pace = sessionPace, Stale = stale },
                    new BarRow { Limit = Limit.Week, Percent = week, Pace = weekPace, Stale = stale }, palette, scale, hover);
                canvas.Image.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        static void RenderCard(string folder, string name, CardModel model, Palette palette, float scale, bool opaque)
        {
            RenderPanel(folder, name, CardRenderer.Measure(model, scale), palette, scale, opaque,
                delegate(Canvas canvas, Rectangle panel) { CardRenderer.Paint(canvas, panel, model, palette, scale); });
        }

        static void RenderMenu(string folder, string name, List<MenuEntry> entries, int selected, Palette palette, float scale)
        {
            RenderPanel(folder, name, MenuRenderer.Measure(entries, scale), palette, scale, false,
                delegate(Canvas canvas, Rectangle panel) { MenuRenderer.Paint(canvas, panel, entries, selected, palette, scale); });
        }

        /// <summary>The panel over a colorful test backdrop, shadow included.</summary>
        static void RenderPanel(string folder, string name, Size size, Palette palette, float scale, bool opaque, Action<Canvas, Rectangle> paint)
        {
            int margin = MenuMetrics.Px(Glass.Margin, scale);
            using (Bitmap scene = Scene(new Size(size.Width + 2 * margin, size.Height + 2 * margin)))
            {
                PaintPanel(scene, new Rectangle(new Point(margin, margin), size), palette, scale, opaque, paint);
                scene.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        static void PaintPanel(Bitmap scene, Rectangle panel, Palette palette, float scale, bool opaque, Action<Canvas, Rectangle> paint)
        {
            int margin = MenuMetrics.Px(Glass.Margin, scale);
            Rectangle window = Rectangle.Inflate(panel, margin, margin);
            using (var canvas = new Canvas(window.Size))
            {
                canvas.Load(Glass.Render(window, opaque ? null : new Backdrop(scene, Point.Empty, scale), palette, scale));
                paint(canvas, new Rectangle(new Point(margin, margin), panel.Size));
                canvas.Flush();
                using (Graphics g = Graphics.FromImage(scene)) g.DrawImageUnscaled(canvas.Image, window.Location);
            }
        }

        /// <summary>The picture in the README: bar, card and menu above a taskbar, over a made-up wallpaper, at 2x.</summary>
        static void RenderPreview(string folder, string name, List<MenuEntry> menu, Theme theme)
        {
            const float Scale = 2;
            const int Taskbar = 80, Gap = 16;
            CardModel model = Model(28, 24, false, "", null);
            Size card = CardRenderer.Measure(model, Scale), menuSize = MenuRenderer.Measure(menu, Scale);
            using (var scene = new Bitmap(1520, 800, PixelFormat.Format32bppRgb))
            using (var strip = new Canvas(new Size(scene.Width, BarRenderer.HeightFor(Scale))))
            {
                int barTop = scene.Height - Taskbar - strip.Size.Height;
                strip.Graphics.Clear(Color.Transparent);
                BarRenderer.Paint(strip, model.Sections[0].Bar, model.Sections[1].Bar, theme.Strip, Scale, 0);
                strip.Flush();
                using (Graphics g = Graphics.FromImage(scene))
                using (var tint = new SolidBrush(theme.StripTint))
                {
                    PaintWallpaper(g, scene.Size, theme.Panel == Palette.Dark);
                    g.FillRectangle(tint, 0, barTop, scene.Width, scene.Height - barTop);
                    g.DrawImageUnscaled(strip.Image, 0, barTop);
                }
                PaintPanel(scene, new Rectangle(new Point(150, barTop - Gap - card.Height), card), theme.Panel, Scale, false,
                    delegate(Canvas canvas, Rectangle panel) { CardRenderer.Paint(canvas, panel, model, theme.Panel, Scale); });
                PaintPanel(scene, new Rectangle(new Point(900, barTop - Gap - menuSize.Height), menuSize), theme.Panel, Scale, false,
                    delegate(Canvas canvas, Rectangle panel) { MenuRenderer.Paint(canvas, panel, menu, 2, theme.Panel, Scale); });
                scene.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        static void PaintWallpaper(Graphics g, Size size, bool dark)
        {
            g.Clear(dark ? Color.FromArgb(24, 20, 56) : Color.FromArgb(196, 214, 246));
            PaintGlow(g, dark ? Color.FromArgb(122, 58, 210) : Color.FromArgb(236, 178, 240), 260, 180, 760);
            PaintGlow(g, dark ? Color.FromArgb(232, 96, 92) : Color.FromArgb(255, 206, 168), 860, 620, 560);
            PaintGlow(g, dark ? Color.FromArgb(22, 128, 214) : Color.FromArgb(142, 200, 255), 1330, 140, 660);
        }

        static void PaintGlow(Graphics g, Color color, int x, int y, int radius)
        {
            using (var path = new System.Drawing.Drawing2D.GraphicsPath())
            {
                path.AddEllipse(x - radius, y - radius, 2 * radius, 2 * radius);
                using (var brush = new System.Drawing.Drawing2D.PathGradientBrush(path))
                {
                    brush.CenterColor = color;
                    brush.SurroundColors = new[] { Color.FromArgb(0, color) };
                    brush.SetSigmaBellShape(1);
                    g.FillPath(brush, path);
                }
            }
        }

        static Bitmap Scene(Size size)
        {
            var scene = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(scene))
            using (var sky = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(Point.Empty, size), Color.FromArgb(46, 74, 60), Color.FromArgb(94, 86, 44), 60f))
            {
                g.FillRectangle(sky, new Rectangle(Point.Empty, size));
                g.FillPolygon(Brushes.Peru, new[] { new Point(size.Width * 5 / 8, 0), new Point(size.Width * 7 / 8, 0), new Point(size.Width * 6 / 8, size.Height), new Point(size.Width / 2, size.Height) });
                g.FillEllipse(Brushes.OliveDrab, size.Width / 12, size.Height / 3, size.Width / 4, size.Height / 3);
            }
            return scene;
        }

        static void Equal(string name, object expected, object actual)
        {
            if (Equals(expected, actual)) return;
            failed++;
            Console.WriteLine("FAILED " + name + ": expected <" + expected + ">, got <" + actual + ">");
        }
    }
}
