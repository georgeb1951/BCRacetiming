using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using BCRacetiming.Core.Merge;
using BCRacetiming.Core.Privacy;

namespace BCRacetiming.Uploader
{
    /// <summary>
    /// Watches the Jaguar folder and sends changed files to the site.
    /// Jaguar rewrites whole files, so there is no queue: if a send fails, the next check simply
    /// sends the newest version of the file, which is always the complete, current data.
    /// </summary>
    internal static class Program
    {
        private static readonly Dictionary<string, string> Kinds = new Dictionary<string, string>
        {
            { "CurrentRaceDataV7.csv", "RaceData" },
            { "DivisionsV7.csv", "Divisions" },
            { "AgeGroupsV7.csv", "AgeGroups" },
        };

        private static readonly Dictionary<string, string> LastSent = new Dictionary<string, string>();
        private const int HeartbeatSeconds = 30;
        private static readonly AutoResetEvent Changed = new AutoResetEvent(false);

        private static string _siteUrl, _uploadKey, _laptop, _folder;
        private static int _eventId, _checkSeconds;
        private static LaptopRole _role;
        private static HttpClient _http;

        private static int Main()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288 /* Tls13 */;
            if (!LoadSettings()) { Console.WriteLine("Fix BCRTUploader.exe.config and start again. Press Enter."); Console.ReadLine(); return 1; }

            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.Add("X-BCRT-Key", _uploadKey);

            Console.Title = "BCRT Uploader - " + _laptop + " (" + _role + ")";
            Log("Watching " + _folder + " for event " + _eventId + " as " + _laptop + " (" + _role + ")");
            Ping();
            if (!File.Exists(Path.Combine(_folder, "CurrentRaceDataV7.csv")))
                Log("WARNING: no CurrentRaceDataV7.csv in " + _folder + ". Is JaguarFolder right? (Jaguar normally uses C:\\CurrentRaceV7)");

            using (var watcher = new FileSystemWatcher(_folder, "*.csv") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName })
            {
                watcher.Changed += (s, e) => Changed.Set();
                watcher.Created += (s, e) => Changed.Set();
                watcher.Renamed += (s, e) => Changed.Set();
                watcher.EnableRaisingEvents = true;

                while (true)
                {
                    Changed.WaitOne(TimeSpan.FromSeconds(_checkSeconds));
                    Thread.Sleep(750);   // let Jaguar finish writing
                    foreach (var kv in Kinds)
                    {
                        if (kv.Value != "RaceData" && !_role.IsMaster) continue;   // settings files come from Finish/Reporting
                        TrySend(Path.Combine(_folder, kv.Key), kv.Value);
                    }
                    if ((DateTime.UtcNow - _lastPing).TotalSeconds >= HeartbeatSeconds) Ping();
                }
            }
        }

        private static bool LoadSettings()
        {
            var s = ConfigurationManager.AppSettings;
            _siteUrl = (s["SiteUrl"] ?? "").TrimEnd('/');
            _uploadKey = s["UploadKey"];
            _laptop = string.IsNullOrWhiteSpace(s["LaptopName"]) ? Environment.MachineName : s["LaptopName"].Trim();
            _folder = s["JaguarFolder"];
            int.TryParse(s["EventId"], out _eventId);
            if (!int.TryParse(s["CheckSeconds"], out _checkSeconds) || _checkSeconds < 1) _checkSeconds = 5;

            var ok = true;
            if (!_siteUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) { Log("SiteUrl must start with https://"); ok = false; }
            if (_eventId <= 0) { Log("EventId is not set"); ok = false; }
            if (string.IsNullOrWhiteSpace(_uploadKey)) { Log("UploadKey is not set"); ok = false; }
            if (!LaptopRole.TryParse(s["Role"], out _role)) { Log("Role must be Start, Split1..Split10, Finish or Reporting"); ok = false; }
            if (string.IsNullOrWhiteSpace(_folder) || !Directory.Exists(_folder)) { Log("JaguarFolder does not exist: " + _folder); ok = false; }
            return ok;
        }

        private static DateTime _lastPing = DateTime.MinValue;
        private static bool? _lastPingOk;

        /// <summary>
        /// Checks in with the site (so Manage can show "last heard from") and reports only when the
        /// connection state changes, to keep the window readable on race day.
        /// </summary>
        private static void Ping()
        {
            _lastPing = DateTime.UtcNow;
            bool ok;
            string message;
            try
            {
                var r = _http.GetAsync(_siteUrl + "/DesktopModules/BCRacetiming/API/Upload/Ping?eventId=" + _eventId +
                                       "&laptop=" + Uri.EscapeDataString(_laptop) + "&role=" + _role).Result;
                ok = r.IsSuccessStatusCode;
                message = ok ? "Connected: " + r.Content.ReadAsStringAsync().Result : "Site said " + (int)r.StatusCode + ": " + r.Content.ReadAsStringAsync().Result;
            }
            catch (Exception ex) { ok = false; message = "Cannot reach site (" + Inner(ex) + "); will keep trying."; }
            if (_lastPingOk != ok) Log(message);
            _lastPingOk = ok;
        }

        private static void TrySend(string path, string kind)
        {
            string text;
            try
            {
                if (!File.Exists(path)) return;
                // Jaguar may have the file open; share read/write so we never block it.
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(fs, new UTF8Encoding(false), true))
                    text = reader.ReadToEnd();
            }
            catch (IOException) { return; }   // mid-write; next check gets it

            if (kind == "RaceData") text = PrivacyScrubber.ScrubRaceData(text);

            string last;
            if (LastSent.TryGetValue(kind, out last) && last == text) return;

            try
            {
                var url = _siteUrl + "/DesktopModules/BCRacetiming/API/Upload/File?eventId=" + _eventId +
                          "&laptop=" + Uri.EscapeDataString(_laptop) + "&role=" + _role + "&kind=" + kind;
                var response = _http.PostAsync(url, new StringContent(text, new UTF8Encoding(false), "text/csv")).Result;
                var body = response.Content.ReadAsStringAsync().Result;
                if (response.IsSuccessStatusCode)
                {
                    LastSent[kind] = text;
                    Log("Sent " + Path.GetFileName(path) + ": " + body);
                }
                else Log("Site rejected " + Path.GetFileName(path) + " (" + (int)response.StatusCode + "): " + body);
            }
            catch (Exception ex) { Log("Send failed (" + Inner(ex) + "); retrying on next check."); }
        }

        private static string Inner(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex.Message;
        }

        private static void Log(string message)
        {
            Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + message);
        }
    }
}
