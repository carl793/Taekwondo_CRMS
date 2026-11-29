using NTA.APPLICATION.Common;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.UI;
using NTA_CRMS.Views;
using NTA_CRMS.Views.Athletes;
using NTA_CRMS.Views.Business;
using NTA_CRMS.Views.Dashboard;
using NTA_CRMS.Views.Development;
using NTA_CRMS.Views.Leads;
using NTA_CRMS.Views.Payments;
using NTA_CRMS.Views.Reports;

namespace NTA_CRMS;

/// <summary>
/// Application shell, matching the mock's layout: dark top bar, sidebar navigation,
/// module content on the right. Modules are created on first visit and kept alive.
/// The sidebar follows the three locks: a module the tier doesn't include is shown locked;
/// a Main-only module is hidden at other branches; inside a module, ModuleView adds only the
/// tabs this session may see.
/// </summary>
public partial class MainForm : Form
{
    private sealed record ModuleRoute(string Title, string Subtitle, ModuleTab[] Tabs);

    private readonly AppServices _services;
    private readonly Dictionary<Button, ModuleRoute> _routes;
    private readonly Dictionary<Button, ModuleView> _views = new();
    /// <summary>Modules this session can open. Tracked explicitly: Control.Visible reads false until the form is shown.</summary>
    private readonly List<Button> _open = new();
    private readonly string? _licenceNotice;

    internal MainForm(AppServices services, string? licenceNotice = null)
    {
        _licenceNotice = licenceNotice;
        _services = services;
        InitializeComponent();

        pnlTop.BackColor = UiKit.Sidebar;
        pnlSidebar.BackColor = UiKit.Sidebar;
        pnlContent.BackColor = UiKit.Canvas;
        lblMark.BackColor = UiKit.Accent;
        lblMark.ForeColor = UiKit.Sidebar;
        foreach (var caption in new[] { lblCaptionOverview, lblCaptionOps, lblCaptionManage })
            caption.ForeColor = UiKit.SidebarCaption;
        lblLicence.ForeColor = UiKit.SidebarCaption;
        var session = services.Session;
        lblUser.Text = $"Logged in as {session.FullName}  ·  {session.RoleLabel}  ·  {session.BranchName}";
        lblLicence.Text = LicenceText(session);

        _routes = new()
        {
            [btnNavDashboard] = new("Dashboard", "Club status at a glance.",
                [new("Dashboard", Features.Dashboard, () => new DashboardTab(_services, OpenFeature))]),
            [btnNavLeads] = new("Leads & Inquiries",
                "Capture prospects, book free trial classes, and review system-drafted emails.",
                [new("Leads", Features.Leads, () => new LeadsTab(_services)),
                 new("Trial Bookings", Features.TrialBookings, () => new TrialBookingsTab(_services)),
                 new("Emails", Features.Emails, () => new EmailsTab(_services))]),
            [btnNavAthletes] = new("Athletes", "Register athlete profiles and record attendance.",
                [new("Registration", Features.Registration, () => new RegistrationTab(_services)),
                 new("Attendance", Features.Attendance, () => new AttendanceTab(_services))]),
            [btnNavPayments] = new("Payments & Feedback",
                "Manual payment collection, and customer-care records kept separate from finances.",
                [new("Payments", Features.Payments, () => new PaymentsTab(_services)),
                 new("Feedback & Complaints", Features.Feedback, () => new FeedbackTab(_services))]),
            [btnNavDevelopment] = new("Development & Retention", "Athletes through their development at the club.",
                [new("Athlete Records", Features.AthleteRecords, () => new AthleteRecordsTab(_services)),
                 // Development work beyond the records is for Managers and Admins (lock #3).
                 new("Promotion Tests", Features.PromotionTests, () => new PromotionTestsTab(_services), UserRoles.Manager),
                 new("Tournament Rosters", Features.TournamentRosters, () => new TournamentsTab(_services), UserRoles.Manager),
                 new("At-Risk & Retention", Features.RetentionActions, () => new RetentionTab(_services), UserRoles.Manager),
                 new("Inventory", Features.Inventory, () => new InventoryTab(_services), UserRoles.Manager)]),
            // Business Management is Admin-only (lock #3): the module is hidden from other roles.
            [btnNavBusiness] = new("Business Management", "Admin oversight: work queues, revenue, the club catalog, configuration, staff and the audit trail.",
                [new("Operations", Features.Operations, () => new OperationsTab(_services), UserRoles.Admin),
                 new("Revenue", Features.Revenue, () => new RevenueTab(_services), UserRoles.Admin),
                 new("Catalog", Features.Catalog, () => new CatalogTab(_services), UserRoles.Admin),
                 new("Configuration", Features.Configuration, () => new ConfigurationTab(_services), UserRoles.Admin),
                 new("People", Features.People, () => new PeopleTab(_services), UserRoles.Admin),
                 new("Audit Logs", Features.AuditLogs, () => new AuditLogsTab(_services), UserRoles.Admin),
                 new("Branch Management", Features.BranchManagement, null, UserRoles.Admin)]),
            [btnNavReports] = new("Reports", "KPIs, graphs and exports.",
                [new("Reports", Features.Reports, () => new ReportsTab(_services), UserRoles.Admin),
                 new("Branch Consolidation", Features.Consolidation, null, UserRoles.Admin)]),
        };

        foreach (var (nav, route) in _routes)
        {
            nav.FlatAppearance.BorderSize = 0;
            nav.FlatAppearance.MouseOverBackColor = UiKit.SidebarHover;
            nav.ForeColor = UiKit.SidebarText;
            nav.Click += (_, _) => Navigate(nav);
            if (ApplyLock(nav, route, session)) _open.Add(nav);
        }
        UiKit.Secondary(btnLogout);

        // Cloud backup is MANUAL: the "Sync to cloud" button pushes local changes through NTA.API.
        // No timer, no automatic run — only one cheap pending count at startup.
        UiKit.Primary(btnSync);
        _sync = new SyncCoordinator(services.CloudSync);
        _sync.Started += () =>
        {
            btnSync.Enabled = false;
            btnSync.Text = "Syncing...";
            SetSyncText("Backing up to the cloud...", UiKit.SidebarText);
        };
        _sync.Completed += ShowSyncReport;
        _sync.PendingCounted += ShowPending;
        _syncTip.SetToolTip(btnSync, "Push all changes saved on this PC to the cloud backup");
        Shown += (_, _) =>
        {
            if (_sync.IsConfigured) _sync.CountPending();
            else SetSyncText("Cloud backup: not configured", UiKit.SidebarCaption);
        };

        // "As the trial date gets close, the system quietly drafts a reminder" (never sends it).
        // No polling: drafted once at startup and again whenever the Emails tab is opened.
        Shown += (_, _) => DraftDueTrialReminders();
        Shown += (_, _) => ShowLicenceNotice();

        if (_open.Count > 0) Navigate(_open[0]);
    }

    /// <summary>
    /// Lock #1 shows the module as locked (a tier upgrade would unlock it); lock #2 hides it
    /// (a Main-only module is never usable at another branch, whatever the tier); lock #3 hides
    /// it from roles it isn't meant for (e.g. Business Management for non-Admins).
    /// </summary>
    /// <returns>True when the module can be opened.</returns>
    private bool ApplyLock(Button nav, ModuleRoute route, UserSession session)
    {
        if (ModuleView.AnyVisible(session, route.Tabs)) return true;

        var roleBlocked = route.Tabs.Any(t => session.CanRead(t.Feature) && t.MinimumRole is { } r && !session.HasAtLeast(r))
                          || route.Tabs.All(t => t.MinimumRole is { } r && !session.HasAtLeast(r));
        if (roleBlocked)
        {
            nav.Visible = false;
            return false;
        }

        var mainOnly = route.Tabs.All(t => Features.Find(t.Feature)?.MainOnly == true);
        if (mainOnly && !session.IsMainBranch)
        {
            nav.Visible = false;
            return false;
        }
        nav.Enabled = false;
        nav.Text += "  (locked)";
        _lockTip.SetToolTip(nav, $"Not included in the {session.Licence.Tier} plan.");
        return false;
    }

    private readonly ToolTip _lockTip = new();

    private static string LicenceText(UserSession session)
    {
        var licence = session.Licence;
        var status = session.LicenceStatus;
        var lines = new List<string>
        {
            session.CompanyName,
            session.BranchName + (session.IsMainBranch ? " (Main branch)" : ""),
            $"{licence.Tier} plan · {Labels.LicenceStatus(status)}"
        };
        if (status == LicenceStatus.Grace)
            lines.Add($"Renew by {AppClock.FormatDate(Entitlements.GraceEndsOn(licence.SubscriptionEndDate))}");
        else if (status == LicenceStatus.Active && licence.SubscriptionEndDate is { } end)
            lines.Add($"Paid until {AppClock.FormatDate(end)}");
        return string.Join(Environment.NewLine, lines);
    }

    private void ShowLicenceNotice()
    {
        var session = _services.Session;
        var message = session.LicenceStatus switch
        {
            LicenceStatus.Grace =>
                $"The club's {session.Licence.Tier} subscription has ended. Everything keeps working during the " +
                $"{Entitlements.GracePeriodDays}-day grace period. Please renew by " +
                $"{AppClock.FormatDate(Entitlements.GraceEndsOn(session.Licence.SubscriptionEndDate))}.",
            LicenceStatus.Lapsed =>
                "The club's subscription has lapsed, so this workstation is now on the free Basic plan. " +
                "Nothing was deleted: paid features stay viewable (read-only)" +
                (session.IsMainBranch ? "." : ", and this additional branch is read-only until the subscription is renewed."),
            LicenceStatus.Suspended =>
                "The provider has suspended this club's account. Records stay viewable, but nothing can be recorded until it is reinstated.",
            _ => null
        };
        if (_licenceNotice is not null)
            message = message is null ? _licenceNotice : message + Environment.NewLine + Environment.NewLine + _licenceNotice;
        if (message is not null) UiKit.ShowInfo(this, message, "Subscription");
    }

    private readonly SyncCoordinator _sync;
    private readonly ToolTip _syncTip = new();

    private async void DraftDueTrialReminders()
    {
        try
        {
            await Task.Run(() =>
            {
                _services.Trials.GenerateDueReminders();
                _services.Retention.Refresh();   // at-risk flags, by the club's rules (Standard plan)
            });
        }
        catch
        {
            // Best effort: retried when the Emails or At-Risk tab is opened.
        }
    }

    private void SetSyncText(string text, Color color)
    {
        lblSync.Text = text;
        lblSync.ForeColor = color;
    }

    private void ShowPending(int pending) => SetSyncText(pending switch
    {
        < 0 => "Cloud backup: status unknown",
        0 => "Cloud backup: up to date",
        _ => $"Cloud backup: {pending} change(s) not backed up"
    }, pending > 0 ? UiKit.Accent : UiKit.SidebarCaption);

    private void ShowSyncReport(SyncRunReport report)
    {
        btnSync.Enabled = true;
        btnSync.Text = "Sync to cloud";
        var waiting = report.Pending > 0 ? $" · {report.Pending} waiting" : "";
        switch (report.State)
        {
            case SyncState.Synced:
                SetSyncText($"Backed up {report.FinishedAtLocal:h:mm tt}{waiting}", UiKit.Accent);
                break;
            case SyncState.Offline:
                SetSyncText($"Backup failed: offline{waiting}", ColorTranslator.FromHtml("#ff8a8a"));
                UiKit.ShowInfo(this, "Couldn't reach the cloud. Check the internet connection (and that NTA.API is running), then try again.\n\n" +
                                     "Nothing is lost — every change stays saved on this PC until it's backed up.", "Cloud backup");
                break;
            case SyncState.NotConfigured:
                SetSyncText("Cloud backup: not configured", UiKit.SidebarCaption);
                break;
            default:
                SetSyncText($"Backup error{waiting}", ColorTranslator.FromHtml("#ff8a8a"));
                UiKit.ShowInfo(this, "The cloud backup didn't finish:\n\n" + report.Message +
                                     "\n\nNothing is lost — changes stay saved on this PC.", "Cloud backup");
                break;
        }
        _syncTip.SetToolTip(lblSync, $"{report.Message}\nLast attempt {report.FinishedAtLocal:h:mm:ss tt}.");
    }

    private void btnSync_Click(object? sender, EventArgs e)
    {
        if (!_services.CloudSync.IsConfigured)
        {
            UiKit.ShowInfo(this,
                "Cloud sync is not configured on this PC.\n\nThe cloud address (Sync:ApiBaseUrl) must be set and the workstation activated. " +
                "Everything is still saved locally and will be pushed once sync is set up.",
                "Cloud sync");
            return;
        }
        if (_sync.IsRunning) return;
        _sync.RunNow();
    }

    public bool LogoutRequested { get; private set; }

    /// <summary>Opens the module tab for a feature (used by the dashboard's shortcuts).</summary>
    private void OpenFeature(string feature)
    {
        var nav = _routes.FirstOrDefault(r => r.Value.Tabs.Any(t => t.Feature == feature)).Key;
        if (nav is null || !_open.Contains(nav)) return;
        Navigate(nav);
        _views[nav].SelectFeature(feature);
    }

    private void Navigate(Button nav)
    {
        foreach (var b in _routes.Keys)
        {
            b.BackColor = b == nav ? UiKit.Brand : UiKit.Sidebar;
            b.Font = new Font(b.Font, b == nav ? FontStyle.Bold : FontStyle.Regular);
        }

        if (!_views.TryGetValue(nav, out var view))
        {
            var route = _routes[nav];
            view = new ModuleView(route.Title, route.Subtitle, _services.Session, route.Tabs);
            view.Dock = DockStyle.Fill;
            _views[nav] = view;
        }

        pnlContent.SuspendLayout();
        pnlContent.Controls.Clear();
        pnlContent.Controls.Add(view);
        pnlContent.ResumeLayout();
        view.ActivateCurrentTab();
    }

    private void btnLogout_Click(object sender, EventArgs e)
    {
        LogoutRequested = true;
        Close();
    }
}
