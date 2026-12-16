using System;

namespace BCRacetiming.Core.Jaguar
{
    /// <summary>
    /// One bib from CurrentRaceDataV7.csv (34 columns). Private columns (SMS phone, email,
    /// user fields) are deliberately not modelled so they can never reach the database.
    /// </summary>
    public class RaceDataRow
    {
        public const int SplitCount = 10;

        public int Bib { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public TimeSpan? GunStart { get; set; }
        public TimeSpan? ChipStart { get; set; }
        public TimeSpan?[] Splits { get; set; } = new TimeSpan?[SplitCount];
        public TimeSpan? Adjustment { get; set; }
        public TimeSpan? Finish { get; set; }
        public TimeSpan? GunElapsed { get; set; }
        public TimeSpan? ChipElapsed { get; set; }
        public int? Age { get; set; }
        public string Division { get; set; }
        public string Gender { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string TeamName { get; set; }
        public string TeamOrder { get; set; }
        public string Chip { get; set; }
        public string RegistrationId { get; set; }
        public string LastSeen { get; set; }

        public bool HasName
        {
            get { return !string.IsNullOrEmpty(FirstName) || !string.IsNullOrEmpty(LastName); }
        }
    }

    /// <summary>Column positions (1-based) in CurrentRaceDataV7.csv.</summary>
    public static class RaceDataColumns
    {
        public const int Bib = 1, FirstName = 2, LastName = 3, GunStart = 4, ChipStart = 5,
            Split1 = 6, Adjustment = 16, Finish = 17, GunElapsed = 18, ChipElapsed = 19,
            Age = 20, Division = 21, Gender = 22, City = 23, State = 24, TeamName = 25,
            TeamOrder = 26, SmsPhone = 27, Email = 28, Chip = 29, UserField1 = 30,
            UserField2 = 31, UserField3 = 32, IYRaceId = 33, LastSeen = 34, Count = 34;

        /// <summary>Columns that must never leave the timing laptop.</summary>
        public static readonly int[] Private = { SmsPhone, Email, UserField1, UserField2, UserField3 };
    }
}
