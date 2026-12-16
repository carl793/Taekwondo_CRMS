using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → Configuration (Admin, Main branch only): the automatic emails. Each
/// email = wording (EMAIL_TEMPLATE_CONFIG) + its own trigger (RISK_RULE_CONFIG: kind + condition,
/// linked by TriggerRuleId). Built-in emails can be reworded, re-timed and switched off; the club
/// can add its own (e.g. a second renewal reminder 1 day before expiry). Nothing is deleted.
/// Only trigger kinds the plan includes are offered. Changes are club-wide and audited.
/// </summary>
public sealed partial class ConfigurationService : ServiceBase
{
    public const int MaxBodyLength = 4000;

    public ConfigurationService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    /// <summary>Trigger kinds this plan offers (all their features readable).</summary>
    public List<EmailTriggerKind> AvailableKinds() =>
        EmailTemplates.Kinds.Where(k => k.Features.All(CanRead)).ToList();

    /// <summary>
    /// Trigger kinds a NEW email may use. Basic clubs add emails for leads only; their built-in
    /// athlete emails (renewal, absence) keep working. From Standard every available kind.
    /// </summary>
    public List<EmailTriggerKind> CreatableKinds() =>
        AvailableKinds().Where(k => k.ForLeads || CanRead(Features.RetentionActions)).ToList();

    public List<AutomaticEmailItem> List()
    {
        if (!CanReadAsAdmin(Features.Configuration)) return new();
        using var db = Databases.Branch();
        var rules = db.RiskRuleConfigs.AsNoTracking().ToList();
        var kinds = AvailableKinds();
        return db.EmailTemplateConfigs.AsNoTracking().ToList()
            .Select(t => (Template: t, Rule: rules.FirstOrDefault(r => r.RuleId == t.TriggerRuleId)))
            .Select(x => (x.Template, x.Rule, Kind: kinds.FirstOrDefault(k => k.Code == x.Rule?.RuleType)))
            .Where(x => x.Kind is not null)
            .OrderBy(x => kinds.IndexOf(x.Kind!)).ThenBy(x => EmailTemplates.DisplayName(x.Template))
            .Select(x => new AutomaticEmailItem
            {
                TemplateType = x.Template.TemplateType,
                IsActive = x.Template.IsActive,
                IsBuiltIn = EmailTemplates.BuiltIn(x.Template.TemplateType) is not null,
                Email = EmailTemplates.DisplayName(x.Template),
                Trigger = x.Kind!.Describe(x.Rule!.ThresholdValue),
                Status = x.Template.IsActive ? "On" : "Off",
                Subject = string.IsNullOrWhiteSpace(x.Template.Subject) ? x.Kind.DefaultSubject : x.Template.Subject!,
                Wording = string.IsNullOrWhiteSpace(x.Template.Subject) && string.IsNullOrWhiteSpace(x.Template.Body) ? "Built-in" : "Club's own"
            }).ToList();
    }

    /// <summary>
    /// A new email pre-filled with its kind's wording: <paramref name="kindCode"/> when given and available (a report
    /// finding suggests one), else "Membership expiring", else the first available kind.
    /// </summary>
    public AutomaticEmailFormModel New(string? kindCode = null)
    {
        var kinds = CreatableKinds();
        var kind = kinds.FirstOrDefault(k => k.Code == kindCode) ?? kinds.FirstOrDefault(k => k.Code == RiskRuleTypes.MembershipExpiringDays) ?? kinds.First();
        return new AutomaticEmailFormModel
        {
            TriggerKind = kind.Code, Days = kind.DefaultDays, IsActive = true,
            Subject = kind.DefaultSubject, Body = kind.DefaultBody
        };
    }

    public OperationResult<AutomaticEmailFormModel> Get(string templateType)
    {
        if (!CanReadAsAdmin(Features.Configuration)) return OperationResult<AutomaticEmailFormModel>.Fail("Only an Admin at the Main branch can edit automatic emails.");
        using var db = Databases.Branch();
        var t = db.EmailTemplateConfigs.AsNoTracking().FirstOrDefault(x => x.TemplateType == templateType);
        var rule = t?.TriggerRuleId is { } id ? db.RiskRuleConfigs.AsNoTracking().FirstOrDefault(r => r.RuleId == id) : null;
        if (t is null || EmailTemplates.Kind(rule?.RuleType) is not { } kind || !AvailableKinds().Contains(kind))
            return OperationResult<AutomaticEmailFormModel>.Fail("This email isn't used by the club's plan.");
        return OperationResult<AutomaticEmailFormModel>.Ok(new AutomaticEmailFormModel
        {
            TemplateType = t.TemplateType,
            IsBuiltIn = EmailTemplates.BuiltIn(t.TemplateType) is not null,
            Name = EmailTemplates.DisplayName(t),
            TriggerKind = kind.Code,
            Days = (int)rule!.ThresholdValue,
            IsActive = t.IsActive,
            Subject = string.IsNullOrWhiteSpace(t.Subject) ? kind.DefaultSubject : t.Subject!,
            Body = string.IsNullOrWhiteSpace(t.Body) ? kind.DefaultBody : t.Body!
        });
    }

    /// <summary>Adds or updates an automatic email and its trigger. Returns the email's code.</summary>
    public OperationResult<string> Save(AutomaticEmailFormModel m)
    {
        if (DenyAdminWrite<string>(Features.Configuration, "change the automatic emails") is { } denied) return denied;
        var kind = AvailableKinds().FirstOrDefault(k => k.Code == m.TriggerKind);
        var errors = new List<string>();
        var name = CleanRequired(m.Name);
        if (kind is null) errors.Add("Choose what triggers the email.");
        else if (m.TemplateType is null && !CreatableKinds().Contains(kind))
            errors.Add("The Basic plan adds automatic emails for leads only. Athlete emails can be added from the Standard plan.");
        if (name.Length == 0) errors.Add("Give the email a name (e.g. \"Renewal reminder, 1 day before\").");
        else errors.AddIf(InputRules.Title(name, "Name", 100));
        if (kind is { HasDays: true } && (m.Days < kind.MinDays || m.Days > kind.MaxDays))
            errors.Add($"Days: {kind.MinDays} to {kind.MaxDays}.");
        if (kind is not null) errors.AddRange(ValidateWording(kind, m.Subject, m.Body));
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);

        using var db = Databases.Branch();
        var all = db.EmailTemplateConfigs.ToList();
        var template = m.TemplateType is { } code ? all.FirstOrDefault(t => t.TemplateType == code) : null;
        if (m.TemplateType is not null && template is null) return OperationResult<string>.Fail("Email not found.");
        if (all.Any(t => t != template && string.Equals(EmailTemplates.DisplayName(t), name, StringComparison.OrdinalIgnoreCase)))
            return OperationResult<string>.Fail("Another automatic email already has this name.");
        var builtIn = template is null ? null : EmailTemplates.BuiltIn(template.TemplateType);
        if (builtIn is not null && builtIn.TriggerKind != kind!.Code)
            return OperationResult<string>.Fail("A built-in email keeps its trigger kind (its timing can change). Add a new email for a different trigger.");

        // The trigger: each email owns its rule (a rule shared with another email is split off).
        var rule = template?.TriggerRuleId is { } ruleId ? db.RiskRuleConfigs.FirstOrDefault(r => r.RuleId == ruleId) : null;
        if (rule is not null && all.Count(t => t.TriggerRuleId == rule.RuleId) > 1) rule = null;
        var isNew = template is null;
        var before = isNew ? "" : $"{EmailTemplates.Kind(rule?.RuleType)?.Describe(rule?.ThresholdValue ?? 0)}";
        if (rule is null)
        {
            rule = new RiskRuleConfig();
            db.RiskRuleConfigs.Add(rule);
        }
        rule.RuleType = kind!.Code;
        rule.ThresholdValue = kind.HasDays ? m.Days : 1;

        if (template is null)
        {
            template = new EmailTemplateConfig { TemplateType = EmailTemplates.CustomPrefix + Guid.NewGuid().ToString("N")[..8] };
            db.EmailTemplateConfigs.Add(template);
        }
        var subject = m.Subject.Trim();
        var body = m.Body.Trim();
        var wordingChanged = !isNew && (template.Subject != StoredText(subject, kind.DefaultSubject) || template.Body != StoredText(body, kind.DefaultBody));
        template.TriggerRule = rule;
        // Built-in name / wording identical to the default is stored as null (follows product updates).
        template.Name = builtIn is not null && name == Labels.EmailTemplate(template.TemplateType) ? null : name;
        template.Subject = StoredText(subject, kind.DefaultSubject);
        template.Body = StoredText(body, kind.DefaultBody);
        if (isNew) template.IsActive = m.IsActive;

        var after = kind.Describe(rule.ThresholdValue);
        if (isNew)
            ClubAudit(db, AuditActions.Create, nameof(EmailTemplateConfig), template.TemplateId, $"Automatic email \"{name}\": {after}");
        else
        {
            var changes = new List<string>();
            if (before != after) changes.Add($"trigger {before} → {after}");
            if (wordingChanged) changes.Add("wording changed");
            if (changes.Count > 0) ClubAudit(db, AuditActions.Update, nameof(EmailTemplateConfig), template.TemplateId, $"Automatic email \"{name}\": {string.Join("; ", changes)}");
        }
        db.SaveChanges();
        return OperationResult<string>.Ok(template.TemplateType);
    }

    /// <summary>Switches an automatic email on or off (never deleted).</summary>
    public OperationResult SetActive(string templateType, bool active)
    {
        if (DenyAdminWrite(Features.Configuration, "change the automatic emails") is { } denied) return denied;
        using var db = Databases.Branch();
        var t = db.EmailTemplateConfigs.FirstOrDefault(x => x.TemplateType == templateType);
        if (t is null) return OperationResult.Fail("Email not found.");
        if (t.IsActive == active) return OperationResult.Ok();
        t.IsActive = active;
        ClubAudit(db, active ? AuditActions.Activate : AuditActions.Deactivate, nameof(EmailTemplateConfig), t.TemplateId, $"Automatic email \"{EmailTemplates.DisplayName(t)}\"");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Subject and body with sample values, for the editor's preview.</summary>
    public (string Subject, string Body) Preview(string kindCode, string subject, string body) =>
        EmailTemplates.Kind(kindCode) is { } kind
            ? EmailTemplates.Render(kind, subject, body, EmailTemplates.SampleValues(Session.CompanyName))
            : (subject, body);

    /// <summary>Who athlete emails can reach, for the screen's note.</summary>
    public string ReachNote()
    {
        using var db = Databases.Branch();
        var total = db.Athletes.Count();
        var reachable = db.Athletes.Count(a => a.Email != null && a.Email != "" && a.EmailOptIn);
        return $"Athlete emails reach {reachable} of {total} athletes right now: those with an email address who agreed to email updates.";
    }

    public static List<string> ValidateWording(EmailTriggerKind kind, string? subject, string? body)
    {
        var errors = new List<string>();
        errors.AddIf(InputRules.Text(subject, "Subject", 200, required: true, multiline: false));
        errors.AddIf(InputRules.Text(body, "Message", MaxBodyLength, required: true));
        var unknown = Placeholder().Matches((subject ?? "") + " " + (body ?? ""))
            .Select(x => x.Value).Distinct().Where(p => !kind.Placeholders.Contains(p)).ToList();
        if (unknown.Count > 0)
            errors.Add($"Not available for this trigger: {string.Join(", ", unknown)}. You can use: {string.Join(" ", kind.Placeholders)}");
        return errors;
    }

    private static string? StoredText(string text, string defaultText) =>
        Normalize(text) == Normalize(defaultText) ? null : text;

    private static string Normalize(string text) => text.Replace("\r\n", "\n").Trim();

    [GeneratedRegex(@"\{[A-Za-z]+\}")]
    private static partial Regex Placeholder();
}
