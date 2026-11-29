using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Dialogs;

/// <summary>Onboarding: club details, plan, its Main branch and the cloud database it backs up to.</summary>
public partial class NewTenantForm : Form
{
    private readonly TenantAdminService _tenants;
    private readonly List<TierModel> _tiers;

    internal NewTenantForm(TenantAdminService tenants, List<TierModel> tiers, IEnumerable<string> cloudNames)
    {
        _tenants = tenants;
        _tiers = tiers;
        InitializeComponent();
        foreach (var t in tiers) cboTier.Items.Add($"{t.DisplayName} — PHP {t.MonthlyPrice:#,##0}/month");
        cboCloud.Items.AddRange(cloudNames.Cast<object>().ToArray());
        txtBranch.Text = "Main Branch";
        dtpPaidUntil.Value = DateTime.Today.AddMonths(1);
        if (tiers.Count > 0) cboTier.SelectedIndex = 0;
    }

    internal Guid CreatedId { get; private set; }

    private TierModel? Tier => cboTier.SelectedIndex >= 0 ? _tiers[cboTier.SelectedIndex] : null;

    private void cboTier_SelectedIndexChanged(object? sender, EventArgs e) =>
        dtpPaidUntil.Enabled = lblPaidUntil.Enabled = Tier is { MonthlyPrice: > 0 };

    private void btnCreate_Click(object? sender, EventArgs e)
    {
        var tier = Tier;
        var result = _tenants.Create(new NewTenantModel
        {
            Code = txtCode.Text,
            Name = txtName.Text,
            ContactEmail = txtEmail.Text,
            Tier = tier?.Tier ?? "",
            PaidUntil = tier is { MonthlyPrice: > 0 } ? DateOnly.FromDateTime(dtpPaidUntil.Value) : null,
            MainBranchName = txtBranch.Text,
            MainBranchAddress = txtAddress.Text,
            CloudCredentialKey = cboCloud.Text
        });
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
