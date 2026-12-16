using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>Feedback & Complaints tab, Log form, and Admin-only Resolve (spec 4.3 – 4.5).</summary>
public sealed class FeedbackService : ServiceBase
{
    public FeedbackService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<FeedbackListItem> List(FeedbackFilter filter)
    {
        if (!CanRead(Features.Feedback)) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var query = db.FeedbackComplaints.AsNoTracking().Include(f => f.Athlete).AsQueryable();
        if (filter.Type is { } type) query = query.Where(f => f.Type == type);
        if (filter.Status is { } status) query = query.Where(f => f.Status == status);

        return query.OrderByDescending(f => f.CreatedAt).ToList()
            .Select(f => new FeedbackListItem
            {
                FeedbackId = f.FeedbackId,
                IsOpen = FeedbackRules.IsOpen(f.Status),
                Description = f.Description,
                ResolutionSummary = f.ResolvedBy is null
                    ? ""
                    : $"{Labels.FeedbackStatus(f.Status)} by {lookups.UserName(f.ResolvedBy)} on {AppClock.FormatDateTime(f.ResolvedAt)}: {f.ResolutionNotes}",
                ReviewSummary = f.ReviewStartedBy is null
                    ? ""
                    : $"Under review by {lookups.UserName(f.ReviewStartedBy)} since {AppClock.FormatDateTime(f.ReviewStartedAt)}: {f.ReviewNotes}",
                Type = f.Type,
                About = lookups.UserName(f.SubjectStaffId),
                Status = Labels.FeedbackStatus(f.Status),
                FiledBy = f.Athlete?.FullName ?? "Anonymous",
                Date = AppClock.FormatDate(f.CreatedAt),
                RecordedBy = lookups.UserName(f.RecordedBy)
            }).ToList();
    }

    /// <summary>
    /// "About" dropdown: active Desk Staff and Managers only. Admins are excluded IN THE QUERY,
    /// so they never reach the UI at all.
    /// </summary>
    public List<ListOption> SubjectStaffOptions()
    {
        using var db = Databases.Branch();
        return db.Users.AsNoTracking()
            .Where(u => u.IsActive && (u.Role == UserRoles.DeskStaff || u.Role == UserRoles.Manager))
            .OrderBy(u => u.FullName)
            .Select(u => new { u.UserId, u.FullName, u.Role })
            .ToList()
            .Select(u => new ListOption(u.UserId, $"{u.FullName} ({Labels.Role(u.Role)})"))
            .ToList();
    }

    public OperationResult<Guid> Log(FeedbackFormModel model)
    {
        if (DenyWrite<Guid>(Features.Feedback) is { } locked) return locked;
        var errors = new List<string>();
        if (!FeedbackTypes.All.Contains(model.Type ?? "")) errors.Add("Type is required.");
        errors.AddIf(InputRules.Text(model.Description, "Description", 2000, required: true, minLetters: 3));

        // Re-check the subject server-side: must be an active Desk Staff / Manager, never an Admin.
        if (model.SubjectStaffId is not { } subjectId) errors.Add("Select the staff member this is about.");
        else
        {
            using var club = Databases.Branch();
            var subject = club.Users.AsNoTracking().FirstOrDefault(u => u.UserId == subjectId);
            if (subject is null || !subject.IsActive || !FeedbackRules.IsValidSubjectRole(subject.Role))
                errors.Add("Feedback can only be about an active Desk Staff member or Manager.");
        }

        using var db = Databases.Branch();
        if (model.AthleteId is { } athleteId && !db.Athletes.Any(a => a.AthleteId == athleteId))
            errors.Add("The selected athlete was not found.");

        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        var entry = new FeedbackComplaint
        {
            Type = model.Type!,
            SubjectStaffId = model.SubjectStaffId!.Value,
            AthleteId = model.AthleteId,
            Description = model.Description.Trim(),
            Status = FeedbackStatuses.Pending,   // always starts Pending
            RecordedBy = Session.UserId
        };
        db.FeedbackComplaints.Add(entry);
        Audit(db, AuditActions.Create, nameof(FeedbackComplaint), entry.FeedbackId, $"{entry.Type} logged{(entry.AthleteId is null ? " (anonymous)" : "")}");
        db.SaveChanges();
        return OperationResult<Guid>.Ok(entry.FeedbackId);
    }

    /// <summary>Admin: starts the review and records who, when and why (kept after it is closed).</summary>
    public OperationResult MarkUnderReview(Guid feedbackId, string notes)
    {
        if (DenyWrite(Features.Feedback) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "change the status of feedback") is { } denied) return denied;
        if (Clean(notes) is not { } why) return OperationResult.Fail("Say what is being reviewed (e.g. who you will talk to).");
        if (InputRules.Text(why, "Notes", 1000, minLetters: 3) is { } badNotes) return OperationResult.Fail(badNotes);
        using var db = Databases.Branch();
        var entry = db.FeedbackComplaints.FirstOrDefault(f => f.FeedbackId == feedbackId);
        if (entry is null) return OperationResult.Fail("Entry not found.");
        if (entry.Status != FeedbackStatuses.Pending) return OperationResult.Fail("Only a Pending entry can be moved to Under Review.");
        entry.Status = FeedbackStatuses.UnderReview;
        entry.ReviewStartedBy = Session.UserId;
        entry.ReviewStartedAt = AppClock.UtcNow;
        entry.ReviewNotes = why;
        Audit(db, AuditActions.FeedbackReview, nameof(FeedbackComplaint), entry.FeedbackId, why);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Admin-only: close as Resolved or Dismissed with required notes.</summary>
    public OperationResult Resolve(Guid feedbackId, string outcome, string notes)
    {
        if (DenyWrite(Features.Feedback) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "resolve or dismiss feedback") is { } denied) return denied;
        if (outcome is not (FeedbackStatuses.Resolved or FeedbackStatuses.Dismissed))
            return OperationResult.Fail("Choose Resolved or Dismissed.");
        if (Clean(notes) is not { } cleanNotes) return OperationResult.Fail("Resolution notes are required.");
        if (InputRules.Text(cleanNotes, "Resolution notes", 2000, minLetters: 3) is { } badNotes) return OperationResult.Fail(badNotes);

        using var db = Databases.Branch();
        var entry = db.FeedbackComplaints.FirstOrDefault(f => f.FeedbackId == feedbackId);
        if (entry is null) return OperationResult.Fail("Entry not found.");
        if (!FeedbackRules.IsOpen(entry.Status)) return OperationResult.Fail($"This entry is already {entry.Status}.");

        entry.Status = outcome;
        entry.ResolutionNotes = cleanNotes;
        entry.ResolvedBy = Session.UserId;
        entry.ResolvedAt = AppClock.UtcNow;
        Audit(db, AuditActions.FeedbackResolve, nameof(FeedbackComplaint), entry.FeedbackId, outcome);
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
