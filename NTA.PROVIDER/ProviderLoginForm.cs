using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER;

/// <summary>
/// Super-admin sign-in. On the very first run (no provider account yet) the same form creates the
/// account instead — the confirm-password field appears and the button reads "Create account".
/// </summary>
public partial class ProviderLoginForm : Form
{
    private readonly ProviderAuthService _auth;
    private readonly Task<string> _startup;
    private bool _setupMode;

    internal ProviderLoginForm(ProviderAuthService auth, Task<string> startup)
    {
        _auth = auth;
        _startup = startup;
        InitializeComponent();
        lblConfirm.Visible = txtConfirm.Visible = false;
        btnSignIn.Enabled = false;
        lblError.Text = "Preparing the local Master database...";
        Shown += async (_, _) => await PrepareAsync();
    }

    internal ProviderSession? Session { get; private set; }

    private async Task PrepareAsync()
    {
        try
        {
            await _startup;
            _setupMode = !await Task.Run(_auth.AnyAdmins);
        }
        catch (Exception ex)
        {
            lblError.Text = "The local Master database could not be opened (ConnectionStrings:MasterLocal): " + ex.GetBaseException().Message;
            return;
        }
        lblConfirm.Visible = txtConfirm.Visible = _setupMode;
        btnSignIn.Text = _setupMode ? "Create account" : "Sign in";
        lblError.Text = _setupMode ? "First run: create the provider (super-admin) account." : "";
        btnSignIn.Enabled = true;
        txtEmail.Focus();
    }

    private async void btnSignIn_Click(object? sender, EventArgs e)
    {
        btnSignIn.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var (email, password, confirm) = (txtEmail.Text, txtPassword.Text, txtConfirm.Text);
            var result = await Task.Run(() => _setupMode
                ? _auth.CreateFirstAdmin(email, password, confirm)
                : _auth.Login(email, password));
            if (!result.Succeeded)
            {
                lblError.Text = result.ErrorText;
                return;
            }
            Session = result.Value;
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            if (!IsDisposed)
            {
                btnSignIn.Enabled = true;
                UseWaitCursor = false;
            }
        }
    }
}
