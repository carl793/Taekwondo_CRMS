using NTA.APPLICATION.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.Infrastructure;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS;

/// <summary>
/// Sign-in. The chosen workstation's start-up (migrate database, read licence, seed catalogs) runs
/// in the background; signing in waits for it only if it hasn't finished. Signing in first asks
/// Master for the current licence (LOGIN → MASTER), falling back to the saved one when offline,
/// then checks the staff account against this branch's own copy of the club's users.
/// The workstation dropdown appears only when this PC has more than one branch database (demo laptop);
/// with one, the card closes up the space it took.
/// </summary>
public partial class LoginForm : Form
{
    private readonly Func<WorkstationProfile, Workstation> _open;
    private Workstation? _workstation;

    internal LoginForm(IReadOnlyList<WorkstationProfile> profiles, Func<WorkstationProfile, Workstation> open, string? lastProfile)
    {
        _open = open;
        InitializeComponent();
        Skin.Attach(this);
        if (Skin.On)
        {
            Skin.SetRole(lblMark, Role.Brand);
            Skin.SetRole(lblAppName, Role.Title);
            foreach (var record in new[] { lblClub, lblError, lblHint }) record.Font = SkinFonts.Records(8.75f);
        }
        else
        {
            lblMark.BackColor = UiKit.Accent;
            lblMark.ForeColor = UiKit.Sidebar;
        }
        lblError.ForeColor = UiKit.Danger;
        lblHint.ForeColor = UiKit.Muted;
        lblClub.ForeColor = UiKit.Muted;
        UiKit.Primary(btnSignIn);
        UiKit.Secondary(btnCancel);
        UiKit.Secondary(btnActivate);

        var multiple = profiles.Count > 1;
        lblWorkstation.Visible = multiple;
        cboWorkstation.Visible = multiple;
        if (!multiple) CloseWorkstationGap();
        cboWorkstation.Items.AddRange(profiles.Cast<object>().ToArray());
        var start = profiles.FirstOrDefault(p => p.Name == lastProfile) ?? profiles[0];
        cboWorkstation.SelectedItem = start;   // raises SelectedIndexChanged → opens it (hidden or not)
    }

    /// <summary>One workstation: no picker, so everything under it moves up and the window gets shorter.</summary>
    private void CloseWorkstationGap()
    {
        var gap = lblClub.Top - lblWorkstation.Top;
        foreach (Control c in pnlCard.Controls)
            if (c.Top >= lblClub.Top) c.Top -= gap;
        pnlCard.Height -= gap;
        ClientSize = new Size(ClientSize.Width, ClientSize.Height - gap);
    }

    internal Workstation? Workstation => _workstation;
    public UserSession? Session { get; private set; }

    /// <summary>
    /// How long opening may take before the screen says why it is still waiting. A normal start takes a few
    /// seconds; SQL Server short of memory can take minutes (Angga's 8 GB PC, 2026-11-30).
    /// </summary>
    internal static TimeSpan SlowStart = TimeSpan.FromSeconds(15);

    private void cboWorkstation_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cboWorkstation.SelectedItem is WorkstationProfile profile) Select(profile);
    }

    private async void Select(WorkstationProfile profile)
    {
        var ws = _open(profile);
        _workstation = ws;
        lblError.Text = "";
        await ShowStateAsync(ws);
    }

    /// <summary>
    /// Waits for start-up, then shows who this workstation is. False if the database couldn't be opened;
    /// the Sign in button then reads "Try again" and opens the workstation afresh.
    /// </summary>
    private async Task<bool> ShowStateAsync(Workstation ws)
    {
        btnSignIn.Enabled = false;
        btnSignIn.Text = "Sign in";
        btnActivate.Visible = false;
        lblClub.Text = "Opening the branch database...";
        lblHint.Text = "";
        try
        {
            // A slow start says why, so the screen never looks stuck.
            if (await Task.WhenAny(ws.Startup, Task.Delay(SlowStart)) != ws.Startup && ws == _workstation)
                lblHint.Text = "Still opening: SQL Server is slow to answer. This PC may be short of memory; " +
                               "closing programs you don't need helps.";
            await ws.Startup;
        }
        catch (Exception ex)
        {
            if (ws != _workstation) return false;
            lblClub.Text = "This branch database could not be opened.";
            lblError.ForeColor = UiKit.Danger;
            lblError.Text = ex.GetBaseException().Message;
            lblHint.Text = "Check that its SQL Server instance is running and close programs you don't need, " +
                           "then click Try again.";
            btnSignIn.Text = "Try again";
            btnSignIn.Enabled = true;
            return false;
        }
        if (ws != _workstation) return false;   // the user picked another workstation meanwhile
        lblHint.Text = "";

        if (ws.Licence is not { } licence)
        {
            lblClub.Text = "Not activated yet — this workstation needs its branch key.";
            btnActivate.Visible = true;
            lblHint.Text = "Click Activate and enter the branch key issued by the provider (Provider Console → Tenants).";
            return true;
        }

        lblClub.Text = $"{licence.CompanyName} — {licence.BranchName}{(licence.IsMainBranch ? " (Main)" : "")}\n" +
                       $"{licence.Tier} plan · {Labels.LicenceStatus(Entitlements.Status(licence.ToSnapshot(), AppClock.Today))}";
        btnSignIn.Enabled = true;
        if (ws.DemoNotice is { } demo) lblHint.Text = demo;
        var anyUsers = await Task.Run(ws.Auth.AnyUsers);
        if (!anyUsers)
            lblHint.Text = "No staff accounts exist yet. For development, set the User Secret \"Seed:DevUserPassword\" " +
                           "(id nta-crms-dev) and restart to create the demo logins.";
        return true;
    }

    private async void btnActivate_Click(object? sender, EventArgs e)
    {
        if (_workstation is not { } ws) return;
        using var dialog = new ActivationForm(ws);
        if (dialog.ShowDialog(this) == DialogResult.OK) await ShowStateAsync(ws);
    }

    private async void btnSignIn_Click(object sender, EventArgs e)
    {
        if (_workstation is not { } ws) return;
        if (ws.Startup.IsFaulted)
        {
            Select(ws.Profile);   // Try again: Program.Open starts a failed workstation afresh
            return;
        }
        lblError.Text = "";
        btnSignIn.Enabled = false;
        UseWaitCursor = true;
        try
        {
            if (!await ShowStateAsync(ws) || ws.Licence is null) return;

            lblError.ForeColor = UiKit.Muted;
            lblError.Text = "Checking the licence with the provider...";
            var refresh = await Task.Run(ws.RefreshLicenceAsync);

            var (email, password, licence) = (txtEmail.Text, txtPassword.Text, ws.Licence!);
            var result = await Task.Run(() => ws.Auth.Login(email, password, licence));
            lblError.ForeColor = UiKit.Danger;
            if (!result.Succeeded)
            {
                lblError.Text = result.ErrorText;
                txtPassword.SelectAll();
                txtPassword.Focus();
                return;
            }
            LicenceNotice = refresh.Refreshed ? null : refresh.Message;
            Session = result.Value;
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            if (!IsDisposed)
            {
                btnSignIn.Enabled = _workstation?.Licence is not null;
                UseWaitCursor = false;
            }
        }
    }

    /// <summary>Set when the licence could not be confirmed online (the saved licence is in use).</summary>
    internal string? LicenceNotice { get; private set; }
}
