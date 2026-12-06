using NTA.APPLICATION.Provider;
using NTA.PROVIDER.Views;

namespace NTA.PROVIDER;

/// <summary>
/// Provider Console shell: Library (tiers → features), Tenants (onboarding, plans, branches,
/// keys) and, from Lab 3, Branch requests (clubs asking for branches). Everything is saved in the local Master; "Sync Master to cloud" publishes it to the
/// cloud Master that NTA.API reads, and clubs pick it up at their next online sign-in.
/// </summary>
public partial class ProviderMainForm : Form
{
    private readonly MasterSyncService _sync;
    private bool _syncing;

    internal ProviderMainForm(MasterDatabases databases, ProviderSession session)
    {
        InitializeComponent();
        _sync = new MasterSyncService(databases);
        lblUser.Text = "Signed in as " + session.Email;

        var library = new LibraryService(databases, session);
        var libraryView = new LibraryView(library) { Dock = DockStyle.Fill };
        var tenantsView = new TenantsView(new TenantAdminService(databases, session), library) { Dock = DockStyle.Fill };
        // Lab 3: clubs' branch requests, read and decided in the cloud Master.
        var requestsView = new RequestsView(new BranchRequestService(databases, session)) { Dock = DockStyle.Fill };
        pageLibrary.Controls.Add(libraryView);
        pageTenants.Controls.Add(tenantsView);
        pageRequests.Controls.Add(requestsView);
        libraryView.Changed += CountPending;
        tenantsView.Changed += CountPending;
        requestsView.Changed += () =>
        {
            tenantsView.LoadData();   // the approval added a branch and a key
            CountPending();
        };
        tabMain.SelectedIndexChanged += (_, _) =>
        {
            if (tabMain.SelectedTab == pageRequests) requestsView.LoadData();
        };

        Shown += (_, _) =>
        {
            libraryView.LoadData();
            tenantsView.LoadData();
            CountPending();
        };
    }

    public bool LogoutRequested { get; private set; }

    private async void CountPending()
    {
        if (!_sync.IsConfigured)
        {
            lblSync.Text = "Cloud Master: not configured (MasterCloud)";
            return;
        }
        try
        {
            var pending = await Task.Run(_sync.CountPending);
            lblSync.Text = pending == 0 ? "Cloud Master: up to date" : $"Cloud Master: {pending} change(s) not published";
        }
        catch (Exception ex)
        {
            lblSync.Text = "Cloud Master: status unknown (" + ex.GetBaseException().Message + ")";
        }
    }

    private async void btnSync_Click(object? sender, EventArgs e)
    {
        if (_syncing) return;
        _syncing = true;
        btnSync.Enabled = false;
        btnSync.Text = "Syncing...";
        lblSync.Text = "Publishing to the cloud Master...";
        try
        {
            var report = await Task.Run(_sync.PushToCloud);
            lblSync.Text = report.Succeeded
                ? $"Cloud Master: up to date ({DateTime.Now:h:mm tt})"
                : $"Cloud Master: {report.Pending} change(s) not published";
            if (!report.Succeeded) MessageBox.Show(this, report.Message, "Sync Master to cloud", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _syncing = false;
            btnSync.Enabled = true;
            btnSync.Text = "Sync Master to cloud";
        }
    }

    private void btnLogout_Click(object? sender, EventArgs e)
    {
        LogoutRequested = true;
        Close();
    }
}
