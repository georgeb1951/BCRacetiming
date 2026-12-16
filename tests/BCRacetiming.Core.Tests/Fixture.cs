using System.IO;
using BCRacetiming.Core.Jaguar;

namespace BCRacetiming.Core.Tests
{
    internal static class Fixture
    {
        public static string Read(string name) =>
            File.ReadAllText(Path.Combine(System.AppContext.BaseDirectory, "Fixtures", name));

        public static EventSettings Settings(string ev)
        {
            var s = new EventSettings { Divisions = SettingsParser.ParseDivisions(Read(ev + "_DivisionsV7.csv")) };
            SettingsParser.ParseAgeGroups(Read(ev + "_AgeGroupsV7.csv"), out var groups, out var sets);
            s.AgeGroups = groups;
            s.SetSettings = sets;
            return s;
        }
    }
}
