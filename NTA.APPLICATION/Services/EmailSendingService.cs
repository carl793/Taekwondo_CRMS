using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Sends an APPROVED email through NTA.API, only when a person asks for it (never by itself, no
/// background retry). The desktop never holds a mail password. Before sending it re-checks that
/// there is still an address, that the athlete still agrees, and that the reason still holds.
/// The API remembers each EmailId, so retrying after a lost answer can't send twice.
/// </summary>
public sealed class EmailSendingService : ServiceBase
{
    private readonly CloudApi _cloud;
    private readonly LicenceService _licences;

    public EmailSendingService(CrmsDatabases databases, UserSession session, CloudApi cloud, LicenceService licences) : base(databases, session)
    {
        _cloud = cloud;
        _licences = licences;
    }

    public bool IsConfigured => _cloud.IsConfigured;

    /// <summary>Where replies to this club's emails go (its contact email in Master), or null while unknown (offline since start-up).</summary>
    public string? ReplyTo => _licences.ReplyToAddress;

    /// <param name="confirmed">True to send although the reason for it no longer holds.</param>
    public async Task<EmailSendResult> SendAsync(Guid emailId, bool confirmed = false, CancellationToken ct = default)
    {
        if (DenyWrite(Features.Emails) is { } locked) return new(EmailSendOutcome.Blocked, locked.ErrorText);
        if (!_cloud.IsConfigured) return new(EmailSendOutcome.NotSent, "The cloud address (Sync:ApiBaseUrl) is not configured on this PC.");
        if (_licences.SyncKey() is not { } key) return new(EmailSendOutcome.NotSent, "This workstation is not activated.");

        EmailSendRequest request;
        string before;
        using (var db = Databases.Branch())
        {
            var e = db.EmailLogs.FirstOrDefault(x => x.EmailId == emailId);
            if (e is null) return new(EmailSendOutcome.Blocked, "Email not found.");
            if (e.Status is not (EmailStatuses.Approved or EmailStatuses.Failed or EmailStatuses.Sending))
                return new(EmailSendOutcome.Blocked, e.Status == EmailStatuses.DraftPendingReview ? "Approve the email first." : $"This email is already {Labels.EmailStatus(e.Status)}.");
            var recipient = EmailQueueService.Recipients(db, [e]).GetValueOrDefault((e.RecipientType, e.RecipientId));
            if (recipient is null) return new(EmailSendOutcome.Blocked, "The recipient was not found.");
            if (recipient.Problem is { } problem) return new(EmailSendOutcome.Blocked, $"{recipient.Name}: {problem}.");
            if (!confirmed && EmailQueueService.NoLongerApplies(db, e) is { } changed) return new(EmailSendOutcome.NeedsConfirmation, changed);

            before = e.Status == EmailStatuses.Sending ? EmailStatuses.Approved : e.Status;
            e.Status = EmailStatuses.Sending;
            e.ToAddress = recipient.Email!.Trim();
            e.SentBy = Session.UserId;
            e.SendAttempts++;
            e.LastError = null;
            db.SaveChanges();
            request = new EmailSendRequest
            {
                EmailId = e.EmailId, ToAddress = e.ToAddress, ToName = ToName(db, e, recipient.Name), Subject = e.Subject ?? "", Text = e.Body ?? "", ConfirmResend = confirmed,
                Attachments = QrAttachment(db, e)
            };
        }

        try
        {
            var answer = await _cloud.SendEmailAsync(key, request, ct);
            // The server's own answer is the truth about where replies go (the provider may have changed it since sign-in).
            _licences.RememberReplyTo(answer.ReplyTo);
            var message = answer.AlreadySent ? "It was already sent earlier." : answer.Note is { Length: > 0 } note ? $"Sent ({note})." : "Sent.";
            if (answer.ReplyTo is { Length: > 0 } replyTo) message += $" Replies go to {replyTo}.";
            return Finish(emailId, AuditActions.EmailSend, e =>
            {
                e.Status = EmailStatuses.Sent;
                e.SentAt = AppClock.UtcNow;
                e.ProviderMessageId = answer.MessageId is { Length: > 200 } long_ ? long_[..200] : answer.MessageId;
                e.LastError = null;
            }, new(EmailSendOutcome.Sent, message), answer.Note);
        }
        catch (CloudApiException ex) when (ex.Status == System.Net.HttpStatusCode.Conflict)
        {
            // An earlier attempt was cut off and may have gone out: a person checks the inbox first.
            var error = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            return Finish(emailId, null, e => { e.Status = EmailStatuses.Failed; e.LastError = error; }, new(EmailSendOutcome.NeedsConfirmation, ex.Message));
        }
        catch (CloudApiException ex) when (ex.Status == System.Net.HttpStatusCode.ServiceUnavailable)
        {
            // Sending isn't set up on the server: nothing left this PC, so it simply stays approved.
            return Finish(emailId, null, e => { e.Status = before; e.LastError = null; e.ToAddress = null; }, new(EmailSendOutcome.NotSent, ex.Message));
        }
        catch (CloudApiException ex)
        {
            var error = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            return Finish(emailId, AuditActions.EmailFail, e => { e.Status = EmailStatuses.Failed; e.LastError = error; }, new(EmailSendOutcome.Failed, ex.Message), error);
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError is HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError)
        {
            return Finish(emailId, null, e => { e.Status = before; e.ToAddress = null; },
                new(EmailSendOutcome.NotSent, "Couldn't reach the cloud. The email stays approved; send it when the connection is back."));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            const string unknown = "No answer came back, so it may or may not have been sent. Retrying is safe: it can't be sent twice.";
            return Finish(emailId, null, e => e.LastError = unknown, new(EmailSendOutcome.Unknown, unknown));
        }
    }

    /// <summary>Sends every approved email. One whose reason no longer holds, or with no address, is left for a person to decide.</summary>
    public async Task<EmailBatchResult> SendAllApprovedAsync(CancellationToken ct = default)
    {
        if (DenyWrite(Features.Emails) is { } locked) return new(0, 0, 0, locked.ErrorText);
        List<Guid> ids;
        using (var db = Databases.Branch())
            ids = db.EmailLogs.AsNoTracking().Where(e => e.Status == EmailStatuses.Approved).OrderBy(e => e.CreatedAt).Select(e => e.EmailId).ToList();
        if (ids.Count == 0) return new(0, 0, 0, "There are no approved emails to send.");
        int sent = 0, failed = 0, skipped = 0;
        string? lastProblem = null;
        foreach (var id in ids)
        {
            var r = await SendAsync(id, ct: ct);
            switch (r.Outcome)
            {
                case EmailSendOutcome.Sent: sent++; break;
                case EmailSendOutcome.Blocked or EmailSendOutcome.NeedsConfirmation: skipped++; break;
                case EmailSendOutcome.NotSent:
                    return new(sent, failed, ids.Count - sent - failed, $"{sent} sent, then stopped: {r.Message}");
                default: failed++; lastProblem = r.Message; break;
            }
        }
        return new(sent, failed, skipped, $"{sent} sent" + (failed > 0 ? $", {failed} failed ({lastProblem})" : "") +
                                          (skipped > 0 ? $", {skipped} left for you to check (no address, opted out, or no longer needed)" : "") + ".");
    }

    private EmailSendResult Finish(Guid emailId, string? action, Action<EmailLog> apply, EmailSendResult result, string? detail = null)
    {
        using var db = Databases.Branch();
        var e = db.EmailLogs.First(x => x.EmailId == emailId);
        apply(e);
        if (action is not null) Audit(db, action, nameof(EmailLog), emailId, EmailQueueService.Describe(db, e) + (string.IsNullOrEmpty(detail) ? "" : $": {detail}"));
        db.SaveChanges();
        return result;
    }

    /// <summary>The welcome email carries the athlete's check-in QR code.</summary>
    internal static bool CarriesQrCode(EmailLog e) => e.TemplateType == EmailTemplateTypes.Welcome && e.RecipientType == EmailRecipientTypes.Athlete;

    /// <summary>
    /// The check-in QR code as an image inside the welcome email (the code as it is when the email is SENT, so a
    /// code replaced after the draft was made goes out as the new one). Issued first if this branch's athlete has none.
    /// </summary>
    private List<EmailAttachment> QrAttachment(BranchDbContext db, EmailLog e)
    {
        if (!CarriesQrCode(e)) return [];
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == e.RecipientId);
        if (athlete is null) return [];
        var had = athlete.QrToken is not null;
        if (AthleteQr.Ensure(athlete, Session.BranchId) is not { } token) return [];
        if (!had) db.SaveChanges();
        return
        [
            new EmailAttachment
            {
                FileName = "check-in-qr-code.png", ContentType = "image/png", Data = AthleteQr.Png(token, 10),
                InlineCaption = $"{athlete.FirstName}'s check-in QR code: show it at the front desk"
            }
        ];
    }

    /// <summary>A minor's email is addressed to the guardian.</summary>
    private static string ToName(BranchDbContext db, EmailLog e, string name) =>
        e.RecipientType == EmailRecipientTypes.Athlete && db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == e.RecipientId) is { } a
        && EmailTemplates.RecipientName(a) is var recipient && recipient != a.FirstName ? recipient : name;
}
