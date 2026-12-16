using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Athletes → Attendance tab and the Check-In form (spec 3.3 / 3.4).
/// Once a day: an athlete is let in (Allowed, or an approved override) at most once per local
/// calendar day. A second check-in that day is refused without recording anything, an override
/// for a day the athlete was already let in can't be requested or approved, and two desks
/// checking in the same athlete at the same moment are serialized by a lock on that athlete's day.
/// A denied entry is not a check-in: an athlete denied earlier today can try again (e.g. after renewing).
/// </summary>
public sealed class AttendanceService : ServiceBase
{
    public AttendanceService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<AttendanceListItem> List(AttendanceFilter filter)
    {
        if (!CanRead(Features.Attendance)) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();

        var query = db.AttendanceRecords.AsNoTracking().Include(r => r.Athlete).AsQueryable();
        if (filter.From is { } from) { var f = AppClock.StartOfDayUtc(from); query = query.Where(r => r.CheckInDateTime >= f); }
        if (filter.To is { } to) { var t = AppClock.StartOfDayUtc(to.AddDays(1)); query = query.Where(r => r.CheckInDateTime < t); }
        // The filter uses the displayed status (an approved override is allowed, not denied).
        query = filter.Status switch
        {
            null => query,
            AttendanceDisplayStatuses.Allowed => query.Where(r => r.Status == AttendanceStatuses.Allowed),
            AttendanceDisplayStatuses.AllowedByOverride => query.Where(r => r.Status == AttendanceStatuses.Denied && r.OverrideStatus == OverrideStatuses.Approved),
            AttendanceDisplayStatuses.OverridePending => query.Where(r => r.Status == AttendanceStatuses.Denied && r.OverrideStatus == OverrideStatuses.Requested),
            _ => query.Where(r => r.Status == AttendanceStatuses.Denied && (r.OverrideStatus == null || r.OverrideStatus == OverrideStatuses.Rejected))
        };
        if (Clean(filter.Search) is { } q)
            query = query.Where(r => (r.Athlete!.FirstName + " " + r.Athlete.LastName).Contains(q));

        return query.OrderByDescending(r => r.CheckInDateTime).Take(1000).ToList()
            .Select(r => new AttendanceListItem
            {
                AttendanceId = r.AttendanceId,
                OverrideRequested = r.OverrideStatus == OverrideStatuses.Requested,
                RequestedBy = lookups.UserName(r.OverrideRequestedBy),
                RequestNote = r.OverrideRequestNote ?? "",
                AthleteName = r.Athlete?.FullName ?? "",
                CheckInDateTime = AppClock.FormatDateTime(r.CheckInDateTime),
                Status = CheckInRules.DisplayStatus(r.Status, r.OverrideStatus),
                DenialReason = r.Status == AttendanceStatuses.Denied ? Labels.DenialReason(r.DenialReason) : "",
                Override = OverrideText(r.OverrideStatus, r.OverrideRequestedBy, r.OverrideRequestNote, r.OverrideBy, r.OverrideReason, lookups),
                RecordedBy = lookups.UserName(r.RecordedBy),
                Note = string.Join(" · ", new[]
                {
                    r.Status == AttendanceStatuses.Denied ? Labels.DenialReason(r.DenialReason) : "",
                    r.OverrideStatus switch
                    {
                        OverrideStatuses.Requested => "override waiting",
                        OverrideStatuses.Approved => "let in by override",
                        OverrideStatuses.Rejected => "override rejected",
                        _ => ""
                    }
                }.Where(part => part.Length > 0))
            }).ToList();
    }

    /// <summary>Shows staff what the system will decide before they record the check-in.</summary>
    public OperationResult<CheckInPreview> Preview(Guid athleteId)
    {
        using var db = Databases.Branch();
        var state = LoadState(db, athleteId);
        if (state is null) return OperationResult<CheckInPreview>.Fail("Athlete not found.");

        var today = AppClock.Today;
        var letIn = LetInOn(db, athleteId, today);
        var todayStart = AppClock.StartOfDayUtc(today);
        var deniedToday = db.AttendanceRecords.AsNoTracking()
            .Where(r => r.AthleteId == athleteId && r.CheckInDateTime >= todayStart && r.Status == AttendanceStatuses.Denied)
            .OrderByDescending(r => r.CheckInDateTime)
            .ToList();
        var waiting = deniedToday.FirstOrDefault(r => r.OverrideStatus == OverrideStatuses.Requested);

        return OperationResult<CheckInPreview>.Ok(new CheckInPreview
        {
            AthleteId = athleteId,
            AthleteName = state.Athlete.FullName,
            PhotoUrl = state.Athlete.PhotoUrl,
            MembershipStatus = state.MembershipStatus,
            MembershipExpiry = AppClock.FormatDate(state.Athlete.MembershipExpiryDate),
            OverdueChargeCount = state.OverdueCharges.Count,
            OverdueAmount = state.OverdueCharges.Sum(c => c.Amount),
            WillBeAllowed = state.Evaluation.IsAllowed,
            DenialReason = Labels.DenialReason(state.Evaluation.DenialReason),
            CheckedInToday = letIn is null ? null : OnceADay(state.Athlete.FullName, letIn),
            DeniedEarlierToday = letIn is not null || deniedToday.Count == 0
                ? null
                : $"Denied earlier today at {AppClock.ToLocal(deniedToday[0].CheckInDateTime):h:mm tt} ({Labels.DenialReason(deniedToday[0].DenialReason)})" +
                  (waiting is null ? "." : $"; an override requested at {AppClock.ToLocal(waiting.CheckInDateTime):h:mm tt} is waiting for an Admin.")
        });
    }

    /// <summary>
    /// Records the check-in. The outcome is re-evaluated here at save time (never taken from
    /// the UI), and CheckInDateTime is always the current timestamp.
    /// </summary>
    public OperationResult<CheckInOutcome> CheckIn(Guid athleteId)
    {
        if (DenyWrite<CheckInOutcome>(Features.Attendance) is { } locked) return locked;
        using var db = Databases.Branch();
        var state = LoadState(db, athleteId);
        if (state is null) return OperationResult<CheckInOutcome>.Fail("Athlete not found.");

        // Once a day, checked and written under a lock on this athlete's day (two desks at once).
        AttendanceRecord? record = null, earlier = null;
        var now = AppClock.UtcNow;
        db.Database.CreateExecutionStrategy().Execute(() =>
        {
            db.ChangeTracker.Clear();
            record = null;
            using var tx = db.Database.BeginTransaction();
            earlier = LetInOn(db, athleteId, AppClock.ToLocalDate(now), lockDay: true);
            if (earlier is not null) return;   // nothing recorded; the transaction rolls back
            record = new AttendanceRecord
            {
                AthleteId = athleteId,
                CheckInDateTime = now,
                Status = state.Evaluation.IsAllowed ? AttendanceStatuses.Allowed : AttendanceStatuses.Denied,
                DenialReason = state.Evaluation.DenialReason,
                RecordedBy = Session.UserId
            };
            db.AttendanceRecords.Add(record);
            db.SaveChanges();
            tx.Commit();
        });
        if (earlier is not null) return OperationResult<CheckInOutcome>.Fail(OnceADay(state.Athlete.FullName, earlier));
        if (record is null) return OperationResult<CheckInOutcome>.Fail("The check-in could not be saved. Please try again.");

        return OperationResult<CheckInOutcome>.Ok(new CheckInOutcome
        {
            AttendanceId = record.AttendanceId,
            IsAllowed = state.Evaluation.IsAllowed,
            DenialReason = Labels.DenialReason(state.Evaluation.DenialReason),
            CheckInTime = AppClock.FormatDateTime(record.CheckInDateTime)
        });
    }

    /// <summary>
    /// Desk staff (any role) ask an Admin to let a denied athlete in. Nobody is let in yet: the record
    /// stays Denied and is marked "override requested" in the Admin's Operations queue.
    /// </summary>
    public OperationResult RequestOverride(Guid attendanceId, string note)
    {
        if (DenyWrite(Features.Attendance) is { } locked) return locked;
        if (Clean(note) is not { } cleanNote) return OperationResult.Fail("Say why the athlete should be let in (e.g. will pay the renewal today).");
        using var db = Databases.Branch();
        var record = db.AttendanceRecords.FirstOrDefault(r => r.AttendanceId == attendanceId);
        if (record is null) return OperationResult.Fail("Check-in record not found.");
        if (record.Status != AttendanceStatuses.Denied) return OperationResult.Fail("Only a denied check-in needs an override.");
        if (record.OverrideStatus is not null) return OperationResult.Fail($"This check-in already has an override ({record.OverrideStatus.ToLowerInvariant()}).");
        var day = AppClock.ToLocalDate(record.CheckInDateTime);
        if (LetInOn(db, record.AthleteId, day) is { } letIn)
            return OperationResult.Fail(OnceADay(AthleteName(db, record.AthleteId), letIn) + " No override is needed.");
        // One waiting request per athlete per day: approving one lets the athlete in for that day.
        var (dayStart, dayEnd) = (AppClock.StartOfDayUtc(day), AppClock.StartOfDayUtc(day.AddDays(1)));
        if (db.AttendanceRecords.AsNoTracking().FirstOrDefault(r => r.AthleteId == record.AthleteId && r.AttendanceId != record.AttendanceId
                && r.CheckInDateTime >= dayStart && r.CheckInDateTime < dayEnd && r.OverrideStatus == OverrideStatuses.Requested) is { } pending)
            return OperationResult.Fail($"An override request for {AthleteName(db, record.AthleteId)} from {AppClock.ToLocal(pending.CheckInDateTime):h:mm tt} that day is already waiting for an Admin.");
        record.OverrideStatus = OverrideStatuses.Requested;
        record.OverrideRequestedBy = Session.UserId;
        record.OverrideRequestNote = cleanNote.Length > 250 ? cleanNote[..250] : cleanNote;
        Audit(db, AuditActions.OverrideRequest, nameof(AttendanceRecord), record.AttendanceId, cleanNote);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>
    /// An Admin decides a pending request. Approve = the athlete is let in (the record stays Denied,
    /// the system's evaluation, with the Admin's name and reason); Reject = not let in.
    /// </summary>
    public OperationResult ReviewOverride(Guid attendanceId, bool approve, string reason)
    {
        if (DenyWrite(Features.Attendance) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "approve or reject an override request") is { } denied) return denied;
        if (Clean(reason) is not { } cleanReason) return OperationResult.Fail("A reason for the decision is required.");
        if (InputRules.Reason(cleanReason) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        string? error = null;
        // Approving lets the athlete in for the day of the request: once a day, under the day lock.
        db.Database.CreateExecutionStrategy().Execute(() =>
        {
            db.ChangeTracker.Clear();
            error = null;
            using var tx = db.Database.BeginTransaction();
            var record = db.AttendanceRecords.FirstOrDefault(r => r.AttendanceId == attendanceId);
            if (record is null) { error = "Check-in record not found."; return; }
            if (record.OverrideStatus != OverrideStatuses.Requested) { error = "This check-in has no pending override request."; return; }
            if (approve && LetInOn(db, record.AthleteId, AppClock.ToLocalDate(record.CheckInDateTime), except: record.AttendanceId, lockDay: true) is { } letIn)
            {
                error = OnceADay(AthleteName(db, record.AthleteId), letIn) + " Reject this request instead.";
                return;
            }
            record.OverrideStatus = approve ? OverrideStatuses.Approved : OverrideStatuses.Rejected;
            record.OverrideBy = Session.UserId;
            record.OverrideReason = cleanReason.Length > 500 ? cleanReason[..500] : cleanReason;
            Audit(db, approve ? AuditActions.CheckInOverride : AuditActions.OverrideReject, nameof(AttendanceRecord), record.AttendanceId, cleanReason);
            db.SaveChanges();
            tx.Commit();
        });
        return error is null ? OperationResult.Ok() : OperationResult.Fail(error);
    }

    /// <summary>The override state in words, for lists and the profile.</summary>
    internal static string OverrideText(string? status, Guid? requestedBy, string? note, Guid? decidedBy, string? reason, NTA.APPLICATION.Lookups.TenantLookups lookups) => status switch
    {
        OverrideStatuses.Requested => $"Requested by {lookups.UserName(requestedBy)}: {note}",
        OverrideStatuses.Approved => $"Let in by {lookups.UserName(decidedBy)}: {reason}",
        OverrideStatuses.Rejected => $"Request rejected by {lookups.UserName(decidedBy)}: {reason}",
        _ => ""
    };

    /// <summary>
    /// The athlete's let-in record (Allowed, or an approved override) on that local day, if any.
    /// <paramref name="lockDay"/> (inside a transaction) holds an update range lock on the athlete's
    /// records for that day until commit, so a second desk waits and then sees the first check-in.
    /// </summary>
    private static AttendanceRecord? LetInOn(BranchDbContext db, Guid athleteId, DateOnly day, Guid? except = null, bool lockDay = false)
    {
        var start = AppClock.StartOfDayUtc(day);
        var end = AppClock.StartOfDayUtc(day.AddDays(1));
        if (lockDay)
            db.Database.ExecuteSqlRaw(
                "SELECT COUNT(*) FROM AttendanceRecords WITH (UPDLOCK, HOLDLOCK) WHERE AthleteId = {0} AND CheckInDateTime >= {1} AND CheckInDateTime < {2}",
                athleteId, start, end);
        var skip = except ?? Guid.Empty;
        return db.AttendanceRecords.AsNoTracking()
            .Where(r => r.AthleteId == athleteId && r.CheckInDateTime >= start && r.CheckInDateTime < end && r.AttendanceId != skip
                        && (r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved))
            .OrderBy(r => r.CheckInDateTime)
            .FirstOrDefault();
    }

    private static string OnceADay(string athlete, AttendanceRecord letIn)
    {
        var at = AppClock.ToLocal(letIn.CheckInDateTime);
        var when = DateOnly.FromDateTime(at) == AppClock.Today ? "today" : "on " + AppClock.FormatDate(DateOnly.FromDateTime(at));
        return $"{athlete} already checked in {when} at {at:h:mm tt}" +
               (letIn.OverrideStatus == OverrideStatuses.Approved ? " (let in by Admin override)" : "") +
               ". An athlete can check in once a day.";
    }

    private static string AthleteName(BranchDbContext db, Guid athleteId) =>
        db.Athletes.AsNoTracking().Where(a => a.AthleteId == athleteId).Select(a => a.FirstName + " " + a.LastName).FirstOrDefault() ?? "This athlete";

    private sealed record AthleteState(Athlete Athlete, string MembershipStatus, List<Charge> OverdueCharges, CheckInEvaluation Evaluation);

    private static AthleteState? LoadState(BranchDbContext db, Guid athleteId)
    {
        var athlete = db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return null;

        var today = AppClock.Today;
        var status = MembershipRules.EffectiveStatus(athlete.MembershipStatus, athlete.MembershipExpiryDate, today);
        // An unpaid event fee blocks that event (no result, no roster place), never the daily class.
        var overdue = db.Charges.AsNoTracking()
            .Where(c => c.AthleteId == athleteId && c.Status == ChargeStatuses.Unpaid && c.DueDate != null && c.DueDate < today
                        && c.ChargeType != ChargeTypes.PromotionTest && c.ChargeType != ChargeTypes.Tournament)
            .ToList();
        return new AthleteState(athlete, status, overdue, CheckInRules.Evaluate(status, overdue.Count > 0));
    }
}
