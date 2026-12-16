using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → At-Risk &amp; Retention (Standard). The rules are the club's own
/// (Catalog → At-risk rules): no check-in for N days, membership not renewed after N days, and
/// optionally an unpaid balance. Detection runs at sign-in and when the tab or dashboard opens
/// (no timer). One flag per athlete is watched at a time; it closes by itself when the athlete
/// comes back, renews or settles. Everything else is a person's decision: log an action (notes
/// required) or dismiss it (reason required).
/// </summary>
public sealed class RetentionService : ServiceBase
{
    private const string OneLive = "IX_RetentionFlags_LivePerAthlete";

    public RetentionService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.RetentionActions);
    public bool CanWrite => CanView && Session.CanWrite(Features.RetentionActions);

    // ------------------------------------------------------------------ detection

    private sealed record Match(string Code, string Episode, DateTime EpisodeStart, string Text);

    /// <summary>Opens flags for athletes who match a rule and closes the ones who recovered. Safe to run any time, on any PC.</summary>
    public RetentionRun Refresh()
    {
        if (!Session.CanWrite(Features.RetentionActions)) return new RetentionRun(0, 0);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return RefreshOnce();
            }
            catch (DbUpdateException ex) when (IsDuplicate(ex, OneLive) && attempt < 5)
            {
                Thread.Sleep(20 * attempt);   // another PC opened the same flag: look again
            }
        }
    }

    private RetentionRun RefreshOnce()
    {
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var rules = db.RiskRuleConfigs.AsNoTracking().Where(r => r.IsActive && RiskRuleTypes.AtRisk.Contains(r.RuleType)).ToList()
            .GroupBy(r => r.RuleType).ToDictionary(g => g.Key, g => (int)g.Min(r => r.ThresholdValue));
        // Gone longer than this: they have left, so nothing is flagged any more (switched off = no limit).
        var stopAfter = db.RiskRuleConfigs.AsNoTracking().Where(r => r.IsActive && r.RuleType == RiskRuleTypes.AtRiskStopAfter)
            .Select(r => (int?)r.ThresholdValue).Min() ?? int.MaxValue;
        bool Recent(DateOnly since) => today.DayNumber - since.DayNumber < stopAfter;
        // Members who cancelled left on purpose: not at risk.
        var left = MembershipLedger.Cancelled(db, LoadLookups());
        var flags = db.RetentionFlags.ToList().ToLookup(f => f.AthleteId);
        var lastIn = SessionCounter.LastLetIn(db);
        var unpaid = db.Charges.AsNoTracking()
            .Where(c => c.Status == ChargeStatuses.Unpaid && c.DueDate != null && c.ChargeType != ChargeTypes.PromotionTest && c.ChargeType != ChargeTypes.Tournament)
            .Select(c => new { c.ChargeId, c.AthleteId, c.DueDate }).ToList().ToLookup(c => c.AthleteId);
        // Attendance drop (Lab 2 revision): the let-in days are only loaded when the rule is on.
        var dropPercent = rules.TryGetValue(RiskRuleTypes.AtRiskAttendanceDrop, out var p) ? p : (int?)null;
        var letInDays = dropPercent is null ? new() : SessionCounter.LetInDays(db);

        int opened = 0, resolved = 0;
        var toOpen = new List<(Athlete Athlete, List<Match> Matches)>();
        foreach (var a in db.Athletes.AsNoTracking().ToList())
        {
            var live = flags[a.AthleteId].FirstOrDefault(f => RetentionFlagStatuses.Live.Contains(f.Status));
            var matches = new List<Match>();
            var status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);
            if (status != MembershipStatuses.Suspended && !left.Contains(a.AthleteId))
            {
                // No check-in: only active members are flagged, but a flag already open for this absence
                // stays open if the membership lapses meanwhile (they still haven't come back).
                var since = lastIn.TryGetValue(a.AthleteId, out var last) ? AppClock.ToLocalDate(last) : a.EnrollmentDate;
                var absence = RetentionRules.AbsenceEpisode(since);
                var alreadyOpen = live is not null && RetentionRules.Split(live.EpisodeKey, RetentionRules.EpisodeSeparator).Contains(absence);
                if (rules.TryGetValue(RiskRuleTypes.AtRiskNoAttendance, out var absentDays)
                    && (status == MembershipStatuses.Active || alreadyOpen) && today.DayNumber - since.DayNumber >= absentDays && Recent(since))
                    matches.Add(new(RiskRuleTypes.AtRiskNoAttendance, absence, AppClock.StartOfDayUtc(since),
                        lastIn.ContainsKey(a.AthleteId) ? $"No check-in since {AppClock.FormatDate(since)}" : $"No check-in since enrolling on {AppClock.FormatDate(since)}"));
                if (rules.TryGetValue(RiskRuleTypes.AtRiskNotRenewed, out var lapsedDays)
                    && status == MembershipStatuses.Expired && a.MembershipExpiryDate is { } expiry && today.DayNumber - expiry.DayNumber >= lapsedDays && Recent(expiry))
                    matches.Add(new(RiskRuleTypes.AtRiskNotRenewed, RetentionRules.LapseEpisode(expiry), AppClock.StartOfDayUtc(expiry),
                        $"Membership expired {AppClock.FormatDate(expiry)}, not renewed"));
                if (rules.TryGetValue(RiskRuleTypes.AtRiskUnpaid, out var unpaidDays)
                    && unpaid[a.AthleteId].Where(c => today.DayNumber - c.DueDate!.Value.DayNumber >= unpaidDays && Recent(c.DueDate.Value)).OrderBy(c => c.DueDate).FirstOrDefault() is { } owed)
                    matches.Add(new(RiskRuleTypes.AtRiskUnpaid, RetentionRules.UnpaidEpisode(owed.ChargeId), AppClock.StartOfDayUtc(owed.DueDate!.Value),
                        $"Payment due {AppClock.FormatDate(owed.DueDate)} is unpaid"));
                if (dropPercent is { } percent && status == MembershipStatuses.Active
                    && RetentionRules.AttendanceRates(letInDays.TryGetValue(a.AthleteId, out var days) ? days : [], today, a.EnrollmentDate) is { } rates
                    && RetentionRules.IsDrop(rates, percent))
                {
                    var episode = DropEpisode(flags[a.AthleteId], live, today);
                    matches.Add(new(RiskRuleTypes.AtRiskAttendanceDrop, episode, AppClock.StartOfDayUtc(today.AddDays(1 - RetentionRules.DropRecentDays)),
                        $"Attendance dropped: {rates.Recent:0.#} a week in the last 2 weeks, usually {rates.Usual:0.#} ({rates.Recent / rates.Usual:P0} of usual)"));
                }
            }

            if (live is not null)
            {
                var keys = RetentionRules.Split(live.EpisodeKey, RetentionRules.EpisodeSeparator);
                if (matches.Any(m => keys.Contains(m.Episode)))
                {
                    Apply(live, matches, keys);   // still the same situation (a second reason may have joined)
                    continue;
                }
                live.Status = RetentionFlagStatuses.Resolved;
                live.ResolvedAt = AppClock.UtcNow;
                live.Outcome = left.Contains(a.AthleteId) ? RetentionOutcomes.MembershipCancelled : Outcome(live, a, status, lastIn, unpaid[a.AthleteId].Select(c => c.ChargeId).ToHashSet());
                resolved++;
            }
            var seen = flags[a.AthleteId].SelectMany(f => RetentionRules.Split(f.EpisodeKey, RetentionRules.EpisodeSeparator)).ToHashSet();
            if (matches.Any(m => !seen.Contains(m.Episode))) toOpen.Add((a, matches));
        }
        if (resolved > 0 || db.ChangeTracker.HasChanges()) db.SaveChanges();   // closed flags first: one live flag per athlete

        foreach (var (athlete, matches) in toOpen)
        {
            var flag = new RetentionFlag { AthleteId = athlete.AthleteId, Status = RetentionFlagStatuses.Open, OpenedOn = today };
            Apply(flag, matches, []);
            db.RetentionFlags.Add(flag);
            EmailAutomationService.OnFlagOpened(db, Session, athlete, flag, matches.Min(m => m.EpisodeStart),
                lastIn.TryGetValue(athlete.AthleteId, out var at) ? at : null);
            opened++;
        }
        if (opened > 0) db.SaveChanges();
        return new RetentionRun(opened, resolved);
    }

    /// <summary>
    /// The episode of an attendance drop: the one already being watched, or one that closed within the last
    /// 4 weeks (so a dismissed drop is not reopened the next day), otherwise a new one starting today.
    /// </summary>
    private static string DropEpisode(IEnumerable<RetentionFlag> athleteFlags, RetentionFlag? live, DateOnly today)
    {
        static IEnumerable<string> Drops(RetentionFlag f) =>
            RetentionRules.Split(f.EpisodeKey, RetentionRules.EpisodeSeparator).Where(e => e.StartsWith("drop:"));
        if (live is not null && Drops(live).FirstOrDefault() is { } watched) return watched;
        var recent = athleteFlags.Where(f => f != live && f.ResolvedAt is { } at && today.DayNumber - AppClock.ToLocalDate(at).DayNumber < RetentionRules.DropQuietDays)
            .OrderByDescending(f => f.ResolvedAt).SelectMany(Drops).FirstOrDefault();
        return recent ?? RetentionRules.DropEpisode(today);
    }

    private static void Apply(RetentionFlag flag, List<Match> matches, IReadOnlyCollection<string> knownEpisodes)
    {
        var reasons = string.Join(RetentionRules.ReasonSeparator, matches.Select(m => m.Code));
        var text = string.Join(" · ", matches.Select(m => m.Text));
        var episodes = string.Join(RetentionRules.EpisodeSeparator, knownEpisodes.Union(matches.Select(m => m.Episode)));
        if (episodes.Length > 300) episodes = string.Join(RetentionRules.EpisodeSeparator, matches.Select(m => m.Episode));
        if (flag.ReasonCode != reasons) flag.ReasonCode = reasons;
        if (flag.FlagReason != text) flag.FlagReason = text;
        if (flag.EpisodeKey != episodes) flag.EpisodeKey = episodes;
    }

    /// <summary>Why the flag no longer applies: came back, renewed, settled, or nothing of the kind (not a recovery).</summary>
    private static string Outcome(RetentionFlag flag, Athlete a, string status, Dictionary<Guid, DateTime> lastIn, HashSet<Guid> unpaidCharges)
    {
        var episodes = RetentionRules.Split(flag.EpisodeKey, RetentionRules.EpisodeSeparator);
        var absent = episodes.Where(e => e.StartsWith("absent:")).ToList();
        var lapsed = episodes.Where(e => e.StartsWith("expired:")).ToList();
        var owed = episodes.Where(e => e.StartsWith("unpaid:")).ToList();
        var dropped = episodes.Any(e => e.StartsWith("drop:"));
        var returned = (absent.Count > 0 && lastIn.TryGetValue(a.AthleteId, out var last) && !absent.Contains(RetentionRules.AbsenceEpisode(AppClock.ToLocalDate(last))))
            // a drop closes when the rate is back up, which needs check-ins after the flag opened
            || (dropped && status == MembershipStatuses.Active && lastIn.TryGetValue(a.AthleteId, out var since) && AppClock.ToLocalDate(since) >= flag.OpenedOn);
        var renewed = lapsed.Count > 0 && status == MembershipStatuses.Active && a.MembershipExpiryDate is { } expiry && !lapsed.Contains(RetentionRules.LapseEpisode(expiry));
        var settled = owed.Count > 0 && owed.All(e => !unpaidCharges.Any(id => RetentionRules.UnpaidEpisode(id) == e));
        return (returned, renewed) switch
        {
            (true, true) => RetentionOutcomes.ReturnedAndRenewed,
            (true, false) => RetentionOutcomes.Returned,
            (false, true) => RetentionOutcomes.Renewed,
            _ => settled ? RetentionOutcomes.Settled : RetentionOutcomes.NoLongerMatches
        };
    }

    // ------------------------------------------------------------------ the screen

    public List<RetentionFlagItem> List(RetentionFilter filter)
    {
        if (!CanView) return new();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var query = db.RetentionFlags.AsNoTracking().Include(f => f.Athlete).AsQueryable();
        if (filter.Status == RetentionViews.Live) query = query.Where(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken);
        else if (filter.Status != RetentionViews.All) query = query.Where(f => f.Status == filter.Status);
        if (filter.Reason is { } reason) query = query.Where(f => f.ReasonCode.Contains(reason));
        if (Clean(filter.Search) is { } q) query = query.Where(f => (f.Athlete!.FirstName + " " + f.Athlete.LastName).Contains(q));
        var flags = query.ToList();
        var lastIn = SessionCounter.LastLetIn(db);
        string[] kinds = [EmailTemplateTypes.AtRiskCheckIn, EmailTemplateTypes.AbsenceFollowUp, EmailTemplateTypes.MembershipExpired];
        var athleteIds = flags.Select(f => f.AthleteId).Distinct().ToList();
        var emails = db.EmailLogs.AsNoTracking()
            .Where(e => e.RecipientType == EmailRecipientTypes.Athlete && kinds.Contains(e.TemplateType)).WhereIn(e => e.RecipientId, athleteIds)
            .Select(e => new { e.EmailId, e.RecipientId, e.Status, e.CreatedAt, e.SourceKey }).ToList().ToLookup(e => e.RecipientId);

        return flags
            .OrderBy(f => f.Status == RetentionFlagStatuses.Open ? 0 : f.Status == RetentionFlagStatuses.ActionTaken ? 1 : 2)
            .ThenByDescending(f => f.OpenedOn).ThenBy(f => f.Athlete!.LastName)
            .Select(f =>
            {
                var a = f.Athlete!;
                var episodes = RetentionRules.Split(f.EpisodeKey, RetentionRules.EpisodeSeparator);
                var email = emails[f.AthleteId]
                    .Where(e => e.SourceKey == $"flag:{f.FlagId:N}" || (e.SourceKey is { } k && episodes.Contains(k)))
                    .OrderByDescending(e => e.CreatedAt).FirstOrDefault();
                DateTime? last = lastIn.TryGetValue(f.AthleteId, out var at) ? at : null;
                var live = RetentionFlagStatuses.Live.Contains(f.Status);
                var age = today.DayNumber - f.OpenedOn.DayNumber;
                return new RetentionFlagItem
                {
                    FlagId = f.FlagId,
                    AthleteId = f.AthleteId,
                    IsLive = live,
                    EmailId = email?.EmailId,
                    Athlete = a.FullName,
                    Reason = f.FlagReason,
                    LastCheckIn = last is { } l ? AppClock.FormatDate(l) : "None yet",
                    DaysAbsent = (today.DayNumber - (last is { } l2 ? AppClock.ToLocalDate(l2) : a.EnrollmentDate).DayNumber).ToString(),
                    Membership = $"{MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today)}, {AppClock.FormatDate(a.MembershipExpiryDate)}",
                    Flagged = AppClock.FormatDate(f.OpenedOn) + (live ? age == 0 ? " (today)" : $" ({age} day{(age == 1 ? "" : "s")})" : ""),
                    Status = live ? Labels.RetentionStatus(f.Status)
                        : f.Status == RetentionFlagStatuses.Dismissed ? "Dismissed" : $"Resolved: {Labels.RetentionOutcome(f.Outcome)}",
                    Email = email is null ? "" : Labels.EmailStatus(email.Status),
                    LastAction = f.ActionBy is { } by ? $"{lookups.UserName(by)}, {AppClock.FormatDate(f.ActionAt)}" : "",
                    Details = string.Join("\r\n\r\n", new[]
                    {
                        f.FlagReason,
                        f.ActionNotes is { Length: > 0 } notes ? "Actions:\r\n" + notes : "",
                        f.Status == RetentionFlagStatuses.Dismissed ? $"Dismissed by {lookups.UserName(f.ResolvedBy)} on {AppClock.FormatDateTime(f.ResolvedAt)}: {f.ResolutionNotes}" : "",
                        f.Status == RetentionFlagStatuses.Resolved ? $"Closed on {AppClock.FormatDateTime(f.ResolvedAt)}: {Labels.RetentionOutcome(f.Outcome)}" : ""
                    }.Where(s => s.Length > 0))
                };
            }).ToList();
    }

    public RetentionCounts Counts()
    {
        if (!CanView) return new(0, 0, new());
        using var db = Databases.Branch();
        var live = db.RetentionFlags.AsNoTracking().Where(f => f.Status == RetentionFlagStatuses.Open || f.Status == RetentionFlagStatuses.ActionTaken)
            .Select(f => new { f.Status, f.ReasonCode }).ToList();
        return new(live.Count(f => f.Status == RetentionFlagStatuses.Open), live.Count(f => f.Status == RetentionFlagStatuses.ActionTaken),
            live.SelectMany(f => RetentionRules.Split(f.ReasonCode, RetentionRules.ReasonSeparator)).GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count()));
    }

    /// <summary>The rules in words, for the screen's subtitle ("No attendance: 7 days · …").</summary>
    public string RulesText()
    {
        using var db = Databases.Branch();
        var rules = db.RiskRuleConfigs.AsNoTracking().Where(r => r.IsActive && RiskRuleTypes.AtRisk.Contains(r.RuleType)).ToList()
            .OrderBy(r => Array.IndexOf(RiskRuleTypes.AtRisk, r.RuleType))
            .Select(r => $"{r.Name ?? Labels.AtRiskRule(r.RuleType)} (" +
                         (r.RuleType == RiskRuleTypes.AtRiskAttendanceDrop ? $"below {r.ThresholdValue:0}% of usual" : $"{r.ThresholdValue:0} day{(r.ThresholdValue == 1 ? "" : "s")}") + ")").ToList();
        if (rules.Count > 0 && db.RiskRuleConfigs.AsNoTracking().FirstOrDefault(r => r.IsActive && r.RuleType == RiskRuleTypes.AtRiskStopAfter) is { } stop)
            rules.Add($"not after {stop.ThresholdValue:0} days away");
        return rules.Count == 0 ? "No at-risk rule is switched on (Business Management → Catalog → At-risk rules)." : "Rules: " + string.Join(" · ", rules) + ". Edited in Business Management → Catalog → At-risk rules.";
    }

    /// <summary>The kinds of action staff can log, for the dropdown.</summary>
    public static List<ListOption> ActionTypes() => ListOption.FromCodes(RetentionActionTypes.All, Labels.RetentionActionType);

    /// <summary>
    /// Records what staff did (call, message, visit...), typed so the club can later see which responses bring
    /// athletes back. The flag stays watched until the athlete recovers.
    /// </summary>
    public OperationResult LogAction(Guid flagId, string notes) => LogAction(flagId, RetentionActionTypes.Other, notes);

    public OperationResult LogAction(Guid flagId, string actionType, string notes, Guid? campaignId = null)
    {
        if (DenyManagerWrite(Features.RetentionActions, "log a retention action") is { } denied) return denied;
        if (!RetentionActionTypes.All.Contains(actionType)) return OperationResult.Fail("Choose what was done.");
        if (Clean(notes) is not { } text) return OperationResult.Fail("Notes are required: say what was done.");
        if (InputRules.Text(text, "Notes", 1000, minLetters: 3) is { } badNotes) return OperationResult.Fail(badNotes);
        using var db = Databases.Branch();
        var flag = db.RetentionFlags.Include(f => f.Athlete).FirstOrDefault(f => f.FlagId == flagId);
        if (flag is null) return OperationResult.Fail("Flag not found.");
        if (!RetentionFlagStatuses.Live.Contains(flag.Status)) return OperationResult.Fail($"This flag is already {Labels.RetentionStatus(flag.Status).ToLowerInvariant()}.");
        var now = AppClock.UtcNow;
        var kind = actionType == RetentionActionTypes.Other ? "" : $"[{Labels.RetentionActionType(actionType)}] ";
        var entry = $"{AppClock.FormatDateTime(now)}, {Session.FullName}: {kind}{text}";
        var all = string.IsNullOrEmpty(flag.ActionNotes) ? entry : entry + "\r\n" + flag.ActionNotes;   // newest first
        flag.ActionNotes = all.Length > 2000 ? all[..2000] : all;
        flag.ActionBy = Session.UserId;
        flag.ActionAt = now;
        flag.Status = RetentionFlagStatuses.ActionTaken;
        db.RetentionActions.Add(new RetentionAction
        {
            FlagId = flagId, AthleteId = flag.AthleteId, ActionType = actionType, Notes = text,
            ActionAt = now, ActionBy = Session.UserId, CampaignId = campaignId
        });
        Audit(db, AuditActions.RetentionAction, nameof(RetentionFlag), flagId, $"{flag.Athlete!.FullName}: {kind}{text}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>A person decides the flag needs nothing more (e.g. moved away). Not opened again for the same absence or lapse.</summary>
    public OperationResult Dismiss(Guid flagId, string reason)
    {
        if (DenyManagerWrite(Features.RetentionActions, "dismiss a retention flag") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to dismiss a flag.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var flag = db.RetentionFlags.Include(f => f.Athlete).FirstOrDefault(f => f.FlagId == flagId);
        if (flag is null) return OperationResult.Fail("Flag not found.");
        if (!RetentionFlagStatuses.Live.Contains(flag.Status)) return OperationResult.Fail($"This flag is already {Labels.RetentionStatus(flag.Status).ToLowerInvariant()}.");
        flag.Status = RetentionFlagStatuses.Dismissed;
        flag.ResolvedAt = AppClock.UtcNow;
        flag.ResolvedBy = Session.UserId;
        flag.Outcome = RetentionOutcomes.Dismissed;
        flag.ResolutionNotes = why.Length > 2000 ? why[..2000] : why;
        Audit(db, AuditActions.RetentionDismiss, nameof(RetentionFlag), flagId, $"{flag.Athlete!.FullName}: {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
