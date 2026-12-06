using System.Data;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Reports;

/// <summary>
/// Lab 3 (D4): Reports → Branch Consolidation (Premium, Main branch, Admin). The key figures of a period side by side,
/// one column per branch and one for all branches together, counted with the same rules as Reports from Main's copies
/// of the other branches' records (as received at Main's last sync). Reports and Revenue also have a branch selector.
/// </summary>
public partial class ConsolidationTab : DataTabBase
{
    private readonly AppServices _services;
    private BranchComparison? _data;
    private string _period = "6m";

    internal ConsolidationTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        lblSummary.ForeColor = UiKit.Muted;
        if (!Skin.On) txtDetails.BackColor = UiKit.Canvas;
        btnMain.Text = "Refresh";
        UiKit.Secondary(btnMain);
        btnSecond.Visible = btnThird.Visible = false;
        Pills.Set(flpView, [("month", "This month"), ("3m", "3 months"), ("6m", "6 months"), ("year", "Year")], _period, p =>
        {
            _period = (string)p!;
            RefreshData();
        });
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn c in grid.Columns)
            {
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
                c.FillWeight = c.Name == "Figure" ? 26 : c.Name == "Group" ? 12 : 14;
                if (c.Name == "All branches") c.DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
            }
        };
    }

    public override string HelpText =>
        "Every branch's key figures for the period, side by side, and the club as a whole in the last column. They are counted with the same rules as " +
        "Reports (point at a figure there to read how). The other branches' figures come from the records they backed up, as received when Main last " +
        "synced: click Sync to cloud first for the latest. Rates for all branches are worked out from all the records together, not averaged.\r\n" +
        "Reports and Revenue have the same choice (this branch / all branches / one branch) in their branch selector.";

    private (DateOnly From, DateOnly To) Period()
    {
        var today = AppClock.Today;
        var month = new DateOnly(today.Year, today.Month, 1);
        return _period switch
        {
            "month" => (month, today),
            "3m" => (month.AddMonths(-2), today),
            "year" => (new DateOnly(today.Year, 1, 1), today),
            _ => (month.AddMonths(-5), today)
        };
    }

    public override void RefreshData()
    {
        var (from, to) = Period();
        LoadAsync(() => _services.Reports.Compare(new ReportFilter { From = from, To = to }), result =>
        {
            if (!result.Succeeded)
            {
                grid.DataSource = null;
                lblSummary.Text = result.ErrorText;
                return;
            }
            _data = result.Value!;
            var table = new DataTable();
            table.Columns.Add("Group");
            table.Columns.Add("Figure");
            foreach (var c in _data.Columns) table.Columns.Add(c);
            foreach (var row in _data.Rows)
                table.Rows.Add([row.Group, row.Figure, .. row.Values]);
            grid.DataSource = table;
            lblSummary.Text = _data.Note;
            lblCount.Text = $"{_data.Period} · {_data.Columns.Count - 1} branch(es)";
            ShowDetails();
        });
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);

    private void ShowDetails()
    {
        var i = grid.CurrentRow?.Index ?? -1;
        txtDetails.Text = _data is null || i < 0 || i >= _data.Rows.Count ? "Select a figure to read how it is counted."
            : $"{_data.Rows[i].Figure}: {_data.Rows[i].Definition}\r\n\r\n" +
              string.Join("   ·   ", _data.Columns.Select((c, n) => $"{c}: {_data.Rows[i].Values[n]}"));
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e) { }

    private void btnMain_Click(object? sender, EventArgs e) => RefreshData();

    private void btnSecond_Click(object? sender, EventArgs e) { }

    private void btnThird_Click(object? sender, EventArgs e) { }
}
