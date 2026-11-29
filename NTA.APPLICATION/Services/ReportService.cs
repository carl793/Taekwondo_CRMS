using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Reports (Standard, Admin only: it contains money). Key figures for a period compared with the
/// period of equal length before it, six graphs and the age of unpaid balances. Read-only: every
/// figure is derived from the records, and the money equals the Revenue tab for the same dates.
/// </summary>
public sealed class ReportService : ServiceBase
{
    /// <summary>A renewal that starts within this many days after a period ended counts as renewing it.</summary>
    private const int RenewalWindowDays = 7;

    public ReportService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsAdmin(Features.Reports);

    public OperationResult<ReportData> Get(ReportFilter filter)
    {
        if (!CanView) return OperationResult<ReportData>.Fail("Reports are for Admins, from the Standard plan.");
        if (filter.From > filter.To) return OperationResult<ReportData>.Fail("The \"From\" date is after the \"To\" date.");
        if (filter.To.DayNumber - filter.From.DayNumber > 366 * 5) return OperationResult<ReportData>.Fail("Choose a period of at most 5 years.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var now = new Snapshot(db, lookups, filter.From, filter.To);
        var (previousFrom, previousTo) = filter.Previous;
        var before = new Snapshot(db, lookups, previousFrom, previousTo);

        // ---- as of today
        var athletes = db.Athletes.AsNoTracking().Select(a => new { a.MembershipStatus, a.MembershipExpiryDate }).ToList()
            .Select(a => (Status: MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today), a.MembershipExpiryDate)).ToList();
        var active = athletes.Count(a => a.Status == MembershipStatuses.Active);
        var expiring = athletes.Count(a => a.Status == MembershipStatuses.Active && a.MembershipExpiryDate <= today.AddDays(7));
        var open = db.Charges.AsNoTracking().Where(c => c.Status == ChargeStatuses.Unpaid).Select(c => new { c.Amount, c.DueDate }).ToList();
        var overdue = open.Where(c => c.DueDate < today).Sum(c => c.Amount);
        var liveFlags = db.RetentionFlags.AsNoTracking().Count(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken);
        var weeks = Math.Max(1m, (filter.To.DayNumber - filter.From.DayNumber + 1) / 7m);
        var previousWeeks = weeks;

        var kpis = new List<ReportKpi>
        {
            Money("Money", "Collected", now.Collected, before.Collected, "Payments received in the period, by the date received. Voided payments are not counted. Equals Revenue → Collected."),
            Money("Money", "Refunded", now.Refunded, before.Refunded, "Money given back in the period, by refund date."),
            Money("Money", "Net collected", now.Collected - now.Refunded, before.Collected - before.Refunded, "Collected minus refunded. Income only: the CRMS records no expenses."),
            new("Money", "Outstanding now", AppClock.FormatMoney(open.Sum(c => c.Amount)), null, $"{AppClock.FormatMoney(overdue)} overdue", "Every unpaid charge as of today, whatever the period.", open.Sum(c => c.Amount)),
            new("Members", "Active members today", active.ToString("#,##0"), null, $"{expiring} expire within 7 days", "Athletes with a membership that has not expired and is not suspended, as of today.", active),
            Count("Members", "New enrolments", now.Enrolments, before.Enrolments, "Athletes whose enrolment date is in the period."),
            Count("Members", "Renewals", now.Renewals, before.Renewals, "Paid membership charges, by payment date, other than each athlete's first."),
            Rate("Members", "Renewal rate", now.PeriodsRenewed, now.PeriodsEnded, before.PeriodsRenewed, before.PeriodsEnded,
                $"Paid membership periods that ended in the period and were followed by another one starting within {RenewalWindowDays} days."),
            Count("Training", "Let-ins", now.LetIns, before.LetIns, "Athlete-days let in (allowed, or by an approved override); once a day per athlete."),
            new("Training", "Let-ins per active member per week", Per(now.LetIns, active, weeks), Per(before.LetIns, active, previousWeeks), "", "Let-ins ÷ active members today ÷ weeks in the period.", active == 0 ? 0 : Math.Round(now.LetIns / (decimal)active / weeks, 2)),
            Rate("Leads", "Lead conversion", now.LeadsConverted, now.Leads, before.LeadsConverted, before.Leads, "Leads recorded in the period that became athletes."),
            Rate("Leads", "Trial show rate", now.TrialsAttended, now.TrialsAttended + now.TrialsNoShow, before.TrialsAttended, before.TrialsAttended + before.TrialsNoShow, "Attended ÷ (attended + no-show), for trials scheduled in the period."),
            new("Retention", "At risk now", liveFlags.ToString("#,##0"), null, $"{now.FlagsOpened} flagged in the period", "Athletes with an open at-risk flag as of today.", liveFlags),
            Rate("Retention", "Recovered", now.FlagsRecovered, now.FlagsOpened, before.FlagsRecovered, before.FlagsOpened, "Flags opened in the period that closed because the athlete came back, renewed or settled."),
            Rate("Development", "Promotion pass rate", now.TestsPassed, now.TestsPassed + now.TestsFailed, before.TestsPassed, before.TestsPassed + before.TestsFailed, "Passed ÷ (passed + failed) in tests held in the period. Absent athletes are not counted."),
            Count("Development", "Tournament entries submitted", now.TournamentEntries, before.TournamentEntries, "Athletes on submitted rosters of events held in the period.")
        };

        var buckets = new (string Name, Func<int, bool> In)[]
        {
            ("Not due yet", late => late <= 0), ("1 to 7 days late", late => late is >= 1 and <= 7), ("8 to 30 days late", late => late is >= 8 and <= 30), ("31 days late or more", late => late >= 31)
        };
        var aging = buckets.Select(b =>
        {
            var rows = open.Where(c => b.In(c.DueDate is { } due ? today.DayNumber - due.DayNumber : 0)).ToList();
            return new AgingRow(b.Name, rows.Count, rows.Sum(c => c.Amount));
        }).ToList();

        return OperationResult<ReportData>.Ok(new ReportData
        {
            Club = Session.CompanyName,
            Branch = Session.BranchName,
            From = filter.From,
            To = filter.To,
            Period = $"{AppClock.FormatDate(filter.From)} – {AppClock.FormatDate(filter.To)}",
            ComparedWith = $"{AppClock.FormatDate(previousFrom)} – {AppClock.FormatDate(previousTo)}",
            PreparedBy = Session.FullName,
            PreparedOn = AppClock.FormatDateTime(AppClock.UtcNow),
            Kpis = kpis,
            Aging = aging,
            Collected = now.Collected,
            Refunded = now.Refunded,
            FileName = EventFees.SafeFileName($"{Session.CompanyName}-Report-{filter.From:yyyyMMdd}-{filter.To:yyyyMMdd}"),
            Charts =
            [
                RevenueChart(now, filter),
                AttendanceChart(now, filter),
                new ReportChart
                {
                    Title = "Membership status", Subtitle = "As of today", Kind = ReportChartKind.HorizontalBars, LabelHeader = "Status",
                    Labels = ["Active", "Expires within 7 days", "Expired", "Suspended"],
                    Series = [new("Athletes", [active - expiring, expiring, athletes.Count(a => a.Status == MembershipStatuses.Expired), athletes.Count(a => a.Status == MembershipStatuses.Suspended)])],
                    EmptyText = "No athletes on record."
                },
                new ReportChart
                {
                    Title = "From lead to athlete", Subtitle = "Leads recorded in the period", Kind = ReportChartKind.HorizontalBars, LabelHeader = "Stage",
                    Labels = ["Leads", "Trial booked", "Trial attended", "Converted"],
                    Series = [new("Leads", [now.Leads, now.LeadsBooked, now.LeadsAttended, now.LeadsConverted])],
                    EmptyText = "No leads were recorded in this period."
                },
                RetentionChart(now, filter),
                new ReportChart
                {
                    Title = "Promotion results", Subtitle = "Tests held in the period" + (now.Tests.Count > 8 ? " (latest 8)" : ""), Kind = ReportChartKind.GroupedColumns, LabelHeader = "Test",
                    Labels = now.Tests.TakeLast(8).Select(t => $"{Short(t.Name)}\n{t.Date:MMM d}").ToArray(),
                    Series = [new("Passed", now.Tests.TakeLast(8).Select(t => (double)t.Passed).ToArray()), new("Failed", now.Tests.TakeLast(8).Select(t => (double)t.Failed).ToArray())],
                    EmptyText = "No promotion test was completed in this period."
                }
            ]
        });
    }

    // ------------------------------------------------------------------ graphs

    private static ReportChart RevenueChart(Snapshot s, ReportFilter filter)
    {
        var months = Months(filter);
        return new ReportChart
        {
            Title = "Revenue per month", Subtitle = "Collected, by what it was for", Kind = ReportChartKind.StackedColumns, IsMoney = true, LabelHeader = "Month",
            Labels = months.Select(m => m.ToString(months.Count > 1 && months[0].Year != months[^1].Year ? "MMM yy" : "MMM")).ToArray(),
            Series = ChargeTypes.All.Where(t => s.Payments.Any(p => p.Type == t))
                .Select(t => new ReportSeries(Labels.ChargeType(t), months.Select(m => (double)s.Payments.Where(p => p.Type == t && p.Date.Year == m.Year && p.Date.Month == m.Month).Sum(p => p.Amount)).ToArray()))
                .ToList(),
            EmptyText = "No payments were received in this period."
        };
    }

    /// <summary>Per day for up to a month, else per week (weeks start on Monday).</summary>
    private static ReportChart AttendanceChart(Snapshot s, ReportFilter filter)
    {
        var days = filter.To.DayNumber - filter.From.DayNumber + 1;
        var perDay = days <= 31;
        List<DateOnly> starts;
        if (perDay) starts = Enumerable.Range(0, days).Select(filter.From.AddDays).ToList();
        else
        {
            starts = [];
            for (var d = Monday(filter.From); d <= filter.To; d = d.AddDays(7)) starts.Add(d);
        }
        return new ReportChart
        {
            Title = "Attendance", Subtitle = perDay ? "Athletes let in per day" : "Athletes let in per week (week starting)", Kind = ReportChartKind.Line, LabelHeader = perDay ? "Day" : "Week starting",
            Labels = starts.Select(d => d.ToString("MMM d")).ToArray(),
            Series = [new("Let-ins", starts.Select(d => (double)s.LetInDays.Count(x => perDay ? x == d : Monday(x) == d)).ToArray())],
            EmptyText = "No check-ins were recorded in this period."
        };
    }

    private static ReportChart RetentionChart(Snapshot s, ReportFilter filter)
    {
        var months = Months(filter);
        return new ReportChart
        {
            Title = "At-risk athletes", Subtitle = "Flagged and recovered per month", Kind = ReportChartKind.GroupedColumns, LabelHeader = "Month",
            Labels = months.Select(m => m.ToString(months.Count > 1 && months[0].Year != months[^1].Year ? "MMM yy" : "MMM")).ToArray(),
            Series =
            [
                new("Flagged", months.Select(m => (double)s.FlagDates.Count(d => d.Year == m.Year && d.Month == m.Month)).ToArray()),
                new("Recovered", months.Select(m => (double)s.RecoveryDates.Count(d => d.Year == m.Year && d.Month == m.Month)).ToArray())
            ],
            EmptyText = "Nobody was flagged in this period."
        };
    }

    private static List<DateOnly> Months(ReportFilter filter)
    {
        var months = new List<DateOnly>();
        for (var m = new DateOnly(filter.From.Year, filter.From.Month, 1); m <= filter.To; m = m.AddMonths(1)) months.Add(m);
        return months;
    }

    private static DateOnly Monday(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    private static string Short(string text) => text.Length <= 18 ? text : text[..17] + "…";

    // ------------------------------------------------------------------ key figures

    private static ReportKpi Money(string group, string name, decimal now, decimal before, string definition) =>
        new(group, name, AppClock.FormatMoney(now), AppClock.FormatMoney(before), Change(now, before), definition, now);

    private static ReportKpi Count(string group, string name, int now, int before, string definition) =>
        new(group, name, now.ToString("#,##0"), before.ToString("#,##0"), Change(now, before), definition, now);

    private static ReportKpi Rate(string group, string name, int part, int whole, int previousPart, int previousWhole, string definition) =>
        new(group, name, Percent(part, whole), Percent(previousPart, previousWhole), whole == 0 ? "nothing to measure" : $"{part} of {whole}", definition,
            whole == 0 ? 0 : Math.Round(part / (decimal)whole, 4));

    private static string Percent(int part, int whole) => whole == 0 ? "—" : (part / (decimal)whole).ToString("0%");

    private static string Per(int letIns, int members, decimal weeks) => members == 0 ? "—" : (letIns / (decimal)members / weeks).ToString("0.0");

    private static string Change(decimal now, decimal before) =>
        before == 0 ? now == 0 ? "no change" : "none before" : now == before ? "no change" : $"{(now > before ? "+" : "−")}{Math.Abs(now - before) / before:0%} vs before";

    // ------------------------------------------------------------------ one period's records

    private sealed record PaidRow(string Type, DateOnly Date, decimal Amount);
    private sealed record TestRow(string Name, DateOnly Date, int Passed, int Failed);

    /// <summary>Everything the key figures of one period need.</summary>
    private sealed class Snapshot
    {
        public Snapshot(BranchDbContext db, TenantLookups lookups, DateOnly from, DateOnly to)
        {
            var (start, end) = (AppClock.StartOfDayUtc(from), AppClock.StartOfDayUtc(to.AddDays(1)));
            var today = AppClock.Today;

            // Money: exactly the Revenue tab's rules (live payments by received date, refunds by refund date).
            Payments = db.Payments.AsNoTracking().Where(p => !p.IsVoided && p.PaymentDate >= from && p.PaymentDate <= to)
                .Select(p => new { p.Charge!.ChargeType, p.PaymentDate, p.AmountDue }).ToList()
                .Select(p => new PaidRow(p.ChargeType, p.PaymentDate, p.AmountDue)).ToList();
            Collected = Payments.Sum(p => p.Amount);
            Refunded = db.Refunds.AsNoTracking().Where(r => r.RefundDate >= from && r.RefundDate <= to).Sum(r => (decimal?)r.Amount) ?? 0m;

            Enrolments = db.Athletes.AsNoTracking().Count(a => a.EnrollmentDate >= from && a.EnrollmentDate <= to);

            var memberships = db.Charges.AsNoTracking().Where(c => c.ChargeType == ChargeTypes.Membership && c.Status != ChargeStatuses.Void && c.DueDate != null)
                .Select(c => new
                {
                    c.ChargeId, c.AthleteId, Start = c.DueDate!.Value, c.MembershipPlanId, c.CancelledOn, c.CreatedAt, c.Status,
                    PaidOn = c.Payments.Where(p => !p.IsVoided).Select(p => (DateOnly?)p.PaymentDate).FirstOrDefault()
                }).ToList()
                .Where(c => c.CancelledOn is not { } cancelled || cancelled > c.Start)   // cancelled before it began: never a period
                .GroupBy(c => c.AthleteId)
                .Select(g => g.OrderBy(c => c.Start).ThenBy(c => c.CreatedAt).ToList()).ToList();
            foreach (var periods in memberships)
            {
                Renewals += periods.Skip(1).Count(c => c.PaidOn is { } paid && paid >= from && paid <= to);
                foreach (var c in periods.Where(c => c.PaidOn is not null))
                {
                    if (c.CancelledOn is null && lookups.Plan(c.MembershipPlanId) is null) continue;   // length not recorded
                    var ended = c.CancelledOn ?? c.Start.AddMonths(lookups.Plan(c.MembershipPlanId)!.DurationMonths);
                    if (ended < from || ended > to || ended > today) continue;
                    PeriodsEnded++;
                    if (periods.Any(n => n.ChargeId != c.ChargeId && n.Start > c.Start && n.Start <= ended.AddDays(RenewalWindowDays))) PeriodsRenewed++;
                }
            }

            LetInDays = db.AttendanceRecords.AsNoTracking()
                .Where(r => r.CheckInDateTime >= start && r.CheckInDateTime < end && (r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved))
                .Select(r => new { r.AthleteId, r.CheckInDateTime }).ToList()
                .Select(r => (r.AthleteId, Day: AppClock.ToLocalDate(r.CheckInDateTime))).Distinct().Select(x => x.Day).ToList();

            var leads = db.Leads.AsNoTracking().Where(l => l.CreatedAt >= start && l.CreatedAt < end)
                .Select(l => new { l.Status, Booked = l.TrialSessions.Any(), Attended = l.TrialSessions.Any(t => t.Status == TrialStatuses.Attended) }).ToList();
            Leads = leads.Count;
            LeadsBooked = leads.Count(l => l.Booked);
            LeadsAttended = leads.Count(l => l.Attended);
            LeadsConverted = leads.Count(l => l.Status == LeadStatuses.Converted);
            var trials = db.TrialSessions.AsNoTracking().Where(t => t.ScheduledAt >= start && t.ScheduledAt < end).Select(t => t.Status).ToList();
            TrialsAttended = trials.Count(t => t == TrialStatuses.Attended);
            TrialsNoShow = trials.Count(t => t == TrialStatuses.NoShow);

            var flags = db.RetentionFlags.AsNoTracking().Select(f => new { f.OpenedOn, f.Status, f.Outcome, f.ResolvedAt }).ToList();
            bool Recovered(string status, string? outcome) => status == RetentionFlagStatuses.Resolved && RetentionOutcomes.Recoveries.Contains(outcome);
            FlagDates = flags.Where(f => f.OpenedOn >= from && f.OpenedOn <= to).Select(f => f.OpenedOn).ToList();
            FlagsRecovered = flags.Count(f => f.OpenedOn >= from && f.OpenedOn <= to && Recovered(f.Status, f.Outcome));
            RecoveryDates = flags.Where(f => Recovered(f.Status, f.Outcome) && f.ResolvedAt is not null).Select(f => AppClock.ToLocalDate(f.ResolvedAt!.Value))
                .Where(d => d >= from && d <= to).ToList();

            Tests = db.PromotionTestEvents.AsNoTracking().Where(e => e.Status == PromotionTestStatuses.Completed && e.EventDate >= from && e.EventDate <= to)
                .OrderBy(e => e.EventDate)
                .Select(e => new { e.Name, e.EventDate, Passed = e.Participants.Count(p => p.Result == PromotionResults.Passed), Failed = e.Participants.Count(p => p.Result == PromotionResults.Failed) })
                .ToList().Select(t => new TestRow(t.Name, t.EventDate, t.Passed, t.Failed)).ToList();
            TournamentEntries = db.TournamentRosters.AsNoTracking().Count(r => r.Status == RosterStatuses.Listed && r.Tournament!.Status == TournamentStatuses.Submitted
                                                                               && r.Tournament.EventDate >= from && r.Tournament.EventDate <= to);
        }

        public List<PaidRow> Payments { get; }
        public decimal Collected { get; }
        public decimal Refunded { get; }
        public int Enrolments { get; }
        public int Renewals { get; }
        public int PeriodsEnded { get; }
        public int PeriodsRenewed { get; }
        public List<DateOnly> LetInDays { get; }
        public int LetIns => LetInDays.Count;
        public int Leads { get; }
        public int LeadsBooked { get; }
        public int LeadsAttended { get; }
        public int LeadsConverted { get; }
        public int TrialsAttended { get; }
        public int TrialsNoShow { get; }
        public List<DateOnly> FlagDates { get; }
        public int FlagsOpened => FlagDates.Count;
        public int FlagsRecovered { get; }
        public List<DateOnly> RecoveryDates { get; }
        public List<TestRow> Tests { get; }
        public int TestsPassed => Tests.Sum(t => t.Passed);
        public int TestsFailed => Tests.Sum(t => t.Failed);
        public int TournamentEntries { get; }
    }
}
