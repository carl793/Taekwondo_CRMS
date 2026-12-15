using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// First-run set-up of a workstation: the branch key issued in the Provider Console is checked
/// with Master (through NTA.API), and this branch database is bound to that club and branch.
/// Lab 3: for a workstation added for a new branch, the database is created only after the key is accepted, and the
/// window shows each step as it runs (key, database and tables, the club's set-up from Main, licence).
/// </summary>
public partial class ActivationForm : Form
{
    private readonly Workstation _workstation;

    internal ActivationForm(Workstation workstation)
    {
        _workstation = workstation;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Primary(btnActivate);
        UiKit.Secondary(btnCancel);
        lblStatus.ForeColor = UiKit.Danger;
        Text = $"Activate workstation — {workstation.Profile.Name}";
        if (workstation.Profile.IsAdded)
        {
            Text = $"Set up {workstation.Profile.Name}";
            lblIntro.Text = $"Paste the branch key the provider issued for {workstation.Profile.BranchName}. Once the key is accepted, this PC " +
                            "creates the branch's database (the same tables as every branch) and downloads the club's set-up from Main.";
        }
    }

    private async void btnActivate_Click(object? sender, EventArgs e)
    {
        lblStatus.ForeColor = UiKit.Muted;
        lblStatus.Text = "Checking the key with the provider...";
        btnActivate.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var steps = new Progress<string>(step => { if (!IsDisposed) lblStatus.Text = step; });
            var result = await _workstation.ActivateAsync(txtKey.Text, steps);
            if (!result.Succeeded)
            {
                lblStatus.ForeColor = UiKit.Danger;
                lblStatus.Text = result.ErrorText;
                return;
            }
            var licence = result.Value!;
            UiKit.ShowInfo(this,
                $"This workstation is now {licence.CompanyName} — {licence.BranchName} ({licence.Tier} plan).\n\n" +
                (licence.IsMainBranch
                    ? "The branch database is ready and the default catalogs were created."
                    : "The branch database is ready and the club's catalogs and settings arrived from Main." +
                      (_workstation.NeedsOnboarding ? "\n\nNext: create this branch's Admin account." : "")), "Activated");
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            if (!IsDisposed)
            {
                btnActivate.Enabled = true;
                UseWaitCursor = false;
            }
        }
    }
}
