using System;
using System.Collections.Generic;
using System.Linq;
using BCRacetiming.Core.Jaguar;

namespace BCRacetiming.Core.Ranking
{
    public enum TimeBasis { Gun, Chip }

    public class RankedResult
    {
        public RaceDataRow Racer { get; set; }
        public string Race { get; set; }
        public TimeSpan GunTime { get; set; }
        public TimeSpan ChipTime { get; set; }
        public int OverallPlace { get; set; }
        public int GenderPlace { get; set; }
        public string AgeGroup { get; set; }
        public int? AgeGroupNo { get; set; }
        public int? AgeGroupPlace { get; set; }
        /// <summary>True when the racer was left out of age-group awards as a top overall finisher.</summary>
        public bool ExcludedFromAgeGroup { get; set; }
    }

    /// <summary>
    /// Computes finishers and places. A finisher has a name, a finish time and a division that
    /// is not DNF/DNS/DQ, regardless of LastSeen (George: stray chip reads happen).
    /// </summary>
    public static class Ranker
    {
        public static bool IsFinisher(RaceDataRow r, EventSettings settings)
        {
            if (!r.HasName || !r.Finish.HasValue || string.IsNullOrEmpty(r.Division)) return false;
            if (Division.IsStatusName(r.Division)) return false;
            var d = settings == null ? null : settings.FindDivision(r.Division);
            return d == null || !d.IsStatusDivision;
        }

        /// <summary>Gun time; falls back to chip time when the racer has no gun start (seen in tri data).</summary>
        public static TimeSpan? GunTime(RaceDataRow r)
        {
            return RawGunTime(r) ?? RawChipTime(r);
        }

        /// <summary>Chip time; falls back to gun time when there was no start mat.</summary>
        public static TimeSpan? ChipTime(RaceDataRow r)
        {
            return RawChipTime(r) ?? RawGunTime(r);
        }

        private static TimeSpan? RawGunTime(RaceDataRow r)
        {
            return r.GunElapsed ?? JaguarTime.Elapsed(r.GunStart, r.Finish);
        }

        private static TimeSpan? RawChipTime(RaceDataRow r)
        {
            return r.ChipElapsed ?? JaguarTime.Elapsed(r.ChipStart, r.Finish);
        }

        public static List<RankedResult> Rank(IEnumerable<RaceDataRow> rows, EventSettings settings, TimeBasis basis = TimeBasis.Gun)
        {
            settings = settings ?? new EventSettings();
            var results = new List<RankedResult>();
            foreach (var r in rows)
            {
                if (!IsFinisher(r, settings)) continue;
                var gun = GunTime(r);
                if (!gun.HasValue) continue;
                results.Add(new RankedResult { Racer = r, Race = r.Division, GunTime = gun.Value, ChipTime = ChipTime(r) ?? gun.Value });
            }

            Func<RankedResult, TimeSpan> key = x => basis == TimeBasis.Gun ? x.GunTime : x.ChipTime;

            foreach (var race in results.GroupBy(x => x.Race, StringComparer.OrdinalIgnoreCase))
            {
                AssignPlaces(race, key, (x, p) => x.OverallPlace = p);
                foreach (var g in race.GroupBy(x => x.Racer.Gender ?? "?"))
                    AssignPlaces(g, key, (x, p) => x.GenderPlace = p);

                var div = settings.FindDivision(race.Key);
                char set = div == null ? 'A' : div.AgeGroupSet;
                var setSettings = settings.SetSettings.FirstOrDefault(s => s.Set == set);

                foreach (var x in race)
                {
                    var ag = FindAgeGroup(settings, set, x.Racer);
                    if (ag != null) { x.AgeGroup = ag.Label; x.AgeGroupNo = ag.GroupNo; }
                    if (setSettings != null)
                    {
                        int exclude = x.Racer.Gender == "F" ? setSettings.FemaleTopExclude : setSettings.MaleTopExclude;
                        x.ExcludedFromAgeGroup = exclude > 0 && x.GenderPlace <= exclude;
                    }
                }
                foreach (var g in race.Where(x => x.AgeGroup != null && !x.ExcludedFromAgeGroup)
                                      .GroupBy(x => (x.Racer.Gender ?? "?") + "|" + x.AgeGroup))
                    AssignPlaces(g, key, (x, p) => x.AgeGroupPlace = p);
            }
            return results.OrderBy(x => x.Race).ThenBy(x => x.OverallPlace).ToList();
        }

        public static AgeGroup FindAgeGroup(EventSettings settings, char set, RaceDataRow r)
        {
            if (!r.Age.HasValue || r.Gender == null) return null;
            return settings.AgeGroups.Where(a => a.Set == set && a.Gender == r.Gender && a.Contains(r.Age.Value))
                                     .OrderBy(a => a.GroupNo).FirstOrDefault();
        }

        /// <summary>Standard competition ranking: equal times share a place (1, 2, 2, 4).</summary>
        private static void AssignPlaces(IEnumerable<RankedResult> group, Func<RankedResult, TimeSpan> key, Action<RankedResult, int> set)
        {
            int place = 0, index = 0;
            TimeSpan? last = null;
            foreach (var x in group.OrderBy(key).ThenBy(x => x.Racer.Bib))
            {
                index++;
                var k = key(x);
                if (last == null || k != last.Value) place = index;
                last = k;
                set(x, place);
            }
        }
    }
}
