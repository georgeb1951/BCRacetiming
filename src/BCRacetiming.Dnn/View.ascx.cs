using System;
using System.Globalization;
using System.Web.UI.WebControls;
using BCRacetiming.Dnn.Components;
using BCRacetiming.Dnn.Data;
using DotNetNuke.Entities.Modules;

namespace BCRacetiming.Dnn
{
    public partial class View : PortalModuleBase
    {
        protected Panel pnlAdmin, pnlEdit, pnlUploader, pnlPublic;
        protected GridView gvEvents, gvUploads;
        protected Literal litEditTitle, litSiteUrl, litEventId, litUploadKey;
        protected HiddenField hidEventId;
        protected TextBox txtName, txtDate, txtLocation, txtRefresh;
        protected DropDownList ddlRankBy;
        protected CheckBox chkLive;
        protected Button btnRebuild, btnSave, btnCancel, btnNew;
        protected Label lblMessage;

        private readonly RaceRepository _repo = new RaceRepository();

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            pnlAdmin.Visible = IsEditable;
            if (IsEditable && !IsPostBack) BindEvents();
        }

        private void BindEvents()
        {
            gvEvents.DataSource = _repo.GetEvents(PortalId);
            gvEvents.DataBind();
        }

        protected void gvEvents_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Select") return;
            int row = Convert.ToInt32(e.CommandArgument, CultureInfo.InvariantCulture);
            ShowEvent((int)gvEvents.DataKeys[row].Value);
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
            BindEvents();
            ShowEvent(id);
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
        }
    }
}
