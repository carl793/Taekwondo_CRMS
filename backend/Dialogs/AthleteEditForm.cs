using System.Drawing.Drawing2D;
using System.Globalization;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Camera;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Add / Edit Athlete (spec 3.2), also the Lead → Athlete conversion form (2.5).
///
/// A new enrollment (walk-in or lead conversion) is a two-step wizard (Angga, 2026-11-29):
///   1. the athlete (details, contact, guardian, belt). Next checks these with the same rules the save
///      uses (AthleteService.CheckDetails) and writes nothing;
///   2. the membership and its first payment: plan price − discount = amount due, tendered → change,
///      payment type, received-at.
/// Only "Complete enrollment" saves, and it saves everything in one transaction (athlete, membership
/// charge, payment). Cancel, or closing the window, at any step leaves no record. Problems show in the
/// dialog, and the first field to fix gets the focus (on its step).
///
/// Step 1 also takes an optional photo (camera or file, with consent). It is held here and stored only after the
/// enrollment is saved; a photo that can't be stored then never undoes the enrollment (the message says so, and
/// the photo can be added from the profile). The athlete's check-in QR code is issued by the save itself.
///
/// Editing or viewing an existing athlete shows the same two pages as pills, without the payment (the photo is
/// managed from the profile).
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
    private bool _dirty;
    private bool _saved;
    private int _step = 1;
    /// <summary>The photo chosen during an enrollment (a square JPEG), stored after the save.</summary>
    private byte[]? _photo;

    private bool TakesPayment => _mode is Mode.Register or Mode.Convert;

    private AthleteEditForm(AppServices services, TenantLookups lookups, AthleteFormModel model, Mode mode, string? leadName = null)
    {
        _services = services;
        _lookups = lookups;
        _model = model;
        _mode = mode;
        InitializeComponent();
        // Typing guards (QA round): no digits in names, no letters in numbers; the service checks every rule on save.
        InputGuard.Names(txtFirst, txtLast, txtGuardianName);
        InputGuard.Phones(txtContact, txtGuardianContact);
        InputGuard.EmergencyContacts(txtEmergency);
        InputGuard.Emails(txtEmail);
        Skin.Attach(this);
        _recheck.Tick += (_, _) => RecheckErrors();
        Disposed += (_, _) => _recheck.Dispose();
        UiKit.Primary(btnNext, btnSave);
        UiKit.Secondary(btnCancel, btnBack);
        lblPaymentProblem.ForeColor = UiKit.Danger;
        lblError.ForeColor = UiKit.Danger;
        lblSummary.ForeColor = UiKit.Muted;
        pnlProgress.Paint += PaintProgress;
        Skin.SetRole(pnlProgress, Role.Skip);   // painted here (the bar), not by the skin
        if (Skin.On)
        {
            foreach (var record in new[] { lblError, lblSummary, lblPaymentProblem }) record.Font = SkinFonts.Records(9f);
        }

        _syncing = true;
        UiKit.Prompt(cboGender, "Select gender");
        UiKit.Prompt(cboSpecialization, "Select specialization");
        UiKit.Prompt(cboPlan, "Select a membership plan");
        UiKit.Prompt(cboBelt, "Select belt rank");
        UiKit.Bind(cboGender, ListOption.FromCodes(Genders.All, g => g), model.Gender);
        UiKit.Bind(cboSpecialization, ListOption.FromCodes(Specializations.All, s => s), model.Specialization);
        UiKit.Bind(cboBelt, lookups.BeltRankOptions(), model.BeltRankId);
        UiKit.Bind(cboPlan, lookups.MembershipPlanOptions(model.MembershipPlanId), model.MembershipPlanId);
        // Only the promos this registration may use (QA round): for everyone, or sent to the converted lead by a campaign.
        UiKit.Bind(cboDiscount, mode is Mode.Register or Mode.Convert
            ? OfferChoice.For(model.Offers, membershipCharge: true)
            : ListOption.WithAll(lookups.PromoOptions(AppClock.Today), "No discount"), model.PromoId);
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
        // The photo is part of an enrollment; an existing athlete's photo is managed from the profile.
        lblPhoto.Visible = btnPhoto.Visible = picPhoto.Visible = TakesPayment;
        UiKit.Secondary(btnPhoto);
        if (TakesPayment)
        {
            void Initials(object? sender, EventArgs e) => picPhoto.Initials = AthletePortrait.InitialsOf($"{txtFirst.Text} {txtLast.Text}");
            txtFirst.TextChanged += Initials;
            txtLast.TextChanged += Initials;
            Initials(this, EventArgs.Empty);
        }
        string help;
        switch (mode)
        {
            case Mode.Register:
                Text = "Direct walk-in enrollment";
                help = "Direct walk-in enrollment, in two steps: the athlete first, then the membership and its first payment. " +
                       "Nothing is saved until you click Complete enrollment; Cancel at any step leaves no record.\r\n" +
                       "If this person inquired first, use Convert on their lead instead, so the inquiry history is kept.";
                break;
            case Mode.Convert:
                Text = "Convert lead to athlete";
                help = $"Converting lead \"{leadName}\". Name, contact, email and guardian were copied from the lead; complete the rest. " +
                       "Step 1 is the athlete, step 2 the membership and its first payment. The lead is marked Converted only when the " +
                       "enrollment is completed; Cancel at any step leaves the lead as it was.";
                break;
            case Mode.Edit:
                Text = $"Edit athlete — {model.FirstName} {model.LastName}";
                help = "Age and weight categories are re-derived on save. The plan, start and expiry follow what was paid: renewals are " +
                       "recorded in Payments, and an Admin can correct a wrong start date from the profile.";
                cboPlan.Enabled = dtpStart.Enabled = false;   // the service ignores them too
                _startFollowsEnrollment = false;
                if (services.Athletes.BeltIsLocked)
                {
                    cboBelt.Enabled = false;   // the service ignores it too
                    help += " The belt changes through a promotion test.";
                }
                break;
            default:
                Text = $"Athlete — {model.FirstName} {model.LastName}";
                help = "View only — editing an existing athlete record requires a Manager or Admin.";
                foreach (var group in new Control[] { grpPersonal, grpContact, grpGuardian, grpMembership })
                    foreach (Control c in group.Controls)
                        if (c is TextBox { ReadOnly: false } or ComboBox or DateTimePicker or NumericUpDown or CheckBox) c.Enabled = false;
                break;
        }
        PageHelp.Attach(btnHelp, help);
        SetUpPages();
        RefreshDerived();
        TrackChanges(this);
        Shown += (_, _) => _shown = true;
        FormClosing += ConfirmDiscard;
    }

    private bool _shown;

    // ---- Entry points --------------------------------------------------------------------

    /// <summary>Direct walk-in enrollment (athlete + first membership payment). Returns the new athlete id, or null.</summary>
    internal static Guid? Register(IWin32Window owner, AppServices services)
    {
        // Read in the background ("Opening..." if the database is slow), then built here (also for Open and ConvertLead).
        if (!Opening.Load(owner, () =>
            {
                var lookups = services.Athletes.LoadLookups();
                return (lookups, model: services.Athletes.NewAthlete(lookups));
            }, out var data)) return null;
        using var form = new AthleteEditForm(services, data.lookups, data.model, Mode.Register);
        return form.ShowDialog(owner) == DialogResult.OK ? form.SavedAthleteId : null;
    }

    /// <summary>Edit (Manager+) or view (Desk Staff). Returns true if saved.</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid athleteId)
    {
        if (!Opening.Load(owner, () =>
            {
                var found = services.Athletes.Get(athleteId);
                return (found, lookups: found.Succeeded ? services.Athletes.LoadLookups() : null);
            }, out var data)) return false;
        if (!UiKit.Check(owner, data.found, "Athlete")) return false;
        var mode = services.Session.HasAtLeast(UserRoles.Manager) ? Mode.Edit : Mode.View;
        using var form = new AthleteEditForm(services, data.lookups!, data.found.Value!, mode);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    /// <summary>Lead → Athlete conversion (with first membership payment). True if converted.</summary>
    internal static bool ConvertLead(IWin32Window owner, AppServices services, Guid leadId)
    {
        if (!Opening.Load(owner, () =>
            {
                var lookups = services.Leads.LoadLookups();
                return (lookups, draft: services.Leads.GetConversionDraft(leadId, lookups));
            }, out var data)) return false;
        if (!UiKit.Check(owner, data.draft, "Convert to Athlete")) return false;
        var model = data.draft.Value!;
        using var form = new AthleteEditForm(services, data.lookups, model, Mode.Convert, $"{model.FirstName} {model.LastName}");
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    public Guid? SavedAthleteId { get; private set; }

    // ---- Steps and pages ------------------------------------------------------------------

    /// <summary>An enrollment walks through two steps; an existing athlete's pages switch with pills.</summary>
    private void SetUpPages()
    {
        if (TakesPayment)
        {
            flpPages.Visible = false;
            ShowStep(1);
            return;
        }
        lblStep1.Visible = lblStep2.Visible = pnlProgress.Visible = false;
        btnNext.Visible = btnBack.Visible = false;
        btnSave.Text = "Save";
        btnSave.Visible = _mode == Mode.Edit;
        btnCancel.Text = _mode == Mode.View ? "Close" : "Cancel";
        AcceptButton = _mode == Mode.Edit ? btnSave : null;
        flpPages.Visible = true;
        Pills.Set(flpPages, [(1, "Athlete details"), (2, "Membership")], 1, page => ShowPage(page is 2 ? 2 : 1));
        ShowPage(1);
    }

    private void ShowPage(int page)
    {
        _step = page;
        pnlPage1.Visible = page == 1;
        pnlPage2.Visible = page == 2;
        Pills.Select(flpPages, page);
    }

    private void ShowStep(int step)
    {
        _step = step;
        pnlPage1.Visible = step == 1;
        pnlPage2.Visible = step == 2;
        btnBack.Visible = step == 2;
        btnNext.Visible = step == 1;
        btnSave.Visible = step == 2;
        AcceptButton = step == 1 ? btnNext : btnSave;
        lblStep1.ForeColor = step == 1 ? UiKit.Ink : UiKit.Muted;
        lblStep2.ForeColor = step == 2 ? UiKit.Ink : UiKit.Muted;
        pnlProgress.Invalidate();
        ShowErrors(null);
        if (step == 2) DescribeEnrollment();
        (step == 1 ? (Control)txtFirst : cboPlan).Focus();
    }

    /// <summary>Who is being enrolled, at the top of step 2.</summary>
    private void DescribeEnrollment()
    {
        var d = AthleteService.Derive(ReadForm(), _lookups);
        var belt = _lookups.BeltRankName(UiKit.SelectedGuid(cboBelt));
        var parts = new[] { $"{txtFirst.Text.Trim()} {txtLast.Text.Trim()}".Trim(), d.AgeText, d.AgeCategory, belt + " belt" }
            .Where(p => !string.IsNullOrWhiteSpace(p) && p != "—" && p != "— belt");
        lblSummary.Text = "Enrolling: " + string.Join(" · ", parts);
    }

    /// <summary>The two-part progress bar: half full on step 1, full on step 2.</summary>
    private void PaintProgress(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        var bar = new Rectangle(0, 0, pnlProgress.Width - 1, pnlProgress.Height - 1);
        var filled = new Rectangle(0, 0, (int)Math.Round(bar.Width * (_step / 2.0)), bar.Height);
        if (!Skin.On)
        {
            g.Clear(BackColor);
            using var track = new SolidBrush(UiKit.Line);
            using var fill = new SolidBrush(UiKit.Brand);
            g.FillRectangle(track, bar);
            g.FillRectangle(fill, filled);
            return;
        }
        var look = Look.Current;
        var s = Skin.Scale(pnlProgress);
        Skin.Backdrop(pnlProgress, g, pnlProgress.ClientRectangle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var radius = bar.Height / 2f;
        Painters.Fill(g, bar, radius, look.Surface);
        Depth.Inner(g, bar, radius, look.InsetSm, s);
        Depth.Face(g, filled, radius, look.ToggleA, look.ToggleB);
        Depth.Inner(g, filled, radius, look.PrimaryInner, s);
        // The divide between the two steps.
        using var pen = new Pen(Look.Alpha(look.Hi, 0.9), 2f * s);
        var mid = bar.Width / 2f;
        g.DrawLine(pen, mid, 2 * s, mid, bar.Height - 2 * s);
    }

    private void btnNext_Click(object? sender, EventArgs e)
    {
        // Step 1 is checked with the save's own rules; nothing is written.
        var check = _services.Athletes.CheckDetails(ReadForm());
        if (!check.Succeeded)
        {
            ShowErrors(check.Errors);
            return;
        }
        ShowStep(2);
    }

    private void btnBack_Click(object? sender, EventArgs e) => ShowStep(1);

    /// <summary>Takes or picks the photo (nothing is stored until the enrollment is saved).</summary>
    private void btnPhoto_Click(object? sender, EventArgs e)
    {
        var name = $"{txtFirst.Text.Trim()} {txtLast.Text.Trim()}".Trim();
        using var current = PhotoImage.Load(_photo);
        var choice = PhotoCaptureForm.Ask(this, name, current, canRemove: true);
        if (choice is null) return;
        _photo = choice.Remove ? null : choice.Jpeg;
        using var shown = PhotoImage.Load(_photo);
        picPhoto.Picture = shown;
        picPhoto.Initials = AthletePortrait.InitialsOf(name);
        btnPhoto.Text = _photo is null ? "Add photo..." : "Change photo...";
        _dirty = true;
    }

    private void btnCancel_Click(object? sender, EventArgs e) => Close();   // FormClosing asks before discarding typed details

    // ---- Problems -------------------------------------------------------------------------

    /// <summary>Lists the problems under the form and puts the cursor on the first field to fix (on its step).</summary>
    private void ShowErrors(IReadOnlyList<string>? errors)
    {
        if (errors is null || errors.Count == 0)
        {
            ShowErrorLine(null);
            return;
        }
        // First go to the step (or page) holding the first field to fix; switching steps clears the line.
        var field = FieldFor(errors[0]);
        if (field is not null)
        {
            var page = pnlPage1.Contains(field) ? 1 : 2;
            if (page != _step)
            {
                if (TakesPayment) ShowStep(page);
                else ShowPage(page);
            }
        }
        ShowErrorLine(errors);
        field?.Focus();
    }

    /// <summary>The problem line under the form (all of them when pointed at).</summary>
    private void ShowErrorLine(IReadOnlyList<string>? errors)
    {
        _recheck.Stop();
        if (errors is null || errors.Count == 0)
        {
            lblError.Text = "";
            _errorTip.SetToolTip(lblError, null);
            return;
        }
        lblError.Text = errors.Count == 1
            ? errors[0]
            : $"Please check {errors.Count} things: " + string.Join(" ", errors.Take(3)) + (errors.Count > 3 ? $" (and {errors.Count - 3} more)" : "");
        _errorTip.SetToolTip(lblError, string.Join(Environment.NewLine, errors));
    }

    /// <summary>
    /// Enrollment, step 1: after Next found problems, the line follows the fixes as they are made (the same
    /// check as Next, nothing saved), so it never lists a problem that is already fixed. The cursor stays put.
    /// </summary>
    private void RecheckErrors()
    {
        _recheck.Stop();
        if (IsDisposed || !TakesPayment || _step != 1 || lblError.Text.Length == 0) return;
        var check = _services.Athletes.CheckDetails(ReadForm());
        ShowErrorLine(check.Succeeded ? null : check.Errors);
    }

    private readonly ToolTip _errorTip = new();

    /// <summary>Checks step 1 again half a second after the last change, while its problems are listed.</summary>
    private readonly System.Windows.Forms.Timer _recheck = new() { Interval = 500 };

    /// <summary>The field a service message is about (the messages are the save's own).</summary>
    private Control? FieldFor(string error)
    {
        var map = new (string Start, Control Field)[]
        {
            ("First name", txtFirst), ("Last name", txtLast), ("Birthdate", dtpBirthdate), ("Gender", cboGender),
            ("Weight", numWeight), ("Specialization", cboSpecialization), ("Emergency contact", txtEmergency), ("Contact number", txtContact), ("Address", txtAddress),
            ("Email address", txtEmail), ("Belt rank", cboBelt), ("Guardian name", txtGuardianName),
            ("Guardian contact", txtGuardianContact), ("Membership plan", cboPlan), ("Enrollment date", dtpEnrollment),
            ("Membership start", dtpStart), ("Payment type", cboMethod), ("Received-at", dtpReceived),
            ("Amount tendered", numTendered), ("The selected discount", cboDiscount), ("The \"", cboPlan), ("The ", cboPlan)
        };
        foreach (var (start, field) in map)
            if (error.StartsWith(start, StringComparison.OrdinalIgnoreCase)) return field;
        return null;
    }

    // ---- Leaving without saving -------------------------------------------------------------

    /// <summary>Any typing marks the form as changed, so leaving asks first.</summary>
    private void TrackChanges(Control parent)
    {
        // Only what happens after the window is shown counts (setting up and skinning it changes values too).
        void Changed(object? sender, EventArgs e)
        {
            if (!_shown) return;
            _dirty = true;
            if (TakesPayment && _step == 1 && lblError.Text.Length > 0)
            {
                _recheck.Stop();
                _recheck.Start();
            }
        }
        foreach (Control c in parent.Controls)
        {
            switch (c)
            {
                case TextBox { ReadOnly: false } t: t.TextChanged += Changed; break;
                case ComboBox box: box.SelectedIndexChanged += Changed; break;
                case DateTimePicker d: d.ValueChanged += Changed; break;
                case NumericUpDown n: n.ValueChanged += Changed; break;
                case CheckBox k: k.CheckedChanged += Changed; break;
            }
            TrackChanges(c);
        }
    }

    private void ConfirmDiscard(object? sender, FormClosingEventArgs e)
    {
        if (_saved || !_dirty || _mode == Mode.View) return;
        var question = TakesPayment
            ? "Cancel this enrollment? Nothing has been saved, and the details you entered will be discarded."
            : "Close without saving your changes?";
        if (!UiKit.Confirm(this, question, TakesPayment ? "Cancel enrollment" : "Discard changes")) e.Cancel = true;
    }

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
        if (_step == 2) DescribeEnrollment();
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

    private async void btnSave_Click(object sender, EventArgs e)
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
        if (!result.Succeeded)
        {
            ShowErrors(result.Errors);
            return;
        }

        _saved = true;
        if (TakesPayment)
        {
            // The enrollment is saved; now the photo, if one was taken. It never undoes the enrollment.
            var photoNote = "";
            if (_photo is { } jpeg && SavedAthleteId is { } athleteId)
            {
                btnSave.Enabled = btnBack.Enabled = btnCancel.Enabled = false;
                UseWaitCursor = true;
                var outcome = await Task.Run(() => _services.Photos.SaveAsync(athleteId, jpeg, consent: true));
                UseWaitCursor = false;
                photoNote = outcome.Succeeded ? $"\n\n{outcome.Message}" : $"\n\nThe photo was not saved: {outcome.Message} Add it later from the athlete's profile.";
            }
            UiKit.ShowInfo(this, (model.CollectPaymentNow
                ? $"{model.FirstName} {model.LastName} is enrolled.\n\nAmount due: {AppClock.FormatMoney(quote.AmountDue)}\n" +
                  $"Tendered: {AppClock.FormatMoney(model.AmountTendered)}\nChange due: {AppClock.FormatMoney(quote.ChangeDue)}"
                : $"{model.FirstName} {model.LastName} is enrolled.\n\nAn unpaid membership charge of {AppClock.FormatMoney(quote.AmountDue)} " +
                  "was added; collect it in Payments & Feedback.") + photoNote,
                "Enrollment complete");
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
