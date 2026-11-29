using System.Globalization;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Add / Edit Athlete (spec 3.2), also the Lead → Athlete conversion form (2.5).
/// New registrations include the first MEMBERSHIP PAYMENT (mock "Membership payment" step):
/// plan price − discount = amount due, tendered → change, payment type, received-at.
/// Saving creates the athlete, the membership charge and the payment in one transaction.
/// All derived values come from AthleteService.Derive — the same rules the save path uses.
/// </summary>
public partial class AthleteEditForm : Form
{
    private enum Mode { Register, Edit, View, Convert }

    private readonly AppServices _services;
    private readonly TenantLookups _lookups;
    private readonly AthleteFormModel _model;
    private readonly Mode _mode;
    private bool _startFollowsEnrollment;
    private bool _syncing;

    private bool TakesPayment => _mode is Mode.Register or Mode.Convert;

    private AthleteEditForm(AppServices services, TenantLookups lookups, AthleteFormModel model, Mode mode, string? leadName = null)
    {
        _services = services;
        _lookups = lookups;
        _model = model;
        _mode = mode;
        InitializeComponent();
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblPaymentProblem.ForeColor = UiKit.Danger;

        _syncing = true;
        UiKit.Prompt(cboGender, "Select gender");
        UiKit.Prompt(cboSpecialization, "Select specialization");
        UiKit.Prompt(cboPlan, "Select a membership plan");
        UiKit.Prompt(cboBelt, "Select belt rank");
        UiKit.Bind(cboGender, ListOption.FromCodes(Genders.All, g => g), model.Gender);
        UiKit.Bind(cboSpecialization, ListOption.FromCodes(Specializations.All, s => s), model.Specialization);
        UiKit.Bind(cboBelt, lookups.BeltRankOptions(), model.BeltRankId);
        UiKit.Bind(cboPlan, lookups.MembershipPlanOptions(model.MembershipPlanId), model.MembershipPlanId);
        UiKit.Bind(cboDiscount, ListOption.WithAll(lookups.PromoOptions(AppClock.Today), "No discount"), model.PromoId);
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), model.PaymentMethod ?? PaymentMethods.Cash);

        txtFirst.Text = model.FirstName;
        txtLast.Text = model.LastName;
        txtContact.Text = model.ContactNumber;
        txtEmail.Text = model.Email;
        txtAddress.Text = model.Address;
        txtEmergency.Text = model.EmergencyContact;
        txtGuardianName.Text = model.GuardianName;
        txtGuardianContact.Text = model.GuardianContactNumber;
        chkEmailOptIn.Checked = model.EmailOptIn;

        dtpBirthdate.MaxDate = DateTime.Today;
        if (model.Birthdate is { } b)
        {
            UiKit.SetDate(dtpBirthdate, b);
            dtpBirthdate.Checked = true;
        }
        else
        {
            dtpBirthdate.Value = DateTime.Today.AddYears(-10);
            dtpBirthdate.Checked = false;
        }
        numWeight.Value = model.WeightKg is { } w ? Math.Clamp(w, numWeight.Minimum, numWeight.Maximum) : 0;
        UiKit.SetDate(dtpEnrollment, model.EnrollmentDate);
        UiKit.SetDate(dtpStart, model.MembershipStartDate);
        dtpReceived.MaxDate = DateTime.Today;
        UiKit.SetDate(dtpReceived, model.PaymentDate == default ? AppClock.Today : model.PaymentDate);
        chkPayLater.Checked = !model.CollectPaymentNow;
        _startFollowsEnrollment = TakesPayment;
        _syncing = false;

        grpPayment.Visible = lblPaymentProblem.Visible = TakesPayment;
        switch (mode)
        {
            case Mode.Register:
                Text = "Direct walk-in enrollment";
                btnSave.Text = "Complete enrollment";
                lblMode.Text = "Direct walk-in enrollment. If this person inquired first, use Convert on their lead instead so the inquiry history is kept.";
                break;
            case Mode.Convert:
                Text = "Convert lead to athlete";
                btnSave.Text = "Complete enrollment";
                lblMode.Text = $"Converting lead \"{leadName}\". Name, contact, email and guardian were copied from the lead; complete the rest. " +
                               "The lead is marked Converted only if this enrollment saves.";
                break;
            case Mode.Edit:
                Text = $"Edit athlete — {model.FirstName} {model.LastName}";
                btnSave.Text = "Save";
                lblMode.Text = "Age and weight categories are re-derived on save. The plan, start and expiry follow what was paid: renewals are recorded in Payments, and an Admin can correct a wrong start date from the profile.";
                cboPlan.Enabled = dtpStart.Enabled = false;   // the service ignores them too
                _startFollowsEnrollment = false;
                if (services.Athletes.BeltIsLocked)
                {
                    cboBelt.Enabled = false;   // the service ignores it too
                    lblMode.Text += " The belt changes through a promotion test.";
                }
                break;
            case Mode.View:
                Text = $"Athlete — {model.FirstName} {model.LastName}";
                btnSave.Visible = false;
                btnCancel.Text = "Close";
                lblMode.Text = "View only — editing an existing athlete record requires a Manager or Admin.";
                foreach (var group in new[] { grpPersonal, grpGuardian, grpMembership })
                    foreach (Control c in group.Controls)
                        if (c is TextBox { ReadOnly: false } or ComboBox or DateTimePicker or NumericUpDown or CheckBox) c.Enabled = false;
                break;
        }
        btnSave.Width = TakesPayment ? 160 : 98;
        btnSave.Left = ClientSize.Width - 12 - btnSave.Width;
        btnCancel.Left = btnSave.Left - 6 - btnCancel.Width;
        RefreshDerived();
    }

    // ---- Entry points --------------------------------------------------------------------

    /// <summary>Direct walk-in enrollment (athlete + first membership payment). Returns the new athlete id, or null.</summary>
    internal static Guid? Register(IWin32Window owner, AppServices services)
    {
        var lookups = services.Athletes.LoadLookups();
        using var form = new AthleteEditForm(services, lookups, services.Athletes.NewAthlete(lookups), Mode.Register);
        return form.ShowDialog(owner) == DialogResult.OK ? form.SavedAthleteId : null;
    }

    /// <summary>Edit (Manager+) or view (Desk Staff). Returns true if saved.</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid athleteId)
    {
        var result = services.Athletes.Get(athleteId);
        if (!UiKit.Check(owner, result, "Athlete")) return false;
        var mode = services.Session.HasAtLeast(UserRoles.Manager) ? Mode.Edit : Mode.View;
        using var form = new AthleteEditForm(services, services.Athletes.LoadLookups(), result.Value!, mode);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    /// <summary>Lead → Athlete conversion (with first membership payment). True if converted.</summary>
    internal static bool ConvertLead(IWin32Window owner, AppServices services, Guid leadId)
    {
        var lookups = services.Leads.LoadLookups();
        var draft = services.Leads.GetConversionDraft(leadId, lookups);
        if (!UiKit.Check(owner, draft, "Convert to Athlete")) return false;
        var model = draft.Value!;
        using var form = new AthleteEditForm(services, lookups, model, Mode.Convert, $"{model.FirstName} {model.LastName}");
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    public Guid? SavedAthleteId { get; private set; }

    // ---- Live derived values --------------------------------------------------------------

    /// <summary>NumericUpDown only commits Value on leave — read the typed text for live change.</summary>
    private static decimal LiveValue(NumericUpDown n) =>
        decimal.TryParse(n.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v) ? v : n.Value;

    private AthleteFormModel ReadForm()
    {
        _model.FirstName = txtFirst.Text;
        _model.LastName = txtLast.Text;
        _model.Birthdate = dtpBirthdate.Checked ? UiKit.ToDateOnly(dtpBirthdate) : null;
        _model.Gender = UiKit.SelectedCode(cboGender);
        _model.WeightKg = numWeight.Value > 0 ? numWeight.Value : null;
        _model.Specialization = UiKit.SelectedCode(cboSpecialization);
        _model.ContactNumber = txtContact.Text;
        _model.Email = txtEmail.Text;
        _model.Address = txtAddress.Text;
        _model.EmergencyContact = txtEmergency.Text;
        _model.GuardianName = txtGuardianName.Text;
        _model.GuardianContactNumber = txtGuardianContact.Text;
        _model.EmailOptIn = chkEmailOptIn.Checked;
        _model.BeltRankId = UiKit.SelectedGuid(cboBelt);
        _model.MembershipPlanId = UiKit.SelectedGuid(cboPlan);
        _model.EnrollmentDate = UiKit.ToDateOnly(dtpEnrollment);
        _model.MembershipStartDate = UiKit.ToDateOnly(dtpStart);

        _model.CollectPaymentNow = !chkPayLater.Checked;
        _model.PromoId = UiKit.SelectedGuid(cboDiscount);
        _model.PaymentMethod = UiKit.SelectedCode(cboMethod);
        _model.AmountTendered = LiveValue(numTendered);
        _model.PaymentDate = UiKit.ToDateOnly(dtpReceived);
        return _model;
    }

    private void RefreshDerived()
    {
        var d = AthleteService.Derive(ReadForm(), _lookups);
        txtAge.Text = d.AgeText;
        txtAgeCategory.Text = d.AgeCategory;
        txtWeightCategory.Text = d.WeightCategory;
        txtExpiry.Text = d.ExpiryText;
        txtMembershipStatus.Text = d.MembershipStatus;
        txtMembershipStatus.ForeColor = UiKit.Ink;

        // Guardian Name / Contact are required (and editable) only while the computed age is under 18.
        txtGuardianName.Enabled = txtGuardianContact.Enabled = d.RequiresGuardian && _mode != Mode.View;
        grpGuardian.Text = d.Age is null
            ? "Guardian — enter a birthdate first"
            : d.RequiresGuardian ? "Guardian — REQUIRED (athlete is under 18)" : "Guardian — not required (18 or older)";
        grpGuardian.ForeColor = d.RequiresGuardian ? UiKit.Warning : UiKit.Ink;

        if (!TakesPayment) return;

        // Membership payment: plan price − discount = amount due; tendered − due = change.
        var collectNow = !chkPayLater.Checked;
        numTendered.Enabled = cboMethod.Enabled = dtpReceived.Enabled = collectNow;
        txtAmountDue.Text = d.AmountDue is { } due ? AppClock.FormatMoney(due) : "—";
        txtChange.Text = collectNow ? AppClock.FormatMoney(d.ChangeDue) : "—";
        lblPriceBreakdown.Text = d.ListPrice is { } list
            ? d.Discount > 0
                ? $"Plan {AppClock.FormatMoney(list)}\r\nless {AppClock.FormatMoney(d.Discount)} discount"
                : $"Plan price {AppClock.FormatMoney(list)}"
            : "";
        lblPaymentProblem.Text = collectNow
            ? d.PaymentProblem ?? ""
            : d.AmountDue is { } owed
                ? $"An unpaid membership charge of {AppClock.FormatMoney(owed)} will be created, due {UiKit.ToDateOnly(dtpStart):MMM d, yyyy}."
                : d.PaymentProblem ?? "";
        lblPaymentProblem.ForeColor = collectNow ? UiKit.Danger : UiKit.Warning;

        // Same rule as Record Payment: no partial payments — Save stays disabled while short.
        var tendered = LiveValue(numTendered);
        btnSave.Enabled = !(collectNow && d.AmountDue is { } amount && tendered > 0 && tendered < amount);
    }

    private void AnyField_Changed(object? sender, EventArgs e)
    {
        if (_syncing) return;
        if (sender == dtpStart) _startFollowsEnrollment = false;   // staff set it independently
        RefreshDerived();
    }

    private void numTendered_KeyUp(object? sender, KeyEventArgs e) => RefreshDerived();

    private void dtpEnrollment_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncing) return;
        // Start Date defaults to Enrollment Date until staff change it on its own.
        if (_startFollowsEnrollment)
        {
            _syncing = true;
            dtpStart.Value = dtpEnrollment.Value;
            _syncing = false;
        }
        RefreshDerived();
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        var model = ReadForm();
        var quote = AthleteService.Derive(model, _lookups);
        if (TakesPayment && model.CollectPaymentNow)
        {
            if (!LateEntry.Ask(this, _services, model.PaymentDate, out var lateReason)) return;
            model.LateReason = lateReason;
        }
        OperationResult result;
        switch (_mode)
        {
            case Mode.Register:
                var registered = _services.Athletes.Register(model);
                result = registered;
                SavedAthleteId = registered.Value;
                break;
            case Mode.Convert:
                var converted = _services.Leads.ConvertToAthlete(model);
                result = converted;
                SavedAthleteId = converted.Value;
                break;
            default:
                result = _services.Athletes.Update(model);
                break;
        }
        if (!UiKit.Check(this, result)) return;

        if (TakesPayment)
        {
            UiKit.ShowInfo(this, model.CollectPaymentNow
                ? $"{model.FirstName} {model.LastName} is enrolled.\n\nAmount due: {AppClock.FormatMoney(quote.AmountDue)}\n" +
                  $"Tendered: {AppClock.FormatMoney(model.AmountTendered)}\nChange due: {AppClock.FormatMoney(quote.ChangeDue)}"
                : $"{model.FirstName} {model.LastName} is enrolled.\n\nAn unpaid membership charge of {AppClock.FormatMoney(quote.AmountDue)} " +
                  "was added; collect it in Payments & Feedback.",
                "Enrollment complete");
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
