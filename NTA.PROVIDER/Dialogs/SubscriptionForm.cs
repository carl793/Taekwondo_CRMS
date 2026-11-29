using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Dialogs;

/// <summary>
/// Change the plan (upgrade / downgrade) or renew it (same plan, new paid-until date).
/// A past paid-until date is allowed on purpose: it is how a late payment is recorded, and how the
/// grace period / lapse can be demonstrated.
/// </summary>
public partial class SubscriptionForm : Form
{
    private readonly TenantAdminService _tenants;
    private readonly TenantDetail _tenant;
    private readonly List<TierModel> _tiers;

    internal SubscriptionForm(TenantAdminService tenants, TenantDetail tenant, List<TierModel> tiers)
    {
        _tenants = tenants;
        _tenant = tenant;
        _tiers = tiers;
        InitializeComponent();
        lblTenant.Text = $"{tenant.Name} — currently {tenant.Tier}";
        foreach (var t in tiers) cboTier.Items.Add($"{t.DisplayName} — PHP {t.MonthlyPrice:#,##0}");
        var current = tenant.History.FirstOrDefault(h => h.IsActive);
        dtpStart.Value = (current?.StartDate ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
        dtpPaidUntil.Value = (tenant.PaidUntil ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(1))).ToDateTime(TimeOnly.MinValue);
        cboTier.SelectedIndex = Math.Max(0, tiers.FindIndex(t => t.Tier == tenant.Tier));
    }

    private TierModel? Tier => cboTier.SelectedIndex >= 0 ? _tiers[cboTier.SelectedIndex] : null;

    private void cboTier_SelectedIndexChanged(object? sender, EventArgs e)
    {
        dtpPaidUntil.Enabled = lblPaidUntil.Enabled = Tier is { MonthlyPrice: > 0 };
        // A different plan starts a new subscription (today by default); the same plan is a renewal.
        if (Tier is { } t && t.Tier != _tenant.Tier) dtpStart.Value = DateTime.Today;
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        if (Tier is not { } tier) return;
        var result = _tenants.ChangeSubscription(_tenant.CompanyId, tier.Tier,
            DateOnly.FromDateTime(dtpStart.Value),
            tier.MonthlyPrice > 0 ? DateOnly.FromDateTime(dtpPaidUntil.Value) : null);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
