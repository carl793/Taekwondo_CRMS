using System.ComponentModel;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Provider;
using NTA.DOMAIN.Licensing;
using NTA.PROVIDER.Dialogs;

namespace NTA.PROVIDER.Views;

/// <summary>
/// Tenants: onboarding (company + Main branch + cloud database), the plan (tier and paid-until),
/// suspension, branches within the plan's limit, and per-branch keys. The provider sees each
/// club's licence, never its members' records.
/// </summary>
public partial class TenantsView : UserControl
{
    private readonly TenantAdminService _tenants;
    private readonly LibraryService _library;
    private List<TenantListItem> _list = new();
    private TenantDetail? _detail;

    internal TenantsView(TenantAdminService tenants, LibraryService library)
    {
        _tenants = tenants;
        _library = library;
        InitializeComponent();
        foreach (var grid in new[] { gridTenants, gridBranches, gridKeys, gridHistory }) GridStyle.Apply(grid);
        // CurrentCellChanged, not SelectionChanged: when the current cell is set in code (LoadData),
        // SelectionChanged fires while CurrentRow still points at the OLD row, which left the detail
        // panel (and every action button) on the previous tenant.
        gridBranches.CurrentCellChanged += (_, _) => UpdateBranchButton();
        ShowDetail(null);
    }

    public event Action? Changed;

    private bool _loading;

    public void LoadData(Guid? select = null)
    {
        select ??= _detail?.CompanyId;
        _list = _tenants.List();
        var index = Math.Max(0, _list.FindIndex(t => t.CompanyId == select));
        _loading = true;   // the grid raises events while rebinding; the detail is set once, below
        try
        {
            gridTenants.DataSource = _list.Select(t => new TenantRow(t)).ToList();
            if (index < gridTenants.Rows.Count) gridTenants.CurrentCell = gridTenants.Rows[index].Cells[0];
        }
        finally
        {
            _loading = false;
        }
        // Always re-read the highlighted tenant, so the panel shows fresh data after every action.
        ShowDetail(index < _list.Count ? Fetch(_list[index].CompanyId) : null);
    }

    private TenantDetail? Fetch(Guid companyId) => _tenants.Get(companyId) is { Succeeded: true } r ? r.Value : null;

    private void gridTenants_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (_loading) return;
        if (gridTenants.CurrentRow?.DataBoundItem is TenantRow row && row.Id != _detail?.CompanyId) ShowDetail(Fetch(row.Id));
    }

    private void ShowDetail(TenantDetail? d)
    {
        _detail = d;
        var has = d is not null;
        foreach (var b in new Control[] { btnSubscription, btnSuspend, btnApplySchema, btnContactEmail, btnAddBranch, btnIssueKey, btnToggleBranch, btnRevokeKey })
            b.Enabled = has;
        if (d is null)
        {
            lblName.Text = "Select a tenant";
            lblCode.Text = lblPlan.Text = lblCloud.Text = "";
            gridBranches.DataSource = gridKeys.DataSource = gridHistory.DataSource = null;
            return;
        }
        lblName.Text = d.Name;
        lblCode.Text = $"{d.Code}  ·  contact email (members' replies go here): {d.ContactEmail}";
        var paid = d.PaidUntil is { } p ? $"paid until {p:MMM d, yyyy}" : "no end date";
        var limit = d.MaxBranches?.ToString() ?? "unlimited";
        lblPlan.Text = $"{d.Tier} plan  ·  PHP {d.MonthlyPrice:#,##0}/month  ·  {paid}  ·  {StatusText(d.Status)}  ·  branch limit {limit}";
        lblCloud.Text = d.CloudDatabase is null ? "No cloud database" : $"Cloud database: {d.CloudDatabase} on {d.CloudServer} (connection '{d.CloudCredentialKey}')";
        btnSuspend.Text = d.IsSuspended ? "Reinstate" : "Suspend";
        gridBranches.DataSource = d.Branches.Select(b => new BranchRow(b)).ToList();
        gridKeys.DataSource = d.Keys.Select(k => new KeyRow(k)).ToList();
        gridHistory.DataSource = d.History.Select(h => new HistoryRow(h)).ToList();
        UpdateBranchButton();
    }

    private static string StatusText(LicenceStatus s) => s switch
    {
        LicenceStatus.Grace => "in grace period",
        LicenceStatus.Lapsed => "LAPSED (Basic fallback)",
        LicenceStatus.Suspended => "SUSPENDED",
        _ => "active"
    };

    private BranchItem? SelectedBranch =>
        gridBranches.CurrentRow?.DataBoundItem is BranchRow row ? _detail?.Branches.FirstOrDefault(b => b.BranchId == row.Id) : null;

    private void UpdateBranchButton()
    {
        var branch = SelectedBranch;
        btnToggleBranch.Text = branch is { IsActive: false } ? "Reactivate branch" : "Deactivate branch";
        btnToggleBranch.Enabled = branch is not null && !branch.IsMain;
    }

    private void AfterChange(OperationResult? result, string title)
    {
        if (result is { Succeeded: false })
        {
            MessageBox.Show(this, result.ErrorText, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        LoadData(_detail?.CompanyId);
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ actions

    private void btnNewTenant_Click(object? sender, EventArgs e)
    {
        using var dialog = new NewTenantForm(_tenants, _library.Tiers(), Program.CloudConnectionNames());
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var createdId = dialog.CreatedId;
        LoadData(createdId);
        Changed?.Invoke();
        // Act on the tenant just created by its id, never on whatever the panel happens to show.
        if (Fetch(createdId) is not { } created) return;
        if (MessageBox.Show(this, $"{created.Code} ({created.Name}) was created with its Main branch.\n\n" +
                                  $"Apply the schema to {created.Code}'s cloud database and issue its Main branch's key now?",
                "New tenant", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            RunApplySchema(createdId);
            if (created.Branches.FirstOrDefault(b => b.IsMain) is { } main) IssueKey(main.BranchId);
        }
    }

    private void btnSubscription_Click(object? sender, EventArgs e)
    {
        if (_detail is null) return;
        using var dialog = new SubscriptionForm(_tenants, _detail, _library.Tiers());
        if (dialog.ShowDialog(this) == DialogResult.OK) AfterChange(null, "Plan");
    }

    private void btnSuspend_Click(object? sender, EventArgs e)
    {
        if (_detail is null) return;
        var suspend = !_detail.IsSuspended;
        if (suspend && MessageBox.Show(this,
                $"Suspend {_detail.Name}?\n\nNothing is deleted: at their next sign-in every branch becomes read-only (records stay viewable, backups still accepted).",
                "Suspend tenant", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        AfterChange(_tenants.SetSuspended(_detail.CompanyId, suspend), "Suspend");
    }

    private void btnContactEmail_Click(object? sender, EventArgs e)
    {
        if (_detail is null) return;
        using var dialog = new ContactEmailForm(_tenants, _detail);
        if (dialog.ShowDialog(this) == DialogResult.OK) AfterChange(null, "Contact email");
    }

    private void btnApplySchema_Click(object? sender, EventArgs e)
    {
        if (_detail is not null) RunApplySchema(_detail.CompanyId);
    }

    private void RunApplySchema(Guid companyId)
    {
        var title = "Cloud schema — " + (_list.FirstOrDefault(t => t.CompanyId == companyId)?.Code ?? "tenant");
        UseWaitCursor = true;
        try
        {
            var result = _tenants.ApplyCloudSchema(companyId);
            MessageBox.Show(this, result.Succeeded ? result.Value! : result.ErrorText, title,
                MessageBoxButtons.OK, result.Succeeded ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (result.Succeeded) Changed?.Invoke();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not reach the cloud database: " + ex.GetBaseException().Message, title,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void btnAddBranch_Click(object? sender, EventArgs e)
    {
        if (_detail is null) return;
        using var dialog = new AddBranchForm(_tenants, _detail);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        AfterChange(null, "Add branch");
        if (MessageBox.Show(this, "Branch added. Issue its key now?", "Add branch", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            IssueKey(dialog.CreatedId);
    }

    private void btnIssueKey_Click(object? sender, EventArgs e)
    {
        if (SelectedBranch is not { } branch) return;
        if (branch.ActiveKeyHint is not null && MessageBox.Show(this,
                $"{branch.Name} already has an active key (…{branch.ActiveKeyHint}). Issuing a new key revokes it: that workstation must be activated again with the new key.\n\nContinue?",
                "Issue new key", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        IssueKey(branch.BranchId);
    }

    private void IssueKey(Guid branchId)
    {
        var result = _tenants.IssueKey(branchId);
        if (!result.Succeeded)
        {
            MessageBox.Show(this, result.ErrorText, "Issue key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using (var shown = new KeyIssuedForm(result.Value!)) shown.ShowDialog(this);
        AfterChange(null, "Issue key");
    }

    private void btnToggleBranch_Click(object? sender, EventArgs e)
    {
        if (SelectedBranch is not { } branch) return;
        if (branch.IsActive && MessageBox.Show(this,
                $"Deactivate {branch.Name}?\n\nIts records are kept and can still be backed up, but the branch becomes read-only at its next sign-in.",
                "Deactivate branch", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        AfterChange(_tenants.SetBranchActive(branch.BranchId, !branch.IsActive), "Branch");
    }

    private void btnRevokeKey_Click(object? sender, EventArgs e)
    {
        if (gridKeys.CurrentRow?.DataBoundItem is not KeyRow key || !key.Active) return;
        if (MessageBox.Show(this, $"Revoke key …{key.Key} of {key.Branch}? That workstation can no longer sync or refresh its licence until it is activated with a new key.",
                "Revoke key", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        AfterChange(_tenants.RevokeKey(key.Id), "Revoke key");
    }

    // ------------------------------------------------------------------ grid rows

    private sealed class TenantRow(TenantListItem t)
    {
        [Browsable(false)] public Guid Id { get; } = t.CompanyId;
        public string Code { get; } = t.Code;
        public string Name { get; } = t.Name;
        public string Plan { get; } = t.Tier;
        public string Status { get; } = t.Status.ToString();
        [DisplayName("Paid until")] public string PaidUntil { get; } = t.PaidUntil?.ToString("MMM d, yyyy") ?? "—";
        public int Branches { get; } = t.Branches;
    }

    private sealed class BranchRow(BranchItem b)
    {
        [Browsable(false)] public Guid Id { get; } = b.BranchId;
        public string Branch { get; } = b.Name;
        public string Type { get; } = b.IsMain ? "Main" : "Additional";
        public string Status { get; } = b.IsActive ? "Active" : "Deactivated";
        [DisplayName("Active key")] public string Key { get; } = b.ActiveKeyHint is { } h ? "…" + h : "none issued";
        public string Address { get; } = b.Address ?? "";
    }

    private sealed class KeyRow(KeyItem k)
    {
        [Browsable(false)] public Guid Id { get; } = k.CredentialId;
        [Browsable(false)] public bool Active { get; } = k.IsActive;
        public string Branch { get; } = k.BranchName;
        public string Key { get; } = k.Hint;
        public string Issued { get; } = k.IssuedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt");
        public string Status { get; } = k.IsActive ? "Active" : $"Revoked {k.RevokedAt?.ToLocalTime():MMM d, yyyy}";
    }

    private sealed class HistoryRow(SubscriptionItem h)
    {
        public string Plan { get; } = h.Tier;
        [DisplayName("PHP / month")] public string Price { get; } = h.MonthlyPrice.ToString("#,##0");
        public string Start { get; } = h.StartDate.ToString("MMM d, yyyy");
        [DisplayName("Paid until")] public string End { get; } = h.EndDate?.ToString("MMM d, yyyy") ?? "—";
        public string Current { get; } = h.IsActive ? "Yes" : "";
    }
}

/// <summary>Plain, read-only list grids.</summary>
internal static class GridStyle
{
    public static void Apply(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        // Plain headers: no highlighted header for the current cell's column.
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
    }
}
