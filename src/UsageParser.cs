using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ClaudeUsageBar
{
    /// <summary>One limit: how much was used and when it resets.</summary>
    public sealed class UsageWindow
    {
        public double Percent;
        public DateTime? ResetsAt;
    }

    public sealed class UsageSnapshot
    {
        public UsageWindow Session;
        public UsageWindow Week;
    }

    /// <summary>
    /// Reads the text printed by "claude -p /usage". The relevant lines look like this:
    ///   Current session: 4% used · 1h 25m of 5h · resets Dec 27, 5:30pm (America/New_York)
    ///   Current week (all models): 29% used · day 2 of 7 · resets Jan 2, 2027, 8am (America/New_York)
    /// </summary>
    public static class UsageParser
    {
        static readonly Regex LinePattern = new Regex(
            @"^Current\s+(?<name>session|week\s+\(all models\)|week)\s*:\s*(?<pct>\d+(?:\.\d+)?)\s*%\s*used(?<rest>.*)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly Regex ResetPattern = new Regex(
            @"\bresets\s+(?:at\s+|on\s+)?(?<when>[^(·]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly Regex WhenPattern = new Regex(
            @"^(?:(?<mon>[a-z]{3})[a-z]*\.?\s+(?<day>\d{1,2})(?:,\s*(?<year>\d{4}))?,?\s+(?:at\s+)?)?(?<h>\d{1,2})(?::(?<m>\d{2}))?\s*(?<ap>am|pm)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        const string Months = "janfebmaraprmayjunjulaugsepoctnovdec";

        /// <returns>null if the text does not contain both limits.</returns>
        public static UsageSnapshot Parse(string text, DateTime now)
        {
            if (string.IsNullOrEmpty(text)) return null;

            var snapshot = new UsageSnapshot();
            foreach (string raw in text.Split('\n'))
            {
                Match line = LinePattern.Match(raw.Trim());
                if (!line.Success) continue;

                var window = new UsageWindow();
                window.Percent = Math.Max(0, Math.Min(100,
                    double.Parse(line.Groups["pct"].Value, CultureInfo.InvariantCulture)));

                Match reset = ResetPattern.Match(line.Groups["rest"].Value);
                if (reset.Success) window.ResetsAt = ParseWhen(reset.Groups["when"].Value.Trim(), now);

                bool isSession = line.Groups["name"].Value.StartsWith("s", StringComparison.OrdinalIgnoreCase);
                if (isSession) snapshot.Session = window;
                else snapshot.Week = window;
            }
            return snapshot.Session != null && snapshot.Week != null ? snapshot : null;
        }

        /// <summary>The CLI prints local time; the year shows up only when it differs from the current one.</summary>
        public static DateTime? ParseWhen(string text, DateTime now)
        {
            Match m = WhenPattern.Match(text);
            if (!m.Success) return null;

            int hour = int.Parse(m.Groups["h"].Value, CultureInfo.InvariantCulture);
            int minute = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
            if (m.Groups["ap"].Success)
            {
                if (hour < 1 || hour > 12) return null;
                bool pm = m.Groups["ap"].Value.Equals("pm", StringComparison.OrdinalIgnoreCase);
                hour = hour % 12 + (pm ? 12 : 0);
            }
            if (hour > 23 || minute > 59) return null;

            if (!m.Groups["mon"].Success)
            {
                DateTime today = now.Date.AddHours(hour).AddMinutes(minute);
                return today < now.AddMinutes(-5) ? today.AddDays(1) : today;
            }

            int index = Months.IndexOf(m.Groups["mon"].Value.ToLowerInvariant(), StringComparison.Ordinal);
            if (index < 0 || index % 3 != 0) return null;
            int month = index / 3 + 1;
            int day = int.Parse(m.Groups["day"].Value, CultureInfo.InvariantCulture);
            bool hasYear = m.Groups["year"].Success;
            int year = hasYear ? int.Parse(m.Groups["year"].Value, CultureInfo.InvariantCulture) : now.Year;
            // Without a year, a date far in the past means next year (December 31 -> January 1).
            if (!hasYear && month < now.Month - 6) year++;
            if (year < 1 || year > 9998 || day < 1 || day > DateTime.DaysInMonth(year, month)) return null;

            return new DateTime(year, month, day, hour, minute, 0);
        }
    }
}
