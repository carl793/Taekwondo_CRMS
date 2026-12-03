using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// First-run set-up of a workstation: the branch key issued in the Provider Console is checked
/// with Master (through NTA.API), and this branch database is bound to that club and branch.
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
    }

    private async void btnActivate_Click(object? sender, EventArgs e)
    {
        lblStatus.ForeColor = UiKit.Muted;
        lblStatus.Text = "Checking the key with the provider...";
        btnActivate.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var result = await _workstation.ActivateAsync(txtKey.Text);
            if (!result.Succeeded)
            {
                lblStatus.ForeColor = UiKit.Danger;
                lblStatus.Text = result.ErrorText;
                return;
            }
            var licence = result.Value!;
            UiKit.ShowInfo(this,
                $"This workstation is now {licence.CompanyName} — {licence.BranchName} ({licence.Tier} plan).\n\n" +
                "The branch database is ready and the default catalogs were created.", "Activated");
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
