using System.Linq;
using BCRacetiming.Core.Jaguar;
using BCRacetiming.Core.Ranking;
using Xunit;

namespace BCRacetiming.Core.Tests
{
    public class RankingTests
    {
        private static System.Collections.Generic.List<RankedResult> Rank5k()
        {
            var rows = RaceDataParser.Parse(Fixture.Read("5k_CurrentRaceDataV7.csv"));
            return Ranker.Rank(rows, Fixture.Settings("5k"));
        }

        [Fact]
        public void Dns_division_is_excluded_even_when_last_seen_is_finish()
        {
            Assert.DoesNotContain(Rank5k(), x => x.Racer.Bib == 2353);
        }

        [Fact]
        public void Finish_time_with_blank_last_seen_still_counts()
        {
            Assert.Contains(Rank5k(), x => x.Racer.Bib == 2377);
        }

        [Fact]
        public void Unassigned_bib_and_no_finish_are_excluded()
        {
            var r = Rank5k();
            Assert.DoesNotContain(r, x => x.Racer.Bib == 610);
            Assert.DoesNotContain(r, x => x.Racer.Bib == 2311);
        }

        [Fact]
        public void Overall_and_gender_places()
        {
            var r = Rank5k();
            var first = r.Single(x => x.OverallPlace == 1);
            Assert.Equal(2376, first.Racer.Bib);       // 16:42.729
            Assert.Equal(1, first.GenderPlace);
            Assert.Equal(1, r.Count(x => x.Racer.Gender == "F" && x.GenderPlace == 1));
            Assert.Equal(Enumerable.Range(1, r.Count), r.Select(x => x.OverallPlace).OrderBy(p => p));
        }

        [Fact]
        public void Age_groups_use_the_division_set()
        {
            var r = Rank5k();
            Assert.Equal("20 to 29", r.Single(x => x.Racer.Bib == 2304).AgeGroup);
            Assert.Equal("9 and Under", r.Single(x => x.Racer.Bib == 2323).AgeGroup);
            Assert.All(r.Where(x => x.AgeGroup != null && !x.ExcludedFromAgeGroup), x => Assert.NotNull(x.AgeGroupPlace));
        }
    

        [Fact]
        public void Chip_only_racer_still_ranks()
        {
            // Shape of a real Jaguar tri row: no gun start, chip start, 4 splits, chip elapsed, private columns blank.
            var line = "8,Test,Racer,0,17:46:59.958,17:51:09.888,17:53:54.671,17:54:00.296,17:54:31.770,0,0,0,0,0,0,0,17:57:22.449,0,00:10:22.491,11,Kids Tri 11-14,M,Littleton,CO, , , , , , , , ,4121925, ";
            var row = RaceDataParser.Parse(line).Single();
            Assert.Equal(System.TimeSpan.Parse("17:54:31.770"), row.Splits[3]);
            var r = Ranker.Rank(new[] { row }, null).Single();
            Assert.Equal(System.TimeSpan.Parse("00:10:22.491"), r.GunTime);
            Assert.Equal(1, r.OverallPlace);
        }
    }
}
