using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// One membership period that has ended, and what happened next (Lab 2 revision, 2026-12-03).
/// LEAVER = the period ended and no new period started within 7 days. STAYER = a new one did.
/// </summary>
internal sealed record Episode(Athlete Athlete, MembershipLedger.Period Period, MembershipLedger.Period? Next, DateOnly? NextBoughtOn)
{
    public DateOnly End => Period.EffectiveEnd;
    public DateOnly Start => Period.Start;
    public bool Left => Next is null || Next.Start > End.AddDays(RetentionHistory.GraceDays);
    public bool Cancelled => Period.IsCancelled;
    /// <summary>Days after the end that the next period started (renewed late), or null.</summary>
    public int? LateDays => Next is { } n && n.Start > End ? n.Start.DayNumber - End.DayNumber : null;
    /// <summary>Days before the end that the renewal was bought (renewed on time), or null.</summary>
    public int? LeadDays => !Left && NextBoughtOn is { } on && on <= End ? End.DayNumber - on.DayNumber : null;
}

/// <summary>
/// The club's own history, loaded once for the evidence, the opportunities and the campaign baselines:
/// membership periods (from the ledger), let-in days, and the unpaid record of membership and walk-in charges.
/// </summary>
internal sealed class RetentionHistory
{
    /// <summary>A new period starting within this many days of the end = renewed (stayed).</summary>
    public const int GraceDays = 7;
    /// <summary>Periods that ended in the last 12 months are compared.</summary>
    public const int LookBackDays = 365;
    /// <summary>The behaviour looked at before each period ended.</summary>
    public const int WindowDays = 60;

    public required DateOnly Today { get; init; }
    public required List<Athlete> Athletes { get; init; }
    public required Dictionary<Guid, List<MembershipLedger.Period>> Periods { get; init; }
    /// <summary>Let-in days per athlete, earliest first.</summary>
    public required Dictionary<Guid, DateOnly[]> LetIns { get; init; }
    /// <summary>Membership and walk-in charges with a due date: when due, and when paid (null = still unpaid).</summary>
    public required ILookup<Guid, (DateOnly Due, DateOnly? Paid)> Billable { get; init; }
    /// <summary>Every ended period with its outcome, looking back 12 months (ending at least 7 days ago).</summary>
    public required List<Episode> Episodes { get; init; }
    /// <summary>The ended periods of the full record (any date), for baselines before a campaign.</summary>
    public required List<Episode> AllEpisodes { get; init; }

    public DateOnly From => Today.AddDays(-LookBackDays);
    public DateOnly To => Today.AddDays(-GraceDays);
    public int LeaverCount => Episodes.Count(e => e.Left);
    public int StayerCount => Episodes.Count(e => !e.Left);
    public DateOnly[] Days(Guid athleteId) => LetIns.TryGetValue(athleteId, out var d) ? d : [];

    public static RetentionHistory Load(BranchDbContext db, TenantLookups lookups, DateOnly today)
    {
        var athletes = db.Athletes.AsNoTracking().ToList();
        var plans = athletes.ToDictionary(a => a.AthleteId, a => a.MembershipPlanId);
        var charges = db.Charges.AsNoTracking().Where(c => c.Status != ChargeStatuses.Void).ToList();
        var paidOn = db.Payments.AsNoTracking().Where(p => !p.IsVoided)
            .GroupBy(p => p.ChargeId).Select(g => new { g.Key, First = g.Min(p => p.PaymentDate) }).ToDictionary(x => x.Key, x => x.First);

        var periods = charges.Where(c => c.ChargeType == ChargeTypes.Membership).GroupBy(c => c.AthleteId)
            .ToDictionary(g => g.Key, g => MembershipLedger.Periods(g, lookups, plans.GetValueOrDefault(g.Key)));
        var letIns = SessionCounter.LetInDays(db).ToDictionary(kv => kv.Key, kv => kv.Value.OrderBy(d => d).ToArray());
        var billable = charges
            .Where(c => c.DueDate != null && (c.ChargeType == ChargeTypes.Membership || c.ChargeType == ChargeTypes.WalkIn))
            .ToLookup(c => c.AthleteId, c => (c.DueDate!.Value, c.Status == ChargeStatuses.Paid ? paidOn.TryGetValue(c.ChargeId, out var on) ? on : (DateOnly?)c.DueDate : null));

        var all = new List<Episode>();
        foreach (var a in athletes)
        {
            if (!periods.TryGetValue(a.AthleteId, out var list)) continue;
            foreach (var p in list)
            {
                if (p.EffectiveEnd > today.AddDays(-GraceDays)) continue;   // too recent to know
                // Contained in a longer period (e.g. a correction): not an end at all.
                if (list.Any(q => q != p && q.Start <= p.Start && q.EffectiveEnd > p.EffectiveEnd)) continue;
                var next = list.Where(q => q != p && q.Start > p.Start).OrderBy(q => q.Start).FirstOrDefault();
                DateOnly? boughtOn = next is null ? null
                    : paidOn.TryGetValue(next.Charge.ChargeId, out var paid) ? Min(paid, AppClock.ToLocalDate(next.Charge.CreatedAt))
                    : AppClock.ToLocalDate(next.Charge.CreatedAt);
                all.Add(new Episode(a, p, next, boughtOn));
            }
        }
        var from = today.AddDays(-LookBackDays);
        return new RetentionHistory
        {
            Today = today,
            Athletes = athletes,
            Periods = periods,
            LetIns = letIns,
            Billable = billable,
            AllEpisodes = all,
            Episodes = all.Where(e => e.End >= from).ToList()
        };
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}

/// <summary>
/// "Would this rule, at this setting, have flagged the athlete before the period ended?" for every ended period;
/// then the share of leavers it caught against the share of stayers it flagged for nothing.
/// </summary>
internal static class RetentionEvidence
{
    /// <summary>Fewer leavers or stayers than this: not enough history to judge a setting.</summary>
    public const int MinGroup = 15;

    public static readonly int[] AbsenceSteps = [5, 7, 10, 14, 21, 30];
    public static readonly int[] DropSteps = [30, 40, 50, 60, 70];
    public static readonly int[] UnpaidSteps = [3, 7, 14, 21, 30];
    public static readonly int[] LateSteps = [1, 3, 7, 14, 21, 30, 45, 60];
    public static readonly int[] StopSteps = [30, 45, 60, 90, 120, 180, 365];
    public static readonly int[] ReminderSteps = [1, 3, 5, 7, 10, 14, 21, 30];

    public sealed record Scored(int Value, double Caught, double FalseAlarm, double? MedianLead);

    /// <summary>The window looked at: the 60 days before the period ended (or from its start, if shorter).</summary>
    public static DateOnly WindowStart(Episode e) =>
        e.Start > e.End.AddDays(-RetentionHistory.WindowDays) ? e.Start : e.End.AddDays(-RetentionHistory.WindowDays);

    /// <summary>The day "no check-in for N days" would have flagged the athlete in the window, or null.</summary>
    public static DateOnly? AbsenceFires(Episode e, DateOnly[] days, int n)
    {
        var from = WindowStart(e);
        // The absence is counted from the last let-in (or enrolment), as the live rule does.
        var prev = days.LastOrDefault(d => d <= from) is var before && before != default ? before
            : e.Athlete.EnrollmentDate <= from ? e.Athlete.EnrollmentDate : from;
        foreach (var d in days)
        {
            if (d <= from) continue;
            if (d > e.End) break;
            if (d.DayNumber - prev.DayNumber >= n) return Later(prev.AddDays(n), from);
            prev = d;
        }
        return e.End.DayNumber - prev.DayNumber >= n ? Later(prev.AddDays(n), from) : null;
    }

    /// <summary>The first day (5 to 1 weeks before the end) the attendance-drop rule would have flagged, or null.</summary>
    public static DateOnly? DropFires(Episode e, DateOnly[] days, int percent)
    {
        for (var d = e.End.AddDays(-35); d <= e.End.AddDays(-7); d = d.AddDays(1))
            if (RetentionRules.IsDrop(RetentionRules.AttendanceRates(days, d, e.Athlete.EnrollmentDate), percent)) return d;
        return null;
    }

    /// <summary>The day "unpaid N days after the due date" would have flagged in the window, or null.</summary>
    public static DateOnly? UnpaidFires(Episode e, IEnumerable<(DateOnly Due, DateOnly? Paid)> charges, int n, DateOnly today)
    {
        var from = WindowStart(e);
        DateOnly? first = null;
        foreach (var (due, paid) in charges)
        {
            if (due < from.AddDays(-n) || due > e.End) continue;
            var late = (paid ?? today).DayNumber - due.DayNumber;
            var fires = due.AddDays(n);
            if (late >= n && fires <= e.End && (first is null || fires < first)) first = fires;
        }
        return first is { } f ? Later(f, from) : null;
    }

    public static List<Scored> Score(RetentionHistory h, int[] steps, Func<Episode, int, DateOnly?> fires)
    {
        var leavers = h.Episodes.Where(e => e.Left).ToList();
        var stayers = h.Episodes.Where(e => !e.Left).ToList();
        return steps.Select(n =>
        {
            var leads = leavers.Select(e => fires(e, n) is { } d ? e.End.DayNumber - d.DayNumber : (int?)null).Where(x => x is not null).Select(x => x!.Value).ToList();
            var falseAlarms = stayers.Count(e => fires(e, n) is not null);
            return new Scored(n,
                leavers.Count == 0 ? 0 : (double)leads.Count / leavers.Count,
                stayers.Count == 0 ? 0 : (double)falseAlarms / stayers.Count,
                leads.Count == 0 ? null : Median(leads));
        }).ToList();
    }

    /// <summary>The setting with the biggest gap between leavers caught and stayers flagged (ties: the smaller value); null when none separates them.</summary>
    public static Scored? Best(List<Scored> scores) =>
        scores.Where(s => s.Caught - s.FalseAlarm > 0.0001)
            .OrderByDescending(s => Math.Round(s.Caught - s.FalseAlarm, 4)).ThenBy(s => s.Value).FirstOrDefault();

    /// <summary>Nearest-rank percentile of whole numbers (p in 0..1).</summary>
    public static int Percentile(IReadOnlyList<int> values, double p)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var rank = (int)Math.Ceiling(p * sorted.Count);
        return sorted[Math.Clamp(rank - 1, 0, sorted.Count - 1)];
    }

    public static double Median(IReadOnlyList<int> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    /// <summary>
    /// Absences in the past year: each gap between two let-ins that ended in the year (came back), and each athlete's
    /// current gap since their last let-in (not back yet).
    /// </summary>
    public static (List<int> Closed, List<int> Open) Gaps(RetentionHistory h)
    {
        var closed = new List<int>();
        var open = new List<int>();
        var from = h.Today.AddDays(-RetentionHistory.LookBackDays);
        foreach (var days in h.LetIns.Values)
        {
            for (var i = 1; i < days.Length; i++)
                if (days[i] >= from) closed.Add(days[i].DayNumber - days[i - 1].DayNumber);
            if (days.Length > 0 && days[^1] >= from.AddDays(-RetentionHistory.LookBackDays)) open.Add(h.Today.DayNumber - days[^1].DayNumber);
        }
        return (closed, open);
    }

    private static DateOnly Later(DateOnly a, DateOnly b) => a > b ? a : b;
}
