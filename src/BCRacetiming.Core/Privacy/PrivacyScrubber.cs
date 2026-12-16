using System.Linq;
using System.Text;
using BCRacetiming.Core.Jaguar;

namespace BCRacetiming.Core.Privacy
{
    /// <summary>
    /// Blanks the private columns of a CurrentRaceDataV7.csv file (SMS phone, email, user fields)
    /// so they never leave the timing laptop. Everything else is left byte-for-byte as Jaguar wrote it.
    /// </summary>
    public static class PrivacyScrubber
    {
        public static string ScrubRaceData(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length);
            foreach (var row in JaguarCsv.ReadRows(text))
            {
                if (row.Length >= RaceDataColumns.Count && JaguarCsv.IsInt(row[0]))
                    foreach (var col in RaceDataColumns.Private) row[col - 1] = " ";
                sb.Append(string.Join(",", row)).Append("\r\n");
            }
            return sb.ToString();
        }

        public static bool ContainsPrivateData(string text)
        {
            return JaguarCsv.ReadRows(text).Any(row => row.Length >= RaceDataColumns.Count && JaguarCsv.IsInt(row[0]) &&
                RaceDataColumns.Private.Any(c => !string.IsNullOrWhiteSpace(row[c - 1])));
        }
    }
}
