using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Dialogs;

/// <summary>Adds an additional (non-main) branch, within the plan's branch limit.</summary>
public partial class AddBranchForm : Form
{
    private readonly TenantAdminService _tenants;
    private readonly TenantDetail _tenant;

    internal AddBranchForm(TenantAdminService tenants, TenantDetail tenant)
    {
        _tenants = tenants;
        _tenant = tenant;
        InitializeComponent();
        var limit = tenant.MaxBranches?.ToString() ?? "unlimited";
        lblTenant.Text = $"{tenant.Name} — {tenant.Branches.Count(b => b.IsActive)} active of {limit} allowed";
    }

    internal Guid CreatedId { get; private set; }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        var result = _tenants.AddBranch(_tenant.CompanyId, txtName.Text, txtAddress.Text);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        CreatedId = result.Value;
        DialogResult = DialogResult.OK;
        Close();
    }
}
