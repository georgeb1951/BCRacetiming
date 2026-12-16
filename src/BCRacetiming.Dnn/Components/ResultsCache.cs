using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using BCRacetiming.Core.Ranking;
using BCRacetiming.Dnn.Data;

namespace BCRacetiming.Dnn.Components
{
    /// <summary>
    /// Keeps ranked results in memory so hundreds of spectators refreshing every few seconds cost one
    /// database read per new upload, not one per page view.
    /// </summary>
    public static class ResultsCache
    {
        private class Entry { public DateTime LoadedUtc; public List<RankedResult> Results; }
        private static readonly ConcurrentDictionary<string, Entry> Cache = new ConcurrentDictionary<string, Entry>();
        private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);

        public static List<RankedResult> Get(int eventId, TimeBasis basis)
        {
            var key = eventId + "|" + basis;
            Entry e;
            if (Cache.TryGetValue(key, out e) && DateTime.UtcNow - e.LoadedUtc < MaxAge) return e.Results;
            var repo = new RaceRepository();
            var results = Ranker.Rank(repo.GetResults(eventId), repo.GetSettings(eventId), basis);
            Cache[key] = new Entry { LoadedUtc = DateTime.UtcNow, Results = results };
            return results;
        }

        public static void Clear(int eventId)
        {
            foreach (TimeBasis b in Enum.GetValues(typeof(TimeBasis))) { Entry e; Cache.TryRemove(eventId + "|" + b, out e); }
        }
    }
}
