using System;
using System.Collections.Generic;
using System.Linq;
using BCRacetiming.Core.Jaguar;
using BCRacetiming.Core.Merge;
using BCRacetiming.Core.Privacy;
using Xunit;

namespace BCRacetiming.Core.Tests
{
    public class MergeAndPrivacyTests
    {
        private static string Row(int bib, string first, string split3, string finish, string email = " ")
        {
            var c = Enumerable.Repeat("0", 34).ToArray();
            c[0] = bib.ToString(); c[1] = first; c[2] = first == " " ? " " : "Racer";
            c[3] = "09:00:00.000"; c[7] = split3; c[16] = finish;
            c[19] = first == " " ? "0" : "40"; c[20] = first == " " ? " " : "10K"; c[21] = first == " " ? " " : "F";
            for (int i = 22; i < 33; i++) c[i] = " ";
            c[27] = email; c[33] = finish == "0" ? " " : "Finish";
            return string.Join(",", c);
        }

        [Fact]
        public void Split_laptop_time_wins_and_roster_comes_from_finish()
        {
            var finish = new LaptopSnapshot { LaptopName = "fin", Role = LaptopRole.Finish, ReceivedUtc = DateTime.UtcNow,
                Rows = RaceDataParser.Parse(Row(101, "Ann", "0", "09:45:00.000")) };
            var split = new LaptopSnapshot { LaptopName = "s3", Role = LaptopRole.Split(3), ReceivedUtc = DateTime.UtcNow,
                Rows = RaceDataParser.Parse(Row(101, " ", "09:20:00.000", "0") + "\r\n" + Row(102, " ", "09:21:00.000", "0")) };

            var merged = ResultMerger.Merge(new[] { split, finish });
            var ann = merged.Single(r => r.Bib == 101);
            Assert.Equal("Ann", ann.FirstName);
            Assert.Equal("10K", ann.Division);
            Assert.Equal(TimeSpan.Parse("09:20:00"), ann.Splits[2]);
            Assert.Equal(TimeSpan.Parse("09:45:00"), ann.Finish);
            Assert.False(merged.Single(r => r.Bib == 102).HasName);   // split-only bib, no roster yet
        }

        [Fact]
        public void Reporting_laptop_beats_finish_for_roster()
        {
            var finish = new LaptopSnapshot { Role = LaptopRole.Finish, Rows = RaceDataParser.Parse(Row(5, "Old", "0", "09:30:00.000")) };
            var report = new LaptopSnapshot { Role = LaptopRole.Reporting, Rows = RaceDataParser.Parse(Row(5, "Fixed", "0", "09:30:01.000")) };
            var m = ResultMerger.Merge(new[] { finish, report }).Single();
            Assert.Equal("Fixed", m.FirstName);
            Assert.Equal(TimeSpan.Parse("09:30:01"), m.Finish);
        }

        [Fact]
        public void Scrubber_removes_private_columns_only()
        {
            var text = "﻿" + Row(7, "Bea", "0", "09:40:00.000", "bea@example.com") + "\r\nDivision Settings File\r\n";
            Assert.True(PrivacyScrubber.ContainsPrivateData(text));
            var clean = PrivacyScrubber.ScrubRaceData(text);
            Assert.False(PrivacyScrubber.ContainsPrivateData(clean));
            Assert.DoesNotContain("example.com", clean);
            var r = RaceDataParser.Parse(clean).Single();
            Assert.Equal("Bea", r.FirstName);
            Assert.Equal(TimeSpan.Parse("09:40:00"), r.Finish);
        }

        [Theory]
        [InlineData("Start", "Start")]
        [InlineData("split 3", "Split3")]
        [InlineData("Finish", "Finish")]
        [InlineData("reporting", "Reporting")]
        public void Laptop_roles_parse(string input, string expected)
        {
            Assert.True(LaptopRole.TryParse(input, out var role));
            Assert.Equal(expected, role.ToString());
        }
    }
}
