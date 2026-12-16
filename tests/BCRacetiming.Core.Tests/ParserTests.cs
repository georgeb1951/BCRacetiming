using System;
using System.Linq;
using BCRacetiming.Core.Jaguar;
using Xunit;

namespace BCRacetiming.Core.Tests
{
    public class ParserTests
    {
        [Fact]
        public void Parses_all_5k_bibs()
        {
            var rows = RaceDataParser.Parse(Fixture.Read("5k_CurrentRaceDataV7.csv"));
            Assert.Equal(82, rows.Count);
            var r = rows.Single(x => x.Bib == 2304);
            Assert.Equal("M", r.Gender);
            Assert.Equal(29, r.Age);
            Assert.Equal("5K", r.Division);
            Assert.Equal(TimeSpan.Parse("09:00:03.308"), r.GunStart);
            Assert.Null(r.ChipStart);
            Assert.Equal(TimeSpan.Parse("09:21:24.026"), r.Finish);
            Assert.Equal(TimeSpan.Parse("00:21:20.718"), r.GunElapsed);
            Assert.Equal("Brush", r.City);
            Assert.Equal("CO", r.State);
            Assert.Equal("Finish", r.LastSeen);
        }

        [Fact]
        public void Unassigned_bib_has_no_name()
        {
            var rows = RaceDataParser.Parse(Fixture.Read("5k_CurrentRaceDataV7.csv"));
            Assert.False(rows.Single(x => x.Bib == 610).HasName);
        }

        [Fact]
        public void Empty_file_gives_no_rows()
        {
            Assert.Empty(RaceDataParser.Parse("﻿"));
        }

        [Fact]
        public void Parses_divisions_with_age_group_set()
        {
            var d = SettingsParser.ParseDivisions(Fixture.Read("pbrbv_DivisionsV7.csv"));
            Assert.Equal(7, d.Count);
            Assert.Equal('B', d.Single(x => x.Name == "VPBR").AgeGroupSet);
            Assert.Equal('C', d.Single(x => x.Name == "44k Classic").AgeGroupSet);
            var five = SettingsParser.ParseDivisions(Fixture.Read("5k_DivisionsV7.csv"));
            Assert.True(five.Single(x => x.Name == "DNS").IsStatusDivision);
            Assert.False(five.Single(x => x.Name == "5K").IsStatusDivision);
        }

        [Fact]
        public void Age_groups_are_split_into_sets_A_to_G()
        {
            var s = Fixture.Settings("pbrbv");
            string[] Labels(char set) => s.AgeGroups.Where(a => a.Set == set && a.Gender == "M").OrderBy(a => a.GroupNo).Select(a => a.Label).ToArray();
            Assert.Equal("Male 13 and Under", Labels('A')[0]);
            Assert.Equal("Male 14 to 18", Labels('A')[1]);
            Assert.Equal("Male 9 and Under", Labels('B')[0]);
            Assert.Equal("Male 10 to 14", Labels('B')[1]);
            Assert.Equal("Male 15 to 19", Labels('C')[0]);
            Assert.Equal("Male 1-100", Labels('D')[0]);
            Assert.Equal(7, s.SetSettings.Count);
        }

        [Fact]
        public void Time_parsing_handles_zero_and_midnight()
        {
            Assert.Null(JaguarTime.Parse("0"));
            Assert.Null(JaguarTime.Parse("00:00:00.000"));
            Assert.Equal(TimeSpan.FromMinutes(10), JaguarTime.Elapsed(TimeSpan.Parse("23:55:00"), TimeSpan.Parse("00:05:00")));
        }
    }
}
