using NTA.APPLICATION.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Lab 3: Main's Admin asks the provider for a new branch (only the Provider Console creates branches).</summary>
public partial class BranchRequestForm : Form
{
    private readonly AppServices _services;

    private BranchRequestForm(AppServices services)
    {
        _services = services;
        InitializeComponent();
        InputGuard.Phones(txtContact);   // typing guard; the service checks every rule on save
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSend);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblIntro.ForeColor = UiKit.Muted;
    }

    /// <summary>True when a request was sent.</summary>
    internal static bool Open(IWin32Window owner, AppServices services)
    {
        using var form = new BranchRequestForm(services);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private async void btnSend_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        btnSend.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var result = await Task.Run(() => _services.Branches.RequestAsync(new BranchRequestModel
            {
                BranchName = txtName.Text, Address = txtAddress.Text, ContactNumber = txtContact.Text, Reason = txtReason.Text
            }));
            if (!result.Succeeded)
            {
                lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(3));
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            UseWaitCursor = false;
            if (!IsDisposed) btnSend.Enabled = true;
        }
    }
}
