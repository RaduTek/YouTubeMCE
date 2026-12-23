using System;
using System.Collections.Generic;
using System.Globalization;

namespace YouTubeMCE
{
    /// <summary>Text formatting shared by the models.</summary>
    public static class Format
    {
        public static string Duration(int seconds)
        {
            if (seconds <= 0) return "";
            TimeSpan t = TimeSpan.FromSeconds(seconds);
            return t.TotalHours >= 1
                ? ((int)t.TotalHours) + ":" + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00")
                : t.Minutes + ":" + t.Seconds.ToString("00");
        }

        public static string Count(long value, string singular, string plural)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture) + " " + (value == 1 ? singular : plural);
        }

        /// <summary>1234567 becomes "1.2M".</summary>
        public static string Short(long value)
        {
            if (value >= 1000000000) return Scaled(value / 1e9, "B");
            if (value >= 1000000) return Scaled(value / 1e6, "M");
            if (value >= 1000) return Scaled(value / 1e3, "K");
            return value.ToString(CultureInfo.CurrentCulture);
        }

        private static string Scaled(double value, string suffix)
        {
            // Rounded down, so 999,999 is "999K" and not "1000K".
            double shown = value < 10 ? Math.Floor(value * 10) / 10 : Math.Floor(value);
            return shown.ToString("0.#", CultureInfo.CurrentCulture) + suffix;
        }

        /// <summary>"3 years ago". Most dates from BackTube are only this precise.</summary>
        public static string Ago(DateTime? date, DateTime now)
        {
            if (date == null) return "";
            double days = (now.ToUniversalTime() - date.Value.ToUniversalTime()).TotalDays;
            if (days < 0) days = 0;
            // Half a day of slack: a server that says "2 years ago" sends exactly 730 days.
            if (days >= 364.5) return Unit((int)((days + 0.5) / 365), "year");
            if (days >= 29.5) return Unit((int)((days + 0.5) / 30), "month");
            if (days >= 7) return Unit((int)(days / 7), "week");
            if (days >= 1) return Unit((int)days, "day");
            double hours = days * 24;
            if (hours >= 1) return Unit((int)hours, "hour");
            return "just now";
        }

        private static string Unit(int count, string unit)
        {
            return count + " " + unit + (count == 1 ? "" : "s") + " ago";
        }

        /// <summary>
        /// Whether the text has letters that Media Center's font doesn't have, such as Korean, Thai,
        /// symbols or emoji. Windows takes them from another font, and that makes the whole line taller.
        /// </summary>
        public static bool HasTallLetters(string text)
        {
            foreach (char c in text)
            {
                // Latin, Greek and Cyrillic, then their extensions and punctuation.
                if (c >= '\u0530' && (c < '\u1E00' || c >= '\u2190')) return true;
            }
            return false;
        }

        /// <summary>Joins the non-empty parts with a separator.</summary>
        public static string Join(params string[] parts)
        {
            var used = new List<string>();
            foreach (string part in parts) if (!string.IsNullOrEmpty(part)) used.Add(part);
            return string.Join("  |  ", used.ToArray());
        }
    }
}
