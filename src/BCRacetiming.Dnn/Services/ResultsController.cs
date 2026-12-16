using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using BCRacetiming.Core.Jaguar;
using BCRacetiming.Core.Ranking;
using BCRacetiming.Dnn.Components;
using BCRacetiming.Dnn.Data;
using DotNetNuke.Web.Api;

namespace BCRacetiming.Dnn.Services
{
    /// <summary>
    /// Public read-only results for the leaderboard page (step 3 builds the UI on top of this).
    /// GET /DesktopModules/BCRacetiming/API/Results/Leaderboard?eventId=1&amp;race=5K&amp;view=overall|male|female|agegroup
    /// </summary>
    public class ResultsController : DnnApiController
    {
        [HttpGet]
        [AllowAnonymous]
        public HttpResponseMessage Leaderboard(int eventId, string race = null, string view = "overall")
        {
            var ev = new RaceRepository().GetEvent(eventId);
            if (ev == null || ev.PortalId != PortalSettings.PortalId || (!ev.IsLive && !UserInfo.IsInRole(PortalSettings.AdministratorRoleName) && !UserInfo.IsSuperUser))
                return Request.CreateResponse(HttpStatusCode.NotFound);

            var basis = string.Equals(ev.RankBy, "Chip", StringComparison.OrdinalIgnoreCase) ? TimeBasis.Chip : TimeBasis.Gun;
            var all = ResultsCache.Get(eventId, basis);
            var races = all.Select(x => x.Race).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var rows = all.Where(x => race == null || string.Equals(x.Race, race, StringComparison.OrdinalIgnoreCase));

            switch ((view ?? "overall").ToLowerInvariant())
            {
                case "male": rows = rows.Where(x => x.Racer.Gender == "M").OrderBy(x => x.GenderPlace); break;
                case "female": rows = rows.Where(x => x.Racer.Gender == "F").OrderBy(x => x.GenderPlace); break;
                case "agegroup":
                    rows = rows.Where(x => x.AgeGroupPlace.HasValue)
                               .OrderBy(x => x.Racer.Gender).ThenBy(x => x.AgeGroupNo).ThenBy(x => x.AgeGroupPlace);
                    break;
                default: rows = rows.OrderBy(x => x.OverallPlace); break;
            }

            return Request.CreateResponse(HttpStatusCode.OK, new
            {
                Event = ev.Name,
                ev.RefreshSeconds,
                RankBy = basis.ToString(),
                LastDataUtc = ev.LastDataUtc.HasValue ? DateTime.SpecifyKind(ev.LastDataUtc.Value, DateTimeKind.Utc).ToString("o") : null,
                Races = races,
                Results = rows.Select(x => new
                {
                    x.Racer.Bib,
                    Name = (x.Racer.FirstName + " " + x.Racer.LastName).Trim(),
                    x.Racer.Gender,
                    x.Racer.Age,
                    x.Racer.City,
                    x.Racer.State,
                    x.Racer.TeamName,
                    x.Race,
                    x.OverallPlace,
                    x.GenderPlace,
                    x.AgeGroup,
                    x.AgeGroupPlace,
                    GunTime = JaguarTime.Display(x.GunTime),
                    ChipTime = JaguarTime.Display(x.ChipTime),
                }),
            });
        }
    }
}
