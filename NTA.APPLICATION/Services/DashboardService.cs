using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// The landing page: status cards (check-ins today, pending leads, active athletes, open feedback,
/// trial classes this week, emails to review) and the latest check-ins. Each card appears only if the
/// plan shows its module. Admins also see two money cards (Revenue): collected this month and unpaid
/// balances. From the Standard plan, Managers and Admins see at-risk athletes, athletes ready to test,
/// low stock and the next event. A short "Needs attention" list counts what is waiting for someone:
/// complaints, email drafts, stock to reorder, check-in overrides.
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
        var overrideRequests = 0;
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
            var parts = new List<string>();
            if (deniedToday > 0) parts.Add($"{deniedToday} denied");
            if (byOverride > 0) parts.Add($"{byOverride} let in by override");
            if (requests > 0) parts.Add($"{requests} override request(s) waiting");
            checkIns = new DashboardCard(letIn,
                parts.Count > 0 ? string.Join(", ", parts)
                : todays.Count == 0 ? "No check-ins recorded yet today" : "No denied check-ins today",
                requests > 0 || deniedToday > 0);
            overrideRequests = requests;

            recent = db.AttendanceRecords.AsNoTracking().Include(r => r.Athlete)
                .OrderByDescending(r => r.CheckInDateTime).Take(12).ToList()
                .Select(r => new RecentCheckInItem
                {
                    CheckedInUtc = r.CheckInDateTime,
                    Athlete = r.Athlete?.FullName ?? "",
                    Time = AppClock.FormatDateTime(r.CheckInDateTime),
                    Status = CheckInRules.DisplayStatus(r.Status, r.OverrideStatus),
                    Reason = r.Status != AttendanceStatuses.Denied ? ""
                        : Labels.DenialReason(r.DenialReason) + OverrideSuffix(r.OverrideStatus)
                }).ToList();
        }

        DashboardCard? leads = null, trials = null;
        if (CanRead(Features.TrialBookings))
        {
            var booked = db.TrialSessions.AsNoTracking().Where(t => t.Status == TrialStatuses.Scheduled)
                .Select(t => t.ScheduledAt).ToList();
            var late = booked.Count(at => at < now);
            var coming = booked.Where(at => at >= now && at < now.AddDays(7)).OrderBy(at => at).ToList();
            trials = new DashboardCard(coming.Count,
                late > 0 ? $"{late} outcome(s) still to record"
                : coming.Count > 0 ? $"Next: {AppClock.FormatDateTime(coming[0])}" : "None booked for the next 7 days",
                late > 0);
        }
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
                expiring > 0 ? $"{expiring} expire within 7 days" : $"of {memberships.Count} athletes on record",
                expiring > 0);
        }

        DashboardCard? feedback = null;
        var openComplaints = 0;
        if (CanRead(Features.Feedback))
        {
            var open = db.FeedbackComplaints.AsNoTracking()
                .Where(f => f.Status == FeedbackStatuses.Pending || f.Status == FeedbackStatuses.UnderReview)
                .Select(f => f.Type).ToList();
            var complaints = open.Count(t => t == FeedbackTypes.Complaint);
            openComplaints = complaints;
            feedback = new DashboardCard(open.Count,
                complaints > 0 ? $"{complaints} complaint(s) for an Admin"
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
                refunded > 0 ? $"{AppClock.FormatMoney(refunded)} refunded · {AppClock.FormatMoney(todayTotal)} today"
                    : $"{AppClock.FormatMoney(todayTotal)} today · {AppClock.FormatMoney(lastMonth)} in {lastMonthStart:MMM}",
                false, AppClock.FormatMoney(thisMonth.Sum(p => p.AmountDue)));

            var open = db.Charges.AsNoTracking().Where(c => c.Status == ChargeStatuses.Unpaid)
                .Select(c => new { c.Amount, c.DueDate, c.Status }).ToList();
            var overdue = open.Where(c => ChargeRules.IsOverdue(c.Status, c.DueDate, today)).ToList();
            unpaid = new DashboardCard(open.Count,
                overdue.Count > 0 ? $"{AppClock.FormatMoney(overdue.Sum(c => c.Amount))} overdue · {overdue.Count} charge(s)"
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
        var lowStockCount = 0;
        if (CanReadAsManager(Features.Inventory))
        {
            var low = new InventoryService(Databases, Session).LowStockCount();
            lowStockCount = low;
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
                : new DashboardCard(next.Entries, $"{next.Name} · {next.Entries} athlete(s)", false, next.EventDate == today ? "Today" : next.EventDate.ToString("MMM d"));
        }

        DashboardCard? emails = null;
        if (CanRead(Features.Emails))
        {
            var drafts = db.EmailLogs.AsNoTracking().Where(e => e.Status == EmailStatuses.DraftPendingReview)
                .Select(e => e.CreatedAt).ToList();
            emails = new DashboardCard(drafts.Count,
                drafts.Count == 0 ? "Nothing waiting for review" : $"Oldest drafted {AppClock.FormatDate(AppClock.ToLocalDate(drafts.Min()))}",
                false);
        }

        // Needs attention: only what is waiting for someone, each line opening the module that deals with it.
        var needs = new List<AttentionItem>();
        if (openComplaints > 0)
            needs.Add(new AttentionItem("Complaints", openComplaints, openComplaints == 1 ? "complaint waiting for an Admin" : "complaints waiting for an Admin", Features.Feedback, true));
        if (emails is { Value: > 0 })
            needs.Add(new AttentionItem("Emails", emails.Value, emails.Value == 1 ? "email draft to review" : "email drafts to review", Features.Emails, false));
        if (lowStockCount > 0)
            needs.Add(new AttentionItem("Stock", lowStockCount, lowStockCount == 1 ? "stock item at its reorder level" : "stock items at their reorder level", Features.Inventory, false));
        if (overrideRequests > 0)
            needs.Add(new AttentionItem("Overrides", overrideRequests, overrideRequests == 1 ? "check-in override waiting" : "check-in overrides waiting",
                CanReadAsAdmin(Features.Operations) ? Features.Operations : Features.Attendance, false));

        return new DashboardSummary
        {
            TrialsThisWeek = trials,
            EmailsToReview = emails,
            Attention = needs,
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
