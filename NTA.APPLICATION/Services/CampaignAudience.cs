using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Who a campaign is for (QA round, 2026-12-16: "who will be able to receive these promotional emails"). A rule is a
/// saved segment, as in a CRM: everyone, members who match a few plain filters, or leads. It is turned into people
/// when the draft is made and again when the campaign starts, so a draft planned last week reaches the people it
/// describes on the day it starts. Suspended members are never included. Only people with an email address who agreed
/// to emails are emailed; the others are counted, so staff can reach them another way.
/// </summary>
internal static class CampaignAudience
{
    public sealed record Person(string Type, Guid Id, string Name, string Membership, string Belt, bool Reachable, string EmailNote);

    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    public static string Save(AudienceRule rule) => JsonSerializer.Serialize(rule, Json);

    public static AudienceRule? Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<AudienceRule>(json, Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>The goal's usual group (the wizard's starting point): renewals → ending soon, win-back → lapsed, and so on.</summary>
    public static AudienceRule ForGoal(string goal) => goal switch
    {
        CampaignGoals.Renewal => new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Ending, Days = 30 },
        CampaignGoals.WinBack => new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Ended, Days = 90 },
        CampaignGoals.Conversion => new AudienceRule { Kind = AudienceKinds.Leads },
        // Flagged athletes include members whose membership lapsed ("not renewed"): any membership state.
        CampaignGoals.AtRisk => new AudienceRule { Kind = AudienceKinds.Members, Membership = AudienceMemberships.Any, AtRiskOnly = true },
        _ => new AudienceRule { Kind = AudienceKinds.Everyone }
    };

    /// <summary>Open leads: not converted, not lost.</summary>
    private static readonly string[] OpenLeads = [LeadStatuses.New, LeadStatuses.Contacted, LeadStatuses.FollowUp];

    public static List<Person> Resolve(BranchDbContext db, TenantLookups lookups, AudienceRule rule, DateOnly start, DateOnly today) =>
        rule.Kind == AudienceKinds.Leads ? Leads(db, rule) : Members(db, lookups, rule, start, today);

    private static List<Person> Leads(BranchDbContext db, AudienceRule rule)
    {
        string[] statuses = rule.LeadStatus is { } one ? [one] : OpenLeads;
        var query = db.Leads.AsNoTracking().Where(l => statuses.Contains(l.Status));
        if (rule.LeadSource is { } source) query = query.Where(l => l.Source == source);
        return query.OrderBy(l => l.LastName).ThenBy(l => l.FirstName).ToList()
            .Select(l =>
            {
                var ok = !string.IsNullOrWhiteSpace(l.Email) && ContactRules.IsValidEmail(l.Email);
                return new Person(EmailRecipientTypes.Lead, l.LeadId, l.FullName, $"Lead · {Labels.LeadStatus(l.Status)}", "",
                    ok, ok ? "Can be emailed" : string.IsNullOrWhiteSpace(l.Email) ? "No email address" : "Email address not valid");
            }).ToList();
    }

    private static List<Person> Members(BranchDbContext db, TenantLookups lookups, AudienceRule rule, DateOnly start, DateOnly today)
    {
        var everyone = rule.Kind == AudienceKinds.Everyone;
        var chosen = rule.Kind == AudienceKinds.Chosen;
        var membership = everyone ? AudienceMemberships.Active : chosen ? AudienceMemberships.Any : rule.Membership;
        var filters = rule.Kind == AudienceKinds.Members;
        var lastIn = filters && rule.NoCheckInDays is not null ? SessionCounter.LastLetIn(db) : null;
        var atRisk = filters && rule.AtRiskOnly
            ? db.RetentionFlags.AsNoTracking().Where(f => RetentionFlagStatuses.Live.Contains(f.Status)).Select(f => f.AthleteId).ToHashSet()
            : null;
        var people = new List<Person>();
        foreach (var a in db.Athletes.AsNoTracking().OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToList())
        {
            var status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);
            if (status == MembershipStatuses.Suspended) continue;   // never marketed to
            var active = status == MembershipStatuses.Active;
            var expiry = a.MembershipExpiryDate;
            var inMembership = membership switch
            {
                AudienceMemberships.Active => active,
                AudienceMemberships.Ending => active && expiry is { } e1 && e1 <= today.AddDays(rule.Days),
                AudienceMemberships.Ended => !active && expiry is { } e2 && e2 >= today.AddDays(-rule.Days),
                _ => true
            };
            if (!inMembership) continue;
            if (filters)
            {
                if (rule.PlanId is { } plan && a.MembershipPlanId != plan) continue;
                if (rule.BeltRankId is { } belt && a.BeltRankId != belt) continue;
                if (rule.AgeCategoryId is { } age && a.AgeCategoryId != age) continue;
                if (rule.MinMonths is { } months && a.EnrollmentDate > today.AddMonths(-months)) continue;
                if (rule.NoCheckInDays is { } quiet)
                {
                    var since = today.AddDays(-quiet);
                    var last = lastIn!.TryGetValue(a.AthleteId, out var at) ? AppClock.ToLocalDate(at) : (DateOnly?)null;
                    if (last is { } l ? l > since : a.EnrollmentDate > since) continue;   // never in: counted once enrolled long enough
                }
                if (atRisk is not null && !atRisk.Contains(a.AthleteId)) continue;
                if (rule.BirthdayMonth && a.Birthdate.Month != start.Month) continue;
            }
            var reachable = EmailAutomationService.Reachable(a);
            var note = reachable ? "Can be emailed" : string.IsNullOrWhiteSpace(a.Email) ? "No email address" : !a.EmailOptIn ? "Hasn't agreed to emails" : "Email address not valid";
            var state = active ? $"Active until {AppClock.FormatDate(expiry!.Value)}" : expiry is { } ended ? $"Ended {AppClock.FormatDate(ended)}" : "No membership";
            people.Add(new Person(EmailRecipientTypes.Athlete, a.AthleteId, a.FullName, state, lookups.BeltRankName(a.BeltRankId), reachable, note));
        }
        return people;
    }

    /// <summary>The rule in plain words, kept with the campaign ("Members: membership ends within 30 days · on Monthly").</summary>
    public static string Describe(AudienceRule r, TenantLookups lookups, DateOnly start, int chosen = 0)
    {
        switch (r.Kind)
        {
            case AudienceKinds.Everyone: return "Everyone: all active members";
            case AudienceKinds.Chosen: return $"{chosen} chosen athlete{(chosen == 1 ? "" : "s")}";
            case AudienceKinds.Opportunity: return "The group the opportunity found";
            case AudienceKinds.Leads:
                return "Leads: " + (r.LeadStatus is { } s ? Labels.LeadStatus(s).ToLowerInvariant() : "open (new, contacted, follow-up)") +
                       (r.LeadSource is { } src ? $" · from {Labels.LeadSource(src)}" : "");
        }
        var parts = new List<string>
        {
            r.Membership switch
            {
                AudienceMemberships.Ending => $"membership ends within {r.Days} days",
                AudienceMemberships.Ended => $"membership ended within the last {r.Days} days",
                AudienceMemberships.Any => "active or ended membership",
                _ => "active membership"
            }
        };
        if (r.PlanId is { } plan) parts.Add($"on {lookups.PlanName(plan)}");
        if (r.BeltRankId is { } belt) parts.Add(lookups.BeltRankName(belt));
        if (r.AgeCategoryId is { } age) parts.Add(lookups.AgeCategoryName(age));
        if (r.MinMonths is { } months) parts.Add($"members for {months}+ months");
        if (r.NoCheckInDays is { } days) parts.Add($"no check-in for {days}+ days");
        if (r.AtRiskOnly) parts.Add("at risk now");
        if (r.BirthdayMonth) parts.Add($"birthday in {start:MMMM}");
        return "Members: " + string.Join(" · ", parts);
    }

    /// <summary>"38 people match today · 31 can be emailed (7 can't: no address, or no agreement to emails)".</summary>
    public static string Summary(IReadOnlyCollection<Person> people)
    {
        if (people.Count == 0) return "Nobody matches today.";
        var reach = people.Count(p => p.Reachable);
        var who = people.Count == 1 ? "1 person matches today" : $"{people.Count} people match today";
        return reach == people.Count ? $"{who} · all can be emailed" : $"{who} · {reach} can be emailed ({people.Count - reach} can't: no address, or no agreement to emails)";
    }
}
