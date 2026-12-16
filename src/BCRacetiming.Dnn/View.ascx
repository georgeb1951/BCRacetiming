<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="View.ascx.cs" Inherits="BCRacetiming.Dnn.View" %>
<%-- Admins see event management above the leaderboard; everyone sees the leaderboard (js/leaderboard.js). --%>
<div class="bcrt">
  <asp:Panel ID="pnlAdmin" runat="server" Visible="false" CssClass="bcrt-admin">
   <details class="bcrt-admin-box" <%= AdminOpenAttr %>>
    <summary><strong>Race timing admin</strong> (only you see this)</summary>
    <h3>Race events</h3>
    <details class="bcrt-help">
      <summary><strong>Help</strong></summary>
      <h4>Set up an event</h4>
      <ol>
        <li>Click <em>Add event</em>, enter the name and date, and Save.</li>
        <li>Click <em>Manage</em> to see the <strong>Event id</strong> and <strong>Upload key</strong> the timing laptops need. Treat the key like a password.</li>
        <li>Tick <em>Published</em> when the public should see results. Until then only admins see them.</li>
        <li><em>Refresh every</em> sets how often leaderboards reload (5 seconds minimum).</li>
        <li><em>Rank by</em> chooses gun time (default) or chip time for places.</li>
      </ol>
      <h4>Put leaderboards on pages</h4>
      <ul>
        <li>On each page with this module, click <em>Show on this page</em> next to the event. Without it, the page shows the newest published event.</li>
        <li><em>Race shown on this page</em> limits the page to one race (Jaguar division), e.g. one page each for 5K, 10K and Half. "All races" shows race buttons.</li>
        <li><em>Reports shown</em> picks which reports this page offers (Overall, Overall Male, Overall Female, Age Groups).</li>
        <li><em>Show top</em> N limits each report to its first N finishers (in Age Groups, the first N of each group). The search box still finds any racer.</li>
        <li><em>Rotate reports every</em> N seconds switches to the next report automatically, e.g. for a TV at the finish. With "All races" it then moves on to the next race. A visitor clicking or searching pauses rotation for 2 minutes.</li>
        <li><em>Refresh data every</em> overrides the event refresh for this page only. Leave blank to use the event setting.</li>
      </ul>
      <h4>Set up each timing laptop</h4>
      <ol>
        <li>Copy <code>BCRTUploader.exe</code>, <code>BCRTUploader.exe.config</code> and <code>BCRacetiming.Core.dll</code> into a folder such as <code>C:\BCRacetiming</code>.</li>
        <li>Edit <code>BCRTUploader.exe.config</code> (not App.config): <code>EventId</code>, <code>UploadKey</code>, a <code>LaptopName</code>,
          <code>Role</code> (<code>Start</code>, <code>Split1</code>&ndash;<code>Split10</code>, <code>Finish</code> or <code>Reporting</code>) and
          <code>JaguarFolder</code> (normally <code>C:\CurrentRaceV7</code>).</li>
        <li>Run <code>BCRTUploader.exe</code> and leave it open. It should say <em>Connected</em>, then <em>Sent CurrentRaceDataV7.csv</em> whenever Jaguar saves.</li>
      </ol>
      <p>Emails, phone numbers and user fields are stripped on the laptop and never reach the site. Divisions and age groups are taken only from the Finish or Reporting laptop.
        When several laptops send, each timing point's own laptop wins for its time; names, ages and divisions come from Reporting, then Finish.</p>
      <h4>Who counts as a finisher</h4>
      <p>Anyone with a name, a finish time and a division other than DNF, DNS or DQ. Moving a racer to a DNS/DNF/DQ division in Jaguar removes them on the next upload.
        Age groups follow the Jaguar age-group set (A&ndash;G) assigned to each division.</p>
      <h4>Troubleshooting</h4>
      <ul>
        <li><strong>Uploader says EventId/UploadKey not set:</strong> you edited the wrong file; edit <code>BCRTUploader.exe.config</code> next to the exe.</li>
        <li><strong>Is a laptop still connected?</strong> Manage         <li><strong>Connected but nothing arrives:</strong>gt; Timing laptops. Each uploader checks in every 30 seconds; NOT CONNECTED means nothing heard for 90 seconds. "Last new data" is the last time its file actually changed.</li>
        <li><strong>Connected but nothing arrives:</strong> check the first line shows the right Jaguar folder.</li>
        <li><strong>401 / wrong upload key:</strong> copy the key again from Manage.</li>
        <li><strong>Results look stale:</strong> check <em>Recent uploads</em> below and the uploader window. <em>Rebuild results from stored files</em> re-merges everything the site has.</li>
        <li><strong>No internet at the venue:</strong> leave the uploader running. It retries and sends the newest data as soon as the connection is back.</li>
      </ul>
    </details>
    <asp:GridView ID="gvEvents" runat="server" AutoGenerateColumns="false" DataKeyNames="EventId" CssClass="bcrt-grid table table-sm table-bordered"
        OnRowCommand="gvEvents_RowCommand">
      <Columns>
        <asp:BoundField DataField="EventId" HeaderText="Id" />
        <asp:BoundField DataField="Name" HeaderText="Event" />
        <asp:BoundField DataField="EventDate" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd}" />
        <asp:CheckBoxField DataField="IsLive" HeaderText="Published" />
        <asp:BoundField DataField="RefreshSeconds" HeaderText="Refresh (s)" />
        <asp:BoundField DataField="RankBy" HeaderText="Rank by" />
        <asp:BoundField DataField="LastDataUtc" HeaderText="Last data (UTC)" />
        <asp:TemplateField>
          <ItemTemplate>
            <%-- Plain submit buttons: no inline JavaScript, so DNN's Content Security Policy can't block them. --%>
            <asp:Button runat="server" Text='<%# IsOpen(Eval("EventId")) ? "Hide" : "Manage" %>' CommandName="Manage" CommandArgument='<%# Eval("EventId") %>'
                CausesValidation="false" UseSubmitBehavior="true" CssClass="btn btn-sm btn-secondary" />
            <asp:Button runat="server" Text='<%# IsShownHere(Eval("EventId")) ? "Shown on this page" : "Show on this page" %>'
                Enabled='<%# !IsShownHere(Eval("EventId")) %>' CommandName="Show" CommandArgument='<%# Eval("EventId") %>'
                CausesValidation="false" UseSubmitBehavior="true" CssClass="btn btn-sm btn-secondary" />
          </ItemTemplate>
        </asp:TemplateField>
      </Columns>
    </asp:GridView>

    <asp:Panel ID="pnlEdit" runat="server" Visible="false">
      <h4><asp:Literal ID="litEditTitle" runat="server" /></h4>
      <asp:HiddenField ID="hidEventId" runat="server" />
      <p><label>Name <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="200" /></label></p>
      <p><label>Date <asp:TextBox ID="txtDate" runat="server" CssClass="form-control" TextMode="Date" /></label></p>
      <p><label>Location <asp:TextBox ID="txtLocation" runat="server" CssClass="form-control" MaxLength="200" /></label></p>
      <p><label>Refresh every <asp:TextBox ID="txtRefresh" runat="server" CssClass="form-control" TextMode="Number" Width="60" /> seconds</label></p>
      <p><label>Rank by <asp:DropDownList ID="ddlRankBy" runat="server" CssClass="form-control"><asp:ListItem>Gun</asp:ListItem><asp:ListItem>Chip</asp:ListItem></asp:DropDownList></label></p>
      <p><label><asp:CheckBox ID="chkLive" runat="server" /> Published (visible to the public; admins always see it)</label></p>
      <asp:Panel ID="pnlUploader" runat="server">
        <p><strong>Uploader settings for the laptops</strong><br />
          Site URL: <code><asp:Literal ID="litSiteUrl" runat="server" /></code><br />
          Event id: <code><asp:Literal ID="litEventId" runat="server" /></code><br />
          Upload key: <code><asp:Literal ID="litUploadKey" runat="server" /></code></p>
        <asp:Button ID="btnRebuild" runat="server" CssClass="btn btn-secondary" Text="Rebuild results from stored files" OnClick="btnRebuild_Click" CausesValidation="false" />
        <h4>Timing laptops</h4>
        <asp:GridView ID="gvLaptops" runat="server" AutoGenerateColumns="false" CssClass="bcrt-grid table table-sm table-bordered"
            EmptyDataText="No laptop has connected yet.">
          <Columns>
            <asp:BoundField DataField="Laptop" HeaderText="Laptop" />
            <asp:BoundField DataField="Role" HeaderText="Role" />
            <asp:BoundField DataField="LastHeard" HeaderText="Last heard from" />
            <asp:BoundField DataField="LastNewData" HeaderText="Last new data" />
            <asp:BoundField DataField="Status" HeaderText="Status" />
          </Columns>
        </asp:GridView>
        <asp:Button ID="btnRefreshStatus" runat="server" CausesValidation="false" CssClass="btn btn-sm btn-secondary" Text="Refresh status" OnClick="btnRefreshStatus_Click" />
        <h4>Recent uploads</h4>
        <asp:GridView ID="gvUploads" runat="server" AutoGenerateColumns="true" CssClass="bcrt-grid table table-sm table-bordered" />
      </asp:Panel>
      <asp:Button ID="btnSave" runat="server" CausesValidation="false" Text="Save" CssClass="btn btn-primary" OnClick="btnSave_Click" />
      <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-secondary" Text="Close" OnClick="btnCancel_Click" CausesValidation="false" />
    </asp:Panel>
    <fieldset class="bcrt-page">
      <legend>This page's leaderboard</legend>
      <p><label>Race shown
        <asp:DropDownList ID="ddlRace" runat="server" CssClass="form-control" /></label></p>
      <p>Reports shown
        <asp:CheckBoxList ID="cblViews" runat="server" RepeatDirection="Horizontal" RepeatLayout="Flow" CssClass="bcrt-views-choice">
          <asp:ListItem Value="overall" Selected="True">Overall</asp:ListItem>
          <asp:ListItem Value="male" Selected="True">Overall Male</asp:ListItem>
          <asp:ListItem Value="female" Selected="True">Overall Female</asp:ListItem>
          <asp:ListItem Value="agegroup" Selected="True">Age Groups</asp:ListItem>
        </asp:CheckBoxList></p>
      <p><label>Show top <asp:TextBox ID="txtTopN" runat="server" CssClass="form-control" TextMode="Number" Width="70" /> finishers</label>
        (per report, and per age group; blank = everyone. Search still finds anyone.)</p>
      <p><label>Rotate reports every <asp:TextBox ID="txtRotate" runat="server" CssClass="form-control" TextMode="Number" Width="70" /> seconds</label>
        (blank = no rotation; with "All races" it also steps through each race)</p>
      <p><label>Refresh data every <asp:TextBox ID="txtPageRefresh" runat="server" CssClass="form-control" TextMode="Number" Width="70" /> seconds</label>
        (blank = event setting)</p>
      <asp:Button ID="btnRace" runat="server" CssClass="btn btn-secondary" Text="Save page settings" OnClick="btnRace_Click" CausesValidation="false" />
    </fieldset>
    <p><asp:Button ID="btnNew" runat="server" CssClass="btn btn-secondary" Text="Add event" OnClick="btnNew_Click" CausesValidation="false" /></p>
    <asp:Label ID="lblMessage" runat="server" EnableViewState="false" CssClass="text-success" />
   </details>
  </asp:Panel>

  <asp:Panel ID="pnlPublic" runat="server">
    <asp:Literal ID="litBoard" runat="server" />
  </asp:Panel>
</div>
