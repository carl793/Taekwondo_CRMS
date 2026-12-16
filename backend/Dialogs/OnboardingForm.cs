using NTA.APPLICATION.Licensing;
using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Lab 3, a new branch's set-up (onboarding), right after its key is accepted and before anyone can sign in there.
///   Step 1: what arrived from Main (catalogs and settings are club-wide and Main's to decide, so nothing is typed again),
///           and the lists built into the app.
///   Step 2: the branch's own Admin account (BranchOnboardingService.CreateAdminAsync), homed at this branch.
/// Cancel leaves the branch not set up; the sign-in screen offers "Set up branch" again.
/// </summary>
public partial class OnboardingForm : Form
{
    private readonly Workstation _workstation;
    private readonly OnboardingSummary _summary;
    /// <summary>One account id for this window: pressing Create again after a lost answer never makes a second account.</summary>
    private readonly BranchAdminModel _model = new();
    private bool _busy;

    internal OnboardingForm(Workstation workstation, OnboardingSummary summary)
    {
        _workstation = workstation;
        _summary = summary;
        InitializeComponent();
        InputGuard.Names(txtName);   // typing guards; the service checks every rule on save
        InputGuard.Emails(txtEmail);
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed details are lost
        if (Skin.On) Skin.SetRole(lblTitle, Role.Title);
        UiKit.Primary(btnNext);
        UiKit.Secondary(btnBack);
        UiKit.Secondary(btnCancel);
        lblStep.ForeColor = UiKit.Muted;
        lblBuiltIn.ForeColor = UiKit.Muted;
        lblAdminNote.ForeColor = UiKit.Muted;

        Text = $"Set up {summary.BranchName}";
        lblTitle.Text = $"Set up {summary.BranchName}";
        lblIntro.Text = $"{summary.BranchName} is part of {summary.CompanyName}. The club's catalogs and settings are decided at the Main branch, " +
                        "so they arrived with the key. Nothing here needs typing again:";
        lblReceived.Text = string.Join(Environment.NewLine, summary.Received.Select(r => $"•  {r.What}: {r.Count:N0}"));
        lblBuiltIn.Text = "Built into the app: " + string.Join("; ", summary.BuiltIn) + "." + Environment.NewLine +
                          (summary.Records == 0 ? "Records: none yet. This branch's athletes, payments and attendance start from zero." : $"Records: {summary.Records:N0}.");
        lblAdminIntro.Text = $"Create {summary.BranchName}'s Admin account. Until it exists, nobody can sign in at this branch.";
        lblAdminNote.Text = $"This account is an Admin at {summary.BranchName} only: it signs in here, not at Main or other branches. " +
                            "Main's Admin sees it in People after Main's next Sync, and can reset its password or add more staff for this branch there.";
        ShowStep(1);
    }

    /// <summary>The new Admin's email, for the sign-in screen.</summary>
    internal string? AdminEmail { get; private set; }

    private void ShowStep(int step)
    {
        pnlReceived.Visible = step == 1;
        pnlAdmin.Visible = step == 2;
        btnBack.Visible = step == 2;
        btnNext.Text = step == 1 ? "Next" : "Create account";
        lblStep.Text = step == 1 ? "Step 1 of 2 · What this branch received from Main" : "Step 2 of 2 · The branch's Admin account";
        lblStatus.Text = "";
        if (step == 2) txtName.Focus();
    }

    private void btnBack_Click(object? sender, EventArgs e)
    {
        if (!_busy) ShowStep(1);
    }

    private async void btnNext_Click(object? sender, EventArgs e)
    {
        if (_busy) return;
        if (pnlReceived.Visible)
        {
            ShowStep(2);
            return;
        }

        _model.FullName = txtName.Text;
        _model.Email = txtEmail.Text;
        _model.Password = txtPassword.Text;
        _model.ConfirmPassword = txtConfirm.Text;
        var errors = BranchOnboardingService.Validate(_model);
        if (errors.Count > 0)
        {
            ShowProblem(string.Join(Environment.NewLine, errors));
            return;
        }

        _busy = true;
        btnNext.Enabled = btnBack.Enabled = btnCancel.Enabled = false;
        UseWaitCursor = true;
        lblStatus.ForeColor = UiKit.Muted;
        lblStatus.Text = "Creating the account in the cloud and bringing it to this PC...";
        try
        {
            var result = await _workstation.Onboarding.CreateAdminAsync(_model);
            if (IsDisposed) return;
            if (!result.Succeeded)
            {
                ShowProblem(result.ErrorText);
                return;
            }
            AdminEmail = result.Value;
            UiKit.ShowInfo(this,
                $"{_summary.BranchName} is set up.\n\nSign in with {AdminEmail} and the password you just chose.", "Branch set up");
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            if (!IsDisposed)
            {
                _busy = false;
                btnNext.Enabled = btnBack.Enabled = btnCancel.Enabled = true;
                UseWaitCursor = false;
            }
        }
    }

    private void ShowProblem(string text)
    {
        lblStatus.ForeColor = UiKit.Danger;
        lblStatus.Text = text;
    }
}
