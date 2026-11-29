using System.Collections.Concurrent;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using NTA.DOMAIN.Entities.Master;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// POST api/email/send — one email a person at a branch approved and chose to send. The sender is
/// never in the request: From is this server's own mail account with the club's name, and replies
/// go to the club's contact address in Master. Sending is idempotent by EmailId, capped per club per
/// day, and refuses a suspended club. The log keeps the id and the outcome only: no addresses, no text.
/// </summary>
[ApiController]
[Route("api/email")]
public sealed class EmailController(MasterCrmDbContext master, BranchKeyAuthenticator auth, EmailSettings settings, ILogger<EmailController> log) : ControllerBase
{
    private const string LogType = "Email";
    private const int MaxText = 4000, MaxSubject = 300;
    // Outcomes in the provider's log. Sending/Writing = an attempt whose outcome was never recorded.
    private const string Sent = "Sent", Written = "Written", Sending = "Sending", Writing = "Writing", Failed = "Failed";

    /// <summary>
    /// The same email sent from two PCs at the same moment: one waits for the other. A fixed set of
    /// locks picked by the email's id, so the list never grows (different emails may share one; they
    /// just take turns).
    /// </summary>
    private static readonly SemaphoreSlim[] Gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    [HttpPost("send")]
    public async Task<ActionResult<EmailSendResponse>> Send([FromBody] EmailSendRequest request)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (!caller.Company.IsActive || !caller.Branch.IsActive)
            return StatusCode(403, new { error = "The provider has suspended this club's account, so emails can't be sent." });
        if (settings.Problem is { } problem) return StatusCode(503, new { error = problem });

        if (request.EmailId == Guid.Empty) return BadRequest(new { error = "EmailId is required." });
        var subject = OneLine(request.Subject);
        if (subject.Length == 0 || subject.Length > MaxSubject) return BadRequest(new { error = $"Subject: 1 to {MaxSubject} characters." });
        if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > MaxText) return BadRequest(new { error = $"Message: 1 to {MaxText} characters." });
        if (!MailboxAddress.TryParse(OneLine(request.ToAddress), out var recipient)) return BadRequest(new { error = "The recipient's email address is not valid." });

        var gate = Gates[(int)((uint)request.EmailId.GetHashCode() % (uint)Gates.Length)];
        await gate.WaitAsync();
        try
        {
            var key = Key(request.EmailId);
            var attempts = await master.SystemLogs.AsNoTracking()
                .Where(l => l.CompanyId == caller.Company.CompanyId && l.LogType == LogType && l.Details != null && l.Details.StartsWith(key))
                .OrderByDescending(l => l.Timestamp).Select(l => new { l.Status, l.Details }).ToListAsync();
            if (attempts.FirstOrDefault(a => a.Status is Sent or Written) is { } done)
                return new EmailSendResponse { AlreadySent = true, MessageId = done.Details!.Length > key.Length + 1 ? done.Details[(key.Length + 1)..] : null, ReplyTo = ReplyAddress(caller.Company) };
            // The last attempt was cut off between sending and recording: it may have gone out.
            if (attempts.FirstOrDefault()?.Status is Sending or Writing && !request.ConfirmResend)
                return StatusCode(409, new { error = "An earlier attempt to send this email was cut off, so it may already have gone out. Check the inbox first; send it again only if it isn't there." });

            // The daily limit follows the club's calendar day (Philippines: UTC+8 by default). Test files and
            // real emails are counted apart, so trying things out never uses up the real day's limit.
            var offset = TimeSpan.FromHours(settings.UtcOffsetHours);
            var since = (DateTime.UtcNow + offset).Date - offset;
            var counted = settings.Mode == EmailSettings.File ? Written : Sent;
            var today = await master.SystemLogs.CountAsync(l => l.CompanyId == caller.Company.CompanyId && l.LogType == LogType && l.Status == counted && l.Timestamp >= since);
            if (today >= settings.DailyCapPerClub)
                return StatusCode(429, new { error = $"This club has reached its limit of {settings.DailyCapPerClub} emails for today. Try again tomorrow." });

            var message = Build(caller, request, subject, recipient);
            string? note = settings.RedirectAllTo is null ? null : "redirected to the test inbox";
            var toFile = settings.Mode == EmailSettings.File;
            // Recorded BEFORE the attempt, so an attempt that is cut off can never be repeated blindly.
            var attempt = await LogAsync(caller, toFile ? Writing : Sending, key);
            try
            {
                if (toFile)
                {
                    Directory.CreateDirectory(settings.FileFolder);
                    await message.WriteToAsync(Path.Combine(settings.FileFolder, $"{request.EmailId:N}.eml"));
                    note = "saved to a file, not sent";
                }
                else await SendSmtpAsync(message);
            }
            catch (Exception ex)
            {
                // Every mail failure becomes a readable answer (and is recorded); nothing reaches the client as a crash.
                log.LogWarning("Email {EmailId} failed for {Company}: {Error}", request.EmailId, caller.Company.CompanyCode, ex.GetType().Name);
                await UpdateAsync(attempt, Failed, $"{key} {ex.GetType().Name}");
                return StatusCode(502, new { error = "The mail server did not accept the email: " + Reason(ex) });
            }
            await UpdateAsync(attempt, toFile ? Written : Sent, $"{key} {message.MessageId}");
            return new EmailSendResponse { MessageId = message.MessageId, Note = note, ReplyTo = ReplyAddress(caller.Company) };
        }
        finally
        {
            gate.Release();
        }
    }

    private MimeMessage Build(BranchCaller caller, EmailSendRequest request, string subject, MailboxAddress recipient)
    {
        var message = new MimeMessage();
        var club = OneLine(caller.Company.CompanyName);
        var from = settings.User.Length > 0 ? settings.User : "no-reply@localhost";
        message.From.Add(new MailboxAddress(club, from));
        if (ReplyAddress(caller.Company) is { } replyTo) message.ReplyTo.Add(new MailboxAddress(club, replyTo));
        if (settings.RedirectAllTo is { } inbox)
        {
            message.To.Add(MailboxAddress.Parse(inbox));
            subject = $"[To: {OneLine(request.ToName)} <{recipient.Address}>] {subject}";
        }
        else message.To.Add(new MailboxAddress(OneLine(request.ToName), recipient.Address));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = request.Text };
        return message;
    }

    private async Task SendSmtpAsync(MimeMessage message)
    {
        using var smtp = new SmtpClient { Timeout = 20_000 };
        await smtp.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(settings.User, settings.Password);
        await smtp.SendAsync(new SmtpSendRequest(message));
        await smtp.DisconnectAsync(true);
    }

    /// <summary>
    /// Where replies go: the club's contact email in Master. The app only sends, so members' answers
    /// reach the club's own mailbox. The licence answer tells the club's PCs the same address.
    /// </summary>
    public static string? ReplyAddress(Company company) =>
        MailboxAddress.TryParse(OneLine(company.ContactEmail), out var address) ? address.Address : null;

    /// <summary>Line breaks in a header could inject another header.</summary>
    private static string OneLine(string? text) => string.Join(' ', (text ?? "").Split(['\r', '\n', '\0'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static string Reason(Exception ex) => ex switch
    {
        MailKit.Security.AuthenticationException => "the server's mail account was refused (check the App Password).",
        MailKit.Security.SslHandshakeException => "its security certificate was not trusted (check the mail server's name, Email:Smtp:Host).",
        NotSupportedException => "it does not offer an encrypted connection (STARTTLS), so nothing was sent.",
        SmtpCommandException c => c.Message,
        SmtpProtocolException => "it broke off the conversation.",
        TimeoutException or OperationCanceledException => "it did not answer in time.",
        System.Net.Sockets.SocketException or IOException => "it could not be reached.",
        _ => $"an unexpected error ({ex.GetType().Name})."
    };

    private static string Key(Guid emailId) => $"email:{emailId:N}";

    private async Task<SystemLog> LogAsync(BranchCaller caller, string status, string details)
    {
        var entry = new SystemLog
        {
            CompanyId = caller.Company.CompanyId,
            BranchId = caller.Branch.BranchId,
            LogType = LogType,
            Status = status,
            Details = details.Length > 1000 ? details[..1000] : details,
            Timestamp = DateTime.UtcNow
        };
        master.SystemLogs.Add(entry);
        await master.SaveChangesAsync();
        return entry;
    }

    private async Task UpdateAsync(SystemLog entry, string status, string details)
    {
        entry.Status = status;
        entry.Details = details.Length > 1000 ? details[..1000] : details;
        await master.SaveChangesAsync();
    }
}
