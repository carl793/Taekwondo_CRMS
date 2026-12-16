using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Athletes;

/// <summary>
/// "Recently enrolled athletes" (spec 3.1): newest enrollments first.
/// Version 3 columns: Name · Belt · Plan · Enrolled · Membership · Expires. Age and weight categories are
/// filters (and in the profile). Open profile and Suspend / Reinstate act on the selected athlete;
/// Enroll walk-in is the main button.
/// </summary>
public partial class RegistrationTab : DataTabBase
{
    private readonly AppServices _services;

    internal RegistrationTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnRegister);
        UiKit.Secondary(btnOpen, btnSuspend);
        btnSuspend.Visible = services.Session.IsAdmin;   // the service enforces Admin too
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            ("Name", "Name", 26), ("BeltRank", "Belt", 13), ("Plan", "Plan", 15), ("Enrolled", "Enrolled", 14),
            ("MembershipStatus", "Membership", 15), ("MembershipExpiry", "Expires", 14));
        UpdateButtons();
    }

    public override string HelpText =>
        "Newest enrollments first. Open profile (or a double-click) shows the athlete's record; Managers and Admins edit it from there. " +
        "Age and weight categories come from the birthdate and the weight, and are kept up to date.\r\n" +
        "Enroll walk-in is for someone who comes in without an earlier inquiry. If they inquired first, convert their lead instead " +
        "(Leads & Inquiries → Convert), so the inquiry history is kept.\r\n" +
        "Suspend (Admins) stops check-ins until the suspension is lifted with Reinstate.";

    protected override void InitializeFilters()
    {
        var lookups = _services.Athletes.LoadLookups();
        UiKit.Bind(cboMembership, ListOption.WithAll(ListOption.FromCodes(MembershipStatuses.All, s => s), "All memberships"), null);
        UiKit.Bind(cboBelt, ListOption.WithAll(lookups.BeltRankOptions(), "All belt ranks"), null);
        UiKit.Bind(cboAgeCategory, ListOption.WithAll(lookups.AgeCategoryOptions(), "All age categories"), null);
        UiKit.Bind(cboWeightCategory, ListOption.WithAll(lookups.WeightCategoryOptions(), "All weight categories"), null);
    }

    public override void RefreshData()
    {
        var filter = new AthleteFilter
        {
            Search = txtSearch.Text,
            BeltRankId = UiKit.SelectedGuid(cboBelt),
            MembershipStatus = UiKit.SelectedCode(cboMembership),
            AgeCategoryId = UiKit.SelectedGuid(cboAgeCategory),
            WeightCategoryId = UiKit.SelectedGuid(cboWeightCategory)
        };
        LoadAsync(() => (Rows: _services.Athletes.List(filter), Total: _services.Athletes.CountAll()), data =>
        {
            GridPager.Bind(grid, data.Rows);
            lblCount.Text = $"Showing {data.Rows.Count} of {data.Total} athletes";
            UpdateButtons();
        });
    }

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<AthleteListItem>(grid);
        btnOpen.Enabled = row is not null;
        btnSuspend.Enabled = row is not null;
        btnSuspend.Text = row?.IsSuspended == true ? "Reinstate" : "Suspend";
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AthleteListItem>(grid, e.RowIndex) is { } row) OpenAthlete(row);
    }

    private void btnOpen_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AthleteListItem>(grid) is { } row) OpenAthlete(row);
    }

    private void btnSuspend_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AthleteListItem>(grid) is { } row) ToggleSuspension(row);
    }

    /// <summary>The athlete's profile (Edit details is inside it); the record form when profiles aren't part of the plan.</summary>
    private void OpenAthlete(AthleteListItem row)
    {
        var changed = _services.Session.CanRead(Features.AthleteRecords)
            ? AthleteProfileForm.Open(FindForm()!, _services, row.AthleteId)
            : AthleteEditForm.Open(FindForm()!, _services, row.AthleteId);
        if (changed) RefreshData();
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

    /// <summary>The dashboard's quick action opens the same dialog as btnRegister.</summary>
    public override bool StartMainAction()
    {
        btnRegister_Click(btnRegister, EventArgs.Empty);
        return true;
    }

    private void btnRegister_Click(object sender, EventArgs e)
    {
        if (AthleteEditForm.Register(FindForm()!, _services) is not null) RefreshData();
    }
}
