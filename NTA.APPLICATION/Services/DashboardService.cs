using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// The landing page: four status cards (check-ins today, pending leads, active athletes, open
/// feedback) and the latest check-ins. Each card appears only if the plan shows its module.
/// Admins also see two money cards (Revenue): collected this month and unpaid balances. From the
/// Standard plan, Managers and Admins see at-risk athletes, athletes ready to test, low stock and
/// the next event.
/// </summary>
public sealed class DashboardService : ServiceBase
{
    public DashboardService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public DashboardSummary Get()
    {
        if (!CanRead(Features.Dashboard)) return new DashboardSummary();
        var today = AppClock.Today;
        var dayStart = AppClock.StartOfDayUtc(today);
        var dayEnd = AppClock.StartOfDayUtc(today.AddDays(1));
        var now = AppClock.UtcNow;
        using var db = Databases.Branch();

        DashboardCard? checkIns = null;
        var recent = new List<RecentCheckInItem>();
        if (CanRead(Features.Attendance))
        {
            var todays = db.AttendanceRecords.AsNoTracking()
                .Where(r => r.CheckInDateTime >= dayStart && r.CheckInDateTime < dayEnd)
                .Select(r => new { r.AthleteId, r.Status, r.OverrideStatus })
                .ToList();
            // Let in = allowed by the system, or an Admin-approved override. A denied entry never counts.
            // Counted per athlete (once a day), so the card means "athletes let in today".
            var letIn = todays.Where(r => r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved)
                .Select(r => r.AthleteId).Distinct().Count();
            var byOverride = todays.Count(r => r.OverrideStatus == OverrideStatuses.Approved);
            var deniedToday = todays.Count(r => r.Status == AttendanceStatuses.Denied && r.OverrideStatus != OverrideStatuses.Approved);
            var requests = db.AttendanceRecords.AsNoTracking().Count(r => r.OverrideStatus == OverrideStatuses.Requested);
            checkIns = new DashboardCard(letIn,
                requests > 0 ? $"{requests} override request(s) waiting for an Admin"
                : deniedToday > 0 ? $"{deniedToday} denied today" + (byOverride > 0 ? $", {byOverride} let in by override" : "")
                : todays.Count == 0 ? "No check-ins recorded yet today" : "No denied check-ins today",
                requests > 0 || deniedToday > 0);

            recent = db.AttendanceRecords.AsNoTracking().Include(r => r.Athlete)
                .OrderByDescending(r => r.CheckInDateTime).Take(12).ToList()
                .Select(r => new RecentCheckInItem
                {
                    Athlete = r.Athlete?.FullName ?? "",
                    Time = AppClock.FormatDateTime(r.CheckInDateTime),
                    Status = CheckInRules.DisplayStatus(r.Status, r.OverrideStatus),
                    Reason = r.Status != AttendanceStatuses.Denied ? ""
                        : Labels.DenialReason(r.DenialReason) + OverrideSuffix(r.OverrideStatus)
                }).ToList();
        }

        DashboardCard? leads = null;
        if (CanRead(Features.Leads))
        {
            var pending = db.Leads.AsNoTracking().Count(l =>
                l.Status == LeadStatuses.New || l.Status == LeadStatuses.Contacted || l.Status == LeadStatuses.FollowUp);
            var note = $"{pending} lead(s) in the pipeline";
            var attention = false;
            if (CanRead(Features.TrialBookings))
            {
                var scheduled = db.TrialSessions.AsNoTracking().Where(t => t.Status == TrialStatuses.Scheduled)
                    .Select(t => t.ScheduledAt).ToList();
                var overdue = scheduled.Count(at => at < now);
                var upcoming = scheduled.Count(at => at >= now && at < now.AddDays(7));
                attention = overdue > 0;
                note = overdue > 0 ? $"{overdue} trial outcome(s) still to record" : $"{upcoming} trial class(es) in the next 7 days";
            }
            leads = new DashboardCard(pending, note, attention);
        }

        DashboardCard? athletes = null;
        if (CanRead(Features.Registration))
        {
            var memberships = db.Athletes.AsNoTracking()
                .Select(a => new { a.MembershipStatus, a.MembershipExpiryDate }).ToList();
            var active = memberships.Where(m =>
                MembershipRules.EffectiveStatus(m.MembershipStatus, m.MembershipExpiryDate, today) == MembershipStatuses.Active).ToList();
            var expiring = active.Count(m => m.MembershipExpiryDate is { } end && end <= today.AddDays(7));
            athletes = new DashboardCard(active.Count,
                expiring > 0 ? $"{expiring} membership(s) expire within 7 days" : $"of {memberships.Count} athletes on record",
                expiring > 0);
        }

        DashboardCard? feedback = null;
        if (CanRead(Features.Feedback))
        {
            var open = db.FeedbackComplaints.AsNoTracking()
                .Where(f => f.Status == FeedbackStatuses.Pending || f.Status == FeedbackStatuses.UnderReview)
                .Select(f => f.Type).ToList();
            var complaints = open.Count(t => t == FeedbackTypes.Complaint);
            feedback = new DashboardCard(open.Count,
                complaints > 0 ? $"{complaints} complaint(s) need an Admin's attention"
                : open.Count > 0 ? "Suggestions and compliments to close" : "Nothing waiting",
                complaints > 0);
        }

        // Money cards: Admin only, like the Revenue tab they open. Same rules as RevenueService:
        // collected = live payments by received-at date; unpaid = every open charge as of today.
        DashboardCard? collected = null, unpaid = null;
        if (CanReadAsAdmin(Features.Revenue))
        {
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var lastMonthStart = monthStart.AddMonths(-1);
            var received = db.Payments.AsNoTracking()
                .Where(p => !p.IsVoided && p.PaymentDate >= lastMonthStart && p.PaymentDate <= today)
                .Select(p => new { p.PaymentDate, p.AmountDue }).ToList();
            var thisMonth = received.Where(p => p.PaymentDate >= monthStart).ToList();
            var todayTotal = thisMonth.Where(p => p.PaymentDate == today).Sum(p => p.AmountDue);
            var lastMonth = received.Where(p => p.PaymentDate < monthStart).Sum(p => p.AmountDue);
            var refunded = db.Refunds.AsNoTracking().Where(r => r.RefundDate >= monthStart && r.RefundDate <= today).Sum(r => (decimal?)r.Amount) ?? 0m;
            collected = new DashboardCard(thisMonth.Count,
                refunded > 0 ? $"{AppClock.FormatMoney(refunded)} refunded this month · {AppClock.FormatMoney(todayTotal)} today"
                    : $"{AppClock.FormatMoney(todayTotal)} today · {AppClock.FormatMoney(lastMonth)} in {lastMonthStart:MMMM}",
                false, AppClock.FormatMoney(thisMonth.Sum(p => p.AmountDue)));

            var open = db.Charges.AsNoTracking().Where(c => c.Status == ChargeStatuses.Unpaid)
                .Select(c => new { c.Amount, c.DueDate, c.Status }).ToList();
            var overdue = open.Where(c => ChargeRules.IsOverdue(c.Status, c.DueDate, today)).ToList();
            unpaid = new DashboardCard(open.Count,
                overdue.Count > 0 ? $"{overdue.Count} overdue charge(s): {AppClock.FormatMoney(overdue.Sum(c => c.Amount))}"
                : open.Count > 0 ? $"{open.Count} open charge(s), none overdue" : "Nothing owed",
                overdue.Count > 0, AppClock.FormatMoney(open.Sum(c => c.Amount)));
        }

        // Manager cards: each needs its own Standard feature.
        DashboardCard? atRisk = null, eligible = null, lowStock = null, nextEvent = null;
        var nextEventFeature = "";
        if (CanReadAsManager(Features.RetentionActions))
        {
            var live = db.RetentionFlags.AsNoTracking().Where(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken)
                .Select(f => f.Status).ToList();
            var waiting = live.Count(s => s == RetentionFlagStatuses.Open);
            atRisk = new DashboardCard(live.Count,
                live.Count == 0 ? "Nobody is flagged" : waiting > 0 ? $"{waiting} with no action yet" : "All being handled", waiting > 0);
        }
        if (CanReadAsManager(Features.PromotionTests))
        {
            var ready = PromotionStanding.Load(db, LoadLookups()).Count(s => s.IsEligible);
            eligible = new DashboardCard(ready, ready == 0 ? "No one has enough sessions yet" : "enough sessions, not in a test yet", false);
        }
        if (CanReadAsManager(Features.Inventory))
        {
            var low = new InventoryService(Databases, Session).LowStockCount();
            lowStock = new DashboardCard(low, low == 0 ? "Everything above its reorder level" : "at or below the reorder level", low > 0);
        }
        if (CanReadAsManager(Features.PromotionTests) || CanReadAsManager(Features.TournamentRosters))
        {
            var tests = CanReadAsManager(Features.PromotionTests)
                ? db.PromotionTestEvents.AsNoTracking().Where(e => e.Status == PromotionTestStatuses.Open && e.EventDate >= today)
                    .Select(e => new { e.Name, e.EventDate, Entries = e.Participants.Count(p => p.Result == PromotionResults.Pending), Feature = Features.PromotionTests }).ToList() : [];
            var tournaments = CanReadAsManager(Features.TournamentRosters)
                ? db.TournamentEvents.AsNoTracking().Where(e => e.Status != TournamentStatuses.Cancelled && e.EventDate >= today)
                    .Select(e => new { e.Name, e.EventDate, Entries = e.Roster.Count(r => r.Status == RosterStatuses.Listed), Feature = Features.TournamentRosters }).ToList() : [];
            var next = tests.Concat(tournaments).OrderBy(e => e.EventDate).FirstOrDefault();
            nextEventFeature = next?.Feature ?? (CanReadAsManager(Features.PromotionTests) ? Features.PromotionTests : Features.TournamentRosters);
            nextEvent = next is null
                ? new DashboardCard(0, "No event planned", false, "—")
                : new DashboardCard(next.Entries, $"{next.Name}: {next.Entries} athlete(s)", false, next.EventDate == today ? "Today" : next.EventDate.ToString("MMM d"));
        }

        return new DashboardSummary
        {
            AtRisk = atRisk,
            PromotionEligible = eligible,
            LowStock = lowStock,
            NextEvent = nextEvent,
            NextEventFeature = nextEventFeature,
            CheckInsToday = checkIns,
            PendingLeads = leads,
            ActiveAthletes = athletes,
            OpenFeedback = feedback,
            CollectedThisMonth = collected,
            UnpaidBalances = unpaid,
            RecentCheckIns = recent
        };
    }

    internal static string OverrideSuffix(string? overrideStatus) => overrideStatus switch
    {
        OverrideStatuses.Requested => " · override requested",
        OverrideStatuses.Approved => " · let in by Admin override",
        OverrideStatuses.Rejected => " · override rejected",
        _ => ""
    };
}
