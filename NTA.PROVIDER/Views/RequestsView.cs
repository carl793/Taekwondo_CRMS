using NTA.APPLICATION.Provider;
using NTA.PROVIDER.Dialogs;

namespace NTA.PROVIDER.Views;

/// <summary>
/// Lab 3: Branch requests. Clubs ask for branches from their app (Branch Management); the requests arrive in the cloud
/// Master and are decided here. Approve creates the branch and its key and publishes Master, so the key works at once;
/// Decline sends the reason back to the club.
/// </summary>
public partial class RequestsView : UserControl
{
    private readonly BranchRequestService _requests;

    internal RequestsView(BranchRequestService requests)
    {
        _requests = requests;
        InitializeComponent();
        GridStyle.Apply(grid);
        ShowSelected();
    }

    /// <summary>Raised after an approval (the local Master changed and was published).</summary>
    public event Action? Changed;

    public async void LoadData()
    {
        lblStatus.Text = "Reading the cloud Master...";
        btnRefresh.Enabled = false;
        var pendingOnly = chkPendingOnly.Checked;
        var result = await Task.Run(() => _requests.List(pendingOnly));
        btnRefresh.Enabled = true;
        if (!result.Succeeded)
        {
            grid.DataSource = null;
            lblStatus.Text = string.Join(" ", result.Errors);
            ShowSelected();
            return;
        }
        var list = result.Value!;
        grid.DataSource = list;
        var waiting = list.Count(r => r.StatusCode == "Pending");
        lblStatus.Text = $"{list.Count} request(s) shown · {waiting} waiting for a decision · read {DateTime.Now:h:mm tt}";
        ShowSelected();
    }

    private BranchRequestItem? Selected => grid.CurrentRow?.DataBoundItem as BranchRequestItem;

    private void ShowSelected()
    {
        var r = Selected;
        txtDetails.Text = r?.Details ?? "Select a request.";
        btnApprove.Enabled = btnDecline.Enabled = r is { StatusCode: "Pending" };
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => ShowSelected();

    private void chkPendingOnly_CheckedChanged(object? sender, EventArgs e) => LoadData();

    private void btnRefresh_Click(object? sender, EventArgs e) => LoadData();

    private async void btnApprove_Click(object? sender, EventArgs e)
    {
        if (Selected is not { StatusCode: "Pending" } r) return;
        var note = NoteForm.Ask(this, "Approve branch request",
            $"Approve {r.BranchName} for {r.Club}? This creates the branch, issues its key and publishes Master to the cloud. " +
            "Optional note for the club:", "Approve", required: false);
        if (note is null) return;
        btnApprove.Enabled = btnDecline.Enabled = false;
        lblStatus.Text = "Creating the branch and publishing Master...";
        var result = await Task.Run(() => _requests.Approve(r.RequestId, note));
        if (!result.Succeeded)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, result.Errors), "Approve branch request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            LoadData();
            return;
        }
        using (var shown = new KeyIssuedForm(result.Value!)) shown.ShowDialog(this);
        Changed?.Invoke();
        LoadData();
    }

    private async void btnDecline_Click(object? sender, EventArgs e)
    {
        if (Selected is not { StatusCode: "Pending" } r) return;
        var reason = NoteForm.Ask(this, "Decline branch request", $"Decline {r.BranchName} for {r.Club}? The club sees this reason:", "Decline", required: true);
        if (reason is null) return;
        var result = await Task.Run(() => _requests.Decline(r.RequestId, reason));
        if (!result.Succeeded) MessageBox.Show(this, string.Join(Environment.NewLine, result.Errors), "Decline branch request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        LoadData();
    }
}
