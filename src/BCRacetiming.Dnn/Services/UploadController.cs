using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http;
using BCRacetiming.Core.Merge;
using BCRacetiming.Dnn.Components;
using BCRacetiming.Dnn.Data;
using DotNetNuke.Instrumentation;
using DotNetNuke.Web.Api;

namespace BCRacetiming.Dnn.Services
{
    /// <summary>
    /// Receives Jaguar files from the laptop uploader.
    /// POST /DesktopModules/BCRacetiming/API/Upload/File?eventId=1&amp;laptop=FinishPC&amp;role=Finish&amp;kind=RaceData
    /// Header X-BCRT-Key: the event's upload key. Body: the CSV file (text/csv, UTF-8).
    /// Anonymous by design (laptops have no DNN login); the per-event key is the credential, so the site must use HTTPS.
    /// </summary>
    public class UploadController : DnnApiController
    {
        private static readonly ILog Log = LoggerSource.Instance.GetLogger(typeof(UploadController));
        private const int MaxBytes = 10 * 1024 * 1024;

        [HttpPost]
        [AllowAnonymous]
        public async Task<HttpResponseMessage> File(int eventId, string laptop, string role, string kind)
        {
            if (!Request.RequestUri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) && !Request.IsLocal())
                return Request.CreateResponse(HttpStatusCode.Forbidden, "HTTPS required");

            var repo = new RaceRepository();
            var ev = repo.GetEvent(eventId);
            var key = Request.Headers.Contains("X-BCRT-Key") ? Request.Headers.GetValues("X-BCRT-Key").FirstOrDefault() : null;
            if (ev == null || !ImportService.KeysMatch(key, ev.UploadKey))
                return Request.CreateResponse(HttpStatusCode.Unauthorized, "Unknown event or wrong upload key");

            LaptopRole laptopRole;
            FileKind fileKind;
            if (string.IsNullOrWhiteSpace(laptop) || laptop.Length > 100)
                return Request.CreateResponse(HttpStatusCode.BadRequest, "laptop name required (max 100 chars)");
            if (!LaptopRole.TryParse(role, out laptopRole))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "role must be Start, Split1-Split10, Finish or Reporting");
            if (!Enum.TryParse(kind, true, out fileKind))
                return Request.CreateResponse(HttpStatusCode.BadRequest, "kind must be RaceData, Divisions or AgeGroups");
            if (fileKind != FileKind.RaceData && !laptopRole.IsMaster)
                return Request.CreateResponse(HttpStatusCode.BadRequest, "Divisions and AgeGroups come from the Finish or Reporting laptop only");

            var bytes = await Request.Content.ReadAsByteArrayAsync();
            if (bytes.Length > MaxBytes)
                return Request.CreateResponse(HttpStatusCode.RequestEntityTooLarge, "File too large");
            var text = new UTF8Encoding(false).GetString(bytes);

            try
            {
                var result = new ImportService(repo).Import(ev, laptop.Trim(), laptopRole, fileKind, text);
                repo.TouchLaptop(eventId, laptop.Trim(), laptopRole.ToString(), result.Changed);
                return Request.CreateResponse(HttpStatusCode.OK, new { result.Changed, result.Rows, result.Message });
            }
            catch (Exception ex)
            {
                Log.Error("BCRacetiming upload failed for event " + eventId + " from " + laptop, ex);
                return Request.CreateResponse(HttpStatusCode.InternalServerError, "Import failed; see the DNN event log");
            }
        }

        /// <summary>Lets the uploader test its settings without sending data.</summary>
        [HttpGet]
        [AllowAnonymous]
        public HttpResponseMessage Ping(int eventId, string laptop = null, string role = null)
        {
            var repo = new RaceRepository();
            var ev = repo.GetEvent(eventId);
            var key = Request.Headers.Contains("X-BCRT-Key") ? Request.Headers.GetValues("X-BCRT-Key").FirstOrDefault() : null;
            if (ev == null || !ImportService.KeysMatch(key, ev.UploadKey))
                return Request.CreateResponse(HttpStatusCode.Unauthorized, "Unknown event or wrong upload key");
            LaptopRole r;
            if (!string.IsNullOrWhiteSpace(laptop) && laptop.Length <= 100 && LaptopRole.TryParse(role, out r))
                repo.TouchLaptop(eventId, laptop.Trim(), r.ToString(), false);
            return Request.CreateResponse(HttpStatusCode.OK, new { ev.Name, ev.EventDate });
        }
    }

    internal static class RequestExtensions
    {
        public static bool IsLocal(this HttpRequestMessage request)
        {
            object ctx;
            if (request.Properties.TryGetValue("MS_HttpContext", out ctx))
            {
                var http = ctx as System.Web.HttpContextBase;
                return http != null && http.Request.IsLocal;
            }
            return false;
        }
    }
}
