using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Adds or edits an automatic email: its name, its trigger (what makes the system draft it, and
/// the number of days where the trigger has one), its wording, with a live preview. Built-in
/// emails keep their trigger kind; their timing and wording can change. On/off is set from the
/// list (new emails start on unless unticked here).
/// </summary>
public partial class AutomaticEmailForm : Form
{
    private readonly AppServices _services;
    private readonly AutomaticEmailFormModel _model;
    private readonly List<EmailTriggerKind> _kinds;
    private readonly System.Windows.Forms.Timer _previewTimer = new() { Interval = 250 };
    private EmailTriggerKind? _kind;

    private AutomaticEmailForm(AppServices services, AutomaticEmailFormModel model)
    {
        _services = services;
        _model = model;
        // A new email offers the kinds this plan may add (Basic: leads only); an existing one keeps its own.
        _kinds = model.TemplateType is null ? services.Configuration.CreatableKinds() : services.Configuration.AvailableKinds();
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel, btnReset);
        lblError.ForeColor = UiKit.Danger;
        Text = model.TemplateType is null ? "Add automatic email" : $"Automatic email — {model.Name}";

        txtName.Text = model.Name;
        UiKit.Bind(cboTrigger, _kinds.Select(k => new ListOption(k.Code, k.Name)), model.TriggerKind);
        cboTrigger.Enabled = !model.IsBuiltIn;   // a built-in email keeps its kind; add a new one for another trigger
        numDays.Value = Math.Clamp(model.Days, (int)numDays.Minimum, (int)numDays.Maximum);
        chkActive.Checked = model.IsActive;
        chkActive.Visible = model.TemplateType is null;
        txtSubject.Text = model.Subject;
        txtBody.Text = model.Body;
        _kind = _kinds.FirstOrDefault(k => k.Code == model.TriggerKind);
        ApplyKind(keepDays: true);

        cboTrigger.SelectedIndexChanged += (_, _) => KindChanged();
        numDays.ValueChanged += (_, _) => DescribeTrigger();
        _previewTimer.Tick += (_, _) => { _previewTimer.Stop(); UpdatePreview(); };
        txtSubject.TextChanged += (_, _) => { _previewTimer.Stop(); _previewTimer.Start(); };
        txtBody.TextChanged += (_, _) => { _previewTimer.Stop(); _previewTimer.Start(); };
        UpdatePreview();
    }

    /// <param name="kindForNew">A new email's trigger (a report finding suggests one); null = the usual first choice.</param>
    /// <returns>True when saved.</returns>
    internal static bool Open(IWin32Window owner, AppServices services, string? templateType, string? kindForNew = null)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () => templateType is not null
                ? services.Configuration.Get(templateType)
                : OperationResult<AutomaticEmailFormModel>.Ok(services.Configuration.New(kindForNew)), out var result)) return false;
        if (!UiKit.Check(owner, result, "Automatic email")) return false;
        using var form = new AutomaticEmailForm(services, result.Value!);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    /// <summary>A different trigger kind: its days range, and (for a new email) its default wording.</summary>
    private void KindChanged()
    {
        var previous = _kind;
        _kind = _kinds.FirstOrDefault(k => k.Code == UiKit.SelectedCode(cboTrigger));
        if (_kind is null) return;
        // Replace the wording only if it is still the previous kind's default (never lose typed text).
        if (previous is null || (txtSubject.Text == previous.DefaultSubject && txtBody.Text == previous.DefaultBody))
        {
            txtSubject.Text = _kind.DefaultSubject;
            txtBody.Text = _kind.DefaultBody;
        }
        ApplyKind(keepDays: false);
        UpdatePreview();
    }

    private void ApplyKind(bool keepDays)
    {
        if (_kind is null) return;
        lblDays.Visible = numDays.Visible = _kind.HasDays;
        if (_kind.HasDays)
        {
            numDays.Minimum = _kind.MinDays;
            numDays.Maximum = _kind.MaxDays;
            if (!keepDays) numDays.Value = _kind.DefaultDays;
        }
        lblPlaceholders.Text = "Placeholders for this trigger (replaced when the email is drafted): " + string.Join("   ", _kind.Placeholders);
        DescribeTrigger();
    }

    private void DescribeTrigger()
    {
        if (_kind is null) return;
        var recipient = _kind.Recipient == NTA.DOMAIN.Common.EmailRecipientTypes.Athlete
            ? " · to the athlete (needs an email address and email updates on)"
            : " · to the lead";
        lblTriggerText.Text = "Drafted: " + _kind.Describe(numDays.Value) + recipient;
    }

    private void UpdatePreview()
    {
        if (_kind is null) return;
        var (subject, body) = _services.Configuration.Preview(_kind.Code, txtSubject.Text, txtBody.Text);
        txtPreview.Text = $"Subject: {subject}\r\n\r\n{body}";
    }

    private void btnReset_Click(object? sender, EventArgs e)
    {
        if (_kind is null) return;
        txtSubject.Text = _kind.DefaultSubject;
        txtBody.Text = _kind.DefaultBody;
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        _model.Name = txtName.Text;
        _model.TriggerKind = UiKit.SelectedCode(cboTrigger);
        _model.Days = (int)numDays.Value;
        _model.IsActive = chkActive.Checked;
        _model.Subject = txtSubject.Text;
        _model.Body = txtBody.Text;
        var result = _services.Configuration.Save(_model);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _previewTimer.Dispose();
        base.OnFormClosed(e);
    }
}
