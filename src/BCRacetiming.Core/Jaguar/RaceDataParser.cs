using System.Collections.Generic;
using System.Linq;
using C = BCRacetiming.Core.Jaguar.RaceDataColumns;

namespace BCRacetiming.Core.Jaguar
{
    public static class RaceDataParser
    {
        public static List<RaceDataRow> Parse(string text)
        {
            var result = new Dictionary<int, RaceDataRow>();
            foreach (var row in JaguarCsv.ReadRows(text))
            {
                if (!JaguarCsv.IsInt(row[0])) continue;   // footer or junk
                var r = ParseRow(row);
                if (r.Bib <= 0) continue;
                result[r.Bib] = r;                         // last row for a bib wins
            }
            return result.Values.OrderBy(r => r.Bib).ToList();
        }

        public static RaceDataRow ParseRow(string[] row)
        {
            var r = new RaceDataRow
            {
                Bib = JaguarCsv.Int(row, C.Bib),
                FirstName = JaguarCsv.Text(row, C.FirstName),
                LastName = JaguarCsv.Text(row, C.LastName),
                GunStart = JaguarTime.Parse(JaguarCsv.Text(row, C.GunStart)),
                ChipStart = JaguarTime.Parse(JaguarCsv.Text(row, C.ChipStart)),
                Adjustment = JaguarTime.Parse(JaguarCsv.Text(row, C.Adjustment)),
                Finish = JaguarTime.Parse(JaguarCsv.Text(row, C.Finish)),
                GunElapsed = JaguarTime.Parse(JaguarCsv.Text(row, C.GunElapsed)),
                ChipElapsed = JaguarTime.Parse(JaguarCsv.Text(row, C.ChipElapsed)),
                Division = JaguarCsv.Text(row, C.Division),
                Gender = NormalizeGender(JaguarCsv.Text(row, C.Gender)),
                City = JaguarCsv.Text(row, C.City),
                State = JaguarCsv.Text(row, C.State),
                TeamName = JaguarCsv.Text(row, C.TeamName),
                TeamOrder = JaguarCsv.Text(row, C.TeamOrder),
                Chip = JaguarCsv.Text(row, C.Chip),
                RegistrationId = JaguarCsv.Text(row, C.IYRaceId),
                LastSeen = JaguarCsv.Text(row, C.LastSeen),
            };
            int age = JaguarCsv.Int(row, C.Age);
            r.Age = age > 0 ? age : (int?)null;
            for (int i = 0; i < RaceDataRow.SplitCount; i++)
                r.Splits[i] = JaguarTime.Parse(JaguarCsv.Text(row, C.Split1 + i));
            return r;
        }

        private static string NormalizeGender(string g)
        {
            if (g == null) return null;
            g = g.ToUpperInvariant();
            if (g.StartsWith("M")) return "M";
            if (g.StartsWith("F") || g.StartsWith("W")) return "F";
            return g;
        }
    }
}
