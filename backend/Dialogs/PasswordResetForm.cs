using NTA.APPLICATION.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Admin sets a new password for a staff account (club-wide audit: "Password reset").</summary>
public partial class PasswordResetForm : Form
{
    private readonly AppServices _services;
    private readonly Guid _userId;

    private PasswordResetForm(AppServices services, Guid userId, string name)
    {
        _services = services;
        _userId = userId;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblIntro.Text = $"Set a new password for {name}. Their current password stops working immediately.";
    }

    internal static bool Ask(IWin32Window owner, AppServices services, Guid userId, string name)
    {
        using var form = new PasswordResetForm(services, userId, name);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        if (txtPassword.Text != txtConfirm.Text)
        {
            lblError.Text = "The two passwords don't match.";
            return;
        }
        if (txtPassword.Text.Length < PeopleService.MinPasswordLength)
        {
            lblError.Text = $"At least {PeopleService.MinPasswordLength} characters.";
            return;
        }
        var result = _services.People.ResetPassword(_userId, txtPassword.Text);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
