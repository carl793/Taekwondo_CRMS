using System.Globalization;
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
/// Emails tab (spec 2.7). Draft-PendingReview → Approved → Sending → Sent (or Failed, which can be
/// retried), or Discarded. Every email is drafted by the system and sent only when a person presses
/// a button; "Mark as Sent" records one that staff sent by hand. Every step is audited.
/// </summary>
public sealed class EmailQueueService : ServiceBase
{
    public EmailQueueService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<EmailListItem> List(EmailFilter filter)
    {
        if (!CanRead(Features.Emails)) return new();
        using var db = Databases.Branch();
        var query = db.EmailLogs.AsNoTracking();
        if (filter.Status is { } status) query = query.Where(e => e.Status == status);
        if (filter.TemplateType is { } type) query = query.Where(e => e.TemplateType == type);

        // Only what the list shows: no subject or message text (up to 4,000 characters each), which SQL Server had to
        // read and sort for every email the club ever drafted (a 6 MB memory request; NFR pass, 2026-12-07).
        // Drafts made together share one CreatedAt: the id (sequential) keeps their order the same on every refresh.
        var emails = query.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.EmailId).Select(e => new EmailLog
        {
            EmailId = e.EmailId, RecipientType = e.RecipientType, RecipientId = e.RecipientId, TemplateType = e.TemplateType,
            Status = e.Status, SentAt = e.SentAt, ToAddress = e.ToAddress, LastError = e.LastError, CreatedAt = e.CreatedAt
        }).ToList();
        var recipients = Recipients(db, emails);
        var templates = TemplateNames(db);

        return emails.Select(e =>
        {
            var r = recipients.GetValueOrDefault((e.RecipientType, e.RecipientId));
            return new EmailListItem
            {
                EmailId = e.EmailId,
                StatusCode = e.Status,
                Recipient = r?.Name ?? "(unknown)",
                Email = e.ToAddress ?? r?.Email ?? "",
                RecipientType = e.RecipientType,
                TemplateType = TemplateName(templates, e.TemplateType),
                Status = Labels.EmailStatus(e.Status),
                GeneratedDate = AppClock.FormatDateTime(e.CreatedAt),
                Note = e.Status switch
                {
                    EmailStatuses.Sent => $"Sent {AppClock.FormatDateTime(e.SentAt)}" + (e.ToAddress is { } to ? $" to {to}" : ""),
                    EmailStatuses.Failed => e.LastError ?? "",
                    EmailStatuses.Sending => "No answer yet: check before retrying",
                    EmailStatuses.Discarded => "",
                    _ => r?.Problem ?? ""
                }
            };
        }).ToList();
    }

    public OperationResult<EmailDetail> Get(Guid emailId)
    {
        using var db = Databases.Branch();
        var e = db.EmailLogs.AsNoTracking().FirstOrDefault(x => x.EmailId == emailId);
        if (e is null) return OperationResult<EmailDetail>.Fail("Email not found.");
        var recipient = Recipients(db, [e]).GetValueOrDefault((e.RecipientType, e.RecipientId));
        var waiting = e.Status is EmailStatuses.DraftPendingReview or EmailStatuses.Approved or EmailStatuses.Failed or EmailStatuses.Sending;

        return OperationResult<EmailDetail>.Ok(new EmailDetail
        {
            EmailId = e.EmailId,
            RecipientName = recipient?.Name ?? "(unknown)",
            RecipientEmail = recipient?.Email,
            TemplateType = TemplateName(TemplateNames(db), e.TemplateType),
            Status = Labels.EmailStatus(e.Status),
            Subject = e.Subject ?? "",
            Body = e.Body ?? "",
            CanEdit = e.Status == EmailStatuses.DraftPendingReview,
            CanApprove = e.Status == EmailStatuses.DraftPendingReview,
            CanSend = e.Status is EmailStatuses.Approved or EmailStatuses.Failed or EmailStatuses.Sending,
            CanMarkSent = e.Status is EmailStatuses.Approved or EmailStatuses.Failed or EmailStatuses.Sending,
            CanDiscard = e.Status is EmailStatuses.DraftPendingReview or EmailStatuses.Approved or EmailStatuses.Failed,
            Problem = waiting ? recipient?.Problem : null,
            Warning = waiting ? NoLongerApplies(db, e) : null,
            LastError = e.Status is EmailStatuses.Failed or EmailStatuses.Sending ? e.LastError : null,
            Attachment = EmailSendingService.CarriesQrCode(e) ? "the athlete's check-in QR code" : null
        });
    }

    /// <summary>Reviewer may edit the draft text before approving it.</summary>
    public OperationResult Approve(Guid emailId, string subject, string body)
    {
        if (DenyWrite(Features.Emails) is { } locked) return locked;
        if (string.IsNullOrWhiteSpace(subject)) return OperationResult.Fail("Subject is required.");
        if (subject.Trim().Length > 300) return OperationResult.Fail("Subject: at most 300 characters.");
        if (string.IsNullOrWhiteSpace(body)) return OperationResult.Fail("Body is required.");
        if (body.Trim().Length > 4000) return OperationResult.Fail("Message: at most 4,000 characters.");
        return Transition(emailId, [EmailStatuses.DraftPendingReview], AuditActions.EmailApprove, e =>
        {
            e.Subject = subject.Trim();
            e.Body = body.Trim();
            e.Status = EmailStatuses.Approved;
            e.ReviewedBy = Session.UserId;
            e.ApprovedAt = AppClock.UtcNow;
        });
    }

    /// <summary>Staff sent the approved text themselves (outside the system).</summary>
    public OperationResult MarkSent(Guid emailId) =>
        Transition(emailId, [EmailStatuses.Approved, EmailStatuses.Failed, EmailStatuses.Sending], AuditActions.EmailSend, e =>
        {
            e.Status = EmailStatuses.Sent;
            e.SentAt = AppClock.UtcNow;
            e.SentBy = Session.UserId;
            e.ProviderMessageId = "manual";
        }, "marked as sent by hand");

    public OperationResult Discard(Guid emailId) =>
        Transition(emailId, [EmailStatuses.DraftPendingReview, EmailStatuses.Approved, EmailStatuses.Failed], AuditActions.EmailDiscard, e =>
        {
            e.Status = EmailStatuses.Discarded;
            e.ReviewedBy = Session.UserId;
        });

    private OperationResult Transition(Guid emailId, string[] allowedFrom, string action, Action<EmailLog> apply, string? how = null)
    {
        if (DenyWrite(Features.Emails) is { } locked) return locked;
        using var db = Databases.Branch();
        var e = db.EmailLogs.FirstOrDefault(x => x.EmailId == emailId);
        if (e is null) return OperationResult.Fail("Email not found.");
        if (!allowedFrom.Contains(e.Status))
            return OperationResult.Fail($"This email is already {Labels.EmailStatus(e.Status)}.");
        apply(e);
        Audit(db, action, nameof(EmailLog), e.EmailId, Describe(db, e) + (how is null ? "" : $" ({how})"));
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Automatic emails for the template filter (built-in and the club's own) that this plan uses or has on record.</summary>
    public List<ListOption> TemplateOptions()
    {
        using var db = Databases.Branch();
        var onRecord = db.EmailLogs.AsNoTracking().Select(e => e.TemplateType).Distinct().ToHashSet();
        var kinds = EmailTemplates.Kinds.Where(k => k.Features.All(CanRead)).Select(k => k.Code).ToHashSet();
        var rules = db.RiskRuleConfigs.AsNoTracking().ToDictionary(r => r.RuleId, r => r.RuleType);
        return db.EmailTemplateConfigs.AsNoTracking().ToList()
            .Where(t => onRecord.Contains(t.TemplateType) || (t.TriggerRuleId is { } id && rules.TryGetValue(id, out var kind) && kinds.Contains(kind)))
            .Select(t => new ListOption(t.TemplateType, EmailTemplates.DisplayName(t)))
            .OrderBy(o => o.Label).ToList();
    }

    // ------------------------------------------------------------------ shared with sending

    /// <summary>Who an email goes to. Problem = why it can't be sent (no address, opted out), or null.</summary>
    internal sealed record Recipient(string Name, string? Email, string? Problem);

    /// <summary>RecipientId is polymorphic (Lead or Athlete): resolved here, not by a foreign key.</summary>
    internal static Dictionary<(string, Guid), Recipient> Recipients(BranchDbContext db, IReadOnlyCollection<EmailLog> emails)
    {
        var leadIds = emails.Where(e => e.RecipientType == EmailRecipientTypes.Lead).Select(e => e.RecipientId).Distinct().ToList();
        var athleteIds = emails.Where(e => e.RecipientType == EmailRecipientTypes.Athlete).Select(e => e.RecipientId).Distinct().ToList();
        var result = new Dictionary<(string, Guid), Recipient>();
        foreach (var l in db.Leads.AsNoTracking().IgnoreQueryFilters().WhereIn(l => l.LeadId, leadIds).ToList())
            result[(EmailRecipientTypes.Lead, l.LeadId)] = new Recipient(l.FullName, l.Email, AddressProblem(l.Email));
        foreach (var a in db.Athletes.AsNoTracking().IgnoreQueryFilters().WhereIn(a => a.AthleteId, athleteIds).ToList())
            result[(EmailRecipientTypes.Athlete, a.AthleteId)] = new Recipient(a.FullName, a.Email,
                AddressProblem(a.Email) ?? (a.EmailOptIn ? null : "this athlete no longer agrees to email updates"));
        return result;
    }

    private static string? AddressProblem(string? email) =>
        string.IsNullOrWhiteSpace(email) ? "no email address on file" : ContactRules.IsValidEmail(email) ? null : "the email address on file is not valid";

    internal static string Describe(BranchDbContext db, EmailLog e) =>
        $"{TemplateName(TemplateNames(db), e.TemplateType)} to {Recipients(db, [e]).GetValueOrDefault((e.RecipientType, e.RecipientId))?.Name ?? "(unknown)"}";

    /// <summary>Why the reason for this email no longer holds (e.g. renewed since it was drafted), or null.</summary>
    internal static string? NoLongerApplies(BranchDbContext db, EmailLog e)
    {
        if (e.SourceKey is not { } key) return null;
        var parts = key.Split(':');
        Guid? Id(int i) => parts.Length > i && Guid.TryParseExact(parts[i], "N", out var id) ? id : null;
        DateOnly? Day(int i) => parts.Length > i && DateOnly.TryParseExact(parts[i], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        Athlete? Athlete() => db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == e.RecipientId);
        var today = AppClock.Today;
        switch (parts[0])
        {
            case "trial" when Id(1) is { } id:
                var trial = db.TrialSessions.AsNoTracking().FirstOrDefault(t => t.TrialId == id);
                return trial is not { Status: TrialStatuses.Scheduled } ? "The trial is no longer scheduled." : trial.ScheduledAt < AppClock.UtcNow ? "The trial time has passed." : null;
            case "noshow" or "followup":
                var lead = db.Leads.AsNoTracking().FirstOrDefault(l => l.LeadId == e.RecipientId);
                if (lead?.Status is LeadStatuses.Converted or LeadStatuses.Lost) return $"The lead is now {Labels.LeadStatus(lead.Status)}.";
                return parts[0] == "followup" && parts.Length > 2 && lead?.Status != parts[2] ? "The lead's status has changed since." : null;
            case "expiring" when Day(1) is { } expiry:
                return Athlete()?.MembershipExpiryDate is var now && now != expiry ? "The membership was renewed or changed since." : expiry <= today ? "The membership has already expired." : null;
            case "expired" when Day(1) is { } lapsed:
                return Athlete()?.MembershipExpiryDate != lapsed ? "The membership was renewed since." : null;
            case "absent" when Day(1) is { } since:
                var last = db.AttendanceRecords.AsNoTracking()
                    .Where(r => r.AthleteId == e.RecipientId && (r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved))
                    .Select(r => (DateTime?)r.CheckInDateTime).Max();
                return last is { } at && AppClock.ToLocalDate(at) > since ? "The athlete has checked in since." : null;
            case "due" or "overdue" when Id(1) is { } chargeId:
                var status = db.Charges.AsNoTracking().Where(c => c.ChargeId == chargeId).Select(c => c.Status).FirstOrDefault();
                return status != ChargeStatuses.Unpaid ? "The charge is no longer unpaid." : null;
            case "eligible" when Id(1) is { } beltId:
                return Athlete()?.BeltRankId != beltId ? "The athlete's belt has changed since." : null;
            case "test" when Id(1) is { } participantId:
                var p = db.PromotionTestParticipants.AsNoTracking().Include(x => x.PromotionTest).FirstOrDefault(x => x.ParticipantId == participantId);
                return p is not { Result: PromotionResults.Pending } || p.PromotionTest!.Status != PromotionTestStatuses.Open ? "The athlete is no longer waiting for this test."
                    : p.PromotionTest.EventDate < today || (Day(2) is { } d && d != p.PromotionTest.EventDate) ? "The test date has passed or changed." : null;
            case "tournament" when Id(1) is { } rosterId:
                var r = db.TournamentRosters.AsNoTracking().Include(x => x.Tournament).FirstOrDefault(x => x.RosterId == rosterId);
                return r is not { Status: RosterStatuses.Listed } || r.Tournament!.Status == TournamentStatuses.Cancelled ? "The athlete is no longer on this roster."
                    : r.Tournament.EventDate < today || (Day(2) is { } d2 && d2 != r.Tournament.EventDate) ? "The event date has passed or changed." : null;
            case "flag" when Id(1) is { } flagId:
                var flag = db.RetentionFlags.AsNoTracking().Where(f => f.FlagId == flagId).Select(f => f.Status).FirstOrDefault();
                return flag is not null && !RetentionFlagStatuses.Live.Contains(flag) ? "The athlete is no longer at risk." : null;
            case "campaign" when Id(1) is { } campaignId:
                var campaign = db.Campaigns.AsNoTracking().Where(c => c.CampaignId == campaignId).Select(c => c.Status).FirstOrDefault();
                return campaign is not null && campaign != CampaignStatuses.Active ? "The campaign is no longer running." : null;
            default:
                return null;
        }
    }

    private static Dictionary<string, string> TemplateNames(BranchDbContext db) =>
        db.EmailTemplateConfigs.AsNoTracking().ToList().ToDictionary(t => t.TemplateType, EmailTemplates.DisplayName);

    private static string TemplateName(Dictionary<string, string> names, string code) => names.GetValueOrDefault(code) ?? Labels.EmailTemplate(code);
}
