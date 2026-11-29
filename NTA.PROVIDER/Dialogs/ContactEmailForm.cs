using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Dialogs;

/// <summary>
/// The club's contact email: the mailbox its members' replies go to. The CRMS only sends (with the
/// club's name as the sender); the conversation continues in this mailbox.
/// </summary>
public partial class ContactEmailForm : Form
{
    private readonly TenantAdminService _tenants;
    private readonly TenantDetail _tenant;

    internal ContactEmailForm(TenantAdminService tenants, TenantDetail tenant)
    {
        _tenants = tenants;
        _tenant = tenant;
        InitializeComponent();
        lblTenant.Text = tenant.Name;
        txtEmail.Text = tenant.ContactEmail;
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        var result = _tenants.ChangeContactEmail(_tenant.CompanyId, txtEmail.Text);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
