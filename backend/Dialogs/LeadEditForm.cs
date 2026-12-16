using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Add / Edit Lead (spec 2.2) with trial booking inline (2.3): staff take the inquiry and,
/// if the conversation leads to "want to try a class?", book it here without leaving the form.
/// </summary>
public partial class LeadEditForm : Form
{
    private readonly AppServices _services;
    private readonly TenantLookups _lookups;
    private LeadFormModel _model;
    private bool _canBook;

    /// <param name="lookups">The club's lists and <paramref name="model"/> the lead (or a new one), read in the background by <see cref="OpenForSavedId"/>.</param>
    private LeadEditForm(AppServices services, TenantLookups lookups, LeadFormModel model, bool bookTrial = false)
    {
        _services = services;
        InitializeComponent();
        InputGuard.Names(txtFirst, txtLast, txtGuardian);   // typing guards; the service checks every rule on save
        InputGuard.Phones(txtContact);
        InputGuard.Emails(txtEmail);
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        PageHelp.Attach(btnTrialHelp, "Mark Attended, Mark No-Show, Reschedule and Cancel Trial save at once, without the Save button. " +
            "Reschedule keeps the old booking in the trial history below." + Environment.NewLine +
            "Mark No-Show drafts a follow-up email for review in Leads & Inquiries → Emails when that automatic email is switched on; " +
            "Cancel Trial drafts nothing. The system never marks a trial by itself.");
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel, btnConvert, btnAttended, btnNoShow, btnReschedule);
        UiKit.DangerButton(btnCancelTrial);
        UiKit.StyleGrid(gridHistory);
        lblActiveTrial.ForeColor = UiKit.Info;

        _lookups = lookups;
        _model = model;

        UiKit.Prompt(cboSource, "How did they reach out?");
        UiKit.Prompt(cboReason, "Why are they asking?");
        UiKit.Prompt(cboAssigned, "Select staff member");
        UiKit.Bind(cboSource, ListOption.FromCodes(LeadSources.All, Labels.LeadSource), _model.Source);
        UiKit.Bind(cboReason, _lookups.InquiryReasonOptions(_model.InquiryReasonId), _model.InquiryReasonId);
        UiKit.Bind(cboAssigned, _lookups.AssignableUserOptions(_model.AssignedTo), _model.AssignedTo);
        var statuses = _model.IsConverted ? new[] { LeadStatuses.Converted } : LeadStatuses.ManuallySelectable;
        UiKit.Bind(cboStatus, ListOption.FromCodes(statuses, Labels.LeadStatus), _model.Status);

        txtFirst.Text = _model.FirstName;
        txtLast.Text = _model.LastName;
        txtGuardian.Text = _model.GuardianName;
        txtContact.Text = _model.ContactNumber;
        txtEmail.Text = _model.Email;
        txtNotes.Text = _model.InterestNotes;

        dtpTrialDate.MinDate = DateTime.Today;
        dtpTrialDate.Value = DateTime.Today.AddDays(1);
        dtpTrialTime.Value = DateTime.Today.AddHours(17);

        Text = _model.LeadId is null ? "Add Lead" : $"Lead — {_model.FirstName} {_model.LastName}";
        ApplyMode();
        RenderTrialSection();
        cboReason_SelectedIndexChanged(this, EventArgs.Empty);
        if (bookTrial && _canBook)
        {
            // Leads → Book trial: the booking is ready to fill in (an active trial shows instead, if there is one).
            chkSchedule.Checked = true;
            Shown += (_, _) => dtpTrialDate.Focus();
        }
    }

    /// <summary>Opens the form. Returns true if anything was saved (caller should refresh).</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? leadId) =>
        OpenForSavedId(owner, services, leadId) is not null;

    /// <summary>Opens the form; returns the saved lead's id (a new lead gets one on first save), or null if nothing was saved.</summary>
    internal static Guid? OpenForSavedId(IWin32Window owner, AppServices services, Guid? leadId, bool bookTrial = false)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () =>
            {
                var lookups = services.Leads.LoadLookups();
                if (leadId is not { } id) return (lookups, model: services.Leads.NewLead());
                var result = services.Leads.Get(id);
                if (!result.Succeeded) throw new InvalidOperationException(result.ErrorText);
                return (lookups, model: result.Value!);
            }, out var data)) return null;
        using var form = new LeadEditForm(services, data.lookups, data.model, bookTrial);
        form.ShowDialog(owner);
        return form.Changed ? form._model.LeadId : null;
    }

    public bool Changed { get; private set; }

    private void ApplyMode()
    {
        if (_model.IsConverted)
        {
            // Converted leads are kept as historical record of where the athlete came from.
            foreach (var group in new[] { grpWho, grpContact, grpInquiry, grpFollowUp })
                foreach (Control c in group.Controls)
                    if (c is TextBox or ComboBox) c.Enabled = false;
            btnSave.Visible = false;
            btnConvert.Visible = false;
            lblMeta.Text = $"Converted to athlete: {_model.ConvertedAthleteName}. This lead is read-only.";
        }
        else
        {
            // Visible reads false until the form is shown, so the line's place follows the rule itself
            // (2026-12-07: it read false here and the "Added ..." line sat under Convert to athlete).
            var convert = _model.LeadId is not null && LeadRules.CanConvert(_model.Status);
            btnConvert.Visible = convert;
            lblMeta.Left = convert ? 172 : 12;
            lblMeta.Text = _model.DateAdded is null ? "New lead" : $"Added {_model.DateAdded}";
        }
    }

    private void RenderTrialSection()
    {
        var active = _model.ActiveTrial;
        pnlActiveTrial.Visible = active is not null;
        // A new trial can be booked when none is active: first booking, or after attended / no-show / cancelled.
        _canBook = active is null && !_model.IsConverted;
        chkSchedule.Visible = _canBook;
        if (!_canBook) chkSchedule.Checked = false;
        chkSchedule_CheckedChanged(this, EventArgs.Empty);

        if (active is not null)
        {
            lblActiveTrial.Text = active.IsOverdue
                ? $"OVERDUE — trial was scheduled for {active.ScheduledAt:ddd, MMM d, yyyy h:mm tt} (booked by {active.BookedBy}). Record what happened."
                : $"Trial scheduled: {active.ScheduledAt:ddd, MMM d, yyyy h:mm tt} (booked by {active.BookedBy})";
            lblActiveTrial.ForeColor = active.IsOverdue ? UiKit.Danger : UiKit.Info;
        }

        gridHistory.DataSource = _model.TrialHistory;
        lblHistory.Text = _model.TrialHistory.Count == 0
            ? "Trial history: no trial booked yet (booking is optional — it is not required to convert)."
            : "Trial history (each reschedule is a new linked row; older rows are never edited)";
    }

    /// <summary>Ticking "Schedule a free trial class?" reveals the date/time pickers.</summary>
    private void chkSchedule_CheckedChanged(object? sender, EventArgs e)
    {
        var reveal = _canBook && chkSchedule.Checked;
        lblTrialDate.Visible = lblTrialTime.Visible = dtpTrialDate.Visible = dtpTrialTime.Visible = lblTrialNote.Visible = reveal;
    }

    private void cboReason_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Interest Notes become required when the inquiry reason is "Other".
        lblNotes.Text = _lookups.IsOtherInquiryReason(UiKit.SelectedGuid(cboReason))
            ? "Interest Notes * (required for \"Other\")"
            : "Interest Notes";
    }

    private LeadFormModel ReadForm()
    {
        _model.FirstName = txtFirst.Text;
        _model.LastName = txtLast.Text;
        _model.GuardianName = txtGuardian.Text;
        _model.ContactNumber = txtContact.Text;
        _model.Email = txtEmail.Text;
        _model.Source = UiKit.SelectedCode(cboSource);
        _model.InquiryReasonId = UiKit.SelectedGuid(cboReason);
        _model.InterestNotes = txtNotes.Text;
        _model.AssignedTo = UiKit.SelectedGuid(cboAssigned);
        _model.Status = UiKit.SelectedCode(cboStatus) ?? "";
        _model.ScheduleTrial = _canBook && chkSchedule.Checked;
        _model.TrialScheduledAt = _model.ScheduleTrial ? UiKit.Combine(dtpTrialDate, dtpTrialTime) : null;
        return _model;
    }

    private bool SaveLead()
    {
        var result = _services.Leads.Save(ReadForm());
        if (!UiKit.Check(this, result)) return false;
        Changed = true;
        ReloadModel(result.Value);
        return true;
    }

    private void ReloadModel(Guid leadId)
    {
        var reload = _services.Leads.Get(leadId);
        if (!reload.Succeeded) return;
        _model = reload.Value!;
        Text = $"Lead — {_model.FirstName} {_model.LastName}";
        ApplyMode();
        RenderTrialSection();
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        var bookedTrial = _canBook && chkSchedule.Checked;
        if (!SaveLead()) return;
        if (bookedTrial) UiKit.ShowInfo(this, "Lead saved and free trial class booked.");
        DialogResult = DialogResult.OK;
        Close();
    }

    private void btnConvert_Click(object sender, EventArgs e)
    {
        // Persist any edits first so the registration form is pre-filled with current details.
        if (!SaveLead()) return;
        if (AthleteEditForm.ConvertLead(this, _services, _model.LeadId!.Value))
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    // ---- Inline trial actions: these save immediately through TrialService ----------------

    private void RunTrialAction(Func<Guid, OperationResult> action, string? confirm = null)
    {
        if (_model.ActiveTrial is not { } trial) return;
        if (confirm is not null && !UiKit.Confirm(this, confirm)) return;
        if (!UiKit.Check(this, action(trial.TrialId), "Trial booking")) return;
        Changed = true;
        ReloadModel(_model.LeadId!.Value);
    }

    private void btnAttended_Click(object sender, EventArgs e) => RunTrialAction(_services.Trials.MarkAttended);

    private void btnNoShow_Click(object sender, EventArgs e) =>
        RunTrialAction(_services.Trials.MarkNoShow,
            "Mark this trial as a No-Show?\n\nA follow-up email draft will be queued in the Emails tab for a person to review — nothing is sent automatically.");

    private void btnCancelTrial_Click(object sender, EventArgs e) =>
        RunTrialAction(_services.Trials.Cancel, "Cancel this trial booking? No follow-up email will be drafted.");

    private void btnReschedule_Click(object sender, EventArgs e)
    {
        if (_model.ActiveTrial is not { } trial) return;
        var when = DateTimePromptForm.Ask(this, "Reschedule trial", "New date and time for the free trial class", trial.ScheduledAt);
        if (when is null) return;
        RunTrialAction(id => _services.Trials.Reschedule(id, when.Value));
    }
}
