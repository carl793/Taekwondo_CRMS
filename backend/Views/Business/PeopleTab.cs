using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → People (Admin, Main branch only): the club's staff accounts. Accounts
/// are added and edited here; they are deactivated, never deleted. The service enforces the
/// guards (not yourself, always one active Admin) and writes the club-wide audit log.
/// </summary>
public partial class PeopleTab : DataTabBase
{
    private const string EditColumn = "colEdit";
    private readonly AppServices _services;

    internal PeopleTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAdd);
        lblTitle.ForeColor = UiKit.Ink;
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex].Name == EditColumn) e.Value = "Edit";
        };
        btnAdd.Enabled = services.Session.CanWrite(NTA.DOMAIN.Licensing.Features.People);
    }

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
            grid.DataSource = rows;
            UiKit.ActionColumn(grid, EditColumn, "Action", 70);
            var admins = rows.Count(r => r.IsActive && r.Role == Labels.Role(UserRoles.Admin));
            lblCount.Text = $"Showing {rows.Count} account(s) · {admins} active Admin(s) in this list";
        });
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name == EditColumn && UiKit.RowAt<StaffListItem>(grid, e.RowIndex) is { } row) Edit(row.UserId);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<StaffListItem>(grid, e.RowIndex) is { } row) Edit(row.UserId);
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
