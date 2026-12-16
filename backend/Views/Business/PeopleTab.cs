using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → People (Admin, Main branch only): the club's staff accounts. Accounts
/// are added and edited here; they are deactivated, never deleted. The service enforces the
/// guards (not yourself, always one active Admin) and writes the club-wide audit log.
/// Version 3 columns: Name · Email · Role · Branch · Status · Last sign-in; Edit is a button.
/// </summary>
public partial class PeopleTab : DataTabBase
{
    private readonly AppServices _services;

    internal PeopleTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAdd);
        UiKit.Secondary(btnEdit);
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(StaffListItem.Name), "Name", 22),
            (nameof(StaffListItem.Email), "Email", 26),
            (nameof(StaffListItem.Role), "Role", 13),
            (nameof(StaffListItem.HomeBranch), "Branch", 15),
            (nameof(StaffListItem.Status), "Status", 11),
            (nameof(StaffListItem.LastSignIn), "Last sign-in", 16));
        btnAdd.Enabled = services.Session.CanWrite(NTA.DOMAIN.Licensing.Features.People);
    }

    public override string HelpText =>
        "The club's staff accounts. Accounts are added and edited here, and deactivated, never deleted. You can't deactivate yourself, " +
        "and the club always keeps one active Admin. Every change is in the club-wide audit log.";

    public override string HelpNote =>
        "Branch is where the account signs in. Last sign-in is the last time on this PC. Double-click an account to edit it.";

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboRole, ListOption.WithAll(ListOption.FromCodes([UserRoles.Admin, UserRoles.Manager, UserRoles.DeskStaff], Labels.Role), "All roles"));
        UiKit.Bind(cboStatus, [new ListOption(true, "Active"), new ListOption(false, "Inactive"), new ListOption(null, "All accounts")], true);
    }

    public override void RefreshData()
    {
        var filter = new StaffFilter
        {
            Search = txtSearch.Text,
            Role = UiKit.SelectedCode(cboRole),
            Active = UiKit.Selected(cboStatus)?.Value as bool?
        };
        LoadAsync(() => _services.People.List(filter), rows =>
        {
            GridPager.Bind(grid, rows);
            var admins = rows.Count(r => r.IsActive && r.Role == Labels.Role(UserRoles.Admin));
            lblCount.Text = $"Showing {rows.Count} account(s) · {admins} active Admin(s) in this list";
            UpdateButtons();
        });
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void UpdateButtons() => btnEdit.Enabled = UiKit.SelectedRow<StaffListItem>(grid) is not null;

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<StaffListItem>(grid, e.RowIndex) is { } row) Edit(row.UserId);
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<StaffListItem>(grid) is { } row) Edit(row.UserId);
    }

    private void Edit(Guid userId)
    {
        if (StaffEditForm.Open(FindForm()!, _services, userId)) RefreshData();
    }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        if (StaffEditForm.Open(FindForm()!, _services, null)) RefreshData();
    }
}
