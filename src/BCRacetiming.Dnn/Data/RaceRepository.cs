using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using BCRacetiming.Core.Jaguar;
using DotNetNuke.Common.Utilities;
using DotNetNuke.Data;

namespace BCRacetiming.Dnn.Data
{
    public class RaceEvent
    {
        public int EventId { get; set; }
        public int PortalId { get; set; }
        public string Name { get; set; }
        public DateTime EventDate { get; set; }
        public string Location { get; set; }
        public string UploadKey { get; set; }
        public bool IsLive { get; set; }
        public int RefreshSeconds { get; set; }
        public string RankBy { get; set; }
        public DateTime? LastDataUtc { get; set; }
    }

    public class StoredLaptopFile
    {
        public string LaptopName { get; set; }
        public string FileKind { get; set; }
        public string Role { get; set; }
        public string Content { get; set; }
        public string Sha256 { get; set; }
        public DateTime ReceivedUtc { get; set; }
    }

    public class UploadLogEntry
    {
        public DateTime ReceivedUtc { get; set; }
        public string LaptopName { get; set; }
        public string FileKind { get; set; }
        public string Role { get; set; }
        public int? RowsParsed { get; set; }
        public string Outcome { get; set; }
    }

    public class LaptopStatus
    {
        public string LaptopName { get; set; }
        public string Role { get; set; }
        public DateTime LastSeenUtc { get; set; }
        public DateTime? LastDataUtc { get; set; }
    }

    /// <summary>
    /// Plain ADO.NET against the DNN database. Table names get the site's databaseOwner and
    /// objectQualifier, exactly as the SqlDataProvider install script created them.
    /// </summary>
    public class RaceRepository
    {
        private readonly string _connectionString;
        private readonly string _prefix;

        public RaceRepository()
        {
            var provider = DataProvider.Instance();
            _connectionString = provider.ConnectionString;
            _prefix = provider.DatabaseOwner + provider.ObjectQualifier;
        }

        private string T(string table) { return _prefix + "BCRT_" + table; }

        private SqlConnection Open()
        {
            var c = new SqlConnection(_connectionString);
            c.Open();
            return c;
        }

        private static SqlCommand Cmd(SqlConnection c, string sql, SqlTransaction tx = null, params object[] args)
        {
            var cmd = new SqlCommand(sql, c, tx);
            for (int i = 0; i < args.Length; i++)
                cmd.Parameters.AddWithValue("@p" + i, args[i] ?? DBNull.Value);
            return cmd;
        }

        // ---------- events ----------

        public RaceEvent GetEvent(int eventId)
        {
            return QueryEvents("WHERE EventId = @p0", eventId).FirstOrDefault();
        }

        public List<RaceEvent> GetEvents(int portalId)
        {
            return QueryEvents("WHERE PortalId = @p0 ORDER BY EventDate DESC, EventId DESC", portalId);
        }

        private List<RaceEvent> QueryEvents(string where, params object[] args)
        {
            var list = new List<RaceEvent>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT EventId, PortalId, Name, EventDate, Location, UploadKey, IsLive, RefreshSeconds, RankBy, LastDataUtc FROM " + T("Event") + " " + where, null, args).ExecuteReader())
                while (r.Read())
                    list.Add(new RaceEvent
                    {
                        EventId = r.GetInt32(0), PortalId = r.GetInt32(1), Name = r.GetString(2), EventDate = r.GetDateTime(3),
                        Location = r.IsDBNull(4) ? null : r.GetString(4), UploadKey = r.GetString(5), IsLive = r.GetBoolean(6),
                        RefreshSeconds = r.GetInt32(7), RankBy = r.GetString(8), LastDataUtc = r.IsDBNull(9) ? (DateTime?)null : r.GetDateTime(9),
                    });
            return list;
        }

        public int AddEvent(RaceEvent e)
        {
            using (var c = Open())
                return Convert.ToInt32(Cmd(c, "INSERT INTO " + T("Event") + " (PortalId, Name, EventDate, Location, UploadKey, IsLive, RefreshSeconds, RankBy) OUTPUT INSERTED.EventId VALUES (@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7)",
                    null, e.PortalId, e.Name, e.EventDate, e.Location, e.UploadKey, e.IsLive, e.RefreshSeconds, e.RankBy ?? "Gun").ExecuteScalar());
        }

        public void UpdateEvent(RaceEvent e)
        {
            using (var c = Open())
                Cmd(c, "UPDATE " + T("Event") + " SET Name=@p1, EventDate=@p2, Location=@p3, IsLive=@p4, RefreshSeconds=@p5, RankBy=@p6 WHERE EventId=@p0",
                    null, e.EventId, e.Name, e.EventDate, e.Location, e.IsLive, e.RefreshSeconds, e.RankBy ?? "Gun").ExecuteNonQuery();
        }

        // ---------- laptop files and upload log ----------

        public StoredLaptopFile GetLaptopFile(int eventId, string laptop, string kind)
        {
            return GetLaptopFiles(eventId, kind).FirstOrDefault(f => string.Equals(f.LaptopName, laptop, StringComparison.OrdinalIgnoreCase));
        }

        public List<StoredLaptopFile> GetLaptopFiles(int eventId, string kind)
        {
            var list = new List<StoredLaptopFile>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT LaptopName, FileKind, Role, Content, Sha256, ReceivedUtc FROM " + T("LaptopFile") + " WHERE EventId=@p0 AND FileKind=@p1", null, eventId, kind).ExecuteReader())
                while (r.Read())
                    list.Add(new StoredLaptopFile { LaptopName = r.GetString(0), FileKind = r.GetString(1), Role = r.GetString(2), Content = r.GetString(3), Sha256 = r.GetString(4), ReceivedUtc = r.GetDateTime(5) });
            return list;
        }

        public void SaveLaptopFile(int eventId, StoredLaptopFile f)
        {
            using (var c = Open())
                Cmd(c, "MERGE " + T("LaptopFile") + " AS t USING (SELECT @p0 EventId, @p1 LaptopName, @p2 FileKind) AS s " +
                       "ON t.EventId=s.EventId AND t.LaptopName=s.LaptopName AND t.FileKind=s.FileKind " +
                       "WHEN MATCHED THEN UPDATE SET Role=@p3, Content=@p4, Sha256=@p5, ReceivedUtc=@p6 " +
                       "WHEN NOT MATCHED THEN INSERT (EventId, LaptopName, FileKind, Role, Content, Sha256, ReceivedUtc) VALUES (@p0,@p1,@p2,@p3,@p4,@p5,@p6);",
                    null, eventId, f.LaptopName, f.FileKind, f.Role, f.Content, f.Sha256, f.ReceivedUtc).ExecuteNonQuery();
        }

        public void LogUpload(int eventId, string laptop, string kind, string role, string sha, int? rows, string outcome)
        {
            using (var c = Open())
                Cmd(c, "INSERT INTO " + T("Upload") + " (EventId, LaptopName, FileKind, Role, Sha256, ReceivedUtc, RowsParsed, Outcome) VALUES (@p0,@p1,@p2,@p3,@p4,SYSUTCDATETIME(),@p5,@p6)",
                    null, eventId, laptop, kind, role, sha, rows, outcome).ExecuteNonQuery();
        }

        public List<UploadLogEntry> GetRecentUploads(int eventId, int count)
        {
            var list = new List<UploadLogEntry>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT TOP (@p1) ReceivedUtc, LaptopName, FileKind, Role, RowsParsed, Outcome FROM " + T("Upload") + " WHERE EventId=@p0 ORDER BY UploadId DESC", null, eventId, count).ExecuteReader())
                while (r.Read())
                    list.Add(new UploadLogEntry { ReceivedUtc = r.GetDateTime(0), LaptopName = r.GetString(1), FileKind = r.GetString(2), Role = r.GetString(3), RowsParsed = r.IsDBNull(4) ? (int?)null : r.GetInt32(4), Outcome = r.IsDBNull(5) ? null : r.GetString(5) });
            return list;
        }

        // ---------- laptop heartbeat ----------

        public void TouchLaptop(int eventId, string laptop, string role, bool newData)
        {
            using (var c = Open())
                Cmd(c, "MERGE " + T("Laptop") + " AS t USING (SELECT @p0 EventId, @p1 LaptopName) AS s " +
                       "ON t.EventId=s.EventId AND t.LaptopName=s.LaptopName " +
                       "WHEN MATCHED THEN UPDATE SET Role=@p2, LastSeenUtc=SYSUTCDATETIME(), LastDataUtc=CASE WHEN @p3=1 THEN SYSUTCDATETIME() ELSE t.LastDataUtc END " +
                       "WHEN NOT MATCHED THEN INSERT (EventId, LaptopName, Role, LastSeenUtc, LastDataUtc) VALUES (@p0,@p1,@p2,SYSUTCDATETIME(),CASE WHEN @p3=1 THEN SYSUTCDATETIME() END);",
                    null, eventId, laptop, role, newData ? 1 : 0).ExecuteNonQuery();
        }

        public List<LaptopStatus> GetLaptops(int eventId)
        {
            var list = new List<LaptopStatus>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT LaptopName, Role, LastSeenUtc, LastDataUtc FROM " + T("Laptop") + " WHERE EventId=@p0 ORDER BY LaptopName", null, eventId).ExecuteReader())
                while (r.Read())
                    list.Add(new LaptopStatus { LaptopName = r.GetString(0), Role = r.GetString(1), LastSeenUtc = r.GetDateTime(2), LastDataUtc = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3) });
            return list;
        }

        // ---------- settings ----------

        public void ReplaceDivisions(int eventId, IEnumerable<Division> divisions)
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                Cmd(c, "DELETE FROM " + T("Division") + " WHERE EventId=@p0", tx, eventId).ExecuteNonQuery();
                foreach (var d in divisions)
                    Cmd(c, "INSERT INTO " + T("Division") + " (EventId, DivisionNo, Name, AgeGroupSet, Mode) VALUES (@p0,@p1,@p2,@p3,@p4)",
                        tx, eventId, d.Number, d.Name, d.AgeGroupSet.ToString(), d.Mode).ExecuteNonQuery();
                tx.Commit();
            }
        }

        public void ReplaceAgeGroups(int eventId, IEnumerable<AgeGroup> groups, IEnumerable<AgeGroupSetSettings> sets)
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                Cmd(c, "DELETE FROM " + T("AgeGroup") + " WHERE EventId=@p0; DELETE FROM " + T("AgeGroupSet") + " WHERE EventId=@p0", tx, eventId).ExecuteNonQuery();
                foreach (var g in groups)
                    Cmd(c, "INSERT INTO " + T("AgeGroup") + " (EventId, SetLetter, GroupNo, Gender, Label, MinAge, MaxAge) VALUES (@p0,@p1,@p2,@p3,@p4,@p5,@p6)",
                        tx, eventId, g.Set.ToString(), g.GroupNo, g.Gender, g.Label, g.MinAge, g.MaxAge).ExecuteNonQuery();
                foreach (var s in sets)
                    Cmd(c, "INSERT INTO " + T("AgeGroupSet") + " (EventId, SetLetter, RawSettings) VALUES (@p0,@p1,@p2)",
                        tx, eventId, s.Set.ToString(), string.Join(",", s.Raw)).ExecuteNonQuery();
                tx.Commit();
            }
        }

        public EventSettings GetSettings(int eventId)
        {
            var s = new EventSettings();
            using (var c = Open())
            {
                using (var r = Cmd(c, "SELECT DivisionNo, Name, AgeGroupSet, Mode FROM " + T("Division") + " WHERE EventId=@p0", null, eventId).ExecuteReader())
                    while (r.Read())
                        s.Divisions.Add(new Division { Number = r.GetInt32(0), Name = r.GetString(1), AgeGroupSet = r.GetString(2)[0], Mode = r.IsDBNull(3) ? null : r.GetString(3) });
                using (var r = Cmd(c, "SELECT SetLetter, GroupNo, Gender, Label, MinAge, MaxAge FROM " + T("AgeGroup") + " WHERE EventId=@p0", null, eventId).ExecuteReader())
                    while (r.Read())
                        s.AgeGroups.Add(new AgeGroup { Set = r.GetString(0)[0], GroupNo = r.GetInt32(1), Gender = r.GetString(2), Label = r.GetString(3), MinAge = r.GetInt32(4), MaxAge = r.GetInt32(5) });
                using (var r = Cmd(c, "SELECT SetLetter, RawSettings FROM " + T("AgeGroupSet") + " WHERE EventId=@p0", null, eventId).ExecuteReader())
                    while (r.Read())
                    {
                        var st = new AgeGroupSetSettings { Set = r.GetString(0)[0] };
                        var parts = r.GetString(1).Split(',');
                        for (int i = 0; i < parts.Length && i < st.Raw.Length; i++) int.TryParse(parts[i], out st.Raw[i]);
                        s.SetSettings.Add(st);
                    }
            }
            return s;
        }

        // ---------- results ----------

        private static readonly string[] ResultColumns =
        {
            "EventId", "Bib", "FirstName", "LastName", "Gender", "Age", "Division", "City", "State", "TeamName", "RegistrationId",
            "GunStartMs", "ChipStartMs", "Split1Ms", "Split2Ms", "Split3Ms", "Split4Ms", "Split5Ms", "Split6Ms", "Split7Ms", "Split8Ms",
            "Split9Ms", "Split10Ms", "AdjustmentMs", "FinishMs", "GunElapsedMs", "ChipElapsedMs", "LastSeen", "UpdatedUtc",
        };

        /// <summary>Replaces an event's merged results in one transaction (bulk copy), then stamps LastDataUtc.</summary>
        public void ReplaceResults(int eventId, IList<RaceDataRow> rows)
        {
            var table = new DataTable();
            foreach (var col in ResultColumns) table.Columns.Add(col, ColumnType(col));
            var now = DateTime.UtcNow;
            foreach (var r in rows)
            {
                var values = new List<object>
                {
                    eventId, r.Bib, r.FirstName, r.LastName, r.Gender, r.Age, r.Division, r.City, r.State, r.TeamName, r.RegistrationId,
                    Ms(r.GunStart), Ms(r.ChipStart),
                };
                values.AddRange(r.Splits.Select(s => (object)Ms(s)));
                values.AddRange(new object[] { Ms(r.Adjustment), Ms(r.Finish), Ms(r.GunElapsed), Ms(r.ChipElapsed), r.LastSeen, now });
                table.Rows.Add(values.Select(v => v ?? DBNull.Value).ToArray());
            }

            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                Cmd(c, "DELETE FROM " + T("Result") + " WHERE EventId=@p0", tx, eventId).ExecuteNonQuery();
                using (var bulk = new SqlBulkCopy(c, SqlBulkCopyOptions.Default, tx) { DestinationTableName = T("Result") })
                {
                    foreach (var col in ResultColumns) bulk.ColumnMappings.Add(col, col);
                    bulk.WriteToServer(table);
                }
                Cmd(c, "UPDATE " + T("Event") + " SET LastDataUtc=@p1 WHERE EventId=@p0", tx, eventId, now).ExecuteNonQuery();
                tx.Commit();
            }
        }

        public List<RaceDataRow> GetResults(int eventId)
        {
            var list = new List<RaceDataRow>();
            using (var c = Open())
            using (var r = Cmd(c, "SELECT " + string.Join(",", ResultColumns) + " FROM " + T("Result") + " WHERE EventId=@p0", null, eventId).ExecuteReader())
                while (r.Read())
                {
                    Func<string, string> s = n => r[n] as string;
                    Func<string, TimeSpan?> t = n => r[n] is DBNull ? (TimeSpan?)null : TimeSpan.FromMilliseconds((int)r[n]);
                    var row = new RaceDataRow
                    {
                        Bib = (int)r["Bib"], FirstName = s("FirstName"), LastName = s("LastName"), Gender = s("Gender"),
                        Age = r["Age"] is DBNull ? (int?)null : (int)r["Age"], Division = s("Division"), City = s("City"), State = s("State"),
                        TeamName = s("TeamName"), RegistrationId = s("RegistrationId"), GunStart = t("GunStartMs"), ChipStart = t("ChipStartMs"),
                        Adjustment = t("AdjustmentMs"), Finish = t("FinishMs"), GunElapsed = t("GunElapsedMs"), ChipElapsed = t("ChipElapsedMs"),
                        LastSeen = s("LastSeen"),
                    };
                    for (int i = 0; i < RaceDataRow.SplitCount; i++) row.Splits[i] = t("Split" + (i + 1) + "Ms");
                    list.Add(row);
                }
            return list;
        }

        private static Type ColumnType(string col)
        {
            if (col == "UpdatedUtc") return typeof(DateTime);
            if (col == "EventId" || col == "Bib" || col == "Age" || col.EndsWith("Ms")) return typeof(int);
            return typeof(string);
        }

        private static int? Ms(TimeSpan? t)
        {
            return t.HasValue ? (int)Math.Round(t.Value.TotalMilliseconds) : (int?)null;
        }
    }
}
