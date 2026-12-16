using System.Collections.Generic;
using System.Linq;

namespace BCRacetiming.Core.Jaguar
{
    /// <summary>A race within the event (Jaguar "division"), from DivisionsV7.csv.</summary>
    public class Division
    {
        public static readonly string[] StatusNames = { "DNF", "DNS", "DQ", "DSQ" };

        public int Number { get; set; }
        public string Name { get; set; }
        public char AgeGroupSet { get; set; }
        public string Mode { get; set; }

        public bool IsStatusDivision
        {
            get { return IsStatusName(Name); }
        }

        public static bool IsStatusName(string name)
        {
            return name != null && StatusNames.Contains(name.Trim().ToUpperInvariant());
        }
    }

    public class AgeGroup
    {
        public char Set { get; set; }
        public int GroupNo { get; set; }
        public string Gender { get; set; }
        public string Label { get; set; }
        public int MinAge { get; set; }
        public int MaxAge { get; set; }

        public bool Contains(int age)
        {
            return age >= MinAge && age <= MaxAge;
        }
    }

    /// <summary>
    /// The "Top Finishers and Masters" settings for one age-group set, from the 7 trailer rows
    /// of AgeGroupsV7.csv. Column order is not yet confirmed, so the raw values are kept and
    /// only TopExclude is interpreted (male = value 1, female = value 2, our best guess).
    /// </summary>
    public class AgeGroupSetSettings
    {
        public char Set { get; set; }
        public int[] Raw { get; set; } = new int[14];
        public int MaleTopExclude { get { return Raw[0]; } }
        public int FemaleTopExclude { get { return Raw[1]; } }
    }

    public class EventSettings
    {
        public List<Division> Divisions { get; set; } = new List<Division>();
        public List<AgeGroup> AgeGroups { get; set; } = new List<AgeGroup>();
        public List<AgeGroupSetSettings> SetSettings { get; set; } = new List<AgeGroupSetSettings>();

        public Division FindDivision(string name)
        {
            if (name == null) return null;
            return Divisions.FirstOrDefault(d => string.Equals(d.Name, name.Trim(), System.StringComparison.OrdinalIgnoreCase));
        }
    }

    public static class SettingsParser
    {
        public const int AgeGroupSets = 7;      // A..G
        public const int AgeGroupRows = 26;     // age-group numbers 0..25

        public static List<Division> ParseDivisions(string text)
        {
            var list = new List<Division>();
            foreach (var row in JaguarCsv.ReadRows(text))
            {
                if (!JaguarCsv.IsInt(row[0]) || row.Length < 3) continue;
                var name = JaguarCsv.Text(row, 2);
                if (name == null) continue;
                var set = JaguarCsv.Text(row, 3);
                list.Add(new Division
                {
                    Number = JaguarCsv.Int(row, 1),
                    Name = name,
                    AgeGroupSet = string.IsNullOrEmpty(set) ? 'A' : char.ToUpperInvariant(set[0]),
                    Mode = JaguarCsv.Text(row, 8),
                });
            }
            return list;
        }

        /// <summary>
        /// AgeGroupsV7.csv: 26 groups x 7 rows (one per set A..G), then 7 trailer rows of 14
        /// numbers (one per set), then a footer line.
        /// </summary>
        public static void ParseAgeGroups(string text, out List<AgeGroup> groups, out List<AgeGroupSetSettings> settings)
        {
            groups = new List<AgeGroup>();
            settings = new List<AgeGroupSetSettings>();
            var rows = JaguarCsv.ReadRows(text).Where(r => JaguarCsv.IsInt(r[0])).ToList();
            int groupRows = AgeGroupRows * AgeGroupSets;
            for (int i = 0; i < rows.Count && i < groupRows; i++)
            {
                var row = rows[i];
                char set = (char)('A' + (i % AgeGroupSets));
                int groupNo = JaguarCsv.Int(row, 1);
                AddGroup(groups, set, groupNo, "M", JaguarCsv.Text(row, 3), JaguarCsv.Int(row, 4), JaguarCsv.Int(row, 5));
                AddGroup(groups, set, groupNo, "F", JaguarCsv.Text(row, 6), JaguarCsv.Int(row, 7), JaguarCsv.Int(row, 8));
            }
            for (int s = 0; s < AgeGroupSets && groupRows + s < rows.Count; s++)
            {
                var row = rows[groupRows + s];
                var st = new AgeGroupSetSettings { Set = (char)('A' + s) };
                for (int c = 0; c < 14; c++) st.Raw[c] = JaguarCsv.Int(row, c + 1);
                settings.Add(st);
            }
        }

        private static void AddGroup(List<AgeGroup> groups, char set, int groupNo, string gender, string label, int min, int max)
        {
            if (label == null || max <= 0) return;
            groups.Add(new AgeGroup { Set = set, GroupNo = groupNo, Gender = gender, Label = label, MinAge = min, MaxAge = max });
        }
    }
}
