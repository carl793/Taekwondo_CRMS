using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Training sessions toward the next belt, for every athlete in one query. A session is a local
/// day the athlete was LET IN (allowed, or by an approved override) after the last promotion, or
/// since enrolment if never promoted. It never expires; only a promotion restarts it.
/// </summary>
internal static class SessionCounter
{
    public static Dictionary<Guid, int> Count(BranchDbContext db, IEnumerable<Athlete> athletes)
    {
        var visits = LetInDays(db);
        return athletes.ToDictionary(a => a.AthleteId, a => Count(a, visits));
    }

    public static int Count(Athlete athlete, Dictionary<Guid, HashSet<DateOnly>> visits) =>
        !visits.TryGetValue(athlete.AthleteId, out var days) ? 0
        : athlete.LastPromotionDate is { } last ? days.Count(d => d > last)
        : days.Count(d => d >= athlete.EnrollmentDate);

    /// <summary>The local days each athlete was let in.</summary>
    public static Dictionary<Guid, HashSet<DateOnly>> LetInDays(BranchDbContext db, Guid? athleteId = null)
    {
        var query = db.AttendanceRecords.AsNoTracking()
            .Where(r => r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved);
        if (athleteId is { } id) query = query.Where(r => r.AthleteId == id);
        return query.Select(r => new { r.AthleteId, r.CheckInDateTime }).ToList()
            .GroupBy(r => r.AthleteId)
            .ToDictionary(g => g.Key, g => g.Select(r => AppClock.ToLocalDate(r.CheckInDateTime)).ToHashSet());
    }

    /// <summary>The last let-in instant of each athlete.</summary>
    public static Dictionary<Guid, DateTime> LastLetIn(BranchDbContext db) =>
        db.AttendanceRecords.AsNoTracking()
            .Where(r => r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved)
            .GroupBy(r => r.AthleteId)
            .Select(g => new { g.Key, Last = g.Max(r => r.CheckInDateTime) })
            .ToDictionary(x => x.Key, x => x.Last);
}

/// <summary>Where an athlete stands for the next belt test.</summary>
internal sealed record PromotionStanding(
    Athlete Athlete, BeltRank? Belt, BeltRank? Next, int Sessions, int? Required, string MembershipStatus, string? OpenTest)
{
    public bool MembershipActive => MembershipStatus == MembershipStatuses.Active;
    public bool HasEnoughSessions => Required is { } r && Sessions >= r;
    /// <summary>Enough sessions, a next belt, an active membership, and not already in an open test.</summary>
    public bool IsEligible => HasEnoughSessions && Next is not null && MembershipActive && OpenTest is null;
    /// <summary>Display is capped ("20/20", never "26/20").</summary>
    public string Progress => Required is { } r ? AthleteRules.GetPromotionProgress(Sessions, r).ToString() : $"{Sessions} (no requirement)";

    public static List<PromotionStanding> Load(BranchDbContext db, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var athletes = db.Athletes.AsNoTracking().OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToList();
        var sessions = SessionCounter.Count(db, athletes);
        var openTests = db.PromotionTestParticipants.AsNoTracking()
            .Where(p => p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open)
            .Select(p => new { p.AthleteId, p.PromotionTest!.Name }).ToList()
            .GroupBy(x => x.AthleteId).ToDictionary(g => g.Key, g => g.First().Name);
        return athletes.Select(a =>
        {
            var belt = lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == a.BeltRankId);
            return new PromotionStanding(a, belt, AthleteRules.NextBelt(belt, lookups.BeltRanks), sessions[a.AthleteId], belt?.RequiredSessions,
                MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today), openTests.GetValueOrDefault(a.AthleteId));
        }).ToList();
    }
}
