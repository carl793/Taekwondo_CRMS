using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Leads;

/// <summary>
/// Leads (version 3): status pills with each stage's count (they filter the table), search and filters,
/// and the columns staff decide with: Name · Contact · Source · Status · Next trial · Assigned to · Added.
/// Open, Convert and Book trial act on the selected lead; double-click or Enter opens it.
/// </summary>
public partial class LeadsTab : DataTabBase
{
    private readonly AppServices _services;
    /// <summary>A lead to select (and scroll to) once the next load finishes.</summary>
    private Guid? _selectAfterLoad;

    internal LeadsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAddLead);
        UiKit.Secondary(btnOpen, btnConvert, btnBookTrial);
        grid.CellFormatting += grid_CellFormatting;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            ("Name", "Name", 22), ("Contact", "Contact", 15), ("Source", "Source", 11), ("Status", "Status", 12),
            ("NextTrial", "Next trial", 18), ("AssignedTo", "Assigned to", 14), ("DateAdded", "Added", 11));
        UpdateButtons();
    }

    public override string HelpText =>
        "Every inquiry from Facebook, Instagram, Telegram or a walk-in. Book a free trial class right inside the lead.\r\n" +
        "The pills show how many leads are at each stage; click one to show only those leads. Open, Convert and Book trial act on " +
        "the selected lead; double-click a row, or press Enter, to open it.\r\n" +
        "Direct registration (Athletes → Registration) stays available for walk-ins. When the person inquired first, convert their " +
        "lead instead, so the inquiry and its trial history are kept.";

    protected override void InitializeFilters()
    {
        var lookups = _services.Leads.LoadLookups();
        UiKit.Bind(cboSource, ListOption.WithAll(ListOption.FromCodes(LeadSources.All, Labels.LeadSource), "All sources"), null);
        UiKit.Bind(cboReason, ListOption.WithAll(lookups.InquiryReasonOptions(), "All inquiry reasons"), null);
        UiKit.Bind(cboAssigned, ListOption.WithAll(lookups.StaffFilterOptions(), "Anyone assigned"), null);
        RenderPills(new Dictionary<string, int>());
    }

    private string? StatusFilter => Pills.Selected(flpStatus) as string;

    public override void RefreshData()
    {
        var filter = new LeadFilter
        {
            Search = txtSearch.Text,
            Status = StatusFilter,
            Source = UiKit.SelectedCode(cboSource),
            InquiryReasonId = UiKit.SelectedGuid(cboReason),
            AssignedTo = UiKit.SelectedGuid(cboAssigned)
        };
        LoadAsync(() => (Rows: _services.Leads.List(filter), Counts: _services.Leads.PipelineCounts()), data =>
        {
            grid.DataSource = data.Rows;
            RenderPills(data.Counts);
            var total = data.Counts.Values.Sum();
            lblCount.Text = $"Showing {data.Rows.Count} of {total} leads" +
                            (data.Rows.Count < total ? " (filters are hiding some; clear them to see all)" : "");
            SelectPending();
            UpdateButtons();
        });
    }

    /// <summary>One pill per stage with its count over ALL leads, plus All; the chosen one filters the table.</summary>
    private void RenderPills(Dictionary<string, int> counts)
    {
        var options = new List<(object? Value, string Text)> { (null, $"All {counts.Values.Sum()}") };
        options.AddRange(LeadStatuses.All.Select(s => ((object?)s, $"{Labels.LeadStatus(s)} {counts.GetValueOrDefault(s)}")));
        Pills.Set(flpStatus, options, StatusFilter, _ =>
        {
            if (!Loading) RefreshData();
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
    /// A just-added lead must be visible: clear every filter (status pill, search, source, reason,
    /// assignee) so it can't be hidden, then select it. (Its trial also shows in Trial Bookings.)
    /// </summary>
    private void ShowNewLead(Guid leadId)
    {
        Loading = true;
        try
        {
            txtSearch.Text = "";
            Pills.Select(flpStatus, null);
            foreach (var combo in new[] { cboSource, cboReason, cboAssigned })
                if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }
        finally
        {
            Loading = false;
        }
        _selectAfterLoad = leadId;
        RefreshData();
    }

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<LeadListItem>(grid);
        btnOpen.Enabled = row is not null;
        btnOpen.Text = row?.IsConverted == true ? "View" : "Open";
        btnConvert.Enabled = row?.CanConvert == true;   // offered unless Converted / Lost
        btnBookTrial.Enabled = row is { IsConverted: false };
    }

    /// <summary>An overdue trial is the one value printed in clay: someone has to record what happened.</summary>
    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != "NextTrial" || e.CellStyle is null) return;
        if (e.Value is string text && text.StartsWith("Overdue", StringComparison.Ordinal)) e.CellStyle.ForeColor = UiKit.Danger;
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<LeadListItem>(grid, e.RowIndex) is { } row) OpenLead(row);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Enter && grid.Focused && UiKit.SelectedRow<LeadListItem>(grid) is { } row)
        {
            OpenLead(row);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void OpenLead(LeadListItem row, bool bookTrial = false)
    {
        // An edit keeps the current filters; the edited lead stays selected if it still matches them.
        if (LeadEditForm.OpenForSavedId(FindForm()!, _services, row.LeadId, bookTrial) is { } id)
        {
            _selectAfterLoad = id;
            RefreshData();
        }
    }

    private void btnOpen_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<LeadListItem>(grid) is { } row) OpenLead(row);
    }

    private void btnConvert_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<LeadListItem>(grid) is { CanConvert: true } row && AthleteEditForm.ConvertLead(FindForm()!, _services, row.LeadId))
            RefreshData();
    }

    /// <summary>Opens the lead with "Schedule a free trial class" ticked (or its booked trial, if one is active).</summary>
    private void btnBookTrial_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<LeadListItem>(grid) is { IsConverted: false } row) OpenLead(row, bookTrial: true);
    }

    /// <summary>The dashboard's quick action opens the same dialog as btnAddLead.</summary>
    public override bool StartMainAction()
    {
        btnAddLead_Click(btnAddLead, EventArgs.Empty);
        return true;
    }

    private void btnAddLead_Click(object sender, EventArgs e)
    {
        if (LeadEditForm.OpenForSavedId(FindForm()!, _services, null) is { } id) ShowNewLead(id);
    }
}
