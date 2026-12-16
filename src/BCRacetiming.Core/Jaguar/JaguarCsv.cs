using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BCRacetiming.Core.Jaguar
{
    /// <summary>
    /// Low-level reader for Jaguar V7 CSV files: UTF-8 with BOM, CRLF, no header row,
    /// no quoting, blank text stored as a single space, optional footer line.
    /// </summary>
    public static class JaguarCsv
    {
        public static IEnumerable<string[]> ReadRows(string text)
        {
            if (text == null) yield break;
            if (text.Length > 0 && text[0] == '﻿') text = text.Substring(1);
            using (var reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Trim().Length == 0) continue;
                    yield return line.Split(',');
                }
            }
        }

        public static string ReadAllText(Stream stream)
        {
            using (var reader = new StreamReader(stream, new UTF8Encoding(false), true))
                return reader.ReadToEnd();
        }

        public static string Text(string[] row, int oneBasedColumn)
        {
            int i = oneBasedColumn - 1;
            if (i < 0 || i >= row.Length) return null;
            var v = row[i].Trim();
            return v.Length == 0 ? null : v;
        }

        public static int Int(string[] row, int oneBasedColumn)
        {
            int value;
            return int.TryParse(Text(row, oneBasedColumn), out value) ? value : 0;
        }

        public static bool IsInt(string s)
        {
            int dummy;
            return int.TryParse(s == null ? null : s.Trim(), out dummy);
        }
    }

    /// <summary>Jaguar time values: "HH:mm:ss.fff" or "0" when unset.</summary>
    public static class JaguarTime
    {
        public static TimeSpan? Parse(string value)
        {
            if (value == null) return null;
            value = value.Trim();
            if (value.Length == 0 || value == "0") return null;
            var parts = value.Split(':');
            if (parts.Length != 3) return null;
            int h, m;
            double s;
            if (!int.TryParse(parts[0], out h) || !int.TryParse(parts[1], out m) ||
                !double.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out s))
                return null;
            var ts = new TimeSpan(0, h, m, 0).Add(TimeSpan.FromMilliseconds(Math.Round(s * 1000)));
            return ts == TimeSpan.Zero ? (TimeSpan?)null : ts;
        }

        public static string Format(TimeSpan? value)
        {
            if (!value.HasValue) return "";
            var t = value.Value;
            return string.Format("{0:00}:{1:00}:{2:00}.{3:000}", (int)t.TotalHours, t.Minutes, t.Seconds, t.Milliseconds);
        }

        /// <summary>Results display: tenths, truncated, no leading zero hours (21:20.7, 1:05:22.4).</summary>
        public static string Display(TimeSpan? value)
        {
            if (!value.HasValue) return "";
            var t = value.Value;
            int tenths = t.Milliseconds / 100;
            return t.TotalHours >= 1
                ? string.Format("{0}:{1:00}:{2:00}.{3}", (int)t.TotalHours, t.Minutes, t.Seconds, tenths)
                : string.Format("{0}:{1:00}.{2}", t.Minutes, t.Seconds, tenths);
        }

        /// <summary>Difference between two times of day, allowing a race to cross midnight.</summary>
        public static TimeSpan? Elapsed(TimeSpan? start, TimeSpan? finish)
        {
            if (!start.HasValue || !finish.HasValue) return null;
            var d = finish.Value - start.Value;
            if (d < TimeSpan.Zero) d += TimeSpan.FromDays(1);
            return d;
        }
    }
}
