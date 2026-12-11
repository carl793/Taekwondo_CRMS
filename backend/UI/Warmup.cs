using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;

namespace NTA_CRMS.UI;

/// <summary>
/// Pays the one-time costs (SQL connection, EF model build, first-time query compilation —
/// measured at several seconds on a busy PC) in the background while the login screen is up,
/// so the first visit to each screen doesn't freeze. Read-only; failures are ignored (the
/// screens simply pay the cost themselves later).
///
/// 2026-12-07 (speed): every screen is covered now, in the order people usually open them, with the
/// filters each screen starts with (EF prepares each query shape once, so the same shape must run).
/// Measured on the Standard demo data: a first visit cost 100–850 ms more than a later one (the
/// Dashboard about 0.7 s, Payments 0.6 s, Reports 0.85 s plus 1.3 s to start the graph drawing).
/// The warm-up session is an Admin's, so that the Admin-only reads (money cards, Revenue, Reports,
/// Audit logs) are prepared too; it only ever reads, and nothing it reads is kept or shown.
/// Never here: anything that writes (Retention.Refresh, Trials.DraftDue, Campaigns.Refresh, QR codes).
/// </summary>
internal static class Warmup
{
    public static void Run(CrmsDatabases databases, BranchLicense licence)
    {
        var session = new UserSession(Guid.Empty, "warm-up", UserRoles.Admin,
            licence.BranchId, licence.BranchName, licence.IsMainBranch, licence.CompanyName, licence.ToSnapshot());
        var today = AppClock.Today;
        Try(() => TenantLookups.Load(databases));
        Try(() => new AuthService(databases).AnyUsers());

        // The first screen after signing in.
        Try(() => new DashboardService(databases, session).Get());

        // The desk's everyday screens.
        var athletes = new AthleteService(databases, session);
        var payments = new PaymentService(databases, session);
        Try(() => payments.List(new ChargeFilter { Status = ChargeFilter.AnyOpen, Search = "" }));
        Try(() => payments.CountAll());
        Try(() => payments.ChargeTypeFilterOptions());
        var someone = Try(() => athletes.AthleteOptions());
        Try(() => athletes.List(new AthleteFilter { Search = "" }));
        Try(() => athletes.CountAll());
        Try(() => new AttendanceService(databases, session).List(new AttendanceFilter { From = today.AddDays(-6) }));
        if (someone is { Count: > 0 } && someone[0].Value is Guid athleteId)
        {
            Try(() => payments.GetContext(athleteId));
            Try(() => new AttendanceService(databases, session).Preview(athleteId));
            Try(() => new AthleteRecordService(databases, session).Profile(athleteId));
        }

        var leads = new LeadService(databases, session);
        Try(() => leads.List(new LeadFilter { Search = "" }));
        Try(() => leads.PipelineCounts());
        Try(() => new TrialService(databases, session).List(new TrialFilter { Status = TrialStatuses.Scheduled }));
        Try(() => new EmailQueueService(databases, session).List(new EmailFilter { Status = EmailStatuses.DraftPendingReview }));

        var feedback = new FeedbackService(databases, session);
        Try(() => feedback.List(new FeedbackFilter()));
        Try(() => feedback.SubjectStaffOptions());

        // Development, Business and Reports (each returns at once when the plan or the role doesn't have it).
        Try(() => new AthleteRecordService(databases, session).List(new AthleteRecordFilter { Search = "" }));
        Try(() => new PromotionTestService(databases, session).List());
        Try(() => new TournamentService(databases, session).List());
        var retention = new RetentionService(databases, session);
        Try(() => retention.List(new RetentionFilter { Status = RetentionViews.Live, Search = "" }));
        Try(() => retention.Counts());
        Try(() => new InventoryService(databases, session).List(new InventoryFilter { Search = "" }));
        Try(() => new RetentionInsightsService(databases, session).Evidence());
        Try(() => new OperationsService(databases, session).Queue());
        Try(() => new RevenueService(databases, session).Get(new RevenueFilter()));
        Try(() => new CatalogService(databases, session).List(CatalogKinds.Plans));
        Try(() => new ConfigurationService(databases, session).List());
        Try(() => new PeopleService(databases, session).List(new StaffFilter { Search = "" }));
        Try(() => new AuditLogService(databases, session).List(new AuditFilter { From = today.AddDays(-29), Search = "" }));
        var month = new DateOnly(today.Year, today.Month, 1);
        var report = Try(() => new ReportService(databases, session).Get(new ReportFilter { From = month.AddMonths(-5), To = today }));

        // The graph drawing (fonts, the drawing library) takes about 1.3 s the first time: draw one small graph now.
        Try(() => NTA.DOCUMENTS.ChartRenderer.Render(
            report?.Value?.Charts.FirstOrDefault(c => !c.IsEmpty) ?? new ReportChart
            {
                Kind = ReportChartKind.GroupedColumns,
                Labels = ["a", "b"],
                Series = [new ReportSeries("warm-up", [1, 2])]
            }, 160, 90));
    }

    private static T? Try<T>(Func<T> step)
    {
        try { return step(); }
        catch { return default; /* warm-up only */ }
    }
}
