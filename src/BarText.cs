using System;
using System.Globalization;

namespace ClaudeUsageBar
{
    /// <summary>Texts follow the Windows display language: Romanian or, for everything else, English.</summary>
    public static class L
    {
        public static bool Romanian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ro";

        public static string T(string english, string romanian)
        {
            return Romanian ? romanian : english;
        }
    }

    /// <summary>Pace: how much of the time window has passed, compared to how much was used.</summary>
    public static class Pace
    {
        static readonly TimeSpan SessionLength = TimeSpan.FromHours(5);
        static readonly TimeSpan WeekLength = TimeSpan.FromDays(7);

        /// <summary>Usage this close to the elapsed time, in percent, counts as on pace.</summary>
        const double Tolerance = 2;

        static TimeSpan LengthOf(Limit limit)
        {
            return limit == Limit.Session ? SessionLength : WeekLength;
        }

        /// <summary>Elapsed time in percent; null when the reset time is unknown.</summary>
        public static double? Elapsed(UsageWindow window, Limit limit, DateTime now)
        {
            if (window == null || window.ResetsAt == null) return null;
            double left = Until(window.ResetsAt.Value, now).TotalSeconds / LengthOf(limit).TotalSeconds;
            return Math.Max(0, Math.Min(100, 100 * (1 - left)));
        }

        /// <returns>1 over pace, 0 on pace, -1 under pace.</returns>
        public static int Compare(double percent, double elapsed)
        {
            double ahead = percent - elapsed;
            return Math.Abs(ahead) <= Tolerance ? 0 : Math.Sign(ahead);
        }

        /// <summary>How long a pause has to be until the elapsed time catches up and usage counts as on pace again.</summary>
        public static TimeSpan Pause(double percent, double elapsed, Limit limit)
        {
            double ahead = Math.Max(0, percent - elapsed - Tolerance);
            return TimeSpan.FromTicks((long)(LengthOf(limit).Ticks * ahead / 100));
        }

        /// <summary>Computed in UTC, so that daylight saving changes do not add or lose an hour.</summary>
        public static TimeSpan Until(DateTime when, DateTime now)
        {
            return when.ToUniversalTime() - now.ToUniversalTime();
        }
    }

    public static class BarText
    {
        /// <summary>Time format from the Windows regional settings, like the taskbar clock.</summary>
        public static DateTimeFormatInfo Clock = CultureInfo.CurrentCulture.DateTimeFormat;

        static readonly CultureInfo RomanianCulture = CultureInfo.GetCultureInfo("ro-RO");
        static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");

        static CultureInfo Language
        {
            get { return L.Romanian ? RomanianCulture : EnglishCulture; }
        }

        public static string NameOf(Limit limit)
        {
            return limit == Limit.Session ? L.T("5-Hour Limit", "Limita de 5 ore") : L.T("Weekly Limit", "Limita săptămânală");
        }

        /// <summary>Summary for screen readers.</summary>
        public static string Summary(CardSection section)
        {
            string text = section.Name + ": " + section.Used;
            if (section.Elapsed.Length > 0) text += ", " + L.T("time elapsed", "timp scurs") + " " + section.Elapsed;
            if (section.OnPace.Length > 0) text += ", " + L.T("on pace", "în ritm") + " " + section.OnPace;
            if (section.Budget.Length > 0) text += ", " + L.T("budget", "buget") + " " + section.Budget;
            if (section.Reset.Length > 0) text += ", " + L.T("resets", "se resetează") + " " + section.Reset;
            return text;
        }

        public static string Percent(double value)
        {
            return value.ToString("0.#", Language) + "%";
        }

        public static string Elapsed(double percent, double elapsed)
        {
            int pace = Pace.Compare(percent, elapsed);
            string verdict = pace == 0 ? L.T("on pace", "în ritm")
                : pace > 0 ? L.T("over pace", "peste ritm") : L.T("under pace", "sub ritm");
            return Math.Round(elapsed) + "%, " + verdict;
        }

        /// <summary>What it takes to get on pace: "in 1 hr 20 min, if you pause", "if you use 13% more"; empty when already there.</summary>
        public static string OnPace(double percent, double elapsed, Limit limit)
        {
            int pace = Pace.Compare(percent, elapsed);
            if (pace == 0) return "";
            if (pace > 0) return L.T("in ", "peste ") + Remaining(Pace.Pause(percent, elapsed, limit)) + L.T(", if you pause", ", dacă faci pauză");
            // From the rounded number, so that it matches the ones on the card.
            string more = Percent(Math.Round(elapsed) - percent);
            return L.T("if you use " + more + " more", "dacă mai folosești " + more);
        }

        /// <summary>The steady use that spends exactly what is left by the reset: "24% per hour", "13% per day".</summary>
        public static string Budget(double percent, TimeSpan left, Limit limit)
        {
            double rest = 100 - percent, units = limit == Limit.Session ? left.TotalHours : left.TotalDays;
            // In the last hour or day a rate would promise more than there is.
            if (units <= 1) return Percent(rest) + L.T(" until the reset", " până la resetare");
            double rate = rest / units;
            return Percent(rate < 10 ? rate : Math.Round(rate))
                + (limit == Limit.Session ? L.T(" per hour", " pe oră") : L.T(" per day", " pe zi"));
        }

        /// <summary>"5:30 PM, in 3 hr 8 min", "Sat 8:00 AM, in 5 days 17 hr".</summary>
        public static string Reset(UsageWindow window, DateTime now)
        {
            if (window.ResetsAt == null) return "";
            DateTime when = window.ResetsAt.Value;
            if (when <= now) return L.T("now", "acum");
            return Moment(when, now) + L.T(", in ", ", peste ") + Remaining(Pace.Until(when, now));
        }

        public static string Moment(DateTime when, DateTime now)
        {
            string hour = when.ToString(Clock.ShortTimePattern, Clock);
            if (when.Date == now.Date) return hour;
            if (when.Date == now.Date.AddDays(1)) return L.T("Tomorrow", "mâine") + " " + hour;
            return when.ToString("ddd", Language) + " " + hour;
        }

        public static string Remaining(TimeSpan span)
        {
            // Rounded up, so that "0 min" never shows before the reset.
            long minutes = (long)Math.Ceiling(Math.Max(0, span.TotalMinutes));
            long days = minutes / 1440, hours = minutes / 60 % 24, rest = minutes % 60;
            string hourText = hours + L.T(" hr", " h"), dayText = days + (days == 1 ? L.T(" day", " zi") : L.T(" days", " zile"));
            if (days > 0) return hours > 0 ? dayText + " " + hourText : dayText;
            if (hours > 0) return rest > 0 ? hourText + " " + rest + " min" : hourText;
            return rest + " min";
        }
    }
}
