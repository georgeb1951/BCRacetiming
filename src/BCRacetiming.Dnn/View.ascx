<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="View.ascx.cs" Inherits="BCRacetiming.Dnn.View" %>
<%-- Admins see event management above the leaderboard; everyone sees the leaderboard (js/leaderboard.js). --%>
<div class="bcrt">
  <asp:Panel ID="pnlAdmin" runat="server" Visible="false" CssClass="bcrt-admin">
    <h3>Race events</h3>
    <asp:GridView ID="gvEvents" runat="server" AutoGenerateColumns="false" DataKeyNames="EventId" CssClass="bcrt-grid"
        OnRowCommand="gvEvents_RowCommand">
      <Columns>
        <asp:BoundField DataField="EventId" HeaderText="Id" />
        <asp:BoundField DataField="Name" HeaderText="Event" />
        <asp:BoundField DataField="EventDate" HeaderText="Date" DataFormatString="{0:yyyy-MM-dd}" />
        <asp:CheckBoxField DataField="IsLive" HeaderText="Published" />
        <asp:BoundField DataField="RefreshSeconds" HeaderText="Refresh (s)" />
        <asp:BoundField DataField="RankBy" HeaderText="Rank by" />
        <asp:BoundField DataField="LastDataUtc" HeaderText="Last data (UTC)" />
        <asp:ButtonField CommandName="Select" Text="Manage" ButtonType="Button" />
        <asp:ButtonField CommandName="Show" Text="Show on this page" ButtonType="Button" />
      </Columns>
    </asp:GridView>

    <asp:Panel ID="pnlEdit" runat="server" Visible="false">
      <h4><asp:Literal ID="litEditTitle" runat="server" /></h4>
      <asp:HiddenField ID="hidEventId" runat="server" />
      <p><label>Name <asp:TextBox ID="txtName" runat="server" MaxLength="200" /></label></p>
      <p><label>Date <asp:TextBox ID="txtDate" runat="server" TextMode="Date" /></label></p>
      <p><label>Location <asp:TextBox ID="txtLocation" runat="server" MaxLength="200" /></label></p>
      <p><label>Refresh every <asp:TextBox ID="txtRefresh" runat="server" TextMode="Number" Width="60" /> seconds</label></p>
      <p><label>Rank by <asp:DropDownList ID="ddlRankBy" runat="server"><asp:ListItem>Gun</asp:ListItem><asp:ListItem>Chip</asp:ListItem></asp:DropDownList></label></p>
      <p><label><asp:CheckBox ID="chkLive" runat="server" /> Published (visible to the public; admins always see it)</label></p>
      <asp:Panel ID="pnlUploader" runat="server">
        <p><strong>Uploader settings for the laptops</strong><br />
          Site URL: <code><asp:Literal ID="litSiteUrl" runat="server" /></code><br />
          Event id: <code><asp:Literal ID="litEventId" runat="server" /></code><br />
          Upload key: <code><asp:Literal ID="litUploadKey" runat="server" /></code></p>
        <asp:Button ID="btnRebuild" runat="server" Text="Rebuild results from stored files" OnClick="btnRebuild_Click" CausesValidation="false" />
        <h4>Recent uploads</h4>
        <asp:GridView ID="gvUploads" runat="server" AutoGenerateColumns="true" CssClass="bcrt-grid" />
      </asp:Panel>
      <asp:Button ID="btnSave" runat="server" Text="Save" OnClick="btnSave_Click" />
      <asp:Button ID="btnCancel" runat="server" Text="Close" OnClick="btnCancel_Click" CausesValidation="false" />
    </asp:Panel>
    <p><label>Race shown on this page
      <asp:DropDownList ID="ddlRace" runat="server" /></label>
      <label>Refresh this page every <asp:TextBox ID="txtPageRefresh" runat="server" TextMode="Number" Width="60" /> seconds (blank = event setting)</label>
      <asp:Button ID="btnRace" runat="server" Text="Save" OnClick="btnRace_Click" CausesValidation="false" /></p>
    <p><asp:Button ID="btnNew" runat="server" Text="Add event" OnClick="btnNew_Click" CausesValidation="false" /></p>
    <asp:Label ID="lblMessage" runat="server" EnableViewState="false" />
  </asp:Panel>

  <asp:Panel ID="pnlPublic" runat="server">
    <asp:Literal ID="litBoard" runat="server" />
  </asp:Panel>
</div>
