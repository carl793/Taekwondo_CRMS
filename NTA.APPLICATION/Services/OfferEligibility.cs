using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Who may use which promo (QA round, 2026-12-16). The rule is PricingRules.PromoProblem; this reads the facts it needs
/// from the branch database: the promos running campaigns sent to a person, and the promos the person already used.
/// Used by registration, lead conversion and the payment counter, both for the choices shown and when saving.
/// </summary>
internal static class OfferEligibility
{
    /// <summary>
    /// The promos running campaigns sent to this person: they are in the campaign and not held back, the campaign is
    /// Active, and today is within its start and end dates.
    /// </summary>
    public static HashSet<Guid> SentTo(BranchDbContext db, string recipientType, Guid recipientId, DateOnly today) =>
        db.CampaignTargets.AsNoTracking()
            .Where(t => t.RecipientType == recipientType && t.RecipientId == recipientId && !t.InHoldOut
                        && t.Campaign!.Status == CampaignStatuses.Active && t.Campaign.PromoId != null
                        && t.Campaign.StartDate <= today && t.Campaign.EndDate >= today)
            .Select(t => t.Campaign!.PromoId!.Value)
            .ToHashSet();

    /// <summary>When the athlete first used each promo (charges that were not voided).</summary>
    public static Dictionary<Guid, DateOnly> Used(BranchDbContext db, Guid athleteId) =>
        db.Charges.AsNoTracking()
            .Where(c => c.AthleteId == athleteId && c.PromoId != null && c.Status != ChargeStatuses.Void)
            .Select(c => new { c.PromoId, c.CreatedAt }).ToList()
            .GroupBy(c => c.PromoId!.Value)
            .ToDictionary(g => g.Key, g => AppClock.ToLocalDate(g.Min(c => c.CreatedAt)));

    /// <summary>The person's facts, read once for a list of choices or a save.</summary>
    public sealed record Facts(HashSet<Guid> Sent, Dictionary<Guid, DateOnly> Used);

    /// <summary>An athlete (counter, renewals) or a lead being registered (conversion); both null for a walk-in.</summary>
    public static Facts Load(BranchDbContext db, Guid? athleteId, Guid? leadId, DateOnly today)
    {
        var sent = new HashSet<Guid>();
        if (athleteId is { } a) sent.UnionWith(SentTo(db, EmailRecipientTypes.Athlete, a, today));
        if (leadId is { } l) sent.UnionWith(SentTo(db, EmailRecipientTypes.Lead, l, today));
        return new Facts(sent, athleteId is { } id ? Used(db, id) : new());
    }

    public static string? Problem(Promo promo, Facts facts, bool membershipCharge, DateOnly today) =>
        PricingRules.PromoProblem(promo, today, membershipCharge, facts.Sent.Contains(promo.PromoId), facts.Used.TryGetValue(promo.PromoId, out var on) ? on : null);

    /// <summary>The save's check: null when the chosen promo (if any) may be used.</summary>
    public static string? Problem(BranchDbContext db, TenantLookups lookups, Guid? promoId, Guid? athleteId, Guid? leadId, bool membershipCharge, DateOnly today)
    {
        if (promoId is not { } id) return null;
        if (lookups.Promo(id) is not { } promo) return "The selected discount is not available today.";
        return Problem(promo, Load(db, athleteId, leadId, today), membershipCharge, today);
    }

    /// <summary>The promos this person may use on a membership (true) or another charge (false), as dropdown choices.</summary>
    public static List<OfferChoice> Choices(TenantLookups lookups, Facts facts, DateOnly today) =>
        lookups.Promos
            .Where(p => Problem(p, facts, membershipCharge: true, today) is null || Problem(p, facts, membershipCharge: false, today) is null)
            .OrderBy(p => p.Eligibility == PromoEligibility.CampaignOnly ? 0 : 1).ThenBy(p => p.Name)
            .Select(p => new OfferChoice(p.PromoId, TenantLookups.PromoLabel(p) + (p.Eligibility == PromoEligibility.CampaignOnly ? " (campaign offer)" : ""),
                p.MembershipOnly))
            .ToList();
}
