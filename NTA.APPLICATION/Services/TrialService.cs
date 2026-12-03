using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Services;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Trial-session outcomes (spec 2.3 / 2.4). Used by both the inline section of the Lead
/// form and the cross-lead Trial Bookings tab, so the two can never behave differently.
/// </summary>
public sealed class TrialService : ServiceBase
{
    public const string OverdueFilter = "Overdue";

    public TrialService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<TrialListItem> List(TrialFilter filter)
    {
        if (!CanRead(Features.TrialBookings)) return new();
        var lookups = LoadLookups();
        var now = AppClock.UtcNow;
        using var db = Databases.Branch();

        var query = db.TrialSessions.AsNoTracking().Include(t => t.Lead).AsQueryable();
        if (filter.Status == OverdueFilter)
            query = query.Where(t => t.Status == TrialStatuses.Scheduled && t.ScheduledAt < now);
        else if (filter.Status is { } status)
            query = query.Where(t => t.Status == status);
        if (filter.From is { } from) { var f = AppClock.StartOfDayUtc(from); query = query.Where(t => t.ScheduledAt >= f); }
        if (filter.To is { } to) { var t2 = AppClock.StartOfDayUtc(to.AddDays(1)); query = query.Where(t => t.ScheduledAt < t2); }
        if (Clean(filter.Search) is { } q)
            query = query.Where(t => (t.Lead!.FirstName + " " + t.Lead.LastName).Contains(q));

        var trials = query.ToList();
        var previousIds = trials.Where(t => t.RescheduledFromId is not null).Select(t => t.RescheduledFromId!.Value).ToList();
        var previous = db.TrialSessions.AsNoTracking()
            .Where(t => previousIds.Contains(t.TrialId))
            .ToDictionary(t => t.TrialId, t => t.ScheduledAt);

        // Upcoming/actionable first (soonest at the top), then history (most recent first).
        return trials
            .OrderByDescending(t => t.Status == TrialStatuses.Scheduled)
            .ThenBy(t => t.Status == TrialStatuses.Scheduled ? t.ScheduledAt.Ticks : -t.ScheduledAt.Ticks)
            .Select(t => new TrialListItem
            {
                TrialId = t.TrialId,
                LeadId = t.LeadId,
                IsActionable = t.Status == TrialStatuses.Scheduled,
                LeadName = t.Lead?.FullName ?? "",
                Contact = t.Lead?.ContactNumber ?? t.Lead?.Email ?? "",
                ScheduledAt = AppClock.FormatDateTime(t.ScheduledAt),
                Status = TrialRules.IsOverdue(t, now) ? OverdueFilter : Labels.TrialStatus(t.Status),
                BookedBy = lookups.UserName(t.BookedBy),
                Note = t.RescheduledFromId is { } p && previous.TryGetValue(p, out var prevAt)
                    ? $"Rescheduled from {AppClock.FormatDateTime(prevAt)}"
                    : ""
            }).ToList();
    }

    /// <summary>
    /// Drafts every automatic email that is due (trial reminders, membership expiring, absences),
    /// as configured in Configuration → Automatic emails. Never sends. Safe to call repeatedly.
    /// Returns how many drafts were created.
    /// </summary>
    public int GenerateDueReminders() => new EmailAutomationService(Databases, Session).GenerateDue();

    /// <summary>The same, with the number of emails that were due but have no address to go to.</summary>
    public DraftRun DraftDue() => new EmailAutomationService(Databases, Session).Run();

    public OperationResult MarkAttended(Guid trialId) =>
        Transition(trialId, (db, trial) => trial.Status = TrialStatuses.Attended);

    /// <summary>No-Show also queues a TrialNoShowFollowUp draft — a person reviews and sends it.</summary>
    public OperationResult MarkNoShow(Guid trialId) =>
        Transition(trialId, (db, trial) =>
        {
            trial.Status = TrialStatuses.NoShow;
            EmailAutomationService.OnTrialNoShow(db, Session, trial.Lead!, trial);
        });

    /// <summary>Cancelled: no new row, no follow-up email.</summary>
    public OperationResult Cancel(Guid trialId) =>
        Transition(trialId, (db, trial) => trial.Status = TrialStatuses.Cancelled);

    /// <summary>
    /// Creates a NEW Scheduled row linked back via RescheduledFromId and marks the old row
    /// Rescheduled. The old row is never edited after that, so history is preserved.
    /// </summary>
    public OperationResult Reschedule(Guid trialId, DateTime newLocalTime)
    {
        if (DenyWrite(Features.TrialBookings) is { } locked) return locked;
        if (AppClock.ToUtc(newLocalTime) <= AppClock.UtcNow)
            return OperationResult.Fail("The new trial date/time must be in the future.");

        return Transition(trialId, (db, old) =>
        {
            old.Status = TrialStatuses.Rescheduled;
            db.TrialSessions.Add(new TrialSession
            {
                LeadId = old.LeadId,
                ScheduledAt = AppClock.ToUtc(newLocalTime),
                Status = TrialStatuses.Scheduled,
                BookedBy = Session.UserId,
                RescheduledFromId = old.TrialId
            });
        });
    }

    private OperationResult Transition(Guid trialId, Action<BranchDbContext, TrialSession> apply)
    {
        if (DenyWrite(Features.TrialBookings) is { } locked) return locked;
        using var db = Databases.Branch();
        var trial = db.TrialSessions.Include(t => t.Lead).FirstOrDefault(t => t.TrialId == trialId);
        if (trial is null) return OperationResult.Fail("Trial booking not found.");
        if (TrialRules.CannotActReason(trial) is { } reason) return OperationResult.Fail(reason);

        apply(db, trial);
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
