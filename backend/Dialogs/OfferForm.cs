using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Catalog → Promos (QA round, 2026-12-16): an offer is more than a discount. It has a kind (seasonal, loyalty,
/// early renewal, welcome back, ...), who may use it (everyone, or only the people a campaign sends it to), and
/// conditions (memberships only, once per person). The campaign planner opens it too, for "New offer…".
/// CatalogService validates and audits; the counter and registration enforce who may use it (OfferEligibility).
/// </summary>
public partial class OfferForm : Form
{
    private readonly AppServices _services;
    private readonly CatalogItemModel _model;
    private bool _filling;

    private OfferForm(AppServices services, CatalogItemModel model)
    {
        _services = services;
        _model = model;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        Text = model.Id is null ? "Add offer" : "Edit offer";
        UiKit.Bind(cboKind, ListOption.FromCodes(PromoKinds.All, Labels.PromoKind));
        UiKit.Bind(cboWho,
        [
            new ListOption(PromoEligibility.Everyone, "Everyone (staff can apply it to anyone)"),
            new ListOption(PromoEligibility.CampaignOnly, "Only the people a campaign sends it to")
        ]);
        UiKit.Bind(cboType, [new ListOption(PromoDiscountTypes.Percentage, "Percentage off"), new ListOption(PromoDiscountTypes.FixedAmount, "Fixed amount off")]);
        Fill();
    }

    /// <summary>Catalog → Promos: add (id null) or edit an offer. True when saved.</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? id) => Show(owner, services, id, null) is not null;

    /// <summary>
    /// The campaign planner's "New offer…": a campaign-only offer of the kind that suits the goal, valid for the
    /// campaign's dates. Returns the new offer's id, or null when cancelled.
    /// </summary>
    internal static Guid? NewForCampaign(IWin32Window owner, AppServices services, string goal, string campaignName, DateOnly start, DateOnly end) =>
        Show(owner, services, null, m =>
        {
            m.Name = campaignName.Length > 100 ? campaignName[..100] : campaignName;
            m.OfferKind = PromoKinds.ForGoal(goal);
            m.Eligibility = PromoEligibility.CampaignOnly;
            m.MembershipOnly = goal is CampaignGoals.Renewal or CampaignGoals.WinBack or CampaignGoals.Conversion;
            m.OncePerPerson = true;
            m.Code = PromoDiscountTypes.Percentage;
            m.Amount = 10;
            m.Date1 = start;
            m.Date2 = end;
        });

    private static Guid? Show(IWin32Window owner, AppServices services, Guid? id, Action<CatalogItemModel>? preset)
    {
        if (!Opening.Load(owner, () => id is { } existing
                ? services.Catalog.Get(CatalogKinds.Promos, existing)
                : OperationResult<CatalogItemModel>.Ok(services.Catalog.New(CatalogKinds.Promos)), out var found)) return null;
        if (!UiKit.Check(owner, found, "Offer")) return null;
        var model = found.Value!;
        preset?.Invoke(model);
        using var form = new OfferForm(services, model);
        return form.ShowDialog(owner) == DialogResult.OK ? model.Id : null;
    }

    private void Fill()
    {
        _filling = true;
        try
        {
            txtName.Text = _model.Name;
            UiKit.Select(cboKind, _model.OfferKind);
            UiKit.Select(cboWho, _model.Eligibility);
            UiKit.Select(cboType, _model.Code ?? PromoDiscountTypes.Percentage);
            if (cboType.SelectedIndex < 0) cboType.SelectedIndex = 0;
            AmountField();
            if (_model.Amount is { } amount) numAmount.Value = Math.Clamp(amount, numAmount.Minimum, numAmount.Maximum);
            SetDate(dtpFrom, _model.Date1);
            SetDate(dtpTo, _model.Date2);
            chkMembershipOnly.Checked = _model.MembershipOnly;
            chkOncePerPerson.Checked = _model.OncePerPerson;
            chkActive.Checked = _model.IsActive;
            chkActive.Enabled = false;
            chkActive.Visible = _model.Id is not null;
            lblHint.Text = "\"Everyone\" offers are in the discount list for any athlete while switched on and within their dates. " +
                           "\"Campaign people only\" offers appear only for the people a running campaign sent them to (not those held back), " +
                           "at registration and at the payment counter." +
                           (_model.Id is null ? "" : "\r\nEmails already drafted keep the wording they had; a change applies to payments from now on.");
        }
        finally { _filling = false; }
        Summarize();
    }

    private static void SetDate(DateTimePicker picker, DateOnly? date)
    {
        picker.Checked = date is not null;
        if (date is { } d) UiKit.SetDate(picker, d);
    }

    private void AmountField()
    {
        var percent = UiKit.SelectedCode(cboType) == PromoDiscountTypes.Percentage;
        lblAmount.Text = percent ? "Percent off *" : "Amount off (₱) *";
        numAmount.DecimalPlaces = percent ? 0 : 2;
        numAmount.Maximum = percent ? 100 : 1_000_000;
        numAmount.Increment = percent ? 5 : 50;
    }

    private void cboType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_filling) return;
        AmountField();
        Summarize();
    }

    private void Changed(object? sender, EventArgs e)
    {
        if (!_filling) Summarize();
    }

    /// <summary>The offer in one plain sentence, as it is set now.</summary>
    private void Summarize()
    {
        var percent = UiKit.SelectedCode(cboType) == PromoDiscountTypes.Percentage;
        var value = percent ? $"{numAmount.Value:0}% off" : $"{AppClock.FormatMoney(numAmount.Value)} off";
        var on = chkMembershipOnly.Checked ? "memberships (enrolment and renewals)" : "any charge";
        var who = UiKit.SelectedCode(cboWho) == PromoEligibility.CampaignOnly ? "only for the people a running campaign sends it to" : "for anyone";
        var from = UiKit.CheckedDate(dtpFrom);
        var to = UiKit.CheckedDate(dtpTo);
        var when = (from, to) switch
        {
            (null, null) => "with no date limit",
            ({ } f, null) => $"from {AppClock.FormatDate(f)}",
            (null, { } t) => $"until {AppClock.FormatDate(t)}",
            ({ } f, { } t) => $"from {AppClock.FormatDate(f)} until {AppClock.FormatDate(t)}"
        };
        lblSummary.Text = $"{value} {on}, {who}, {when}" + (chkOncePerPerson.Checked ? "; once per person." : ".");
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        _model.Name = txtName.Text;
        _model.OfferKind = UiKit.SelectedCode(cboKind) ?? PromoKinds.General;
        _model.Eligibility = UiKit.SelectedCode(cboWho) ?? PromoEligibility.Everyone;
        _model.Code = UiKit.SelectedCode(cboType);
        _model.Amount = numAmount.Value;
        _model.Date1 = UiKit.CheckedDate(dtpFrom);
        _model.Date2 = UiKit.CheckedDate(dtpTo);
        _model.MembershipOnly = chkMembershipOnly.Checked;
        _model.OncePerPerson = chkOncePerPerson.Checked;
        var result = _services.Catalog.Save(_model);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
