using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Audit Logs (Admin): who changed what, and when. At the Main branch the
/// list merges this branch's own log with the club-wide log (staff, catalog, configuration);
/// another branch sees its own log only. Read-only: audit rows are never edited or deleted.
/// Version 3 columns: When · Who · Action · Record; the details are in the panel under the table.
/// </summary>
public partial class AuditLogsTab : DataTabBase
{
    private readonly AppServices _services;
    private DateRange? _dates;

    internal AuditLogsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnClear);
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        cboScope.Visible = services.Session.IsMainBranch;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(AuditListItem.When), "When", 18),
            (nameof(AuditListItem.User), "Who", 18),
            (nameof(AuditListItem.Action), "Action", 22),
            (nameof(AuditListItem.Record), "Record", 42));
    }

    public override string HelpText => _services.Session.IsMainBranch
        ? "Who changed what, and when: branch activity (overrides, voids, conversions, suspensions…) and club-wide changes (staff, catalog, " +
          "configuration), newest first. Audit entries are never edited or deleted."
        : "Who changed what, and when, at this branch, newest first. Club-wide changes are logged at the Main branch. Audit entries are " +
          "never edited or deleted.";

    public override string HelpNote => "The last 30 days at first: choose Any date in the date filter to see everything. Select an entry to read its details under the table.";

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboUser, ListOption.WithAll(_services.AuditLogs.UserOptions(), "All staff"));
        UiKit.Bind(cboAction, ListOption.WithAll(_services.AuditLogs.ActionOptions(), "All actions"));
        UiKit.Bind(cboScope, [new ListOption(null, "Both logs"), new ListOption(AuditScopes.Branch, "Branch activity"), new ListOption(AuditScopes.Club, "Club-wide changes")]);
        _dates = DateRange.Attach(btnDates, RefreshData, LastThirtyDays());
    }

    private static DateOnly LastThirtyDays() => DateOnly.FromDateTime(DateTime.Today.AddDays(-29));

    public override void RefreshData()
    {
        var filter = new AuditFilter
        {
            From = _dates?.From,
            To = _dates?.To,
            UserId = UiKit.SelectedGuid(cboUser),
            Action = UiKit.SelectedCode(cboAction),
            Scope = UiKit.SelectedCode(cboScope),
            Search = txtSearch.Text
        };
        LoadAsync(() => _services.AuditLogs.List(filter), rows =>
        {
            GridPager.Bind(grid, rows);
            lblCount.Text = rows.Count >= 1000 ? "Showing the newest 1,000 entries — narrow the filters to see older ones." : $"Showing {rows.Count} entr{(rows.Count == 1 ? "y" : "ies")}";
            ShowDetails();
        });
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);   // after the table's own change

    private void ShowDetails()
    {
        var row = UiKit.SelectedRow<AuditListItem>(grid);
        txtDetails.Text = row is null
            ? "Select an entry to read its full details."
            : $"{row.When} · {row.User} · {row.Action} · {row.Record} ({row.Scope})\r\n{row.Details}";
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        Loading = true;
        try
        {
            _dates?.Set(LastThirtyDays(), null);
            cboUser.SelectedIndex = cboAction.SelectedIndex = cboScope.SelectedIndex = 0;
            txtSearch.Text = "";
        }
        finally
        {
            Loading = false;
        }
        RefreshData();
    }
}
