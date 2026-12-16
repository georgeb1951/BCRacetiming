using System;
using System.Globalization;
using System.Web.UI.WebControls;
using BCRacetiming.Dnn.Components;
using BCRacetiming.Dnn.Data;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Web.Client.ClientResourceManagement;
using System.Linq;

namespace BCRacetiming.Dnn
{
    public partial class View : PortalModuleBase
    {
        protected Panel pnlAdmin, pnlEdit, pnlUploader, pnlPublic;
        protected GridView gvEvents, gvUploads, gvLaptops;
        protected Literal litBoard, litEditTitle, litSiteUrl, litEventId, litUploadKey;
        protected HiddenField hidEventId;
        protected TextBox txtTopN, txtRotate, txtPageRefresh, txtName, txtDate, txtLocation, txtRefresh;
        protected DropDownList ddlRankBy, ddlRace;
        protected CheckBox chkLive;
        protected CheckBoxList cblViews;
        protected Button btnRefreshStatus, btnRace, btnRebuild, btnSave, btnCancel, btnNew;
        protected Label lblMessage;

        private readonly RaceRepository _repo = new RaceRepository();

        // Values saved during this request; DNN's Settings collection is not refreshed until the next request.
        private readonly System.Collections.Generic.Dictionary<string, string> _saved = new System.Collections.Generic.Dictionary<string, string>();

        private string Setting(string key)
        {
            string v;
            if (_saved.TryGetValue(key, out v)) return v;
            return Settings.ContainsKey(key) ? Convert.ToString(Settings[key], CultureInfo.InvariantCulture) : null;
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            // Register the leaderboard script early and on every request, postbacks included.
            ClientResourceManager.RegisterScript(Page, ControlPath + "js/leaderboard.js");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            pnlAdmin.Visible = CanManage;
            if (CanManage && !IsPostBack) { BindEvents(); BindRaces(); }
            BindBoard();
        }

        /// <summary>Module setting "EventId" picks the event; without it, the newest published event is shown.</summary>
        private int? BoardEventId()
        {
            int id;
            var setting = Setting("EventId");
            if (int.TryParse(setting, out id) && id > 0) return id;
            var latest = _repo.GetEvents(PortalId).FirstOrDefault(e => e.IsLive);
            return latest == null ? (int?)null : latest.EventId;
        }

        /// <summary>Module setting "Race": one Jaguar division (e.g. 5K) pinned to this module; blank shows all races as tabs.</summary>
        private string BoardRace()
        {
            var race = Setting("Race");
            return string.IsNullOrWhiteSpace(race) ? null : race;
        }

        private void BindRaces()
        {
            ddlRace.Items.Clear();
            ddlRace.Items.Add(new ListItem("All races (tabs)", ""));
            var id = BoardEventId();
            if (id.HasValue)
                foreach (var d in _repo.GetSettings(id.Value).Divisions.Where(d => !d.IsStatusDivision).OrderBy(d => d.Number))
                    ddlRace.Items.Add(new ListItem(d.Name, d.Name));
            var current = BoardRace();
            if (current != null && ddlRace.Items.FindByValue(current) == null) ddlRace.Items.Add(new ListItem(current, current));
            ddlRace.SelectedValue = current ?? "";
            var pr = PageRefresh();
            txtPageRefresh.Text = pr.HasValue ? pr.Value.ToString(CultureInfo.InvariantCulture) : "";
            var top = TopN();
            txtTopN.Text = top.HasValue ? top.Value.ToString(CultureInfo.InvariantCulture) : "";
            var rot = RotateSeconds();
            txtRotate.Text = rot.HasValue ? rot.Value.ToString(CultureInfo.InvariantCulture) : "";
            var views = PageViews();
            foreach (ListItem item in cblViews.Items) item.Selected = views.Contains(item.Value);
        }

        private static readonly string[] AllViews = { "overall", "male", "female", "agegroup" };

        /// <summary>Module setting "Views": which reports this page offers (and rotates through), in display order.</summary>
        private System.Collections.Generic.List<string> PageViews()
        {
            var raw = Setting("Views");
            if (string.IsNullOrWhiteSpace(raw)) return AllViews.ToList();
            var chosen = raw.Split(',').Select(v => v.Trim().ToLowerInvariant()).ToList();
            var list = AllViews.Where(chosen.Contains).ToList();
            return list.Count == 0 ? AllViews.ToList() : list;
        }

        /// <summary>Module setting "TopN": show only the first N finishers of each report / age group (blank = all).</summary>
        private int? TopN()
        {
            int n;
            return int.TryParse(Setting("TopN"), out n) && n > 0 ? n : (int?)null;
        }

        /// <summary>Module setting "RotateSeconds": switch to the next report every N seconds (blank = off).</summary>
        private int? RotateSeconds()
        {
            int n;
            return int.TryParse(Setting("RotateSeconds"), out n) && n >= 5 ? n : (int?)null;
        }

        /// <summary>Module setting "RefreshSeconds": overrides the event's refresh for this page only.</summary>
        private int? PageRefresh()
        {
            int n;
            return int.TryParse(Setting("RefreshSeconds"), out n) && n >= 5 ? n : (int?)null;
        }

        protected void btnRace_Click(object sender, EventArgs e)
        {
            var mc = new ModuleController();
            mc.UpdateModuleSetting(ModuleId, "Race", ddlRace.SelectedValue);
            _saved["Race"] = ddlRace.SelectedValue;
            int n;
            var refresh = int.TryParse(txtPageRefresh.Text, out n) ? Math.Max(5, n).ToString(CultureInfo.InvariantCulture) : "";
            mc.UpdateModuleSetting(ModuleId, "RefreshSeconds", refresh);
            _saved["RefreshSeconds"] = refresh;
            txtPageRefresh.Text = refresh;
            var views = cblViews.Items.Cast<ListItem>().Where(i => i.Selected).Select(i => i.Value).ToList();
            if (views.Count == 0) views = AllViews.ToList();
            mc.UpdateModuleSetting(ModuleId, "Views", string.Join(",", views));
            _saved["Views"] = string.Join(",", views);
            var topN = int.TryParse(txtTopN.Text, out n) && n > 0 ? n.ToString(CultureInfo.InvariantCulture) : "";
            mc.UpdateModuleSetting(ModuleId, "TopN", topN);
            _saved["TopN"] = topN;
            txtTopN.Text = topN;
            var rotate = int.TryParse(txtRotate.Text, out n) ? Math.Max(5, n).ToString(CultureInfo.InvariantCulture) : "";
            mc.UpdateModuleSetting(ModuleId, "RotateSeconds", rotate);
            _saved["RotateSeconds"] = rotate;
            txtRotate.Text = rotate;
            BindBoard();
            lblMessage.Text = "Page settings saved.";
        }

        private void BindBoard()
        {
            var id = BoardEventId();
            if (!id.HasValue)
            {
                litBoard.Text = "<p>No results are published yet.</p>";
                return;
            }
            var api = DotNetNuke.Common.Globals.ApplicationPath + "/DesktopModules/BCRacetiming/API/";
            litBoard.Text = string.Format(CultureInfo.InvariantCulture,
                "<div class=\"bcrt-board\" data-event=\"{0}\" data-api=\"{1}\" data-race=\"{2}\" data-refresh=\"{3}\" data-views=\"{4}\" data-rotate=\"{5}\" data-top=\"{6}\"></div>",
                id.Value, Server.HtmlEncode(api), Server.HtmlEncode(BoardRace() ?? ""), PageRefresh(), string.Join(",", PageViews()), RotateSeconds(), TopN());
        }

        /// <summary>
        /// Admin screen is shown to anyone allowed to edit this module, whether or not the page is in
        /// DNN's Edit mode (IsEditable is only true in Edit mode, which resets when you log in again).
        /// Outside Edit mode it starts collapsed so the page still looks like the public view.
        /// </summary>
        protected bool CanManage
        {
            get
            {
                return IsEditable || UserInfo.IsSuperUser ||
                       DotNetNuke.Security.Permissions.ModulePermissionController.HasModuleAccess(
                           DotNetNuke.Security.SecurityAccessLevel.Edit, "CONTENT", ModuleConfiguration);
            }
        }

        protected string AdminOpenAttr { get { return IsEditable || IsPostBack ? "open" : ""; } }

        /// <summary>Is this event the one this page's leaderboard shows (pinned, or newest published)?</summary>
        protected bool IsShownHere(object eventId)
        {
            var shown = BoardEventId();
            return shown.HasValue && Convert.ToInt32(eventId, CultureInfo.InvariantCulture) == shown.Value;
        }

        /// <summary>Is this event's Manage panel open?</summary>
        protected bool IsOpen(object eventId)
        {
            return pnlEdit.Visible && hidEventId.Value == Convert.ToString(eventId, CultureInfo.InvariantCulture);
        }

        private void BindEvents()
        {
            gvEvents.DataSource = _repo.GetEvents(PortalId);
            gvEvents.DataBind();
        }

        protected void gvEvents_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int eventId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), out eventId)) return;
            if (e.CommandName == "Manage")
            {
                // Manage toggles: a second click on the open event closes the panel.
                if (IsOpen(eventId)) { pnlEdit.Visible = false; hidEventId.Value = ""; }
                else ShowEvent(eventId);
                BindEvents();
            }
            else if (e.CommandName == "Show")
            {
                new ModuleController().UpdateModuleSetting(ModuleId, "EventId", eventId.ToString(CultureInfo.InvariantCulture));
                _saved["EventId"] = eventId.ToString(CultureInfo.InvariantCulture);
                BindBoard();
                BindRaces();
                BindEvents();
                lblMessage.Text = "This page now shows event " + eventId + ".";
            }
        }

        private void ShowEvent(int eventId)
        {
            var ev = _repo.GetEvent(eventId);
            if (ev == null || ev.PortalId != PortalId) return;
            pnlEdit.Visible = true;
            pnlUploader.Visible = true;
            litEditTitle.Text = Server.HtmlEncode(ev.Name);
            hidEventId.Value = ev.EventId.ToString(CultureInfo.InvariantCulture);
            txtName.Text = ev.Name;
            txtDate.Text = ev.EventDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtLocation.Text = ev.Location;
            txtRefresh.Text = ev.RefreshSeconds.ToString(CultureInfo.InvariantCulture);
            ddlRankBy.SelectedValue = ev.RankBy;
            chkLive.Checked = ev.IsLive;
            litSiteUrl.Text = Server.HtmlEncode(Request.Url.GetLeftPart(UriPartial.Authority));
            litEventId.Text = ev.EventId.ToString(CultureInfo.InvariantCulture);
            litUploadKey.Text = Server.HtmlEncode(ev.UploadKey);
            gvUploads.DataSource = _repo.GetRecentUploads(ev.EventId, 25);
            gvUploads.DataBind();
            var now = DateTime.UtcNow;
            gvLaptops.DataSource = _repo.GetLaptops(ev.EventId).Select(l => new
            {
                Laptop = l.LaptopName,
                l.Role,
                LastHeard = Ago(now - l.LastSeenUtc),
                LastNewData = l.LastDataUtc.HasValue ? Ago(now - l.LastDataUtc.Value) : "never",
                // The uploader checks in every 30 seconds even when nothing changes.
                Status = (now - l.LastSeenUtc).TotalSeconds <= 90 ? "OK" : "NOT CONNECTED",
            }).ToList();
            gvLaptops.DataBind();
        }

        private static string Ago(TimeSpan t)
        {
            if (t.TotalSeconds < 60) return Math.Max(0, (int)t.TotalSeconds) + " s ago";
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + " min ago";
            if (t.TotalHours < 48) return (int)t.TotalHours + " h ago";
            return (int)t.TotalDays + " days ago";
        }

        protected void btnRefreshStatus_Click(object sender, EventArgs e)
        {
            int id;
            if (int.TryParse(hidEventId.Value, out id)) ShowEvent(id);
        }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            pnlEdit.Visible = true;
            pnlUploader.Visible = false;
            litEditTitle.Text = "New event";
            hidEventId.Value = "";
            txtName.Text = txtLocation.Text = "";
            txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtRefresh.Text = "30";
            chkLive.Checked = false;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            DateTime date;
            int refresh;
            if (string.IsNullOrWhiteSpace(txtName.Text) || !DateTime.TryParse(txtDate.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                lblMessage.Text = "Name and date are required.";
                return;
            }
            if (!int.TryParse(txtRefresh.Text, out refresh) || refresh < 5) refresh = 30;

            int id;
            if (int.TryParse(hidEventId.Value, out id))
            {
                var ev = _repo.GetEvent(id);
                if (ev == null || ev.PortalId != PortalId) return;
                ev.Name = txtName.Text.Trim(); ev.EventDate = date; ev.Location = txtLocation.Text.Trim();
                ev.RefreshSeconds = refresh; ev.RankBy = ddlRankBy.SelectedValue; ev.IsLive = chkLive.Checked;
                _repo.UpdateEvent(ev);
                ResultsCache.Clear(id);
            }
            else
            {
                id = _repo.AddEvent(new RaceEvent
                {
                    PortalId = PortalId, Name = txtName.Text.Trim(), EventDate = date, Location = txtLocation.Text.Trim(),
                    UploadKey = ImportService.NewUploadKey(), IsLive = chkLive.Checked, RefreshSeconds = refresh, RankBy = ddlRankBy.SelectedValue,
                });
            }
            ShowEvent(id);
            BindEvents();
            lblMessage.Text = "Saved.";
        }

        protected void btnRebuild_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hidEventId.Value, out id)) return;
            var ev = _repo.GetEvent(id);
            if (ev == null || ev.PortalId != PortalId) return;
            var result = new ImportService(_repo).RebuildResults(id);
            ResultsCache.Clear(id);
            ShowEvent(id);
            lblMessage.Text = Server.HtmlEncode(result.Message + ", " + result.Rows + " bibs.");
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            pnlEdit.Visible = false;
            hidEventId.Value = "";
            BindEvents();
        }
    }
}
