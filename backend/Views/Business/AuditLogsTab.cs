using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Audit Logs (Admin): who changed what, and when. At the Main branch the
/// list merges this branch's own log with the club-wide log (staff, catalog, configuration);
/// another branch sees its own log only. Read-only: audit rows are never edited or deleted.
/// </summary>
public partial class AuditLogsTab : DataTabBase
{
    private readonly AppServices _services;

    internal AuditLogsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnClear);
        lblTitle.ForeColor = UiKit.Ink;
        lblSubtitle.Text = services.Session.IsMainBranch
            ? "Branch activity (overrides, voids, conversions, suspensions…) and club-wide changes (staff, catalog, configuration). Newest first."
            : "This branch's activity. Club-wide changes are logged at the Main branch. Newest first.";
        lblScope.Visible = cboScope.Visible = services.Session.IsMainBranch;
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboUser, ListOption.WithAll(_services.AuditLogs.UserOptions(), "All staff"));
        UiKit.Bind(cboAction, ListOption.WithAll(_services.AuditLogs.ActionOptions(), "All actions"));
        UiKit.Bind(cboScope, [new ListOption(null, "Both logs"), new ListOption(AuditScopes.Branch, "Branch activity"), new ListOption(AuditScopes.Club, "Club-wide changes")]);
        dtpFrom.Value = DateTime.Today.AddDays(-29);
        dtpFrom.Checked = true;
    }

    public override void RefreshData()
    {
        var filter = new AuditFilter
        {
            From = UiKit.CheckedDate(dtpFrom),
            To = UiKit.CheckedDate(dtpTo),
            UserId = UiKit.SelectedGuid(cboUser),
            Action = UiKit.SelectedCode(cboAction),
            Scope = UiKit.SelectedCode(cboScope),
            Search = txtSearch.Text
        };
        LoadAsync(() => _services.AuditLogs.List(filter), rows =>
        {
            grid.DataSource = rows;
            if (grid.Columns[nameof(AuditListItem.Details)] is { } details) details.FillWeight = 220;
            lblCount.Text = rows.Count >= 1000 ? "Showing the newest 1,000 entries — narrow the filters to see older ones." : $"Showing {rows.Count} entr{(rows.Count == 1 ? "y" : "ies")}";
            ShowDetails();
        });
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => ShowDetails();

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
            dtpFrom.Value = DateTime.Today.AddDays(-29);
            dtpFrom.Checked = true;
            dtpTo.Checked = false;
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
