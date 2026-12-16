using System;
using System.Collections.Generic;
using System.Linq;
using BCRacetiming.Core.Jaguar;

namespace BCRacetiming.Core.Merge
{
    /// <summary>The latest file received from one laptop.</summary>
    public class LaptopSnapshot
    {
        public string LaptopName { get; set; }
        public LaptopRole Role { get; set; }
        public DateTime ReceivedUtc { get; set; }
        public IList<RaceDataRow> Rows { get; set; }
    }

    /// <summary>
    /// Merges the latest file from every laptop into one row per bib.
    /// Rules (agreed with George, 2026-12-15):
    ///  - everything keys on bib;
    ///  - roster fields (name, age, gender, division, team...) come from Reporting, then Finish,
    ///    then any laptop that has them (split laptops may have no racer info);
    ///  - a timing point's own laptop wins for its time (Start laptop for starts, SplitN laptop for
    ///    split N); otherwise Reporting, then Finish, then any laptop with a value;
    ///  - finish time and Jaguar-calculated elapsed times come from Reporting, then Finish.
    /// </summary>
    public static class ResultMerger
    {
        public static List<RaceDataRow> Merge(IEnumerable<LaptopSnapshot> snapshots)
        {
            var snaps = snapshots.Where(s => s != null && s.Rows != null).ToList();
            var byBib = new Dictionary<int, List<Tuple<LaptopSnapshot, RaceDataRow>>>();
            foreach (var s in snaps)
                foreach (var r in s.Rows)
                {
                    List<Tuple<LaptopSnapshot, RaceDataRow>> list;
                    if (!byBib.TryGetValue(r.Bib, out list)) byBib[r.Bib] = list = new List<Tuple<LaptopSnapshot, RaceDataRow>>();
                    list.Add(Tuple.Create(s, r));
                }

            var merged = new List<RaceDataRow>();
            foreach (var kv in byBib.OrderBy(k => k.Key))
                merged.Add(MergeBib(kv.Key, kv.Value));
            return merged;
        }

        private static int MasterRank(LaptopSnapshot s)
        {
            switch (s.Role.Kind)
            {
                case LaptopRoleKind.Reporting: return 0;
                case LaptopRoleKind.Finish: return 1;
                default: return 2;
            }
        }

        private static RaceDataRow MergeBib(int bib, List<Tuple<LaptopSnapshot, RaceDataRow>> sources)
        {
            // Masters first (Reporting, Finish), newest first within the same rank.
            var ordered = sources.OrderBy(t => MasterRank(t.Item1)).ThenByDescending(t => t.Item1.ReceivedUtc).ToList();
            var rows = ordered.Select(t => t.Item2).ToList();
            var m = new RaceDataRow { Bib = bib };

            var roster = rows.FirstOrDefault(r => r.HasName) ?? rows[0];
            m.FirstName = roster.FirstName;
            m.LastName = roster.LastName;
            m.Age = roster.Age ?? rows.Select(r => r.Age).FirstOrDefault(a => a.HasValue);
            m.Gender = roster.Gender ?? First(rows, r => r.Gender);
            m.Division = roster.Division ?? First(rows, r => r.Division);
            m.City = roster.City;
            m.State = roster.State;
            m.TeamName = roster.TeamName;
            m.TeamOrder = roster.TeamOrder;
            m.Chip = roster.Chip ?? First(rows, r => r.Chip);
            m.RegistrationId = roster.RegistrationId ?? First(rows, r => r.RegistrationId);

            var masters = ordered.Where(t => t.Item1.Role.IsMaster).Select(t => t.Item2).ToList();
            m.LastSeen = First(masters, r => r.LastSeen) ?? First(rows, r => r.LastSeen);

            m.GunStart = Owned(ordered, LaptopRoleKind.Start, 0, r => r.GunStart);
            m.ChipStart = Owned(ordered, LaptopRoleKind.Start, 0, r => r.ChipStart);
            for (int i = 0; i < RaceDataRow.SplitCount; i++)
            {
                int idx = i;
                m.Splits[i] = Owned(ordered, LaptopRoleKind.Split, i + 1, r => r.Splits[idx]);
            }

            var finishSource = masters.FirstOrDefault(r => r.Finish.HasValue) ?? rows.FirstOrDefault(r => r.Finish.HasValue);
            if (finishSource != null)
            {
                m.Finish = finishSource.Finish;
                m.Adjustment = finishSource.Adjustment;
                m.GunElapsed = finishSource.GunElapsed;
                m.ChipElapsed = finishSource.ChipElapsed;
            }
            return m;
        }

        private static TimeSpan? Owned(List<Tuple<LaptopSnapshot, RaceDataRow>> ordered, LaptopRoleKind kind, int splitNo,
            Func<RaceDataRow, TimeSpan?> pick)
        {
            var owner = ordered.FirstOrDefault(t => t.Item1.Role.Kind == kind && t.Item1.Role.SplitNo == splitNo && pick(t.Item2).HasValue);
            if (owner != null) return pick(owner.Item2);
            return ordered.Select(t => pick(t.Item2)).FirstOrDefault(v => v.HasValue);
        }

        private static string First(IEnumerable<RaceDataRow> rows, Func<RaceDataRow, string> pick)
        {
            return rows.Select(pick).FirstOrDefault(v => !string.IsNullOrEmpty(v));
        }
    }
}
