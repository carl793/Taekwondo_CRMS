using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// What each key figure of the Reports screen is made of (Angga, 2026-12-02: "make each of the KPI cards
/// expandable ... and provide further detail breakdown"). Read-only like the rest of the report, for the same
/// period and with the same rules as the figure itself, so the parts add up to it.
/// </summary>
public sealed partial class ReportService
{
    public OperationResult<ReportBreakdown> Breakdown(string kpi, ReportFilter filter)
    {
        var report = Get(filter);
        if (!report.Succeeded) return OperationResult<ReportBreakdown>.Fail(report.Errors);
        if (report.Value!.Kpis.FirstOrDefault(k => k.Name == kpi) is not { } figure) return OperationResult<ReportBreakdown>.Fail("Unknown key figure.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch(ConsolidationScope(filter.Branches));
        var s = new Snapshot(db, lookups, filter.From, filter.To);
        var sections = kpi switch
        {
            "Collected" => Collected(s, filter),
            "Refunded" => Refunded(db, filter),
            "Net collected" => Net(db, s, filter),
            "Outstanding now" => Outstanding(db, report.Value.Aging, today),
            "Active members today" => ActiveMembers(db, lookups, today),
            "New enrolments" => Enrolments(db, lookups, filter),
            "Renewals" or "Renewal rate" => Renewals(db, lookups, filter, today, rate: kpi == "Renewal rate"),
            "Let-ins" => LetIns(db, lookups, s),
            "Let-ins per active member per week" => Regulars(db, s, today),
            "Lead conversion" => Conversion(s),
            "Trial show rate" => Trials(db, filter),
            "At risk now" => AtRisk(db, today),
            "Recovered" => Recovered(db, filter),
            "Promotion pass rate" => PassRate(db, lookups, filter),
            "Tournament entries submitted" => Entries(db, filter),
            _ => []
        };
        return OperationResult<ReportBreakdown>.Ok(new ReportBreakdown { Kpi = kpi, Value = figure.Value, Definition = figure.Definition, Sections = sections.Where(x => x.Rows.Count > 0).ToList() });
    }

    // ------------------------------------------------------------------ money

    private static List<BreakdownSection> Collected(Snapshot s, ReportFilter filter) =>
    [
        new("By what it was for", Shares(s.Payments.GroupBy(p => Labels.ChargeType(p.Type)).Select(g => (g.Key, g.Sum(p => p.Amount))), money: true)),
        new("By payment method", Shares(s.Payments.GroupBy(p => p.Method).Select(g => (g.Key, g.Sum(p => p.Amount))), money: true)),
        new("By month", Shares(Months(filter).Select(m => (MonthName(m, filter), s.Payments.Where(p => p.Date.Year == m.Year && p.Date.Month == m.Month).Sum(p => p.Amount))), money: true, sort: false))
    ];

    private sealed record RefundRow(string Kind, decimal Amount, DateOnly Date);

    private static List<RefundRow> RefundRows(BranchDbContext db, ReportFilter filter) =>
        db.Refunds.AsNoTracking().Where(r => r.RefundDate >= filter.From && r.RefundDate <= filter.To)
            .Select(r => new { r.Kind, r.Amount, r.RefundDate }).ToList().Select(r => new RefundRow(r.Kind, r.Amount, r.RefundDate)).ToList();

    private static List<BreakdownSection> Refunded(BranchDbContext db, ReportFilter filter)
    {
        var refunds = RefundRows(db, filter);
        return
        [
            new("By reason", Shares(refunds.GroupBy(r => Labels.RefundKind(r.Kind)).Select(g => (g.Key, g.Sum(r => r.Amount))), money: true)),
            new("By month", Shares(Months(filter).Select(m => (MonthName(m, filter), refunds.Where(r => r.Date.Year == m.Year && r.Date.Month == m.Month).Sum(r => r.Amount))), money: true, sort: false))
        ];
    }

    private static List<BreakdownSection> Net(BranchDbContext db, Snapshot s, ReportFilter filter)
    {
        var refunds = RefundRows(db, filter);
        var collected = s.Collected;
        var refunded = refunds.Sum(r => r.Amount);
        var months = Months(filter).Select(m => (Name: MonthName(m, filter),
            Net: s.Payments.Where(p => p.Date.Year == m.Year && p.Date.Month == m.Month).Sum(p => p.Amount) - refunds.Where(r => r.Date.Year == m.Year && r.Date.Month == m.Month).Sum(r => r.Amount))).ToList();
        var top = Math.Max(1m, months.Max(m => Math.Abs(m.Net)));
        return
        [
            new("Collected and given back",
            [
                new("Collected", AppClock.FormatMoney(collected), 1),
                new("Refunded", AppClock.FormatMoney(refunded), collected == 0 ? 0 : (double)(refunded / collected)),
                new("Net", AppClock.FormatMoney(collected - refunded), collected == 0 ? 0 : (double)Math.Max(0, (collected - refunded) / collected))
            ]),
            new("Net by month", months.Select(m => new BreakdownRow(m.Name, AppClock.FormatMoney(m.Net), (double)(Math.Max(0, m.Net) / top))).ToList())
        ];
    }

    private static List<BreakdownSection> Outstanding(BranchDbContext db, List<AgingRow> aging, DateOnly today)
    {
        var open = db.Charges.AsNoTracking().Where(c => c.Status == ChargeStatuses.Unpaid)
            .Select(c => new { c.ChargeType, c.Amount, c.Athlete!.FirstName, c.Athlete.LastName }).ToList();
        var total = open.Sum(c => c.Amount);
        return
        [
            new("By how late", aging.Select(a => new BreakdownRow(a.Bucket, $"{AppClock.FormatMoney(a.Amount)} · {a.Charges} charge(s)", total == 0 ? 0 : (double)(a.Amount / total))).ToList()),
            new("By what it is for", Shares(open.GroupBy(c => Labels.ChargeType(c.ChargeType)).Select(g => (g.Key, g.Sum(c => c.Amount))), money: true)),
            new("Largest balances", open.GroupBy(c => $"{c.FirstName} {c.LastName}".Trim()).Select(g => (Name: g.Key, Amount: g.Sum(c => c.Amount)))
                .OrderByDescending(x => x.Amount).Take(5).Select(x => new BreakdownRow(x.Name, AppClock.FormatMoney(x.Amount), total == 0 ? 0 : (double)(x.Amount / total))).ToList())
        ];
    }

    // ------------------------------------------------------------------ members

    private static List<BreakdownSection> ActiveMembers(BranchDbContext db, TenantLookups lookups, DateOnly today)
    {
        var active = db.Athletes.AsNoTracking()
            .Select(a => new { a.MembershipStatus, a.MembershipExpiryDate, a.MembershipPlanId, a.BeltRankId, a.AgeCategoryId }).ToList()
            .Where(a => MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) == MembershipStatuses.Active).ToList();
        return
        [
            new("By plan", Shares(active.GroupBy(a => lookups.PlanName(a.MembershipPlanId)).Select(g => (g.Key, (decimal)g.Count())))),
            new("By belt", InOrder(active.GroupBy(a => a.BeltRankId).Select(g => (lookups.BeltRankName(g.Key), (decimal)g.Count())), lookups.BeltRanks.Select(b => b.Name))),
            new("By age category", InOrder(active.GroupBy(a => a.AgeCategoryId).Select(g => (lookups.AgeCategoryName(g.Key), (decimal)g.Count())), lookups.AgeCategories.Select(c => c.Name)))
        ];
    }

    private static List<BreakdownSection> Enrolments(BranchDbContext db, TenantLookups lookups, ReportFilter filter)
    {
        var enrolled = db.Athletes.AsNoTracking().Where(a => a.EnrollmentDate >= filter.From && a.EnrollmentDate <= filter.To)
            .Select(a => new { a.AthleteId, a.EnrollmentDate, a.MembershipPlanId }).ToList();
        var ids = enrolled.Select(a => a.AthleteId).ToList();
        var fromLeads = db.Leads.AsNoTracking().Where(l => l.ConvertedAthleteId != null && ids.Contains(l.ConvertedAthleteId.Value))
            .Select(l => new { Id = l.ConvertedAthleteId!.Value, l.Source }).ToList().ToDictionary(l => l.Id, l => l.Source);
        return
        [
            new("How they came", Shares(enrolled.GroupBy(a => fromLeads.TryGetValue(a.AthleteId, out var source) ? $"Lead from {Labels.LeadSource(source)}" : "Walk-in enrolment")
                .Select(g => (g.Key, (decimal)g.Count())))),
            new("By plan", Shares(enrolled.GroupBy(a => lookups.PlanName(a.MembershipPlanId)).Select(g => (g.Key, (decimal)g.Count())))),
            new("By month", Shares(Months(filter).Select(m => (MonthName(m, filter), (decimal)enrolled.Count(a => a.EnrollmentDate.Year == m.Year && a.EnrollmentDate.Month == m.Month))), sort: false))
        ];
    }

    /// <summary>Renewals (paid membership charges other than each athlete's first) and renewal rate, the report's rules.</summary>
    private static List<BreakdownSection> Renewals(BranchDbContext db, TenantLookups lookups, ReportFilter filter, DateOnly today, bool rate)
    {
        var periods = db.Charges.AsNoTracking().Where(c => c.ChargeType == ChargeTypes.Membership && c.Status != ChargeStatuses.Void && c.DueDate != null)
            .Select(c => new
            {
                c.ChargeId, c.AthleteId, Start = c.DueDate!.Value, c.MembershipPlanId, c.CancelledOn, c.CreatedAt,
                PaidOn = c.Payments.Where(p => !p.IsVoided).Select(p => (DateOnly?)p.PaymentDate).FirstOrDefault()
            }).ToList()
            .Where(c => c.CancelledOn is not { } cancelled || cancelled > c.Start)
            .GroupBy(c => c.AthleteId).Select(g => g.OrderBy(c => c.Start).ThenBy(c => c.CreatedAt).ToList()).ToList();
        if (!rate)
        {
            var renewals = periods.SelectMany(p => p.Skip(1)).Where(c => c.PaidOn is { } paid && paid >= filter.From && paid <= filter.To).ToList();
            return
            [
                new("By plan", Shares(renewals.GroupBy(c => lookups.PlanName(c.MembershipPlanId)).Select(g => (g.Key, (decimal)g.Count())))),
                new("By month paid", Shares(Months(filter).Select(m => (MonthName(m, filter), (decimal)renewals.Count(c => c.PaidOn!.Value.Year == m.Year && c.PaidOn.Value.Month == m.Month))), sort: false))
            ];
        }
        var ended = new List<(Guid? Plan, bool Renewed)>();
        foreach (var athlete in periods)
            foreach (var c in athlete.Where(c => c.PaidOn is not null))
            {
                if (c.CancelledOn is null && lookups.Plan(c.MembershipPlanId) is null) continue;
                var end = c.CancelledOn ?? c.Start.AddMonths(lookups.Plan(c.MembershipPlanId)!.DurationMonths);
                if (end < filter.From || end > filter.To || end > today) continue;
                ended.Add((c.MembershipPlanId, athlete.Any(n => n.ChargeId != c.ChargeId && n.Start > c.Start && n.Start <= end.AddDays(RenewalWindowDays))));
            }
        return
        [
            new("Periods that ended", [
                new("Renewed", ended.Count(e => e.Renewed).ToString("#,##0"), ended.Count == 0 ? 0 : ended.Count(e => e.Renewed) / (double)ended.Count),
                new("Not renewed", ended.Count(e => !e.Renewed).ToString("#,##0"), ended.Count == 0 ? 0 : ended.Count(e => !e.Renewed) / (double)ended.Count)]),
            new("By plan", ended.GroupBy(e => lookups.PlanName(e.Plan)).OrderByDescending(g => g.Count()).Select(g => RateRow(g.Key, g.Count(e => e.Renewed), g.Count(), "renewed")).ToList())
        ];
    }

    // ------------------------------------------------------------------ training

    private static List<BreakdownSection> LetIns(BranchDbContext db, TenantLookups lookups, Snapshot s)
    {
        var ages = db.Athletes.AsNoTracking().Select(a => new { a.AthleteId, a.AgeCategoryId }).ToList().ToDictionary(a => a.AthleteId, a => a.AgeCategoryId);
        return
        [
            new("By weekday", Shares(Weekdays.Select((name, i) => (name, (decimal)s.LetInRows.Count(r => ((int)r.Day.DayOfWeek + 6) % 7 == i))), sort: false)),
            new("By age category", InOrder(s.LetInRows.GroupBy(r => ages.GetValueOrDefault(r.AthleteId)).Select(g => (lookups.AgeCategoryName(g.Key), (decimal)g.Count())), lookups.AgeCategories.Select(c => c.Name))),
            new("Busiest days", s.LetInRows.GroupBy(r => r.Day).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(5)
                .Select(g => new BreakdownRow(g.Key.ToString("ddd, MMM d"), g.Count().ToString("#,##0"), s.LetIns == 0 ? 0 : g.Count() / (double)s.LetInRows.GroupBy(r => r.Day).Max(x => x.Count()))).ToList())
        ];
    }

    private static List<BreakdownSection> Regulars(BranchDbContext db, Snapshot s, DateOnly today)
    {
        var active = db.Athletes.AsNoTracking().Select(a => new { a.AthleteId, a.FirstName, a.LastName, a.MembershipStatus, a.MembershipExpiryDate }).ToList()
            .Where(a => MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) == MembershipStatuses.Active).ToList();
        var visits = s.LetInRows.GroupBy(r => r.AthleteId).ToDictionary(g => g.Key, g => g.Count());
        var bands = new (string Name, Func<int, bool> In)[] { ("No visits", v => v == 0), ("1 to 4 visits", v => v is >= 1 and <= 4), ("5 to 12 visits", v => v is >= 5 and <= 12), ("13 or more visits", v => v >= 13) };
        var most = active.Select(a => (Name: $"{a.FirstName} {a.LastName}".Trim(), Visits: visits.GetValueOrDefault(a.AthleteId))).Where(x => x.Visits > 0)
            .OrderByDescending(x => x.Visits).ThenBy(x => x.Name).Take(5).ToList();
        return
        [
            new("Active members by visits in the period", Shares(bands.Select(b => (b.Name, (decimal)active.Count(a => b.In(visits.GetValueOrDefault(a.AthleteId))))), sort: false)),
            new("Most regular", most.Select(x => new BreakdownRow(x.Name, $"{x.Visits} visits", x.Visits / (double)most[0].Visits)).ToList())
        ];
    }

    // ------------------------------------------------------------------ leads

    private static List<BreakdownSection> Conversion(Snapshot s) =>
    [
        new("By source", s.LeadRows.GroupBy(l => Labels.LeadSource(l.Source)).OrderByDescending(g => g.Count()).Select(g => RateRow(g.Key, g.Count(l => l.Converted), g.Count(), "converted")).ToList()),
        new("How far the leads got", Shares(new[] { ("Recorded", (decimal)s.Leads), ("Booked a trial", s.LeadsBooked), ("Attended a trial", s.LeadsAttended), ("Became athletes", s.LeadsConverted) }
            .Select(x => (x.Item1, (decimal)x.Item2)), sort: false, ofFirst: true))
    ];

    private static List<BreakdownSection> Trials(BranchDbContext db, ReportFilter filter)
    {
        var (start, end) = (AppClock.StartOfDayUtc(filter.From), AppClock.StartOfDayUtc(filter.To.AddDays(1)));
        var trials = db.TrialSessions.AsNoTracking().Where(t => t.ScheduledAt >= start && t.ScheduledAt < end).Select(t => new { t.Status, t.Lead!.Source }).ToList();
        return
        [
            new("Trials scheduled in the period", Shares(trials.GroupBy(t => Labels.TrialStatus(t.Status)).Select(g => (g.Key, (decimal)g.Count())))),
            new("Show rate by lead source", trials.Where(t => t.Status is TrialStatuses.Attended or TrialStatuses.NoShow).GroupBy(t => Labels.LeadSource(t.Source))
                .OrderByDescending(g => g.Count()).Select(g => RateRow(g.Key, g.Count(t => t.Status == TrialStatuses.Attended), g.Count(), "attended")).ToList())
        ];
    }

    // ------------------------------------------------------------------ retention

    private static List<BreakdownSection> AtRisk(BranchDbContext db, DateOnly today)
    {
        var live = db.RetentionFlags.AsNoTracking().Where(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken)
            .Select(f => new { f.Status, f.ReasonCode, f.OpenedOn, f.Athlete!.FirstName, f.Athlete.LastName }).ToList();
        return
        [
            new("By status", Shares(live.GroupBy(f => f.Status == RetentionFlagStatuses.Open ? "No action yet" : "Action taken").Select(g => (g.Key, (decimal)g.Count())))),
            new("By reason", Shares(live.SelectMany(f => RetentionRules.Split(f.ReasonCode, ',')).GroupBy(r => Labels.AtRiskRule(r)).Select(g => (g.Key, (decimal)g.Count())))),
            new("Flagged longest", live.OrderBy(f => f.OpenedOn).Take(5).Select(f =>
            {
                var days = today.DayNumber - f.OpenedOn.DayNumber;
                return new BreakdownRow($"{f.FirstName} {f.LastName}".Trim(), days == 0 ? "today" : $"{days} day(s)", Math.Min(1, days / (double)Math.Max(1, today.DayNumber - live.Min(x => x.OpenedOn).DayNumber)));
            }).ToList())
        ];
    }

    private static List<BreakdownSection> Recovered(BranchDbContext db, ReportFilter filter)
    {
        var opened = db.RetentionFlags.AsNoTracking().Where(f => f.OpenedOn >= filter.From && f.OpenedOn <= filter.To)
            .Select(f => new { f.FlagId, f.Status, f.Outcome, f.ReasonCode }).ToList();
        bool Back(string status, string? outcome) => status == RetentionFlagStatuses.Resolved && RetentionOutcomes.Recoveries.Contains(outcome);
        string Ending(string status, string? outcome) => status is RetentionFlagStatuses.Open or RetentionFlagStatuses.ActionTaken ? "Still open" : Labels.RetentionOutcome(outcome);
        // Lab 2 revision: which kind of action came before a recovery (closed flags only; a flag counts under each type logged on it).
        var ids = opened.Select(f => f.FlagId).ToList();
        var actions = db.RetentionActions.AsNoTracking().Where(a => ids.Contains(a.FlagId)).Select(a => new { a.FlagId, a.ActionType }).ToList()
            .ToLookup(a => a.FlagId, a => a.ActionType);
        var closed = opened.Where(f => f.Status == RetentionFlagStatuses.Resolved && f.Outcome != RetentionOutcomes.MembershipCancelled).ToList();
        var byAction = closed.SelectMany(f => (actions[f.FlagId].Any() ? actions[f.FlagId].Distinct().Select(Labels.RetentionActionType) : ["No action logged"])
                .Select(a => (Action: a, Back: Back(f.Status, f.Outcome))))
            .GroupBy(x => x.Action).OrderByDescending(g => g.Count()).Select(g => RateRow(g.Key, g.Count(x => x.Back), g.Count(), "recovered")).ToList();
        return
        [
            new("How the flags ended", Shares(opened.GroupBy(f => Ending(f.Status, f.Outcome)).Select(g => (g.Key, (decimal)g.Count())))),
            new("Recovered, by reason", opened.SelectMany(f => RetentionRules.Split(f.ReasonCode, ',').Select(r => (Reason: r, Back: Back(f.Status, f.Outcome))))
                .GroupBy(x => Labels.AtRiskRule(x.Reason)).OrderByDescending(g => g.Count()).Select(g => RateRow(g.Key, g.Count(x => x.Back), g.Count(), "recovered")).ToList()),
            new("Recovered, by action taken", byAction)
        ];
    }

    // ------------------------------------------------------------------ development

    private static List<BreakdownSection> PassRate(BranchDbContext db, TenantLookups lookups, ReportFilter filter)
    {
        var results = db.PromotionTestParticipants.AsNoTracking()
            .Where(p => p.PromotionTest!.Status == PromotionTestStatuses.Completed && p.PromotionTest.EventDate >= filter.From && p.PromotionTest.EventDate <= filter.To
                        && (p.Result == PromotionResults.Passed || p.Result == PromotionResults.Failed || p.Result == PromotionResults.Absent))
            .Select(p => new { p.PromotionTest!.Name, p.PromotionTest.EventDate, p.Result, p.TargetBeltRankId }).ToList();
        var tested = results.Where(r => r.Result != PromotionResults.Absent).ToList();
        return
        [
            new("By test", results.GroupBy(r => (r.Name, r.EventDate)).OrderBy(g => g.Key.EventDate).Select(g =>
            {
                var passed = g.Count(r => r.Result == PromotionResults.Passed);
                var taken = g.Count(r => r.Result != PromotionResults.Absent);
                var absent = g.Count(r => r.Result == PromotionResults.Absent);
                var row = RateRow($"{g.Key.Name}, {g.Key.EventDate:MMM d}", passed, taken, "passed");
                return absent == 0 ? row : row with { Value = row.Value + $" · {absent} absent" };
            }).ToList()),
            new("By belt tested for", tested.GroupBy(r => r.TargetBeltRankId).OrderBy(g => lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == g.Key)?.SortOrder ?? int.MaxValue)
                .Select(g => RateRow(lookups.BeltRankName(g.Key), g.Count(r => r.Result == PromotionResults.Passed), g.Count(), "passed")).ToList())
        ];
    }

    private static List<BreakdownSection> Entries(BranchDbContext db, ReportFilter filter)
    {
        var entries = db.TournamentRosters.AsNoTracking()
            .Where(r => r.Status == RosterStatuses.Listed && r.Tournament!.Status == TournamentStatuses.Submitted && r.Tournament.EventDate >= filter.From && r.Tournament.EventDate <= filter.To)
            .Select(r => new { r.Tournament!.Name, r.Tournament.EventDate, r.Discipline, r.CompetitionLevel }).ToList();
        return
        [
            new("By tournament", Shares(entries.GroupBy(e => $"{e.Name}, {e.EventDate:MMM d}").Select(g => (g.Key, (decimal)g.Count())))),
            new("By discipline", Shares(entries.GroupBy(e => e.Discipline).Select(g => (g.Key, (decimal)g.Count())))),
            new("By level", Shares(entries.GroupBy(e => e.CompetitionLevel ?? "Not set").Select(g => (g.Key, (decimal)g.Count()))))
        ];
    }

    // ------------------------------------------------------------------ rows

    /// <summary>
    /// Parts of a whole: each with its amount and share. Largest first unless <paramref name="sort"/> is false
    /// (months, weekdays, stages keep their own order). <paramref name="ofFirst"/>: shares of the first row (a funnel).
    /// </summary>
    private static List<BreakdownRow> Shares(IEnumerable<(string Label, decimal Amount)> parts, bool money = false, bool sort = true, bool ofFirst = false)
    {
        var list = parts.ToList();
        if (list.Count == 0) return [];
        if (sort) list = list.Where(p => p.Amount != 0).OrderByDescending(p => p.Amount).ThenBy(p => p.Label).ToList();
        var whole = ofFirst ? list.FirstOrDefault().Amount : list.Sum(p => p.Amount);
        return list.Select(p =>
        {
            var share = whole == 0 ? 0 : (double)(p.Amount / whole);
            var amount = money ? AppClock.FormatMoney(p.Amount) : p.Amount.ToString("#,##0");
            return new BreakdownRow(p.Label, whole == 0 || (ofFirst && p.Label == list[0].Label) ? amount : $"{amount} · {share:0%}", share);
        }).ToList();
    }

    /// <summary>Counts in the catalog's own order (belts, age categories), leaving out the ones with none.</summary>
    private static List<BreakdownRow> InOrder(IEnumerable<(string Label, decimal Amount)> parts, IEnumerable<string> order)
    {
        var rank = order.Select((name, i) => (name, i)).GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.First().i);
        var rows = Shares(parts, sort: true);
        return rows.OrderBy(r => rank.GetValueOrDefault(r.Label, int.MaxValue)).ToList();
    }

    private static BreakdownRow RateRow(string label, int part, int whole, string verb) =>
        new(label, whole == 0 ? "—" : $"{part} of {whole} {verb} · {part / (double)whole:0%}", whole == 0 ? 0 : part / (double)whole);

    private static string MonthName(DateOnly month, ReportFilter filter) =>
        month.ToString(filter.From.Year != filter.To.Year ? "MMM yyyy" : "MMMM");
}
