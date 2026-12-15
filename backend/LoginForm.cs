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
/// Lab 3, demo laptop: the list also follows the club's branches. When the screen opens, and when the list is opened,
/// the cloud is asked for branches the provider approved since; each one appears as its own workstation (e.g.
/// "Tenant C - Toril"), is set up with its key (Set up), then with its Admin account (Set up branch), and only then
/// can anyone sign in there.
/// </summary>
public partial class LoginForm : Form
{
    private readonly Func<WorkstationProfile, Workstation> _open;
    private readonly Func<CancellationToken, Task<BranchListUpdate>>? _findBranches;
    private Workstation? _workstation;
    private bool _finding;
    private DateTime _lastFind = DateTime.MinValue;

    internal LoginForm(IReadOnlyList<WorkstationProfile> profiles, Func<WorkstationProfile, Workstation> open, string? lastProfile)
        : this(profiles, open, lastProfile, null)
    {
    }

    internal LoginForm(IReadOnlyList<WorkstationProfile> profiles, Func<WorkstationProfile, Workstation> open, string? lastProfile,
                       Func<CancellationToken, Task<BranchListUpdate>>? findBranches)
    {
        _open = open;
        _findBranches = findBranches;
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
        if (_findBranches is not null && multiple)
        {
            Shown += (_, _) => FindBranches();
            cboWorkstation.DropDown += (_, _) => FindBranches();
        }
    }

    /// <summary>
    /// Lab 3: asks the cloud (in the background) for branches approved since the list was made, and adds a workstation for
    /// each. At most every 5 seconds; a failure leaves the list as it is (written to errors.log).
    /// </summary>
    private async void FindBranches()
    {
        if (_findBranches is null || _finding || DateTime.UtcNow - _lastFind < TimeSpan.FromSeconds(5)) return;
        _finding = true;
        _lastFind = DateTime.UtcNow;
        try
        {
            var update = await _findBranches(CancellationToken.None);
            if (IsDisposed) return;
            var shown = cboWorkstation.Items.Cast<WorkstationProfile>().ToList();
            foreach (var profile in update.Profiles.Where(p => !shown.Contains(p)))
                cboWorkstation.Items.Add(profile);
            // A branch removed from the club (rehearsal reset) leaves the list, unless it is the one picked now.
            foreach (var gone in shown.Where(p => p.IsAdded && !update.Profiles.Contains(p) && !Equals(p, cboWorkstation.SelectedItem)))
                cboWorkstation.Items.Remove(gone);
            if (update.Added.Count > 0)
                lblHint.Text = (update.Added.Count == 1 ? $"New branch: {update.Added[0]} was added to the list." : $"New branches: {string.Join(", ", update.Added)}.") +
                               " Pick it under Workstation to set it up.";
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex);
        }
        finally
        {
            _finding = false;
        }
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
        btnActivate.Text = "Activate";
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

        if (ws.Pending)
        {
            lblClub.Text = $"{ws.Profile.BranchName} is a new branch: not set up on this PC yet.";
            btnActivate.Text = "Set up";
            btnActivate.Visible = true;
            lblHint.Text = $"Click Set up and paste the branch key the provider issued for {ws.Profile.BranchName}. " +
                           "Its database is created once the key is accepted.";
            return true;
        }

        if (ws.Licence is not { } licence)
        {
            lblClub.Text = "Not activated yet — this workstation needs its branch key.";
            btnActivate.Visible = true;
            lblHint.Text = "Click Activate and enter the branch key issued by the provider (Provider Console → Tenants).";
            return true;
        }

        lblClub.Text = $"{licence.CompanyName} — {licence.BranchName}{(licence.IsMainBranch ? " (Main)" : "")}\n" +
                       $"{licence.Tier} plan · {Labels.LicenceStatus(Entitlements.Status(licence.ToSnapshot(), AppClock.Today))}";
        if (ws.NeedsOnboarding)
        {
            btnActivate.Text = "Set up branch";
            btnActivate.Visible = true;
            lblHint.Text = "This branch is new: create its Admin account before anyone signs in. " +
                           "The club's catalogs and settings have already arrived from Main.";
            return true;
        }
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
        if (ws.Licence is null)
        {
            using var dialog = new ActivationForm(ws);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            await ShowStateAsync(ws);
        }
        // Straight on to the set-up of a new branch: nobody can sign in there before it has its Admin.
        if (ws == _workstation && ws.NeedsOnboarding) await SetUpBranchAsync(ws);
    }

    /// <summary>Lab 3: the new branch's set-up (its Admin account), then the sign-in with that account.</summary>
    private async Task SetUpBranchAsync(Workstation ws)
    {
        if (!Opening.Load(this, ws.Onboarding.Summary, out var summary, "Reading what arrived from Main...")) return;
        using var setup = new OnboardingForm(ws, summary);
        if (setup.ShowDialog(this) != DialogResult.OK) return;
        await ws.RefreshOnboardingAsync();
        if (ws != _workstation || !await ShowStateAsync(ws)) return;
        txtEmail.Text = setup.AdminEmail ?? "";
        txtPassword.Clear();
        txtPassword.Focus();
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
            if (!await ShowStateAsync(ws) || ws.Licence is null || ws.NeedsOnboarding) return;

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
                btnSignIn.Enabled = _workstation is { Licence: not null, NeedsOnboarding: false };
                UseWaitCursor = false;
            }
        }
    }

    /// <summary>Set when the licence could not be confirmed online (the saved licence is in use).</summary>
    internal string? LicenceNotice { get; private set; }
}

/// <summary>Lab 3: the workstation list after a look for new branches, and the names just added.</summary>
internal sealed record BranchListUpdate(IReadOnlyList<WorkstationProfile> Profiles, IReadOnlyList<string> Added);
