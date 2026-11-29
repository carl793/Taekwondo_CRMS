using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// The one place an athlete's membership dates come from: the periods their membership charges
/// bought. Start, plan and expiry on the athlete are only a copy of the latest period, rewritten here
/// after a renewal, a void, a cancellation or a correction, so nobody can type themselves extra time.
///   - A void charge bought nothing.
///   - A cancelled period ends on its cancellation date; one cancelled before it began counts for nothing.
///   - An unpaid charge still counts (the athlete owes it, and an overdue one denies check-in).
/// </summary>
internal static class MembershipLedger
{
    public sealed record Period(Charge Charge, DateOnly Start, DateOnly End, DateOnly EffectiveEnd)
    {
        public bool IsCancelled => Charge.CancelledOn is not null;
    }

    /// <summary>The period a membership charge bought: its stored period, or (older rows) its start + the plan's length.</summary>
    public static (DateOnly Start, DateOnly End)? Bought(Charge c, TenantLookups lookups, Guid? athletePlan)
    {
        if (c.ChargeType != ChargeTypes.Membership || (c.PeriodStart ?? c.DueDate) is not { } start) return null;
        if (c.PeriodEnd is { } end) return (start, end);
        return lookups.Plan(c.MembershipPlanId ?? athletePlan) is { DurationMonths: > 0 } plan ? (start, start.AddMonths(plan.DurationMonths)) : null;
    }

    /// <summary>The periods that still count, earliest first.</summary>
    public static List<Period> Periods(IEnumerable<Charge> charges, TenantLookups lookups, Guid? athletePlan) =>
        charges.Where(c => c.ChargeType == ChargeTypes.Membership && c.Status != ChargeStatuses.Void && !c.IsDeleted)
            .Select(c => (Charge: c, Bought: Bought(c, lookups, athletePlan)))
            .Where(x => x.Bought is not null)
            .Select(x =>
            {
                var (start, end) = x.Bought!.Value;
                var effective = x.Charge.CancelledOn is { } cancelled && cancelled < end ? cancelled : end;
                return new Period(x.Charge, start, end, effective);
            })
            .Where(p => p.EffectiveEnd > p.Start)
            .OrderBy(p => p.Start).ThenBy(p => p.Charge.CreatedAt).ToList();

    /// <summary>The athlete's membership charges, tracked, including ones added in this unit of work.</summary>
    public static List<Charge> Charges(BranchDbContext db, Guid athleteId)
    {
        var stored = db.Charges.Where(c => c.AthleteId == athleteId && c.ChargeType == ChargeTypes.Membership).ToList();
        var added = db.Charges.Local.Where(c => c.AthleteId == athleteId && c.ChargeType == ChargeTypes.Membership && !stored.Contains(c));
        return [.. stored, .. added];
    }

    /// <summary>
    /// Rewrites the athlete's start, plan, expiry and status from the periods. With no period left the
    /// membership simply ends (today at the latest). An athlete with no membership charge at all is
    /// left as recorded. Returns true when something changed.
    /// </summary>
    public static bool Apply(BranchDbContext db, Athlete athlete, TenantLookups lookups, DateOnly today)
    {
        var charges = Charges(db, athlete.AthleteId);
        if (charges.Count == 0) return false;
        var (start, plan, expiry) = (athlete.MembershipStartDate, athlete.MembershipPlanId, athlete.MembershipExpiryDate);
        var latest = Periods(charges, lookups, athlete.MembershipPlanId).OrderByDescending(p => p.EffectiveEnd).ThenByDescending(p => p.Start).FirstOrDefault();
        if (latest is not null)
        {
            athlete.MembershipStartDate = latest.Start;
            athlete.MembershipExpiryDate = latest.EffectiveEnd;
            athlete.MembershipPlanId = latest.Charge.MembershipPlanId ?? athlete.MembershipPlanId;
        }
        else if (athlete.MembershipExpiryDate is not { } current || current > today) athlete.MembershipExpiryDate = today;
        athlete.MembershipStatus = MembershipRules.EffectiveStatus(athlete.MembershipStatus, athlete.MembershipExpiryDate, today);
        return start != athlete.MembershipStartDate || plan != athlete.MembershipPlanId || expiry != athlete.MembershipExpiryDate;
    }

    /// <summary>
    /// Athletes who left the club: their membership is over and the latest period was cancelled.
    /// (A membership that simply ran out is not "cancelled".)
    /// </summary>
    public static HashSet<Guid> Cancelled(BranchDbContext db, TenantLookups lookups, IReadOnlyCollection<Guid>? athleteIds = null)
    {
        var today = AppClock.Today;
        // Only athletes with a cancellation on record and no running membership can have left.
        var candidates = db.Charges.AsNoTracking()
            .Where(c => c.ChargeType == ChargeTypes.Membership && c.CancelledOn != null && c.Status != ChargeStatuses.Void
                        && (c.Athlete!.MembershipExpiryDate == null || c.Athlete.MembershipExpiryDate <= today));
        if (athleteIds is not null) candidates = candidates.Where(c => athleteIds.Contains(c.AthleteId));
        var ids = candidates.Select(c => c.AthleteId).Distinct().ToList();
        if (ids.Count == 0) return [];
        var plans = db.Athletes.AsNoTracking().Where(a => ids.Contains(a.AthleteId)).ToDictionary(a => a.AthleteId, a => a.MembershipPlanId);
        return db.Charges.AsNoTracking().Where(c => ids.Contains(c.AthleteId) && c.ChargeType == ChargeTypes.Membership).ToList()
            .GroupBy(c => c.AthleteId)
            .Where(g =>
            {
                // The period that ended last decides: cancelled = left; ran out = simply expired.
                var last = Periods(g, lookups, plans.GetValueOrDefault(g.Key)).OrderByDescending(p => p.EffectiveEnd).ThenByDescending(p => p.Start).FirstOrDefault();
                return last?.IsCancelled ?? true;
            })
            .Select(g => g.Key).ToHashSet();
    }

    /// <summary>Why this athlete can't take part in an event any more (suspended, or left the club), or null.</summary>
    public static string? EventBlock(Athlete a, IReadOnlySet<Guid> cancelled) =>
        MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, AppClock.Today) == MembershipStatuses.Suspended
            ? "membership suspended: reinstate it or withdraw the athlete"
            : cancelled.Contains(a.AthleteId) ? "membership cancelled (left the club): withdraw the athlete" : null;
}
