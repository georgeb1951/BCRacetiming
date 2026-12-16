using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BCRacetiming.Core.Jaguar;
using BCRacetiming.Core.Merge;
using BCRacetiming.Core.Privacy;
using BCRacetiming.Dnn.Data;

namespace BCRacetiming.Dnn.Components
{
    public enum FileKind { RaceData, Divisions, AgeGroups }

    public class ImportResult
    {
        public bool Changed { get; set; }
        public int Rows { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// Takes one file from one laptop, stores it, and rebuilds the event's merged results.
    /// Every laptop file is a full Jaguar snapshot, so re-merging all latest files is always safe.
    /// </summary>
    public class ImportService
    {
        private static readonly object MergeLock = new object();
        private readonly RaceRepository _repo;

        public ImportService(RaceRepository repo) { _repo = repo; }

        public ImportResult Import(RaceEvent ev, string laptopName, LaptopRole role, FileKind kind, string content)
        {
            // Belt and braces: the uploader already strips private columns, but never trust the client.
            if (kind == FileKind.RaceData) content = PrivacyScrubber.ScrubRaceData(content);
            var sha = Sha256(content);

            var existing = _repo.GetLaptopFile(ev.EventId, laptopName, kind.ToString());
            if (existing != null && existing.Sha256 == sha)
                return new ImportResult { Changed = false, Message = "Unchanged" };

            lock (MergeLock)
            {
                _repo.SaveLaptopFile(ev.EventId, new StoredLaptopFile
                {
                    LaptopName = laptopName, FileKind = kind.ToString(), Role = role.ToString(),
                    Content = content, Sha256 = sha, ReceivedUtc = DateTime.UtcNow,
                });

                ImportResult result;
                switch (kind)
                {
                    case FileKind.Divisions:
                        var divisions = SettingsParser.ParseDivisions(content);
                        _repo.ReplaceDivisions(ev.EventId, divisions);
                        result = new ImportResult { Changed = true, Rows = divisions.Count, Message = "Divisions updated" };
                        break;
                    case FileKind.AgeGroups:
                        System.Collections.Generic.List<AgeGroup> groups;
                        System.Collections.Generic.List<AgeGroupSetSettings> sets;
                        SettingsParser.ParseAgeGroups(content, out groups, out sets);
                        _repo.ReplaceAgeGroups(ev.EventId, groups, sets);
                        result = new ImportResult { Changed = true, Rows = groups.Count, Message = "Age groups updated" };
                        break;
                    default:
                        result = RebuildResults(ev.EventId);
                        break;
                }
                _repo.LogUpload(ev.EventId, laptopName, kind.ToString(), role.ToString(), sha, result.Rows, result.Message);
                ResultsCache.Clear(ev.EventId);
                return result;
            }
        }

        public ImportResult RebuildResults(int eventId)
        {
            var snapshots = _repo.GetLaptopFiles(eventId, FileKind.RaceData.ToString()).Select(f =>
            {
                LaptopRole role;
                if (!LaptopRole.TryParse(f.Role, out role)) role = LaptopRole.Finish;
                return new LaptopSnapshot { LaptopName = f.LaptopName, Role = role, ReceivedUtc = f.ReceivedUtc, Rows = RaceDataParser.Parse(f.Content) };
            }).ToList();
            var merged = ResultMerger.Merge(snapshots);
            _repo.ReplaceResults(eventId, merged);
            return new ImportResult { Changed = true, Rows = merged.Count, Message = "Merged " + snapshots.Count + " laptop file(s)" };
        }

        public static string Sha256(string text)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? "")).Select(b => b.ToString("x2")));
        }

        /// <summary>Constant-time comparison for upload keys.</summary>
        public static bool KeysMatch(string a, string b)
        {
            if (a == null || b == null) return false;
            var x = Encoding.UTF8.GetBytes(a);
            var y = Encoding.UTF8.GetBytes(b);
            int diff = x.Length ^ y.Length;
            for (int i = 0; i < x.Length && i < y.Length; i++) diff |= x[i] ^ y[i];
            return diff == 0;
        }

        public static string NewUploadKey()
        {
            var bytes = new byte[24];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }
    }
}
