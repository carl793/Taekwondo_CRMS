using System.Globalization;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA_CRMS.UI;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Record payment (mock layout + spec 4.2) for recurring members. Pay an existing open charge,
/// or raise a new one priced from the club's list (membership renewal, promotion test,
/// tournament, walk-in), optionally discounted. Change recalculates as you type; Save stays
/// disabled while the tendered amount is short. The service re-checks everything.
/// </summary>
public partial class RecordPaymentForm : Form
{
    private readonly AppServices _services;
    private readonly TenantLookups _lookups;
    private readonly string? _preferredChargeType;
    private readonly Guid? _preferredChargeId;
    private PaymentContext? _context;
    private Guid? _contextFor;
    private bool _contextLoaded;

    private RecordPaymentForm(AppServices services, Guid? athleteId, string? chargeType, Guid? chargeId)
    {
        _services = services;
        _preferredChargeType = chargeType;
        _preferredChargeId = chargeId;
        InitializeComponent();
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblValidation.ForeColor = UiKit.Danger;

        _lookups = services.Payments.LoadLookups();
        UiKit.MakeSearchable(cboAthlete);
        UiKit.Prompt(cboAthlete, "Select athlete (type to search)");
        UiKit.Prompt(cboChargeType, "Pick the athlete payee first");
        UiKit.Bind(cboAthlete, services.Athletes.AthleteOptions(), athleteId);
        UiKit.Bind(cboDiscount, ListOption.WithAll(_lookups.PromoOptions(AppClock.Today), "No discount"), null);
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), PaymentMethods.Cash);
        dtpPaymentDate.MaxDate = DateTime.Today;
        dtpPaymentDate.Value = DateTime.Today;   // when the cash was actually received; editable
        dtpPaymentDate.ValueChanged += (_, _) => { DescribeCharge(); UpdateAmounts(); };
        lblRecordedBy.Text = $"Recorded by: {services.Session.FullName} (set automatically)";

        LoadContext();
    }

    /// <summary>Returns true if a payment was saved. Optionally preselects athlete, charge type or an open charge.</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? athleteId = null, string? chargeType = null, Guid? chargeId = null)
    {
        using var form = new RecordPaymentForm(services, athleteId, chargeType, chargeId);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private bool IsNewCharge => cboCharge.SelectedItem is ListOption { Value: null };

    private ChargeTypeOption? SelectedType =>
        _context?.ChargeTypes.FirstOrDefault(t => t.Key == UiKit.SelectedCode(cboChargeType));

    private void cboAthlete_SelectedIndexChanged(object? sender, EventArgs e) => LoadContext();

    private void LoadContext()
    {
        var athleteId = UiKit.SelectedGuid(cboAthlete);
        if (_contextLoaded && athleteId == _contextFor) return;
        _contextLoaded = true;
        _contextFor = athleteId;
        _context = athleteId is { } id && _services.Payments.GetContext(id) is { Succeeded: true } r ? r.Value : null;

        // "Pay for": a new charge, or one of the athlete's open (unpaid / overdue) charges.
        var payFor = new List<ListOption> { new(null, "New charge") };
        if (_context is not null)
            payFor.AddRange(_context.OpenCharges.Select(c => new ListOption(c.ChargeId, "Open charge: " + c.Label)));
        var preselect = _preferredChargeId is { } pc && _context?.OpenCharges.Any(c => c.ChargeId == pc) == true ? (object)pc : null;
        UiKit.Bind(cboCharge, payFor, preselect);
        if (cboCharge.SelectedIndex < 0) cboCharge.SelectedIndex = 0;

        // One option per membership plan (current plan first) and per fee; preselect the requested type.
        var types = _context?.ChargeTypes.Select(t => new ListOption(t.Key, t.Label)).ToList() ?? new();
        var preferred = _context?.ChargeTypes.FirstOrDefault(t => t.ChargeType == (_preferredChargeType ?? ChargeTypes.Membership))?.Key;
        UiKit.Bind(cboChargeType, types, preferred);
        if (cboChargeType.SelectedIndex < 0 && cboChargeType.Items.Count > 0) cboChargeType.SelectedIndex = 0;

        ApplyChargeMode();
    }

    private void cboCharge_SelectedIndexChanged(object? sender, EventArgs e) => ApplyChargeMode();

    private void cboChargeType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Pre-fill the club's price for the chosen type (staff may still edit it).
        numPrice.Value = SelectedType?.Price is { } price ? Math.Min(price, numPrice.Maximum) : 0;
        DescribeCharge();
        UpdateAmounts();
    }

    /// <summary>New charge: type / price / discount are editable. Existing charge: they're fixed.</summary>
    private void ApplyChargeMode()
    {
        var isNew = IsNewCharge;
        cboChargeType.Enabled = numPrice.Enabled = cboDiscount.Enabled = isNew;
        if (!isNew) UiKit.Select(cboDiscount, null);
        cboChargeType_SelectedIndexChanged(this, EventArgs.Empty);
    }

    private void DescribeCharge()
    {
        lblAutoFill.Text = "";
        if (_context is null) return;
        if (!IsNewCharge)
        {
            lblAutoFill.Text = "Paying an existing open charge: its amount was set when the charge was raised.";
            return;
        }
        if (SelectedType is not { } type) return;
        if (type.Price is null)
        {
            lblAutoFill.Text = type.ChargeType == ChargeTypes.Membership
                ? $"The {type.PlanName} plan has no price yet. An Admin sets it in Business Management → Catalog."
                : $"No club price is set for this charge yet — enter the price.";
            return;
        }
        if (type.ChargeType == ChargeTypes.Membership && type.DurationMonths is { } months)
        {
            var (start, end) = MembershipRules.RenewalPeriod(_context.MembershipExpiry, UiKit.ToDateOnly(dtpPaymentDate), months);
            lblAutoFill.Text = $"Renewal on the {type.PlanName} plan: covers {start:MMM d, yyyy} – {end:MMM d, yyyy} " +
                               (_context.MembershipExpiry > UiKit.ToDateOnly(dtpPaymentDate) ? "(added after the current expiry)" : "(starts on the received-at date)") +
                               (type.IsCurrentPlan || _context.MembershipPlanName is null ? "." : $". The athlete switches from {_context.MembershipPlanName} to {type.PlanName}.");
        }
        else
            lblAutoFill.Text = "Price pre-filled from the club's price list — edit it if this charge differs.";
    }

    private void Amounts_Changed(object? sender, EventArgs e) => UpdateAmounts();

    private void Amount_KeyUp(object? sender, KeyEventArgs e) => UpdateAmounts();

    /// <summary>NumericUpDown only commits Value on leave — read the typed text for live updates.</summary>
    private static decimal LiveValue(NumericUpDown n) =>
        decimal.TryParse(n.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v) ? v : n.Value;

    private decimal AmountDue()
    {
        if (IsNewCharge) return PaymentService.Quote(LiveValue(numPrice), UiKit.SelectedGuid(cboDiscount), _lookups).AmountDue;
        var chargeId = UiKit.Selected(cboCharge)?.Value as Guid?;
        return _context?.OpenCharges.FirstOrDefault(c => c.ChargeId == chargeId)?.Amount ?? 0;
    }

    private void UpdateAmounts()
    {
        var due = AmountDue();
        var tendered = LiveValue(numTendered);
        txtAmountDue.Text = AppClock.FormatMoney(due);
        txtChange.Text = AppClock.FormatMoney(Math.Max(0, PaymentRules.ComputeChange(due, tendered)));

        var problem = "";
        if (UiKit.SelectedGuid(cboAthlete) is null) problem = "Select the athlete payee.";
        else if (due <= 0) problem = IsNewCharge ? "Enter the price of the charge." : "";
        else if (tendered > 0 && !PaymentRules.IsFullySettled(due, tendered))
            problem = $"Amount tendered is {AppClock.FormatMoney(due - tendered)} short. Partial payments are not allowed.";
        lblValidation.Text = problem;

        btnSave.Enabled = UiKit.SelectedGuid(cboAthlete) is not null && due > 0 && PaymentRules.IsFullySettled(due, tendered);
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        var isNew = IsNewCharge;
        if (!LateEntry.Ask(this, _services, UiKit.ToDateOnly(dtpPaymentDate), out var lateReason)) return;
        var result = _services.Payments.RecordPayment(new PaymentFormModel
        {
            AthleteId = UiKit.SelectedGuid(cboAthlete),
            ExistingChargeId = isNew ? null : UiKit.Selected(cboCharge)?.Value as Guid?,
            NewChargeType = isNew ? SelectedType?.ChargeType : null,
            MembershipPlanId = isNew ? SelectedType?.PlanId : null,
            NewChargeAmount = isNew ? LiveValue(numPrice) : null,
            PromoId = isNew ? UiKit.SelectedGuid(cboDiscount) : null,
            PaymentMethod = UiKit.SelectedCode(cboMethod),
            AmountTendered = LiveValue(numTendered),
            PaymentDate = UiKit.ToDateOnly(dtpPaymentDate),
            LateReason = lateReason
        });
        if (!UiKit.Check(this, result)) return;

        var r = result.Value!;
        UiKit.ShowInfo(this,
            $"Payment saved.\n\nAmount due: {AppClock.FormatMoney(r.AmountDue)}\nTendered: {AppClock.FormatMoney(r.AmountTendered)}\nChange due: {AppClock.FormatMoney(r.ChangeGiven)}" +
            (r.MembershipExtendedTo is { } until ? $"\n\nMembership extended to {until:MMM d, yyyy}." : "") +
            (r.PlanChangedTo is { } plan ? $"\nPlan changed to {plan}." : ""),
            "Payment recorded");
        DialogResult = DialogResult.OK;
        Close();
    }
}
