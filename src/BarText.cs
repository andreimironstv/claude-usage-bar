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

        /// <summary>Elapsed time in percent; null when the reset time is unknown.</summary>
        public static double? Elapsed(UsageWindow window, Limit limit, DateTime now)
        {
            if (window == null || window.ResetsAt == null) return null;
            TimeSpan length = limit == Limit.Session ? SessionLength : WeekLength;
            double left = Until(window.ResetsAt.Value, now).TotalSeconds / length.TotalSeconds;
            return Math.Max(0, Math.Min(100, 100 * (1 - left)));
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
            if (section.Reset.Length > 0) text += ", " + L.T("resets", "se resetează") + " " + section.Reset;
            return text;
        }

        public static string Percent(double value)
        {
            return value.ToString("0.#", Language) + "%";
        }

        public static string Elapsed(double percent, double elapsed)
        {
            string verdict = Math.Abs(percent - elapsed) < 2 ? L.T("on pace", "în ritm")
                : percent > elapsed ? L.T("over pace", "peste ritm") : L.T("under pace", "sub ritm");
            return Math.Round(elapsed) + "%, " + verdict;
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
