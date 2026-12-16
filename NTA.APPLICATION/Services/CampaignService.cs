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
/// Retention Insights → Campaigns (Lab 2 revision, 2026-12-03). A campaign is a planned response to a group,
/// started from evidence (an opportunity), with its result MEASURED rather than assumed:
///   - Draft → Start: the group's own earlier rate is fixed as the baseline; a random fifth can be held back
///     (no email) to compare with; one email draft per reachable person goes to Leads → Emails, where a person
///     reviews and sends it (never automatic).
///   - Active: results are worked out live from the records (renewals, check-ins, conversions, promo use).
///   - Ended (by hand, or automatically once its measuring window is over): each target's outcome is kept.
///   - Cancelled (reason required): its unsent drafts are discarded.
/// QA round (2026-12-16): a campaign is also planned from scratch or from a report finding, for an audience rule
/// (everyone, members who match filters, leads, or chosen athletes; see CampaignAudience), and can carry an offer that
/// only its people may use (Promo.Eligibility = CampaignOnly, enforced at registration and at the payment counter).
/// </summary>
public sealed class CampaignService : ServiceBase
{
    public CampaignService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.RetentionInsights);
    public bool CanWrite => CanView && Session.CanWrite(Features.RetentionInsights);

    /// <summary>A hold-out is only kept with at least this many targets (smaller groups can't spare one).</summary>
    public const int MinForHoldOut = 20;
    public const double HoldOutShare = 0.2;
    public const int MaxTargets = 500;

    private static string Pct(double share) => $"{share * 100:0}%";

    private static string? Cut(string? text, int max) => text is null ? null : text.Length > max ? text[..max] : text;

    /// <summary>
    /// The suggested email for each goal. Placeholders: {Recipient}, {FirstName}, {ClubName}, {PromoLine} (the offer in a
    /// sentence, or nothing), {OfferName}, {OfferValue} ("20% off") and {OfferEnds} (the last day it can be used).
    /// </summary>
    public static (string Subject, string Body) DefaultText(string goal)
    {
        var nl = Environment.NewLine;
        return goal switch
        {
            CampaignGoals.Renewal => ("Your membership at {ClubName}",
                $"Hi {{Recipient}},{nl}{nl}Your membership ends soon. We'd love to keep training with you: renew at the front desk or reply to this email.{{PromoLine}}{nl}{nl}See you on the mat,{nl}{{ClubName}}"),
            CampaignGoals.WinBack => ("We miss you at {ClubName}",
                $"Hi {{Recipient}},{nl}{nl}It's been a while since your membership ended, and the team misses you. Come back for a class this week.{{PromoLine}}{nl}{nl}{{ClubName}}"),
            CampaignGoals.Conversion => ("Try a free class at {ClubName}",
                $"Hi {{Recipient}},{nl}{nl}Thanks for your interest in {{ClubName}}. Book a free trial class: just reply with a day that suits you.{{PromoLine}}{nl}{nl}{{ClubName}}"),
            CampaignGoals.AtRisk => ("Checking in from {ClubName}",
                $"Hi {{Recipient}},{nl}{nl}We noticed we haven't seen you as often lately. Is everything all right? If the class times no longer work for you, tell us and we'll help.{{PromoLine}}{nl}{nl}{{ClubName}}"),
            _ => ("Something for you at {ClubName}",
                $"Hi {{Recipient}},{nl}{nl}A quieter month is coming, and we'd love to keep your training going.{{PromoLine}}{nl}{nl}{{ClubName}}")
        };
    }

    /// <summary>
    /// The offers a campaign starting on <paramref name="start"/> can carry: active promos valid on its first day,
    /// campaign-only offers first, each with its terms in a few words.
    /// </summary>
    public List<CampaignOffer> OfferChoices(DateOnly start) =>
        LoadLookups().Promos
            .Where(p => p.IsActive && (p.ValidFrom is null || p.ValidFrom <= start) && (p.ValidTo is null || p.ValidTo >= start))
            .OrderBy(p => p.Eligibility == PromoEligibility.CampaignOnly ? 0 : 1).ThenBy(p => p.Name)
            .Select(p => new CampaignOffer(p.PromoId, $"{p.Name}: {TenantLookups.PromoValue(p)}", CatalogService.OfferTerms(p),
                p.Eligibility == PromoEligibility.CampaignOnly, p.ValidFrom, p.ValidTo))
            .ToList();

    /// <summary>"Summer welcome back: 20% off · memberships only · campaign people only · until Dec 31, 2026".</summary>
    public static string OfferText(DOMAIN.Entities.Club.Promo p, DateOnly? campaignEnd = null) =>
        $"{p.Name}: {CatalogService.OfferTerms(p)}" + (p.ValidTo is { } to
            ? (campaignEnd is { } end && to < end ? " · ends before the campaign: " : " · until ") + AppClock.FormatDate(to) : "");

    /// <summary>The campaign planner's lists (read once, in the background, when it opens).</summary>
    public CampaignPlannerChoices PlannerChoices()
    {
        var lookups = LoadLookups();
        return new CampaignPlannerChoices
        {
            Plans = ListOption.WithAll(lookups.PlanFilterOptions(), "Any plan"),
            Belts = ListOption.WithAll(lookups.BeltRankOptions(), "Any belt"),
            AgeGroups = ListOption.WithAll(lookups.AgeCategoryOptions(), "Any age group"),
            LeadStatuses = ListOption.WithAll(ListOption.FromCodes([LeadStatuses.New, LeadStatuses.Contacted, LeadStatuses.FollowUp, LeadStatuses.Lost], Labels.LeadStatus),
                "Open (new, contacted, follow-up)"),
            LeadSources = ListOption.WithAll(ListOption.FromCodes(LeadSources.All, Labels.LeadSource), "Any source"),
            CanAddOffers = Session.IsAdmin && Session.CanWrite(Features.Catalog)
        };
    }

    /// <summary>The goal's usual group (the wizard's starting point).</summary>
    public static AudienceRule AudienceFor(string goal) => CampaignAudience.ForGoal(goal);

    /// <summary>
    /// Who an audience rule finds today, for the wizard's live count and its "See who" list. With
    /// <paramref name="only"/>, just those people (athletes chosen one by one, or an opportunity's group).
    /// </summary>
    public OperationResult<AudiencePreview> Preview(AudienceRule rule, DateOnly start, IReadOnlyCollection<Guid>? only = null)
    {
        if (!CanView) return OperationResult<AudiencePreview>.Fail("Retention Insights is not available to you.");
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var people = CampaignAudience.Resolve(db, lookups, rule, start, AppClock.Today);
        if (only is not null || rule.Kind == AudienceKinds.Chosen)
        {
            var ids = only?.ToHashSet() ?? [];
            people = people.Where(p => ids.Contains(p.Id)).ToList();
        }
        return OperationResult<AudiencePreview>.Ok(new AudiencePreview
        {
            Count = people.Count,
            Reachable = people.Count(p => p.Reachable),
            Text = CampaignAudience.Describe(rule, lookups, start, people.Count),
            Summary = CampaignAudience.Summary(people),
            People = people.Select(p => new AudiencePerson { Id = p.Id, Name = p.Name, Membership = p.Membership, Belt = p.Belt, EmailNote = p.EmailNote }).ToList()
        });
    }

    /// <summary>Every athlete who can be chosen one by one (members, active or ended; never suspended).</summary>
    public List<AudiencePerson> ChoosablePeople() =>
        Preview(new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Any }, AppClock.Today) is { Succeeded: true } r ? r.Value!.People : new();

    /// <summary>The outcomes that count as success for a goal.</summary>
    public static string[] Successes(string goal) => goal switch
    {
        CampaignGoals.Renewal => [CampaignOutcomes.Renewed, CampaignOutcomes.UsedPromo],
        CampaignGoals.WinBack or CampaignGoals.AtRisk => [CampaignOutcomes.Renewed, CampaignOutcomes.Returned, CampaignOutcomes.UsedPromo],
        CampaignGoals.Conversion => [CampaignOutcomes.Converted],
        _ => [CampaignOutcomes.UsedPromo, CampaignOutcomes.Renewed]
    };

    /// <summary>What success means for a goal, in a few words ("renewed", "became athletes").</summary>
    public static string SuccessText(string goal) => goal switch
    {
        CampaignGoals.Renewal => "renewed",
        CampaignGoals.WinBack => "came back or renewed",
        CampaignGoals.Conversion => "became athletes",
        CampaignGoals.AtRisk => "came back or renewed",
        _ => "renewed or used the offer"
    };

    // ------------------------------------------------------------------ records → outcomes

    private sealed class Records
    {
        public required ILookup<Guid, (DateOnly On, Guid? PromoId)> Memberships { get; init; }
        public required ILookup<Guid, (DateOnly On, Guid PromoId)> PromoUses { get; init; }
        public required Dictionary<Guid, DateOnly[]> LetIns { get; init; }
        public required Dictionary<Guid, DateOnly> Converted { get; init; }

        public static Records Load(BranchDbContext db)
        {
            var charges = db.Charges.AsNoTracking().Where(c => c.Status != ChargeStatuses.Void)
                .Select(c => new { c.AthleteId, c.ChargeType, c.CreatedAt, c.PromoId }).ToList();
            var converted = db.Leads.AsNoTracking().Where(l => l.Status == LeadStatuses.Converted && l.ConvertedAthleteId != null)
                .Select(l => new { l.LeadId, l.ConvertedAthlete!.EnrollmentDate }).ToList();
            return new Records
            {
                Memberships = charges.Where(c => c.ChargeType == ChargeTypes.Membership).ToLookup(c => c.AthleteId, c => (AppClock.ToLocalDate(c.CreatedAt), c.PromoId)),
                PromoUses = charges.Where(c => c.PromoId != null).ToLookup(c => c.AthleteId, c => (AppClock.ToLocalDate(c.CreatedAt), c.PromoId!.Value)),
                LetIns = SessionCounter.LetInDays(db).ToDictionary(kv => kv.Key, kv => kv.Value.OrderBy(d => d).ToArray()),
                Converted = converted.ToDictionary(x => x.LeadId, x => x.EnrollmentDate)
            };
        }
    }

    /// <summary>What a target did within the measuring window (up to <paramref name="until"/>), or (null, null) for nothing yet.</summary>
    private static (string? Outcome, DateOnly? On) Measure(Campaign c, CampaignTarget t, Records r, DateOnly until)
    {
        var from = c.StartDate;
        var to = c.StartDate.AddDays(c.MeasureDays);
        if (until < to) to = until;
        bool In(DateOnly d) => d >= from && d <= to;
        if (t.RecipientType == EmailRecipientTypes.Lead)
            return r.Converted.TryGetValue(t.RecipientId, out var on) && In(on) ? (CampaignOutcomes.Converted, on) : (null, null);

        var allowed = Successes(c.Goal);
        DateOnly? promo = c.PromoId is { } pid ? r.PromoUses[t.RecipientId].Where(p => p.PromoId == pid && In(p.On)).Select(p => (DateOnly?)p.On).Min() : null;
        if (promo is not null && allowed.Contains(CampaignOutcomes.UsedPromo)) return (CampaignOutcomes.UsedPromo, promo);
        var renewed = r.Memberships[t.RecipientId].Where(m => In(m.On)).Select(m => (DateOnly?)m.On).Min();
        if (renewed is not null && allowed.Contains(CampaignOutcomes.Renewed)) return (CampaignOutcomes.Renewed, renewed);
        if (allowed.Contains(CampaignOutcomes.Returned) && r.LetIns.TryGetValue(t.RecipientId, out var days) && days.FirstOrDefault(In) is var back && back != default)
            return (CampaignOutcomes.Returned, back);
        return (null, null);
    }

    private static CampaignResult Result(Campaign c, IReadOnlyCollection<CampaignTarget> targets, Records? r, DateOnly today)
    {
        var final = c.Status == CampaignStatuses.Ended;
        var started = c.Status is CampaignStatuses.Active or CampaignStatuses.Ended;
        string? OutcomeOf(CampaignTarget t) => final ? t.Outcome : started && r is not null ? Measure(c, t, r, today).Outcome : null;
        var success = Successes(c.Goal);
        var group = targets.Where(t => !t.InHoldOut).ToList();
        var held = targets.Where(t => t.InHoldOut).ToList();
        var won = group.Count(t => OutcomeOf(t) is { } o && success.Contains(o));
        var heldWon = held.Count(t => OutcomeOf(t) is { } o && success.Contains(o));
        double? rate = started && group.Count > 0 ? (double)won / group.Count : null;
        double? heldRate = started && held.Count > 0 ? (double)heldWon / held.Count : null;
        double? baseline = c.BaselineRate is { } b ? (double)b : null;
        if (!started)
            return new(targets.Count, group.Count, held.Count, 0, 0, null, null, baseline, false,
                c.Status == CampaignStatuses.Cancelled ? "Cancelled before it started." : "Not started yet.");

        var text = $"{won} of {group.Count} in the group {SuccessText(c.Goal)} ({Pct(rate ?? 0)})";
        if (baseline is { } before)
        {
            var diff = (rate ?? 0) - before;
            text += $"; before the campaign: {Pct(before)} ({(diff >= 0 ? "+" : "−")}{Math.Abs(diff) * 100:0} points)";
        }
        if (heldRate is { } hr) text += $". Held back (no email): {heldWon} of {held.Count} ({Pct(hr)})";
        text += ".";
        if (group.Count < 20) text += " Small group: read it as a signal, not proof.";
        if (!final)
        {
            var until = c.StartDate.AddDays(c.MeasureDays);
            text += c.Status == CampaignStatuses.Cancelled ? " Cancelled; counted up to today." : $" Still measuring until {AppClock.FormatDate(until)}.";
        }
        return new(targets.Count, group.Count, held.Count, won, heldWon, rate, heldRate, baseline, final, text);
    }

    // ------------------------------------------------------------------ baseline (fixed at start)

    /// <summary>Earlier dates the group is rebuilt on: a month apart, each with its whole measuring window before the start.</summary>
    private static IEnumerable<DateOnly> Earlier(DateOnly start, int measure) => Enumerable.Range(0, 4).Select(k => start.AddDays(-measure - 30 * k));

    private static bool TrainingLess(RetentionHistory h, Athlete a, DateOnly asOf) =>
        RetentionRules.IsDrop(RetentionRules.AttendanceRates(h.Days(a.AthleteId), asOf, a.EnrollmentDate), 70);

    /// <summary>
    /// The group's own rate before the campaign, LIKE FOR LIKE: the same kind of group (same selection as the opportunity:
    /// lapsed like these, due soon and training less, on this plan, from this lead source, flagged for this reason) is rebuilt
    /// on four earlier dates a month apart, and what it did in the following measuring window without a campaign is counted.
    /// </summary>
    private (decimal? Rate, string Text) Baseline(BranchDbContext db, Campaign c, IReadOnlyCollection<CampaignTarget> targets)
    {
        var start = c.StartDate;
        var measure = c.MeasureDays;
        var h = RetentionHistory.Load(db, LoadLookups(), start);
        var dates = Earlier(start, measure).ToList();
        var athletes = h.Athletes.ToDictionary(a => a.AthleteId);
        var ids = targets.Select(t => t.RecipientId).ToHashSet();
        int n = 0, yes = 0;
        (decimal?, string) Result(string what) =>
            n < 5 ? (null, $"Not enough comparable history before the campaign ({n} {what}).")
                  : (Math.Round((decimal)yes / n, 4), $"Before: on {dates.Count} earlier dates a month apart, {yes} of {n} {what} ({Pct((double)yes / n)}), without a campaign.");
        switch (c.Goal)
        {
            case CampaignGoals.WinBack:
                foreach (var r in dates)
                    foreach (var e in h.AllEpisodes.Where(e => e.Left && !e.Cancelled && e.End >= r.AddDays(-60) && e.End < r && (e.Next is null || e.Next.Start > r)))
                    {
                        n++;
                        if (e.Next is { } next && next.Start <= r.AddDays(measure)) yes++;
                    }
                return Result($"members lapsed like these came back within {measure} days");

            case CampaignGoals.Conversion:
            {
                var leads = db.Leads.AsNoTracking().Select(l => new { l.LeadId, l.Source, l.CreatedAt, Enrolled = l.ConvertedAthlete == null ? (DateOnly?)null : l.ConvertedAthlete.EnrollmentDate }).ToList();
                var sources = leads.Where(l => ids.Contains(l.LeadId)).Select(l => l.Source).Distinct().ToList();
                var oneSource = c.OpportunityCode == OpportunityCodes.WeakLeadSource && sources.Count == 1 ? sources[0] : null;
                foreach (var r in dates)
                    foreach (var l in leads.Where(l => AppClock.ToLocalDate(l.CreatedAt) is var d && d >= r.AddDays(-30) && d < r && (l.Enrolled is null || l.Enrolled >= r)
                                                       && (oneSource is null || l.Source == oneSource)))
                    {
                        n++;
                        if (l.Enrolled is { } e && e <= r.AddDays(measure)) yes++;
                    }
                return Result($"open leads{(oneSource is null ? "" : $" from {Labels.LeadSource(oneSource)}")} became athletes within {measure} days");
            }

            case CampaignGoals.AtRisk:
            {
                var flags = db.RetentionFlags.AsNoTracking().Select(f => new { f.AthleteId, f.ReasonCode, f.OpenedOn, f.ResolvedAt, f.Outcome, f.Status }).ToList();
                var reasons = flags.Where(f => ids.Contains(f.AthleteId) && RetentionFlagStatuses.Live.Contains(f.Status))
                    .SelectMany(f => RetentionRules.Split(f.ReasonCode, RetentionRules.ReasonSeparator)).GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
                string[] recovered = [RetentionOutcomes.Returned, RetentionOutcomes.Renewed, RetentionOutcomes.ReturnedAndRenewed, RetentionOutcomes.Settled];
                foreach (var r in dates)
                    foreach (var f in flags.Where(f => f.OpenedOn <= r && (f.ResolvedAt is null || AppClock.ToLocalDate(f.ResolvedAt.Value) > r)
                                                       && (reasons is null || RetentionRules.Split(f.ReasonCode, RetentionRules.ReasonSeparator).Contains(reasons))))
                    {
                        n++;
                        if (f.ResolvedAt is { } at && recovered.Contains(f.Outcome) && AppClock.ToLocalDate(at) <= r.AddDays(measure)) yes++;
                    }
                return Result($"athletes flagged{(reasons is null ? "" : $" for \"{Labels.AtRiskRule(reasons)}\"")} recovered within {measure} days");
            }

            default:   // Renewal and Seasonal: memberships due soon, renewed within 7 days of their end
            {
                var targetAthletes = ids.Where(athletes.ContainsKey).Select(id => athletes[id]).ToList();
                var plans = targetAthletes.Select(a => a.MembershipPlanId).Distinct().ToList();
                var onePlan = c.OpportunityCode == OpportunityCodes.PlanSlipping && plans.Count == 1 ? plans[0] : null;
                var lessOnly = c.OpportunityCode == OpportunityCodes.RenewalRisk && targetAthletes.Count > 0 && targetAthletes.All(a => TrainingLess(h, a, start));
                var window = onePlan is null ? 14 : 30;
                foreach (var r in dates)
                    foreach (var e in h.AllEpisodes.Where(e => e.End >= r && e.End <= r.AddDays(window)
                                                              && (onePlan is null || e.Period.Charge.MembershipPlanId == onePlan)
                                                              && (!lessOnly || TrainingLess(h, e.Athlete, r))))
                    {
                        n++;
                        if (!e.Left) yes++;
                    }
                var who = onePlan is { } plan ? $"memberships on {LoadLookups().PlanName(plan)} due within 30 days" : lessOnly ? "memberships due within 14 days, of athletes training less than usual" : "memberships due within 14 days";
                return Result($"{who} were renewed");
            }
        }
    }

    // ------------------------------------------------------------------ the screen

    /// <summary>Ends active campaigns whose measuring window is over (run when the tab opens). Returns how many.</summary>
    public int Refresh()
    {
        if (!Session.CanWrite(Features.RetentionInsights) || !Session.HasAtLeast(UserRoles.Manager)) return 0;
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var due = db.Campaigns.Where(c => c.Status == CampaignStatuses.Active).ToList()
            .Where(c => today > c.StartDate.AddDays(c.MeasureDays) && today > c.EndDate).ToList();
        if (due.Count == 0) return 0;
        var records = Records.Load(db);
        foreach (var c in due) Close(db, c, records, today, automatic: true);
        db.SaveChanges();
        return due.Count;
    }

    public List<CampaignItem> List()
    {
        if (!CanView) return new();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var campaigns = db.Campaigns.AsNoTracking().Include(c => c.Targets).ToList();
        var records = campaigns.Any(c => c.Status is CampaignStatuses.Active or CampaignStatuses.Cancelled) ? Records.Load(db) : null;
        return campaigns
            .OrderBy(c => c.Status == CampaignStatuses.Active ? 0 : c.Status == CampaignStatuses.Draft ? 1 : 2).ThenByDescending(c => c.StartDate)
            .Select(c =>
            {
                var targets = c.Targets.Where(t => !t.IsDeleted).ToList();
                var result = Result(c, targets, records, today);
                return new CampaignItem
                {
                    CampaignId = c.CampaignId, StatusCode = c.Status,
                    Name = c.Name, Goal = Labels.CampaignGoal(c.Goal), Status = c.Status,
                    Dates = $"{AppClock.FormatDate(c.StartDate)} – {AppClock.FormatDate(c.EndDate)}",
                    Targets = $"{targets.Count} {(c.Audience == EmailRecipientTypes.Lead ? "leads" : "athletes")}" + (result.HeldBack > 0 ? $" ({result.HeldBack} held back)" : ""),
                    Result = result.Rate is { } r ? $"{Pct(r)} {SuccessText(c.Goal)}" + (result.Final ? "" : " so far") : "—",
                    Baseline = result.Baseline is { } b ? Pct(b) : c.Status == CampaignStatuses.Draft ? "Fixed at start" : "—"
                };
            }).ToList();
    }

    public OperationResult<CampaignDetail> Detail(Guid id)
    {
        if (!CanView) return OperationResult<CampaignDetail>.Fail("Retention Insights is not available to you.");
        var today = AppClock.Today;
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var c = db.Campaigns.AsNoTracking().Include(x => x.Targets).FirstOrDefault(x => x.CampaignId == id);
        if (c is null) return OperationResult<CampaignDetail>.Fail("Campaign not found.");
        var targets = c.Targets.Where(t => !t.IsDeleted).ToList();
        var records = Records.Load(db);
        var names = Names(db, targets);
        var key = $"campaign:{c.CampaignId:N}";
        var emails = db.EmailLogs.AsNoTracking().Where(e => e.SourceKey == key).Select(e => new { e.RecipientId, e.Status }).ToList()
            .GroupBy(e => e.RecipientId).ToDictionary(g => g.Key, g => g.First().Status);
        var started = c.Status is CampaignStatuses.Active or CampaignStatuses.Ended;
        var history = new List<string> { $"Created by {lookups.UserName(c.CreatedBy)} on {AppClock.FormatDateTime(c.CreatedAt)}." };
        if (c.StartedAt is { } s) history.Add($"Started by {lookups.UserName(c.StartedBy)} on {AppClock.FormatDateTime(s)}.");
        if (c.EndedAt is { } e2) history.Add(c.Status == CampaignStatuses.Cancelled ? $"Cancelled on {AppClock.FormatDateTime(e2)}: {c.CancelReason}" : $"Ended on {AppClock.FormatDateTime(e2)}.");
        var detail = new CampaignDetail
        {
            CampaignId = c.CampaignId, Name = c.Name, GoalCode = c.Goal, Goal = Labels.CampaignGoal(c.Goal), StatusCode = c.Status, Status = c.Status,
            Basis = c.Basis, Audience = c.AudienceText ?? (c.Audience == EmailRecipientTypes.Lead ? "Leads" : "Athletes"),
            Promo = lookups.Promo(c.PromoId) is { } offer ? OfferText(offer, c.EndDate) : "No offer", Subject = c.Subject ?? "", Body = c.Body ?? "",
            StartDate = c.StartDate, EndDate = c.EndDate, MeasureDays = c.MeasureDays, HoldOut = c.HoldOut,
            Baseline = c.BaselineText ?? (c.Status == CampaignStatuses.Draft ? "Fixed when the campaign starts, from the 90 days before." : "—"),
            History = string.Join("\r\n", history),
            Result = Result(c, targets, records, today),
            Targets = targets.Select(t =>
            {
                var (outcome, on) = c.Status == CampaignStatuses.Ended ? (t.Outcome, t.OutcomeOn) : started ? Measure(c, t, records, today) : (null, null);
                return new CampaignTargetItem
                {
                    RecipientId = t.RecipientId,
                    Name = names.GetValueOrDefault(t.RecipientId, "(removed)"),
                    Group = t.InHoldOut ? "Held back" : "Campaign",
                    Email = t.InHoldOut ? "Not emailed" : emails.TryGetValue(t.RecipientId, out var st) ? Labels.EmailStatus(st) : started ? "No email address" : "",
                    Outcome = started ? Labels.CampaignOutcome(outcome) : "",
                    On = on is { } d ? AppClock.FormatDate(d) : ""
                };
            }).OrderBy(t => t.Group).ThenBy(t => t.Name).ToList(),
            CanStart = CanWrite && c.Status == CampaignStatuses.Draft,
            CanEnd = CanWrite && c.Status == CampaignStatuses.Active,
            CanCancel = CanWrite && c.Status is CampaignStatuses.Draft or CampaignStatuses.Active
        };
        return OperationResult<CampaignDetail>.Ok(detail);
    }

    private static Dictionary<Guid, string> Names(BranchDbContext db, IReadOnlyCollection<CampaignTarget> targets)
    {
        var athleteIds = targets.Where(t => t.RecipientType == EmailRecipientTypes.Athlete).Select(t => t.RecipientId).ToList();
        var leadIds = targets.Where(t => t.RecipientType == EmailRecipientTypes.Lead).Select(t => t.RecipientId).ToList();
        var names = db.Athletes.AsNoTracking().WhereIn(a => a.AthleteId, athleteIds).ToList().ToDictionary(a => a.AthleteId, a => a.FullName);
        foreach (var l in db.Leads.AsNoTracking().WhereIn(l => l.LeadId, leadIds).ToList()) names[l.LeadId] = l.FullName;
        return names;
    }

    // ------------------------------------------------------------------ changes

    public OperationResult<Guid> Create(CampaignModel m)
    {
        if (DenyManagerWrite<Guid>(Features.RetentionInsights, "create a campaign") is { } denied) return denied;
        var errors = new List<string>();
        var name = Clean(m.Name);
        errors.AddIf(InputRules.Title(name, "Name", 150));
        if (!CampaignGoals.All.Contains(m.Goal)) errors.Add("Choose a goal.");
        var basis = Clean(m.Basis);
        if (basis is null) errors.Add("Say what the campaign is based on (the evidence).");
        else if (basis.Length > 2000) basis = basis[..2000];
        var audience = m.Rule is { } given && given.Kind != AudienceKinds.Opportunity ? given.RecipientType
            : m.Goal == CampaignGoals.Conversion ? EmailRecipientTypes.Lead : EmailRecipientTypes.Athlete;
        if (m.Goal == CampaignGoals.Conversion && audience != EmailRecipientTypes.Lead) errors.Add("A campaign to convert leads goes to leads: choose Leads under Who.");
        else if (m.Goal != CampaignGoals.Conversion && CampaignGoals.All.Contains(m.Goal) && audience == EmailRecipientTypes.Lead)
            errors.Add("Leads can only be in a campaign whose goal is to convert leads (success = they join).");
        if (m.Rule is { Kind: AudienceKinds.Members } r && r.Membership is AudienceMemberships.Ending or AudienceMemberships.Ended && r.Days is < 1 or > 365)
            errors.Add("Membership days: 1 to 365.");
        errors.AddIf(InputRules.Text(m.Subject, "Email subject", 300, required: true, multiline: false));
        errors.AddIf(InputRules.Text(m.Body, "Email text", 4000, required: true));
        var today = AppClock.Today;
        if (m.StartDate < today) errors.Add("The start date can't be in the past.");
        if (m.EndDate < m.StartDate) errors.Add("The end date can't be before the start date.");
        if (m.MeasureDays is < 7 or > 120) errors.Add("Measure results for 7 to 120 days.");
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var ids = m.Rule is { IsLive: true } live
            ? CampaignAudience.Resolve(db, lookups, live, m.StartDate, today).Select(p => p.Id).ToList()
            : m.TargetIds.Distinct().ToList();
        if (ids.Count == 0) errors.Add(m.Rule is { IsLive: true } ? "Nobody matches this group today: widen the rules under Who." : "The campaign has nobody in it.");
        if (ids.Count > MaxTargets) errors.Add($"At most {MaxTargets} people per campaign ({ids.Count} match): narrow the group under Who.");
        if (m.PromoId is { } promoId)
        {
            if (lookups.Promo(promoId) is not { IsActive: true } promo) errors.Add("The chosen offer is not an active promo.");
            else if (promo.ValidFrom is { } from && from > m.StartDate) errors.Add($"The offer starts on {AppClock.FormatDate(from)}, after the campaign starts.");
            else if (promo.ValidTo is { } to && to < m.EndDate) errors.Add($"The offer ends on {AppClock.FormatDate(to)}, before the campaign ends: end the campaign by then, or choose another offer.");
        }
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        var known = audience == EmailRecipientTypes.Lead
            ? db.Leads.AsNoTracking().WhereIn(l => l.LeadId, ids).Select(l => l.LeadId).ToList()
            : db.Athletes.AsNoTracking().WhereIn(a => a.AthleteId, ids).Select(a => a.AthleteId).ToList();
        if (known.Count == 0) return OperationResult<Guid>.Fail("None of the chosen people were found.");
        var rule = m.Rule ?? new AudienceRule { Kind = AudienceKinds.Opportunity };
        var campaign = new Campaign
        {
            Name = name!, Goal = m.Goal, Basis = basis!, OpportunityCode = m.OpportunityCode, Audience = audience, PromoId = m.PromoId,
            AudienceRule = rule.Kind == AudienceKinds.Opportunity ? null : CampaignAudience.Save(rule),
            AudienceText = Cut(rule.Kind == AudienceKinds.Opportunity ? null : CampaignAudience.Describe(rule, lookups, m.StartDate, known.Count), 500),
            FindingCode = Cut(m.FindingCode, 40),
            Subject = m.Subject!.Trim(), Body = m.Body!.Trim(), StartDate = m.StartDate, EndDate = m.EndDate, MeasureDays = m.MeasureDays,
            HoldOut = m.HoldOut, Status = CampaignStatuses.Draft, CreatedBy = Session.UserId
        };
        foreach (var id in known) campaign.Targets.Add(new CampaignTarget { RecipientType = audience, RecipientId = id });
        db.Campaigns.Add(campaign);
        Audit(db, AuditActions.CampaignCreate, nameof(Campaign), campaign.CampaignId,
            $"{campaign.Name} ({Labels.CampaignGoal(campaign.Goal)}, {known.Count} {(audience == EmailRecipientTypes.Lead ? "leads" : "athletes")}" +
            (campaign.AudienceText is { } who ? $": {who}" : "") + $"). Based on: {campaign.Basis}");
        db.SaveChanges();
        return OperationResult<Guid>.Ok(campaign.CampaignId);
    }

    /// <summary>Fixes the baseline, picks the held-back group, and drafts the emails for review. Returns what happened in words.</summary>
    public OperationResult<string> Start(Guid id)
    {
        if (DenyManagerWrite<string>(Features.RetentionInsights, "start a campaign") is { } denied) return denied;
        var today = AppClock.Today;
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var c = db.Campaigns.Include(x => x.Targets).FirstOrDefault(x => x.CampaignId == id);
        if (c is null) return OperationResult<string>.Fail("Campaign not found.");
        if (c.Status != CampaignStatuses.Draft) return OperationResult<string>.Fail($"This campaign is already {c.Status.ToLowerInvariant()}.");
        if (c.StartDate > today) return OperationResult<string>.Fail($"It is planned to start on {AppClock.FormatDate(c.StartDate)}.");

        // Measured from the day it actually starts.
        if (c.StartDate < today) c.StartDate = today;
        if (c.EndDate < today) c.EndDate = today;

        // A group described by a rule is found again today (QA round): a draft planned last week reaches the people it
        // describes now. Chosen people and an opportunity's group stay as they were.
        var refreshed = "";
        if (CampaignAudience.Read(c.AudienceRule) is { IsLive: true } live)
        {
            var now = CampaignAudience.Resolve(db, lookups, live, c.StartDate, today).Select(p => p.Id).ToHashSet();
            if (now.Count == 0) return OperationResult<string>.Fail("Nobody matches this campaign's group today, so it can't start. Cancel it, or plan a new one.");
            if (now.Count > MaxTargets)
                return OperationResult<string>.Fail($"{now.Count} people match this campaign's group today, more than the {MaxTargets} a campaign can hold. Cancel it and plan it for a narrower group.");
            var before = c.Targets.Where(t => !t.IsDeleted).ToList();
            foreach (var gone in before.Where(t => !now.Contains(t.RecipientId))) gone.IsDeleted = true; // soft delete: sync carries it
            var kept = before.Select(t => t.RecipientId).ToHashSet();
            foreach (var id2 in now.Where(id2 => !kept.Contains(id2))) c.Targets.Add(new CampaignTarget { RecipientType = live.RecipientType, RecipientId = id2 });
            if (now.Count != before.Count || before.Any(t => !now.Contains(t.RecipientId)))
                refreshed = $" The group was found again for today: {now.Count} {(now.Count == 1 ? "person" : "people")} ({before.Count} when it was planned).";
        }
        var (rate, text) = Baseline(db, c, c.Targets.Where(t => !t.IsDeleted).ToList());
        c.BaselineRate = rate;
        c.BaselineText = text.Length > 500 ? text[..500] : text;

        var targets = c.Targets.Where(t => !t.IsDeleted).ToList();
        var holdOutNote = "";
        if (c.HoldOut && targets.Count >= MinForHoldOut)
        {
            var random = new Random(c.CampaignId.GetHashCode());
            foreach (var t in targets.OrderBy(_ => random.Next()).Take((int)Math.Floor(targets.Count * HoldOutShare))) t.InHoldOut = true;
        }
        else if (c.HoldOut)
        {
            c.HoldOut = false;
            holdOutNote = $" No group was held back: that needs at least {MinForHoldOut} people.";
        }

        var promo = lookups.Promo(c.PromoId);
        var offerEnds = promo is null ? null : (DateOnly?)(promo.ValidTo is { } to && to < c.EndDate ? to : c.EndDate);
        var promoLine = promo is null ? "" :
            $"{Environment.NewLine}{Environment.NewLine}Your offer: {promo.Name}, {TenantLookups.PromoValue(promo)}" +
            (promo.MembershipOnly ? " your membership" : "") + $", until {AppClock.FormatDate(offerEnds!.Value)}" +
            (promo.OncePerPerson ? " (once per person)" : "") + ". Mention this email at the front desk.";
        var key = $"campaign:{c.CampaignId:N}";
        int drafted = 0, unreachable = 0;
        var contact = targets.Where(t => !t.InHoldOut).ToList();
        var athleteIds = contact.Where(t => t.RecipientType == EmailRecipientTypes.Athlete).Select(t => t.RecipientId).ToList();
        var leadIds = contact.Where(t => t.RecipientType == EmailRecipientTypes.Lead).Select(t => t.RecipientId).ToList();
        var athletes = db.Athletes.AsNoTracking().WhereIn(a => a.AthleteId, athleteIds).ToDictionary(a => a.AthleteId);
        var leads = db.Leads.AsNoTracking().WhereIn(l => l.LeadId, leadIds).ToDictionary(l => l.LeadId);
        foreach (var t in contact)
        {
            Dictionary<string, string>? values = null;
            if (athletes.TryGetValue(t.RecipientId, out var a) && EmailAutomationService.Reachable(a))
                values = EmailTemplates.AthleteValues(a, Session.CompanyName);
            else if (leads.TryGetValue(t.RecipientId, out var l) && ContactRules.IsValidEmail(l.Email ?? ""))
                values = new() { ["{FirstName}"] = l.FirstName, ["{LastName}"] = l.LastName, ["{Recipient}"] = l.FirstName, ["{ClubName}"] = Session.CompanyName };
            if (values is null) { unreachable++; continue; }
            values["{PromoName}"] = promo?.Name ?? "";
            values["{OfferName}"] = promo?.Name ?? "";
            values["{OfferValue}"] = promo is null ? "" : TenantLookups.PromoValue(promo);
            values["{OfferEnds}"] = offerEnds is { } ends ? AppClock.FormatDate(ends) : "";
            values["{PromoLine}"] = promoLine;
            string Fill(string s) => values.Aggregate(s, (text, kv) => text.Replace(kv.Key, kv.Value));
            var subject = Fill(c.Subject ?? "");
            var body = Fill(c.Body ?? "");
            db.EmailLogs.Add(new EmailLog
            {
                RecipientType = t.RecipientType, RecipientId = t.RecipientId, TemplateType = EmailTemplateTypes.Campaign,
                Status = EmailStatuses.DraftPendingReview, SourceKey = key,
                Subject = subject.Length > 300 ? subject[..300] : subject,
                Body = body.Length > 4000 ? body[..4000] : body
            });
            drafted++;
        }

        c.Status = CampaignStatuses.Active;
        c.StartedAt = AppClock.UtcNow;
        c.StartedBy = Session.UserId;
        var held = targets.Count(t => t.InHoldOut);
        var summary = $"{drafted} email draft{(drafted == 1 ? "" : "s")} are waiting for review in Leads → Emails." +
                      (unreachable > 0 ? $" {unreachable} can't be emailed (no address, or no agreement to email updates): reach them another way." : "") +
                      (held > 0 ? $" {held} were held back at random to compare with." : "") + holdOutNote + refreshed +
                      $" {c.BaselineText}";
        Audit(db, AuditActions.CampaignStart, nameof(Campaign), c.CampaignId, $"{c.Name}: {summary}");
        db.SaveChanges();
        return OperationResult<string>.Ok(summary.Trim());
    }

    public OperationResult End(Guid id)
    {
        if (DenyManagerWrite(Features.RetentionInsights, "end a campaign") is { } denied) return denied;
        using var db = Databases.Branch();
        var c = db.Campaigns.Include(x => x.Targets).FirstOrDefault(x => x.CampaignId == id);
        if (c is null) return OperationResult.Fail("Campaign not found.");
        if (c.Status != CampaignStatuses.Active) return OperationResult.Fail("Only a running campaign can be ended.");
        Close(db, c, Records.Load(db), AppClock.Today, automatic: false);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Keeps each target's outcome as it is now, then ends the campaign.</summary>
    private void Close(BranchDbContext db, Campaign c, Records records, DateOnly today, bool automatic)
    {
        foreach (var t in c.Targets.Where(t => !t.IsDeleted))
        {
            var (outcome, on) = Measure(c, t, records, today);
            t.Outcome = outcome ?? CampaignOutcomes.NoResponse;
            t.OutcomeOn = on;
        }
        c.Status = CampaignStatuses.Ended;
        c.EndedAt = AppClock.UtcNow;
        var result = Result(c, c.Targets.Where(t => !t.IsDeleted).ToList(), records, today);
        Audit(db, AuditActions.CampaignEnd, nameof(Campaign), c.CampaignId,
            $"{c.Name}{(automatic ? " (measuring window over)" : "")}: {result.Text}");
    }

    public OperationResult Cancel(Guid id, string reason)
    {
        if (DenyManagerWrite(Features.RetentionInsights, "cancel a campaign") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to cancel a campaign.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var c = db.Campaigns.FirstOrDefault(x => x.CampaignId == id);
        if (c is null) return OperationResult.Fail("Campaign not found.");
        if (c.Status is not (CampaignStatuses.Draft or CampaignStatuses.Active)) return OperationResult.Fail($"This campaign is already {c.Status.ToLowerInvariant()}.");
        c.Status = CampaignStatuses.Cancelled;
        c.CancelReason = why.Length > 500 ? why[..500] : why;
        c.EndedAt = AppClock.UtcNow;
        var key = $"campaign:{c.CampaignId:N}";
        var unsent = db.EmailLogs.Where(e => e.SourceKey == key && e.Status == EmailStatuses.DraftPendingReview).ToList();
        foreach (var e in unsent)
        {
            e.Status = EmailStatuses.Discarded;
            e.ReviewedBy = Session.UserId;
        }
        Audit(db, AuditActions.CampaignCancel, nameof(Campaign), c.CampaignId,
            $"{c.Name}: {why}" + (unsent.Count > 0 ? $" ({unsent.Count} unsent draft{(unsent.Count == 1 ? "" : "s")} discarded)" : ""));
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
