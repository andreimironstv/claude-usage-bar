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
            RecognizesDock();
            PlacesDesktopPicture();
            FloatsAboveDock();
            PicksStyle();
            KeepsPanelsReadable();
            MatchesWindows10Menu();
            WritesOnTransparency();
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
            Palette p = Palette.Windows10Dark;
            Equal("normal color", p.Session, p.ColorFor(79.9, p.Session));
            Equal("warning color", p.Warning, p.ColorFor(80, p.Session));
            Equal("critical color", p.Critical, p.ColorFor(95, p.Session));
        }

        static readonly Theme[] Themes =
        {
            Theme.Dock, Theme.Create(false, true, true, null), Theme.Create(false, false, true, null), Theme.Create(true, true, true, null), Theme.Create(true, false, true, null)
        };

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

            foreach (Theme theme in Themes)
            {
                Typeface font = theme.Style.Font;
                List<string> lines = font.Wrap("Claude Code did not respond within 30 seconds.", 11, Weight.Regular, 1, 120);
                Equal("long text wraps", true, lines.Count > 1 && lines.TrueForAll(l => font.Measure(l, 11, Weight.Regular, 1) <= 120));
            }
            Typeface inter = Style.Mac.Font;
            Equal("kerning", true, inter.Measure("We", 13, Weight.Regular, 1) < inter.Measure("W", 13, Weight.Regular, 1) + inter.Measure("e", 13, Weight.Regular, 1));
        }

        static void FitsRow(string label, string value)
        {
            foreach (Theme theme in Themes)
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
                {
                    Style style = theme.Style;
                    float width = style.Font.Measure(label, style.DetailText, style.Plain, scale) + style.Font.Measure(value, style.DetailText, style.Plain, scale);
                    float room = CardRenderer.Measure(new CardModel(), theme, scale).Width - 2 * style.CardSide * scale;
                    Equal("fits at " + scale + ": " + label + " " + value, true, width + 12 * scale <= room);
                }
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

        static void RecognizesDock()
        {
            // Not the real name: a running widget would react to it.
            string name = @"Local\ClaudeUsageBar.Tests." + System.Diagnostics.Process.GetCurrentProcess().Id;
            Equal("dock: not running", false, Metamorf.IsSet(name));
            using (var ready = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.ManualReset, name))
            {
                Equal("dock: still starting", false, Metamorf.IsSet(name));
                ready.Set();
                Equal("dock: on the screen", true, Metamorf.IsSet(name));
                Equal("dock: asking changes nothing", true, Metamorf.IsSet(name));
                ready.Reset();
                Equal("dock: leaving", false, Metamorf.IsSet(name));
            }
            Equal("dock: gone", false, Metamorf.IsSet(name));
        }

        static void PlacesDesktopPicture()
        {
            var screen = new Size(1920, 1080);
            Equal("picture: same shape", new RectangleF(0, 0, 1920, 1080), DesktopPicture.PlaceOf(DesktopPicture.Layout.Fill, new Size(3840, 2160), screen));
            Equal("picture: fill", new RectangleF(0, -420, 1920, 1920), DesktopPicture.PlaceOf(DesktopPicture.Layout.Fill, new Size(1000, 1000), screen));
            Equal("picture: fit", new RectangleF(420, 0, 1080, 1080), DesktopPicture.PlaceOf(DesktopPicture.Layout.Fit, new Size(1000, 1000), screen));
            Equal("picture: center", new RectangleF(460, 40, 1000, 1000), DesktopPicture.PlaceOf(DesktopPicture.Layout.Center, new Size(1000, 1000), screen));
            Equal("picture: stretch", new RectangleF(0, 0, 1920, 1080), DesktopPicture.PlaceOf(DesktopPicture.Layout.Stretch, new Size(1000, 1000), screen));

            using (Bitmap missing = new DesktopPicture(null, DesktopPicture.Layout.Fill, Color.Red).Cut(new Rectangle(0, 0, 100, 100), new Rectangle(0, 90, 100, 10)))
                Equal("picture: size of the part", new Size(100, 10), missing.Size);
        }

        static void FloatsAboveDock()
        {
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f })
            {
                BarLayout layout = BarLayout.Floating;
                var window = new Size(1920, layout.HeightFor(scale));
                Rectangle plate = layout.PlateOf(window, scale);
                Equal("plate inside the window at " + scale, true, new Rectangle(Point.Empty, window).Contains(plate) && plate.Bottom < window.Height);
                foreach (bool upper in new[] { true, false })
                {
                    RectangleF row = layout.RowOf(upper, window.Width, 5, scale); // as thick as under the mouse
                    row.Inflate(0, 3 * scale); // the marker with its edge
                    Equal("row inside the plate at " + scale, true, ((RectangleF)plate).Contains(row));
                }
            }

            foreach (Color desktop in new[] { Color.Black, Color.FromArgb(20, 60, 160), Color.White })
                using (var picture = new Bitmap(400, 200, PixelFormat.Format32bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(picture)) g.Clear(desktop);
                    var window = new Rectangle(50, 80, 300, 30);
                    Rectangle plate = BarLayout.Floating.PlateOf(window.Size, 1);
                    int[] pixels = DockGlass.Render(window, plate, picture, Point.Empty, 1);
                    Color middle = Color.FromArgb(pixels[15 * 300 + 150]);
                    Equal("plate is solid on " + desktop, 255, (int)middle.A);
                    Equal("plate stays light on " + desktop, true, middle.R * 0.299 + middle.G * 0.587 + middle.B * 0.114 > 150);
                    Equal("shadow fades out before the dock on " + desktop, true, (uint)pixels[29 * 300 + 150] >> 24 <= 4);
                    Equal("premultiplied on " + desktop, true, Array.TrueForAll(pixels, p => (p >> 16 & 255) <= (p >> 24 & 255) && (p >> 8 & 255) <= (p >> 24 & 255) && (p & 255) <= (p >> 24 & 255)));
                }

            Equal("the bar above the taskbar is unchanged", 19, BarLayout.Attached.HeightFor(1));
            Equal("the bar above the taskbar fills its window", new Rectangle(0, 0, 1920, 19), BarLayout.Attached.PlateOf(new Size(1920, 19), 1));
        }

        static void PicksStyle()
        {
            Color accent = Color.FromArgb(0, 66, 117);
            Equal("dock: style", Style.Mac, Theme.Dock.Style);
            Equal("Windows 10: style", Style.Windows10, Theme.Create(false, true, true, null).Style);
            Equal("Windows 11: style", Style.Windows11, Theme.Create(true, true, true, null).Style);
            Equal("Windows 10: light", Palette.Windows10Light, Theme.Create(false, false, true, null).Panel);
            Equal("Windows 11: light", Palette.Windows11Light, Theme.Create(true, false, true, null).Panel);
            Equal("accent on a light taskbar: white on color", Palette.Windows11Dark, Theme.Create(true, false, true, accent).Strip);
            Equal("accent on a light taskbar: light panels", Palette.Windows11Light, Theme.Create(true, false, true, accent).Panel);
            Equal("no transparency: solid bar", 255, (int)Theme.Create(true, true, false, null).StripTint.A);
        }

        /// <summary>Whatever is under a translucent panel, its text keeps the contrast that Windows asks for: 4.5 to 1.</summary>
        static void KeepsPanelsReadable()
        {
            foreach (Theme theme in Themes)
                foreach (Color under in new[] { Color.Black, Color.White, Color.Red, Color.Yellow, Color.Blue, Color.FromArgb(120, 50, 200) })
                    foreach (Surface surface in new[] { theme.Panel.Card, theme.Panel.Menu })
                        using (var picture = new Bitmap(200, 200, PixelFormat.Format32bppRgb))
                        {
                            using (Graphics g = Graphics.FromImage(picture)) g.Clear(under);
                            Backdrop backdrop = surface.IsSolid ? null : new Backdrop(picture, Point.Empty, 1, Glass.Blur);
                            int[] pixels = Glass.Render(new Rectangle(0, 0, 200, 200), backdrop, surface, 1);
                            Color panel = Color.FromArgb(pixels[100 * 200 + 100]);
                            Equal("panel is opaque", 255, (int)panel.A);
                            double contrast = Contrast(surface == theme.Panel.Card ? theme.Panel.SecondaryText : theme.Panel.Text, panel);
                            Equal("readable over " + under + " on " + surface.Tint + ": " + contrast.ToString("0.0"), true, contrast >= 4.5);
                        }
        }

        static double Contrast(Color text, Color panel)
        {
            float a = text.A / 255f;
            double x = Light(text.R * a + panel.R * (1 - a), text.G * a + panel.G * (1 - a), text.B * a + panel.B * (1 - a)), y = Light(panel.R, panel.G, panel.B);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        static double Light(double red, double green, double blue)
        {
            Func<double, double> linear = v => v / 255 <= 0.03928 ? v / 255 / 12.92 : Math.Pow((v / 255 + 0.055) / 1.055, 2.4);
            return 0.2126 * linear(red) + 0.7152 * linear(green) + 0.0722 * linear(blue);
        }

        /// <summary>A real menu with the same commands, opened by Windows 10 22H2 at 100%, was 225 x 108.</summary>
        static void MatchesWindows10Menu()
        {
            Theme theme = Theme.Create(false, true, true, null);
            List<MenuEntry> menu = SampleMenu();
            Equal("Windows 10 menu: size", new Size(225, 108), MenuRenderer.Measure(menu, theme.Style, 1));
            Equal("Windows 10 menu: last row", new Rectangle(0, 83, 225, 22), MenuRenderer.RowOf(menu, 5, 225, theme.Style, 1));
        }

        /// <summary>Windows itself cannot write on a transparent surface: check that the letters bring their own opacity.</summary>
        static void WritesOnTransparency()
        {
            foreach (Theme theme in Themes)
                foreach (float scale in new[] { 1f, 2f })
                    foreach (Color color in new[] { Color.White, Color.Black, Color.FromArgb(150, 255, 255, 255) })
                        using (var canvas = new Canvas(new Size(200, 60)))
                        {
                            theme.Style.Font.Draw(canvas, "Ținta H", new RectangleF(20, 10, 160, 40), 14, Weight.Regular, color, scale, TextAlign.Left);
                            canvas.Flush();
                            int[] pixels = canvas.Read();
                            int strongest = 0;
                            bool clean = true;
                            for (int i = 0; i < pixels.Length; i++)
                            {
                                int alpha = pixels[i] >> 24 & 255;
                                strongest = Math.Max(strongest, alpha);
                                clean &= Math.Abs((pixels[i] & 255) - alpha * color.B / 255) <= 1; // premultiplied, in the color asked for
                            }
                            Equal("text is opaque", true, strongest > color.A * 0.8 && strongest <= color.A);
                            Equal("text has the right color", true, clean);
                        }
            using (var canvas = new Canvas(new Size(20, 10)))
                Style.Windows10.Font.Draw(canvas, "Reaches out of the surface", new RectangleF(-30, -5, 60, 20), 12, Weight.Regular, Color.White, 1, TextAlign.Left);
        }

        static List<MenuEntry> SampleMenu()
        {
            return new List<MenuEntry>
            {
                new MenuEntry { Text = "Refresh" }, new MenuEntry(),
                new MenuEntry { Text = "Keep Windows Above Bar", IsChecked = () => true },
                new MenuEntry { Text = "Open at Login", IsChecked = () => true }, new MenuEntry(),
                new MenuEntry { Text = "Quit Claude Usage Bar" }
            };
        }

        /// <summary>Images for checking by eye: the bar, card and menu in various states, themes and scales.</summary>
        static void RenderSamples(string folder)
        {
            Directory.CreateDirectory(folder);
            List<MenuEntry> menu = SampleMenu();
            CardModel normal = Model(28, 24, false, "", null);
            CardModel old = Model(83, 97, true, "Updated 7 min ago", "Claude Code did not respond within 30 seconds.");
            var empty = new CardModel { Status = "Click to retry", Message = "Claude Code was not found. Install it and sign in." };

            foreach (bool windows11 in new[] { false, true })
                foreach (bool dark in new[] { true, false })
                {
                    Theme theme = Theme.Create(windows11, dark, true, null);
                    string name = (windows11 ? "windows11" : "windows10") + (dark ? "-dark" : "-light");
                    RenderBar(folder, name + "-bar", 28, 41, 24, 18, false, theme, 1f, 0);
                    RenderBar(folder, name + "-bar-hover", 28, 41, 24, 18, false, theme, 1f, 1);
                    RenderBar(folder, name + "-bar-warning", 83, 60, 97, 88, false, theme, 1f, 0);
                    RenderBar(folder, name + "-bar-stale", 45, 50, 60, 30, true, theme, 1f, 0);
                    foreach (float scale in new[] { 1f, 1.25f, 1.5f })
                        RenderScene(folder, name + "-" + (int)(scale * 100), menu, normal, theme, dark, scale);
                    RenderScene(folder, "preview-" + name, menu, normal, theme, dark, 2);
                    RenderCard(folder, name + "-card-stale", old, theme, 1f, false);
                    RenderCard(folder, name + "-card-empty", empty, theme, 1f, false);
                    RenderCard(folder, name + "-card-solid", normal, theme, 1f, true);
                }
            RenderDock(folder, "dock", menu, 1);
            RenderDock(folder, "dock-200", menu, 2);

            L.Romanian = true;
            BarText.Clock = System.Globalization.CultureInfo.GetCultureInfo("ro-RO").DateTimeFormat;
            foreach (bool windows11 in new[] { false, true })
                RenderCard(folder, windows11 ? "windows11-romanian" : "windows10-romanian", Model(8, 30, false, "Actualizat acum 2 h 59 min", null),
                    Theme.Create(windows11, true, true, null), 1f, false);
        }

        static CardModel Model(double session, double week, bool stale, string status, string message)
        {
            var model = new CardModel { Status = status, Message = message };
            model.Sections.Add(CardModel.Section(Limit.Session, new UsageWindow { Percent = session, ResetsAt = Now.AddMinutes(178) }, stale, Now));
            model.Sections.Add(CardModel.Section(Limit.Week, new UsageWindow { Percent = week, ResetsAt = new DateTime(2027, 1, 2, 8, 0, 0) }, stale, Now));
            return model;
        }

        static void RenderBar(string folder, string name, double session, double sessionPace, double week, double weekPace, bool stale, Theme theme, float scale, float hover)
        {
            using (var canvas = new Canvas(new Size(1920, BarLayout.Attached.HeightFor(scale))))
            {
                canvas.Graphics.Clear(theme.Strip.Text.R == 255 ? Color.FromArgb(38, 30, 54) : Color.FromArgb(230, 226, 236)); // approximates the acrylic
                BarRenderer.Paint(canvas, new BarRow { Limit = Limit.Session, Percent = session, Pace = sessionPace, Stale = stale },
                    new BarRow { Limit = Limit.Week, Percent = week, Pace = weekPace, Stale = stale }, theme, scale, hover);
                canvas.Image.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        /// <summary>The floating bar, the card and the menu in the style of the Metamorf dock, over a made-up wallpaper.</summary>
        static void RenderDock(string folder, string name, List<MenuEntry> menu, float scale)
        {
            using (var scene = new Bitmap(Style.Px(760, scale), Style.Px(400, scale), PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(scene)) PaintWallpaper(g, scene.Size, false);
                PaintDockStyle(scene, scene.Height - Style.Px(BarLayout.Floating.HeightFor(1) + 10, scale), Model(28, 24, false, "", null), menu, scale);
                scene.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        static void PaintDockStyle(Bitmap scene, int top, CardModel model, List<MenuEntry> menu, float scale)
        {
            BarLayout layout = Theme.Dock.Layout;
            Theme theme = Theme.Dock;
            var window = new Rectangle(0, top, scene.Width, layout.HeightFor(scale));
            Rectangle plate = layout.PlateOf(window.Size, scale);
            using (var strip = new Canvas(window.Size))
            using (Graphics g = Graphics.FromImage(scene))
            {
                strip.Load(DockGlass.Render(window, plate, scene, Point.Empty, scale));
                BarRenderer.Paint(strip, model.Sections[0].Bar, model.Sections[1].Bar, theme, scale, 0);
                strip.Flush();
                g.DrawImageUnscaled(strip.Image, window.Location);
            }
            int bottom = top + plate.Y - Style.Px(8, scale);
            Size card = CardRenderer.Measure(model, theme, scale), menuSize = MenuRenderer.Measure(menu, theme.Style, scale);
            PaintPanel(scene, new Rectangle(new Point(Style.Px(60, scale), bottom - card.Height), card), theme.Panel.Card, scale, true,
                delegate(Canvas canvas, Rectangle panel) { CardRenderer.Paint(canvas, panel, model, theme, scale); });
            PaintPanel(scene, new Rectangle(new Point(Style.Px(440, scale), bottom - menuSize.Height), menuSize), theme.Panel.Menu, scale, true,
                delegate(Canvas canvas, Rectangle panel) { MenuRenderer.Paint(canvas, panel, menu, 2, theme, scale); });
        }

        /// <summary>The card over a colorful test backdrop, shadow included.</summary>
        static void RenderCard(string folder, string name, CardModel model, Theme theme, float scale, bool opaque)
        {
            int margin = Style.Px(Glass.Margin, scale);
            Size size = CardRenderer.Measure(model, theme, scale);
            using (Bitmap scene = Scene(new Size(size.Width + 2 * margin, size.Height + 2 * margin)))
            {
                PaintPanel(scene, new Rectangle(new Point(margin, margin), size), theme.Panel.Card, scale, opaque,
                    delegate(Canvas canvas, Rectangle panel) { CardRenderer.Paint(canvas, panel, model, theme, scale); });
                scene.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            }
        }

        static void PaintPanel(Bitmap scene, Rectangle panel, Surface surface, float scale, bool opaque, Action<Canvas, Rectangle> paint)
        {
            int margin = Style.Px(Glass.Margin, scale);
            Rectangle window = Rectangle.Inflate(panel, margin, margin);
            using (var canvas = new Canvas(window.Size))
            {
                canvas.Load(Glass.Render(window, opaque || surface.IsSolid ? null : new Backdrop(scene, Point.Empty, scale, Glass.Blur), surface, scale));
                paint(canvas, new Rectangle(new Point(margin, margin), panel.Size));
                canvas.Flush();
                using (Graphics g = Graphics.FromImage(scene)) g.DrawImageUnscaled(canvas.Image, window.Location);
            }
        }

        /// <summary>The bar, card and menu above a taskbar, over a made-up wallpaper. At 200% this is the picture in the README.</summary>
        static void RenderScene(string folder, string name, List<MenuEntry> menu, CardModel model, Theme theme, bool dark, float scale)
        {
            int taskbar = Style.Px(40, scale), gap = Style.Px(theme.Style.Gap, scale);
            Size card = CardRenderer.Measure(model, theme, scale), menuSize = MenuRenderer.Measure(menu, theme.Style, scale);
            using (var scene = new Bitmap(Style.Px(760, scale), Style.Px(416, scale), PixelFormat.Format32bppRgb))
            using (var strip = new Canvas(new Size(scene.Width, theme.Layout.HeightFor(scale))))
            {
                int barTop = scene.Height - taskbar - strip.Size.Height;
                strip.Graphics.Clear(Color.Transparent);
                BarRenderer.Paint(strip, model.Sections[0].Bar, model.Sections[1].Bar, theme, scale, 0);
                strip.Flush();
                using (Graphics g = Graphics.FromImage(scene))
                using (var tint = new SolidBrush(theme.StripTint))
                {
                    PaintWallpaper(g, scene.Size, dark);
                    g.FillRectangle(tint, 0, barTop, scene.Width, scene.Height - barTop);
                    g.DrawImageUnscaled(strip.Image, 0, barTop);
                }
                PaintPanel(scene, new Rectangle(new Point(Style.Px(75, scale), barTop - gap - card.Height), card), theme.Panel.Card, scale, false,
                    delegate(Canvas canvas, Rectangle panel) { CardRenderer.Paint(canvas, panel, model, theme, scale); });
                PaintPanel(scene, new Rectangle(new Point(Style.Px(450, scale), barTop - gap - menuSize.Height), menuSize), theme.Panel.Menu, scale, false,
                    delegate(Canvas canvas, Rectangle panel) { MenuRenderer.Paint(canvas, panel, menu, 2, theme, scale); });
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
