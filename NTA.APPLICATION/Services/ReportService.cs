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
public sealed partial class ReportService : ServiceBase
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
        var scope = ConsolidationScope(filter.Branches);
        using var db = Databases.Branch(scope);
        var now = new Snapshot(db, lookups, filter.From, filter.To);
        var (previousFrom, previousTo) = filter.Previous;
        var before = new Snapshot(db, lookups, previousFrom, previousTo);

        // ---- as of today
        var athletes = Members(db, today);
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
        var findings = Findings(db, lookups, filter, now, before, active, liveFlags, open.Select(c => (c.Amount, c.DueDate)).ToList(), today, thisBranch: scope is null);

        return OperationResult<ReportData>.Ok(new ReportData
        {
            Club = Session.CompanyName,
            Branch = scope is null ? Session.BranchName : "branches " + ScopeText(scope),
            Scope = ScopeText(scope),
            From = filter.From,
            To = filter.To,
            Period = $"{AppClock.FormatDate(filter.From)} – {AppClock.FormatDate(filter.To)}",
            ComparedWith = $"{AppClock.FormatDate(previousFrom)} – {AppClock.FormatDate(previousTo)}",
            PreparedBy = Session.FullName,
            PreparedOn = AppClock.FormatDateTime(AppClock.UtcNow),
            Kpis = kpis,
            Aging = aging,
            Findings = findings,
            ThisBranchOnly = scope is null,
            Collected = now.Collected,
            Refunded = now.Refunded,
            FileName = EventFees.SafeFileName($"{Session.CompanyName}-Report-{filter.From:yyyyMMdd}-{filter.To:yyyyMMdd}"),
            Charts =
            [
                RevenueChart(now, filter),
                AttendanceChart(now, filter),
                MembershipChart(athletes, today),
                LeadChart(now),
                RetentionChart(now, filter),
                PromotionChart(now.Tests)
            ]
        });
    }

    /// <summary>
    /// One graph of the Reports screen narrowed by its own filter (version 3): a charge type, a grouping,
    /// a plan, a lead source, an at-risk reason or a belt. With no filter it is the report's own graph,
    /// except Revenue, which the screen shows as one total per month. The exports never use these.
    /// </summary>
    public OperationResult<ReportChart> Graph(string graph, ReportFilter filter, string? option)
    {
        if (!CanView) return OperationResult<ReportChart>.Fail("Reports are for Admins, from the Standard plan.");
        if (filter.From > filter.To) return OperationResult<ReportChart>.Fail("The \"From\" date is after the \"To\" date.");
        if (filter.To.DayNumber - filter.From.DayNumber > 366 * 5) return OperationResult<ReportChart>.Fail("Choose a period of at most 5 years.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch(ConsolidationScope(filter.Branches));
        Guid? Id() => Guid.TryParse(option, out var id) ? id : null;
        ReportChart? chart = graph switch
        {
            ReportGraphs.Revenue => RevenueTotalChart(new Snapshot(db, lookups, filter.From, filter.To), filter, option),
            ReportGraphs.Attendance => AttendanceChart(new Snapshot(db, lookups, filter.From, filter.To), filter, AgeGroup(db, Id()), Id() is { } age ? lookups.AgeCategoryName(age) : null),
            ReportGraphs.Membership => MembershipChart(Members(db, today, Id()), today, Id() is { } plan ? lookups.PlanName(plan) : null),
            ReportGraphs.Leads => LeadChart(new Snapshot(db, lookups, filter.From, filter.To), option),
            ReportGraphs.Retention => RetentionChart(new Snapshot(db, lookups, filter.From, filter.To), filter, option),
            ReportGraphs.Promotion => PromotionChart(Tests(db, filter.From, filter.To, Id()), Id() is { } belt ? lookups.BeltRankName(belt) : null),
            _ => null
        };
        return chart is null ? OperationResult<ReportChart>.Fail("Unknown graph.") : OperationResult<ReportChart>.Ok(chart);
    }

    /// <summary>Every athlete's membership as of today (optionally those on one plan).</summary>
    private static List<(string Status, DateOnly? MembershipExpiryDate)> Members(BranchDbContext db, DateOnly today, Guid? planId = null) =>
        db.Athletes.AsNoTracking().Where(a => planId == null || a.MembershipPlanId == planId)
            .Select(a => new { a.MembershipStatus, a.MembershipExpiryDate }).ToList()
            .Select(a => (Status: MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today), a.MembershipExpiryDate)).ToList();

    /// <summary>Completed promotion tests in the period, oldest first, counting only athletes tested for <paramref name="beltId"/> when given.</summary>
    private static List<TestRow> Tests(BranchDbContext db, DateOnly from, DateOnly to, Guid? beltId = null) =>
        db.PromotionTestEvents.AsNoTracking().Where(e => e.Status == PromotionTestStatuses.Completed && e.EventDate >= from && e.EventDate <= to)
            .OrderBy(e => e.EventDate)
            .Select(e => new
            {
                e.Name, e.EventDate,
                Passed = e.Participants.Count(p => p.Result == PromotionResults.Passed && (beltId == null || p.TargetBeltRankId == beltId)),
                Failed = e.Participants.Count(p => p.Result == PromotionResults.Failed && (beltId == null || p.TargetBeltRankId == beltId))
            })
            .ToList().Select(t => new TestRow(t.Name, t.EventDate, t.Passed, t.Failed)).ToList();

    // ------------------------------------------------------------------ graphs

    /// <summary>The screen's revenue graph: one total per month, or one charge type's.</summary>
    private static ReportChart RevenueTotalChart(Snapshot s, ReportFilter filter, string? chargeType)
    {
        var months = Months(filter);
        var paid = s.Payments.Where(p => chargeType is null || p.Type == chargeType).ToList();
        return new ReportChart
        {
            Title = "Revenue per month", Subtitle = chargeType is null ? "Collected" : $"Collected for {Labels.ChargeType(chargeType)}",
            Kind = ReportChartKind.GroupedColumns, IsMoney = true, LabelHeader = "Month",
            Labels = months.Select(m => m.ToString(months.Count > 1 && months[0].Year != months[^1].Year ? "MMM yy" : "MMM")).ToArray(),
            Series = [new("Collected", months.Select(m => (double)paid.Where(p => p.Date.Year == m.Year && p.Date.Month == m.Month).Sum(p => p.Amount)).ToArray())],
            EmptyText = chargeType is null ? "No payments were received in this period." : $"No {Labels.ChargeType(chargeType).ToLowerInvariant()} payments were received in this period."
        };
    }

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

    /// <summary>Day names of the attendance heat map's rows, Monday first.</summary>
    public static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    /// <summary>
    /// Attendance as a calendar heat map (Angga, 2026-12-02: the six graphs should not all be bars and lines): one
    /// column per week (Monday first), one row per weekday, each cell the athletes let in that day. It shows the
    /// trend over the period and which weekdays are busy. A day outside the period is NaN (no cell, empty in the
    /// table). Only athletes of one age category when <paramref name="athletes"/> is given.
    /// </summary>
    private static ReportChart AttendanceChart(Snapshot s, ReportFilter filter, HashSet<Guid>? athletes = null, string? ageCategory = null)
    {
        var counts = s.LetInRows.Where(r => athletes is null || athletes.Contains(r.AthleteId)).GroupBy(r => r.Day).ToDictionary(g => g.Key, g => g.Count());
        var weeks = new List<DateOnly>();
        for (var d = Monday(filter.From); d <= filter.To; d = d.AddDays(7)) weeks.Add(d);
        var spansYears = weeks.Count > 0 && weeks[0].Year != weeks[^1].Year;
        return new ReportChart
        {
            Title = "Attendance",
            Subtitle = ageCategory is null ? "Athletes let in, by weekday and week" : $"{ageCategory} let in, by weekday and week",
            Kind = ReportChartKind.Heatmap, LabelHeader = "Week starting",
            Labels = weeks.Select(w => w.ToString(spansYears ? "MMM d yy" : "MMM d")).ToArray(),
            Series = Weekdays.Select((name, i) => new ReportSeries(name, weeks.Select(w =>
            {
                var day = w.AddDays(i);
                return day < filter.From || day > filter.To ? double.NaN : counts.GetValueOrDefault(day);
            }).ToArray())).ToList(),
            EmptyText = ageCategory is null ? "No check-ins were recorded in this period." : $"No {ageCategory.ToLowerInvariant()} were let in during this period."
        };
    }

    /// <summary>The athletes of one age category (the attendance graph's own filter), or null for everyone.</summary>
    private static HashSet<Guid>? AgeGroup(BranchDbContext db, Guid? ageCategoryId) =>
        ageCategoryId is { } id ? db.Athletes.AsNoTracking().Where(a => a.AgeCategoryId == id).Select(a => a.AthleteId).ToHashSet() : null;

    private static ReportChart MembershipChart(List<(string Status, DateOnly? MembershipExpiryDate)> athletes, DateOnly today, string? plan = null)
    {
        var active = athletes.Count(a => a.Status == MembershipStatuses.Active);
        var expiring = athletes.Count(a => a.Status == MembershipStatuses.Active && a.MembershipExpiryDate <= today.AddDays(7));
        return new ReportChart
        {
            Title = "Membership status", Subtitle = plan is null ? "As of today" : $"As of today, {plan} plan", Kind = ReportChartKind.Donut, LabelHeader = "Status",
            Labels = ["Active", "Expires within 7 days", "Expired", "Suspended"],
            Series = [new("Athletes", [active - expiring, expiring, athletes.Count(a => a.Status == MembershipStatuses.Expired), athletes.Count(a => a.Status == MembershipStatuses.Suspended)])],
            EmptyText = plan is null ? "No athletes on record." : $"No athlete is on the {plan} plan."
        };
    }

    /// <summary>Leads recorded in the period, step by step (only those from <paramref name="source"/> when given).</summary>
    private static ReportChart LeadChart(Snapshot s, string? source = null)
    {
        var leads = s.LeadRows.Where(l => source is null || l.Source == source).ToList();
        return new ReportChart
        {
            Title = "From lead to athlete", Subtitle = source is null ? "Leads recorded in the period" : $"Leads from {Labels.LeadSource(source)} recorded in the period",
            Kind = ReportChartKind.Funnel, LabelHeader = "Stage",
            Labels = ["Leads", "Trial booked", "Trial attended", "Converted"],
            Series = [new("Leads", [leads.Count, leads.Count(l => l.Booked), leads.Count(l => l.Attended), leads.Count(l => l.Converted)])],
            EmptyText = source is null ? "No leads were recorded in this period." : $"No leads from {Labels.LeadSource(source)} were recorded in this period."
        };
    }

    private static ReportChart PromotionChart(List<TestRow> tests, string? belt = null) => new()
    {
        Title = "Promotion results",
        Subtitle = (belt is null ? "Tests held in the period" : $"Tested for {belt}, in tests held in the period") + (tests.Count > 8 ? " (latest 8)" : ""),
        Kind = ReportChartKind.Dots, LabelHeader = "Test",
        Labels = tests.TakeLast(8).Select(t => $"{Short(t.Name)}\n{t.Date:MMM d}").ToArray(),
        Series = [new("Passed", tests.TakeLast(8).Select(t => (double)t.Passed).ToArray()), new("Failed", tests.TakeLast(8).Select(t => (double)t.Failed).ToArray())],
        EmptyText = belt is null ? "No promotion test was completed in this period." : $"Nobody tested for {belt} in this period."
    };

    /// <summary>Flagged and recovered per month (only flags for <paramref name="reason"/>, a RiskRuleTypes code, when given).</summary>
    private static ReportChart RetentionChart(Snapshot s, ReportFilter filter, string? reason = null)
    {
        var months = Months(filter);
        var flagged = reason is null ? s.FlagDates : s.FlagRows.Where(f => f.Opened >= filter.From && f.Opened <= filter.To && f.Has(reason)).Select(f => f.Opened).ToList();
        var recovered = reason is null ? s.RecoveryDates
            : s.FlagRows.Where(f => f.Has(reason) && f.RecoveredOn is { } d && d >= filter.From && d <= filter.To).Select(f => f.RecoveredOn!.Value).ToList();
        return new ReportChart
        {
            Title = "At-risk athletes", Subtitle = reason is null ? "Flagged and recovered per month" : $"{Labels.AtRiskRule(reason)}: flagged and recovered per month",
            Kind = ReportChartKind.Line, LabelHeader = "Month",
            Labels = months.Select(m => m.ToString(months.Count > 1 && months[0].Year != months[^1].Year ? "MMM yy" : "MMM")).ToArray(),
            Series =
            [
                new("Flagged", months.Select(m => (double)flagged.Count(d => d.Year == m.Year && d.Month == m.Month)).ToArray()),
                new("Recovered", months.Select(m => (double)recovered.Count(d => d.Year == m.Year && d.Month == m.Month)).ToArray())
            ],
            EmptyText = reason is null ? "Nobody was flagged in this period." : $"Nobody was flagged for {Labels.AtRiskRule(reason).ToLowerInvariant()} in this period."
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

    private sealed record PaidRow(string Type, DateOnly Date, decimal Amount, string Method);
    private sealed record TestRow(string Name, DateOnly Date, int Passed, int Failed);
    private sealed record LeadRow(string Source, bool Booked, bool Attended, bool Converted);

    /// <summary>One at-risk flag: when it opened, its reasons (RiskRuleTypes codes, comma-joined), and when it recovered.</summary>
    private sealed record FlagRow(DateOnly Opened, string ReasonCodes, DateOnly? RecoveredOn)
    {
        public bool Has(string reason) => ReasonCodes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Contains(reason);
    }

    /// <summary>Everything the key figures of one period need.</summary>
    private sealed class Snapshot
    {
        public Snapshot(BranchDbContext db, TenantLookups lookups, DateOnly from, DateOnly to)
        {
            var (start, end) = (AppClock.StartOfDayUtc(from), AppClock.StartOfDayUtc(to.AddDays(1)));
            var today = AppClock.Today;

            // Money: exactly the Revenue tab's rules (live payments by received date, refunds by refund date).
            Payments = db.Payments.AsNoTracking().Where(p => !p.IsVoided && p.PaymentDate >= from && p.PaymentDate <= to)
                .Select(p => new { p.Charge!.ChargeType, p.PaymentDate, p.AmountDue, p.PaymentMethod }).ToList()
                .Select(p => new PaidRow(p.ChargeType, p.PaymentDate, p.AmountDue, p.PaymentMethod)).ToList();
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

            LetInRows = db.AttendanceRecords.AsNoTracking()
                .Where(r => r.CheckInDateTime >= start && r.CheckInDateTime < end && (r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved))
                .Select(r => new { r.AthleteId, r.CheckInDateTime }).ToList()
                .Select(r => (r.AthleteId, Day: AppClock.ToLocalDate(r.CheckInDateTime))).Distinct().ToList();
            LetInDays = LetInRows.Select(x => x.Day).ToList();

            LeadRows = db.Leads.AsNoTracking().Where(l => l.CreatedAt >= start && l.CreatedAt < end)
                .Select(l => new { l.Source, l.Status, Booked = l.TrialSessions.Any(), Attended = l.TrialSessions.Any(t => t.Status == TrialStatuses.Attended) }).ToList()
                .Select(l => new LeadRow(l.Source, l.Booked, l.Attended, l.Status == LeadStatuses.Converted)).ToList();
            Leads = LeadRows.Count;
            LeadsBooked = LeadRows.Count(l => l.Booked);
            LeadsAttended = LeadRows.Count(l => l.Attended);
            LeadsConverted = LeadRows.Count(l => l.Converted);
            var trials = db.TrialSessions.AsNoTracking().Where(t => t.ScheduledAt >= start && t.ScheduledAt < end).Select(t => t.Status).ToList();
            TrialsAttended = trials.Count(t => t == TrialStatuses.Attended);
            TrialsNoShow = trials.Count(t => t == TrialStatuses.NoShow);

            var flags = db.RetentionFlags.AsNoTracking().Select(f => new { f.OpenedOn, f.Status, f.Outcome, f.ResolvedAt, f.ReasonCode }).ToList();
            bool Recovered(string status, string? outcome) => status == RetentionFlagStatuses.Resolved && RetentionOutcomes.Recoveries.Contains(outcome);
            FlagDates = flags.Where(f => f.OpenedOn >= from && f.OpenedOn <= to).Select(f => f.OpenedOn).ToList();
            FlagsRecovered = flags.Count(f => f.OpenedOn >= from && f.OpenedOn <= to && Recovered(f.Status, f.Outcome));
            RecoveryDates = flags.Where(f => Recovered(f.Status, f.Outcome) && f.ResolvedAt is not null).Select(f => AppClock.ToLocalDate(f.ResolvedAt!.Value))
                .Where(d => d >= from && d <= to).ToList();
            FlagRows = flags.Select(f => new FlagRow(f.OpenedOn, f.ReasonCode,
                Recovered(f.Status, f.Outcome) && f.ResolvedAt is not null ? AppClock.ToLocalDate(f.ResolvedAt!.Value) : null)).ToList();

            Tests = ReportService.Tests(db, from, to);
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
        /// <summary>Who was let in on which day (once a day per athlete).</summary>
        public List<(Guid AthleteId, DateOnly Day)> LetInRows { get; }
        public int LetIns => LetInDays.Count;
        public List<LeadRow> LeadRows { get; }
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
        /// <summary>Every flag on record, for a graph narrowed to one reason.</summary>
        public List<FlagRow> FlagRows { get; }
        public List<TestRow> Tests { get; }
        public int TestsPassed => Tests.Sum(t => t.Passed);
        public int TestsFailed => Tests.Sum(t => t.Failed);
        public int TournamentEntries { get; }
    }
}
