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
/// </summary>
internal static class Warmup
{
    public static void Run(CrmsDatabases databases, BranchLicense licence)
    {
        var session = new UserSession(Guid.Empty, "warm-up", UserRoles.DeskStaff,
            licence.BranchId, licence.BranchName, licence.IsMainBranch, licence.CompanyName, licence.ToSnapshot());
        Try(() => TenantLookups.Load(databases));
        Try(() => new AuthService(databases).AnyUsers());

        var leads = new LeadService(databases, session);
        Try(() => leads.List(new LeadFilter()));
        Try(() => leads.PipelineCounts());
        Try(() => new TrialService(databases, session).List(new TrialFilter { Status = TrialStatuses.Scheduled }));
        Try(() => new EmailQueueService(databases, session).List(new EmailFilter { Status = EmailStatuses.DraftPendingReview }));

        var athletes = new AthleteService(databases, session);
        Try(() => athletes.List(new AthleteFilter()));
        Try(() => athletes.AthleteOptions());
        Try(() => athletes.CountAll());
        Try(() => new AttendanceService(databases, session).List(new AttendanceFilter { From = AppClock.Today.AddDays(-6) }));

        var payments = new PaymentService(databases, session);
        Try(() => payments.List(new ChargeFilter()));
        Try(() => payments.CountAll());

        var feedback = new FeedbackService(databases, session);
        Try(() => feedback.List(new FeedbackFilter()));
        Try(() => feedback.SubjectStaffOptions());
    }

    private static void Try(Func<object> step)
    {
        try { step(); }
        catch { /* warm-up only */ }
    }
}
