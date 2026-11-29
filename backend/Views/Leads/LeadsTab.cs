using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Leads;

/// <summary>
/// Leads list, laid out like the mock: pipeline badges, search + filters, table with per-row
/// View/Edit and Convert actions, "Showing X of Y" footer.
/// Columns: Name · Contact · Source · Inquiry Reason · Status · Trial · Assigned To · Date Added.
/// </summary>
public partial class LeadsTab : DataTabBase
{
    private const string ViewColumn = "colView";
    private const string ConvertColumn = "colConvert";
    private readonly AppServices _services;
    /// <summary>A lead to select (and scroll to) once the next load finishes.</summary>
    private Guid? _selectAfterLoad;

    internal LeadsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAddLead);
        lblTitle.ForeColor = UiKit.Ink;
        grid.CellFormatting += grid_CellFormatting;
    }

    protected override void InitializeFilters()
    {
        var lookups = _services.Leads.LoadLookups();
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(LeadStatuses.All, Labels.LeadStatus), "All statuses"), null);
        UiKit.Bind(cboSource, ListOption.WithAll(ListOption.FromCodes(LeadSources.All, Labels.LeadSource), "All sources"), null);
        UiKit.Bind(cboReason, ListOption.WithAll(lookups.InquiryReasonOptions(), "All inquiry reasons"), null);
        UiKit.Bind(cboAssigned, ListOption.WithAll(lookups.StaffFilterOptions(), "Anyone assigned"), null);
    }

    public override void RefreshData()
    {
        var filter = new LeadFilter
        {
            Search = txtSearch.Text,
            Status = UiKit.SelectedCode(cboStatus),
            Source = UiKit.SelectedCode(cboSource),
            InquiryReasonId = UiKit.SelectedGuid(cboReason),
            AssignedTo = UiKit.SelectedGuid(cboAssigned)
        };
        LoadAsync(() => (Rows: _services.Leads.List(filter), Counts: _services.Leads.PipelineCounts()), data =>
        {
            grid.DataSource = data.Rows;
            UiKit.ActionColumn(grid, ViewColumn, "Actions", 80);
            UiKit.ActionColumn(grid, ConvertColumn, "", 70);
            RenderBadges(data.Counts);
            var total = data.Counts.Values.Sum();
            lblCount.Text = $"Showing {data.Rows.Count} of {total} records" +
                            (data.Rows.Count < total ? " (filters are hiding some; clear them to see all)" : "");
            SelectPending();
        });
    }

    /// <summary>Selects and scrolls to the lead just added or edited, if it is in the list.</summary>
    private void SelectPending()
    {
        if (_selectAfterLoad is not { } id) return;
        _selectAfterLoad = null;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.DataBoundItem is not LeadListItem item || item.LeadId != id) continue;
            var cell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
            if (cell is not null) grid.CurrentCell = cell;
            if (row.Index >= 0) grid.FirstDisplayedScrollingRowIndex = row.Index;
            return;
        }
    }

    /// <summary>
    /// A just-added lead must be visible: clear every filter (status badge, search, source, reason,
    /// assignee) so it can't be hidden, then select it. (Its trial also shows in Trial Bookings.)
    /// </summary>
    private void ShowNewLead(Guid leadId)
    {
        Loading = true;
        try
        {
            txtSearch.Text = "";
            foreach (var combo in new[] { cboStatus, cboSource, cboReason, cboAssigned })
                if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }
        finally
        {
            Loading = false;
        }
        _selectAfterLoad = leadId;
        RefreshData();
    }

    /// <summary>Pipeline badges over ALL leads; clicking one filters the table to that status.</summary>
    private void RenderBadges(Dictionary<string, int> counts)
    {
        flpBadges.SuspendLayout();
        flpBadges.Controls.Clear();
        foreach (var status in LeadStatuses.All)
        {
            var label = Labels.LeadStatus(status);
            var badge = UiKit.Badge($"{label}: {counts[status]}", label, (_, _) =>
            {
                // Toggle: click again to clear the filter.
                UiKit.Select(cboStatus, UiKit.SelectedCode(cboStatus) == status ? null : status);
            });
            if (UiKit.SelectedCode(cboStatus) == status) badge.BorderStyle = BorderStyle.FixedSingle;
            flpBadges.Controls.Add(badge);
        }
        flpBadges.ResumeLayout();
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (UiKit.RowAt<LeadListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ViewColumn) e.Value = row.IsConverted ? "View" : "View/Edit";
        else if (column == ConvertColumn) e.Value = row.CanConvert ? "Convert" : "";   // offered unless Converted / Lost
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<LeadListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ViewColumn) OpenLead(row);
        else if (column == ConvertColumn && row.CanConvert) ConvertLead(row);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<LeadListItem>(grid, e.RowIndex) is { } row && grid.Columns[e.ColumnIndex] is not DataGridViewLinkColumn)
            OpenLead(row);
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) { }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Enter && grid.Focused && UiKit.SelectedRow<LeadListItem>(grid) is { } row)
        {
            OpenLead(row);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void OpenLead(LeadListItem row)
    {
        // An edit keeps the current filters; the edited lead stays selected if it still matches them.
        if (LeadEditForm.OpenForSavedId(FindForm()!, _services, row.LeadId) is { } id)
        {
            _selectAfterLoad = id;
            RefreshData();
        }
    }

    private void ConvertLead(LeadListItem row)
    {
        if (AthleteEditForm.ConvertLead(FindForm()!, _services, row.LeadId)) RefreshData();
    }

    private void btnAddLead_Click(object sender, EventArgs e)
    {
        if (LeadEditForm.OpenForSavedId(FindForm()!, _services, null) is { } id) ShowNewLead(id);
    }
}
