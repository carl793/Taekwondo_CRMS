using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Leads;

/// <summary>
/// Trial Bookings (spec 2.4): a cross-lead view of what trials are happening. Row actions
/// call the same TrialService the Lead form uses, so both behave identically.
/// </summary>
public partial class TrialBookingsTab : DataTabBase
{
    private readonly AppServices _services;

    internal TrialBookingsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnAttended, btnNoShow, btnReschedule, btnOpenLead);
        UiKit.DangerButton(btnCancelTrial);
        lblTitle.ForeColor = UiKit.Ink;
    }

    protected override void InitializeFilters()
    {
        var statuses = new List<ListOption> { new(TrialStatuses.Scheduled, "Scheduled (incl. overdue)"), new(TrialService.OverdueFilter, "Overdue only") };
        statuses.AddRange(ListOption.FromCodes(TrialStatuses.All.Where(s => s != TrialStatuses.Scheduled), Labels.TrialStatus));
        UiKit.Bind(cboStatus, ListOption.WithAll(statuses, "All statuses"), TrialStatuses.Scheduled);   // default: what's coming up
    }

    public override void RefreshData()
    {
        var filter = new TrialFilter
        {
            Search = txtSearch.Text,
            Status = UiKit.SelectedCode(cboStatus),
            From = UiKit.CheckedDate(dtpFrom),
            To = UiKit.CheckedDate(dtpTo)
        };
        LoadAsync(() => _services.Trials.List(filter), rows =>
        {
            grid.DataSource = rows;
            var overdue = rows.Count(r => r.Status == TrialService.OverdueFilter);
            lblCount.Text = $"Showing {rows.Count} booking(s)" + (overdue > 0 ? $" · {overdue} overdue" : "");
            UpdateButtons();
        });
    }

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<TrialListItem>(grid);
        btnAttended.Enabled = btnNoShow.Enabled = btnReschedule.Enabled = btnCancelTrial.Enabled = row?.IsActionable == true;
        btnOpenLead.Enabled = row is not null;
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => UpdateButtons();

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e) { }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) btnOpenLead_Click(sender!, e);
    }

    private void Run(Func<Guid, OperationResult> action, string? confirm = null)
    {
        if (UiKit.SelectedRow<TrialListItem>(grid) is not { IsActionable: true } row) return;
        if (confirm is not null && !UiKit.Confirm(FindForm(), confirm.Replace("{lead}", row.LeadName))) return;
        if (UiKit.Check(FindForm(), action(row.TrialId), "Trial booking")) RefreshData();
    }

    private void btnAttended_Click(object sender, EventArgs e) => Run(_services.Trials.MarkAttended);

    private void btnNoShow_Click(object sender, EventArgs e) =>
        Run(_services.Trials.MarkNoShow, "Mark {lead}'s trial as a No-Show?\n\nA follow-up email draft will be queued in the Emails tab for review.");

    private void btnCancelTrial_Click(object sender, EventArgs e) =>
        Run(_services.Trials.Cancel, "Cancel {lead}'s trial booking? No follow-up email is drafted.");

    private void btnReschedule_Click(object sender, EventArgs e)
    {
        if (UiKit.SelectedRow<TrialListItem>(grid) is not { IsActionable: true } row) return;
        var when = DateTimePromptForm.Ask(FindForm()!, "Reschedule trial", $"New date and time for {row.LeadName}'s trial class", DateTime.Now);
        if (when is null) return;
        Run(id => _services.Trials.Reschedule(id, when.Value));
    }

    private void btnOpenLead_Click(object sender, EventArgs e)
    {
        if (UiKit.SelectedRow<TrialListItem>(grid) is not { } row) return;
        if (LeadEditForm.Open(FindForm()!, _services, row.LeadId)) RefreshData();
    }
}
