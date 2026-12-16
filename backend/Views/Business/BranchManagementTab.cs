using NTA.APPLICATION.Services;
using NTA.INFRASTRUCTURE.sync;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Lab 3: Business Management → Branch Management (Premium, Main branch, Admin). Two pills:
///   Branches — every branch of the club with when the cloud last received its data, and its staff;
///   Requests — the club's requests to the provider with the answers. "Request a branch" sends a new one.
/// Only the Provider Console creates branches (D3). Live data comes from the provider; offline, the list saved here.
/// </summary>
public partial class BranchManagementTab : DataTabBase
{
    private const string Branches = "branches", Requests = "requests";
    private string _view = Branches;
    private readonly AppServices _services;
    private BranchManagementView? _data;

    internal BranchManagementTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnMain);
        UiKit.Secondary(btnSecond, btnThird);
        lblSummary.ForeColor = UiKit.Muted;
        if (!Skin.On) txtDetails.BackColor = UiKit.Canvas;
        btnMain.Text = "Request a branch";
        btnThird.Text = "Refresh";
        btnSecond.Text = "Withdraw";
        GridSkin.Chips(grid, nameof(BranchRow.Status));
        GridSkin.ChipAttention(grid, (rowIndex, column) => column == nameof(BranchRequestRow.Status)
            && UiKit.RowAt<BranchRequestRow>(grid, rowIndex)?.StatusCode == BranchRequestStatuses.Pending);
        grid.DataBindingComplete += (_, _) =>
        {
            if (_view == Branches)
                UiKit.Columns(grid, (nameof(BranchRow.Branch), "Branch", 22), (nameof(BranchRow.Address), "Address", 24), (nameof(BranchRow.Kind), "Type", 9),
                    (nameof(BranchRow.Status), "Status", 11), (nameof(BranchRow.LastSync), "Last data received", 20), (nameof(BranchRow.Staff), "Staff", 8));
            else
                UiKit.Columns(grid, (nameof(BranchRequestRow.Branch), "Branch asked for", 22), (nameof(BranchRequestRow.RequestedBy), "Requested by", 17),
                    (nameof(BranchRequestRow.Requested), "Requested", 13), (nameof(BranchRequestRow.Status), "Status", 12), (nameof(BranchRequestRow.Answer), "Provider's answer", 30));
        };
        Pills.Set(flpView, [(Branches, "Branches"), (Requests, "Requests")], Branches, view =>
        {
            _view = (string)view!;
            Bind();
        });
    }

    public override string HelpText =>
        "The club's branches, as the provider has them. Only the provider creates a branch: click Request a branch, say why, and the provider " +
        "approves or declines it (the answer appears under Requests). An approved branch gets its own key from the provider; install the app at the " +
        "branch's PC and activate it with that key, and it downloads the club's staff and catalogs. A branch has every module of the plan except the " +
        "catalogs, configuration, staff accounts and branch consolidation, which Main keeps. Assign staff to a branch in People.\r\n" +
        "\"Last data received\" is when the cloud last got that branch's backup; Main sees a branch's records in consolidated reports after both have synced.";

    public override void RefreshData()
    {
        LoadAsync(() => _services.Branches.LoadAsync().GetAwaiter().GetResult(), data =>
        {
            _data = data;
            Bind();
        });
    }

    private void Bind()
    {
        if (_data is null) return;
        if (_view == Branches) GridPager.Bind(grid, _data.Branches);
        else GridPager.Bind(grid, _data.Requests);
        lblSummary.Text = _data.Source + (_data.CannotRequest is { } why && _data.Online ? $"\r\nNew requests: {why}" : "");
        lblCount.Text = _view == Branches
            ? $"{_data.Branches.Count(b => b.Status == "Active")} active branch(es)"
            : $"{_data.Requests.Count} request(s) · {_data.Requests.Count(r => r.StatusCode == BranchRequestStatuses.Pending)} waiting for the provider";
        ShowDetails();
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);

    private void ShowDetails()
    {
        btnMain.Enabled = _data is { Online: true, CannotRequest: null } && _services.Branches.CanWrite;
        btnSecond.Visible = _view == Requests;
        if (_view == Branches)
        {
            var b = UiKit.SelectedRow<BranchRow>(grid);
            txtDetails.Text = b is null ? "Select a branch." :
                $"{b.Branch} ({b.Kind}, {b.Status.ToLowerInvariant()})" + (b.Address.Length > 0 ? $"\r\n{b.Address}" : "") +
                $"\r\nLast data received by the cloud: {b.LastSync}\r\nStaff whose home branch this is: {b.Staff} (the club Admin can sign in at any branch)." +
                (b.Kind == "Main" ? "\r\n\r\nMain keeps the club's catalogs, configuration and staff accounts; every branch receives them when it syncs." : "");
            btnSecond.Enabled = false;
            return;
        }
        var r = UiKit.SelectedRow<BranchRequestRow>(grid);
        txtDetails.Text = r?.Details ?? "No request selected.";
        btnSecond.Enabled = r is { StatusCode: BranchRequestStatuses.Pending } && _services.Branches.CanWrite && _data is { Online: true };
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e) { }

    private void btnMain_Click(object? sender, EventArgs e)
    {
        if (!BranchRequestForm.Open(FindForm()!, _services)) return;
        UiKit.ShowInfo(FindForm(), "The request was sent to the provider. Its answer will appear under Requests.", "Request a branch");
        Pills.Select(flpView, Requests, raise: true);
        RefreshData();
    }

    private async void btnSecond_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<BranchRequestRow>(grid) is not { StatusCode: BranchRequestStatuses.Pending } r) return;
        if (!UiKit.Confirm(FindForm(), $"Withdraw the request for {r.Branch}? The provider won't decide it.", "Withdraw request")) return;
        var result = await Task.Run(() => _services.Branches.CancelAsync(r.RequestId, r.Branch));
        if (UiKit.Check(FindForm(), result, "Withdraw request")) RefreshData();
    }

    private void btnThird_Click(object? sender, EventArgs e) => RefreshData();
}
