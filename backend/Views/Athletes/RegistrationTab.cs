using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Athletes;

/// <summary>
/// "Recently enrolled athletes" (mock + spec 3.1): newest enrollments first.
/// Columns: Name · Belt Rank · Age Category · Weight Category · Membership Status · Membership Expiry.
/// </summary>
public partial class RegistrationTab : DataTabBase
{
    private const string ViewColumn = "colView";
    private const string SuspendColumn = "colSuspend";
    private readonly AppServices _services;

    internal RegistrationTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnRegister);
        lblTitle.ForeColor = UiKit.Ink;
        grid.CellFormatting += grid_CellFormatting;
    }

    protected override void InitializeFilters()
    {
        var lookups = _services.Athletes.LoadLookups();
        UiKit.Bind(cboBelt, ListOption.WithAll(lookups.BeltRankOptions(), "All belt ranks"), null);
        UiKit.Bind(cboMembership, ListOption.WithAll(ListOption.FromCodes(MembershipStatuses.All, s => s), "All membership statuses"), null);
        UiKit.Bind(cboAgeCategory, ListOption.WithAll(lookups.AgeCategoryOptions(), "All age categories"), null);
    }

    public override void RefreshData()
    {
        var filter = new AthleteFilter
        {
            Search = txtSearch.Text,
            BeltRankId = UiKit.SelectedGuid(cboBelt),
            MembershipStatus = UiKit.SelectedCode(cboMembership),
            AgeCategoryId = UiKit.SelectedGuid(cboAgeCategory)
        };
        LoadAsync(() => (Rows: _services.Athletes.List(filter), Total: _services.Athletes.CountAll()), data =>
        {
            grid.DataSource = data.Rows;
            if (grid.Columns["Contact"] is { } contact) contact.Visible = false;   // searchable, not a list column
            UiKit.ActionColumn(grid, ViewColumn, "Actions", 80);
            if (_services.Session.IsAdmin) UiKit.ActionColumn(grid, SuspendColumn, "", 110);   // the service enforces Admin too
            lblCount.Text = $"Showing {data.Rows.Count} of {data.Total} records";
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (UiKit.RowAt<AthleteListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ViewColumn) e.Value = _services.Session.HasAtLeast(UserRoles.Manager) ? "View/Edit" : "View";
        else if (column == SuspendColumn) e.Value = row.IsSuspended ? "Lift suspension" : "Suspend";
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AthleteListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ViewColumn) OpenAthlete(row);
        else if (column == SuspendColumn) ToggleSuspension(row);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AthleteListItem>(grid, e.RowIndex) is { } row && grid.Columns[e.ColumnIndex] is not DataGridViewLinkColumn)
            OpenAthlete(row);
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) { }

    private void OpenAthlete(AthleteListItem row)
    {
        if (AthleteEditForm.Open(FindForm()!, _services, row.AthleteId)) RefreshData();
    }

    private void ToggleSuspension(AthleteListItem row)
    {
        if (row.IsSuspended)
        {
            if (!UiKit.Confirm(FindForm(), $"Lift the suspension on {row.Name}? Status goes back to Active/Expired based on the expiry date.")) return;
            if (UiKit.Check(FindForm(), _services.Athletes.SetSuspended(row.AthleteId, false, "Suspension lifted"))) RefreshData();
            return;
        }
        var reason = ReasonPromptForm.Ask(FindForm()!, "Suspend membership",
            $"Reason for suspending {row.Name}'s membership * (disciplinary or other). Suspended athletes are denied at check-in.",
            "Suspend", danger: true);
        if (reason is null) return;
        var entries = _services.Athletes.OpenEventEntries(row.AthleteId);
        var withdraw = entries.Count > 0 && UiKit.Confirm(FindForm(),
            $"{row.Name} is entered in:\n\n{string.Join("\n", entries)}\n\nAlso withdraw them from the events that haven't started? Unpaid fees are cancelled; " +
            "paid ones stay paid (an Admin can refund them on the event screen). If you keep them, the test result or roster submission will ask you to reinstate or withdraw them first.",
            "Suspend membership");
        if (UiKit.Check(FindForm(), _services.Athletes.SetSuspended(row.AthleteId, true, reason, withdraw))) RefreshData();
    }

    private void btnRegister_Click(object sender, EventArgs e)
    {
        if (AthleteEditForm.Register(FindForm()!, _services) is not null) RefreshData();
    }
}
