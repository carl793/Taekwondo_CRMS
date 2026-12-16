using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>Leads & Inquiries → Leads tab, Add/Edit Lead with inline trial booking, and conversion.</summary>
public sealed class LeadService : ServiceBase
{
    public LeadService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<LeadListItem> List(LeadFilter filter)
    {
        if (!CanRead(Features.Leads)) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();

        var query = db.Leads.AsNoTracking();
        if (Clean(filter.Search) is { } q)
            query = query.Where(l => (l.FirstName + " " + l.LastName).Contains(q)
                                     || (l.ContactNumber != null && l.ContactNumber.Contains(q))
                                     || (l.Email != null && l.Email.Contains(q)));
        if (filter.Status is { } status) query = query.Where(l => l.Status == status);
        if (filter.Source is { } source) query = query.Where(l => l.Source == source);
        if (filter.InquiryReasonId is { } reason) query = query.Where(l => l.InquiryReasonId == reason);
        if (filter.AssignedTo is { } assignee) query = query.Where(l => l.AssignedTo == assignee);

        // Only what the list shows (not the interest notes, up to 1,000 characters each): less to read and sort (NFR pass, 2026-12-07).
        var leads = query.OrderByDescending(l => l.CreatedAt).Select(l => new Lead
        {
            LeadId = l.LeadId, FirstName = l.FirstName, LastName = l.LastName, ContactNumber = l.ContactNumber, Email = l.Email,
            Source = l.Source, InquiryReasonId = l.InquiryReasonId, Status = l.Status, AssignedTo = l.AssignedTo, CreatedAt = l.CreatedAt
        }).ToList();
        var ids = leads.Select(l => l.LeadId).ToList();
        var trialsByLead = db.TrialSessions.AsNoTracking()
            .WhereIn(t => t.LeadId, ids)   // any number of leads (QueryLists)
            .ToList()
            .ToLookup(t => t.LeadId);

        var now = AppClock.UtcNow;
        return leads.Select(l => new LeadListItem
        {
            LeadId = l.LeadId,
            CanConvert = LeadRules.CanConvert(l.Status),
            IsConverted = l.Status == LeadStatuses.Converted,
            Name = l.FullName,
            Contact = l.ContactNumber ?? l.Email ?? "",
            Source = Labels.LeadSource(l.Source),
            InquiryReason = lookups.InquiryReasonName(l.InquiryReasonId),
            Status = Labels.LeadStatus(l.Status),
            TrialStatus = DescribeTrial(TrialRules.Latest(trialsByLead[l.LeadId]), now),
            NextTrial = NextTrial(TrialRules.Latest(trialsByLead[l.LeadId]), now),
            AssignedTo = lookups.UserName(l.AssignedTo),
            DateAdded = AppClock.FormatDate(l.CreatedAt)
        }).ToList();
    }

    /// <summary>Derived "Trial Status" column, from the lead's most recent TrialSession.</summary>
    private static string DescribeTrial(TrialSession? latest, DateTime utcNow) => latest switch
    {
        null => "—",
        { Status: TrialStatuses.Scheduled } t when TrialRules.IsOverdue(t, utcNow) =>
            $"Overdue · {AppClock.FormatDateTime(t.ScheduledAt)}",
        { Status: TrialStatuses.Scheduled } t => $"Scheduled · {AppClock.FormatDateTime(t.ScheduledAt)}",
        { Status: TrialStatuses.Attended } => "Attended",
        { Status: TrialStatuses.NoShow } => "No-Show",
        { Status: TrialStatuses.Cancelled } => "Cancelled",
        var t => Labels.TrialStatus(t.Status)
    };

    /// <summary>The trial class still to come, for the leads table: only a Scheduled one counts.</summary>
    private static string NextTrial(TrialSession? latest, DateTime utcNow) => latest switch
    {
        { Status: TrialStatuses.Scheduled } t when TrialRules.IsOverdue(t, utcNow) => $"Overdue · {AppClock.FormatDateTime(t.ScheduledAt)}",
        { Status: TrialStatuses.Scheduled } t => AppClock.FormatDateTime(t.ScheduledAt),
        _ => "—"
    };

    /// <summary>Pipeline badge counts across ALL leads (not affected by the list filters).</summary>
    public Dictionary<string, int> PipelineCounts()
    {
        if (!CanRead(Features.Leads)) return new();
        using var db = Databases.Branch();
        var counts = db.Leads.AsNoTracking().GroupBy(l => l.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(x => x.Key, x => x.Count);
        return LeadStatuses.All.ToDictionary(s => s, s => counts.GetValueOrDefault(s));
    }

    public LeadFormModel NewLead() => new()
    {
        AssignedTo = Session.UserId,     // defaults to the current user, reassignable
        Status = LeadStatuses.New
    };

    public OperationResult<LeadFormModel> Get(Guid leadId)
    {
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var lead = db.Leads.AsNoTracking()
            .Include(l => l.TrialSessions)
            .Include(l => l.ConvertedAthlete)
            .FirstOrDefault(l => l.LeadId == leadId);
        if (lead is null) return OperationResult<LeadFormModel>.Fail("Lead not found.");

        var now = AppClock.UtcNow;
        var latest = TrialRules.Latest(lead.TrialSessions);
        var model = new LeadFormModel
        {
            LeadId = lead.LeadId,
            FirstName = lead.FirstName,
            LastName = lead.LastName,
            GuardianName = lead.GuardianName,
            ContactNumber = lead.ContactNumber,
            Email = lead.Email,
            Source = lead.Source,
            InquiryReasonId = lead.InquiryReasonId,
            InterestNotes = lead.InterestNotes,
            AssignedTo = lead.AssignedTo,
            Status = lead.Status,
            IsConverted = lead.Status == LeadStatuses.Converted,
            ConvertedAthleteName = lead.ConvertedAthlete?.FullName,
            DateAdded = AppClock.FormatDateTime(lead.CreatedAt),
            ActiveTrial = TrialRules.IsActive(latest)
                ? new TrialSummary
                {
                    TrialId = latest!.TrialId,
                    ScheduledAt = AppClock.ToLocal(latest.ScheduledAt),
                    IsOverdue = TrialRules.IsOverdue(latest, now),
                    BookedBy = lookups.UserName(latest.BookedBy)
                }
                : null,
            TrialHistory = BuildHistory(lead.TrialSessions, lookups, now)
        };
        return OperationResult<LeadFormModel>.Ok(model);
    }

    internal static List<TrialHistoryItem> BuildHistory(IEnumerable<TrialSession> sessions, TenantLookups lookups, DateTime utcNow)
    {
        var list = sessions.OrderByDescending(t => t.CreatedAt).ToList();
        var byId = list.ToDictionary(t => t.TrialId);
        return list.Select(t => new TrialHistoryItem
        {
            TrialId = t.TrialId,
            ScheduledAt = AppClock.FormatDateTime(t.ScheduledAt),
            Status = TrialRules.IsOverdue(t, utcNow) ? "Overdue" : Labels.TrialStatus(t.Status),
            BookedBy = lookups.UserName(t.BookedBy),
            BookedOn = AppClock.FormatDate(t.CreatedAt),
            Note = t.RescheduledFromId is { } from && byId.TryGetValue(from, out var prev)
                ? $"Rescheduled from {AppClock.FormatDateTime(prev.ScheduledAt)}"
                : ""
        }).ToList();
    }

    /// <summary>Creates or updates a lead; optionally books a first/next trial in the same save.</summary>
    public OperationResult<Guid> Save(LeadFormModel model)
    {
        if (DenyWrite<Guid>(Features.Leads) is { } locked) return locked;
        if (model.ScheduleTrial && DenyWrite<Guid>(Features.TrialBookings) is { } trialLocked) return trialLocked;
        var lookups = LoadLookups();
        using var db = Databases.Branch();

        Lead lead;
        if (model.LeadId is { } id)
        {
            var existing = db.Leads.Include(l => l.TrialSessions).FirstOrDefault(l => l.LeadId == id);
            if (existing is null) return OperationResult<Guid>.Fail("Lead not found.");
            if (existing.Status == LeadStatuses.Converted)
                return OperationResult<Guid>.Fail("This lead has been converted to an athlete and is kept as a read-only record.");
            lead = existing;
        }
        else
        {
            lead = new Lead();
        }

        var errors = new List<string>();

        // "Converted" is never manually selectable — only the Convert action sets it.
        if (!LeadStatuses.ManuallySelectable.Contains(model.Status))
            errors.Add("Status must be New, Contacted, Follow-up or Lost. \"Converted\" is set only by Convert to Athlete.");

        var assignee = lookups.User(model.AssignedTo);
        if (assignee is null) errors.Add("Assigned To is required.");
        else if (!assignee.IsActive && assignee.UserId != lead.AssignedTo)
            errors.Add($"{assignee.FullName} is no longer an active user.");

        var reason = lookups.InquiryReason(model.InquiryReasonId);
        if (reason is not null && !reason.IsActive && reason.InquiryReasonId != lead.InquiryReasonId)
            errors.Add($"The inquiry reason \"{reason.Name}\" is no longer in use.");

        lead.FirstName = CleanRequired(model.FirstName);
        lead.LastName = CleanRequired(model.LastName);
        lead.GuardianName = Clean(model.GuardianName);
        lead.ContactNumber = Clean(model.ContactNumber);
        lead.Email = Clean(model.Email);
        lead.Source = model.Source ?? "";
        lead.InquiryReasonId = reason?.InquiryReasonId ?? Guid.Empty;
        lead.InterestNotes = Clean(model.InterestNotes);
        lead.AssignedTo = assignee?.UserId ?? Guid.Empty;
        if (LeadStatuses.ManuallySelectable.Contains(model.Status)) lead.Status = model.Status;

        errors.InsertRange(0, LeadRules.Validate(lead, reason?.Name));

        if (model.ScheduleTrial)
        {
            if (TrialRules.IsActive(TrialRules.Latest(lead.TrialSessions)))
                errors.Add("This lead already has a scheduled trial. Use Reschedule instead.");
            else if (model.TrialScheduledAt is not { } when)
                errors.Add("Pick a date and time for the trial class.");
            else if (AppClock.ToUtc(when) <= AppClock.UtcNow)
                errors.Add("The trial date/time must be in the future.");
        }

        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        if (model.LeadId is null) db.Leads.Add(lead);

        if (model.ScheduleTrial)
        {
            lead.TrialSessions.Add(new TrialSession
            {
                ScheduledAt = AppClock.ToUtc(model.TrialScheduledAt!.Value),
                Status = TrialStatuses.Scheduled,
                BookedBy = Session.UserId
            });
        }

        db.SaveChanges();
        return OperationResult<Guid>.Ok(lead.LeadId);
    }

    /// <summary>Registration form pre-filled from the lead (spec 2.5). Everything else is entered at conversion.</summary>
    public OperationResult<AthleteFormModel> GetConversionDraft(Guid leadId, TenantLookups lookups)
    {
        using var db = Databases.Branch();
        var lead = db.Leads.AsNoTracking().FirstOrDefault(l => l.LeadId == leadId);
        if (lead is null) return OperationResult<AthleteFormModel>.Fail("Lead not found.");
        if (!LeadRules.CanConvert(lead.Status))
            return OperationResult<AthleteFormModel>.Fail($"A {Labels.LeadStatus(lead.Status)} lead cannot be converted.");

        var today = AppClock.Today;
        return OperationResult<AthleteFormModel>.Ok(new AthleteFormModel
        {
            SourceLeadId = lead.LeadId,
            FirstName = lead.FirstName,
            LastName = lead.LastName,
            ContactNumber = lead.ContactNumber,
            Email = lead.Email,
            GuardianName = lead.GuardianName,
            BeltRankId = lookups.StartingBeltRankId,
            EnrollmentDate = today,
            MembershipStartDate = today,
            PaymentDate = today,
            // The promos for everyone, plus any a running campaign sent to this lead (e.g. a welcome offer).
            Offers = OfferEligibility.Choices(lookups, OfferEligibility.Load(db, athleteId: null, lead.LeadId, today), today)
        });
    }

    /// <summary>
    /// Creates the athlete and marks the lead Converted in ONE SaveChanges (one transaction):
    /// if the athlete insert fails, the lead is never marked Converted. The lead row is kept.
    /// </summary>
    public OperationResult<Guid> ConvertToAthlete(AthleteFormModel model)
    {
        // Conversion records the lead's outcome AND registers the athlete with their first payment.
        if (DenyWrite<Guid>(Features.Leads) is { } locked) return locked;
        if (DenyWrite<Guid>(Features.Registration) is { } regLocked) return regLocked;
        if (model.SourceLeadId is not { } leadId) return OperationResult<Guid>.Fail("No lead selected for conversion.");

        var lookups = LoadLookups();
        using var db = Databases.Branch();
        // Two desks at once (NFR scan, 2026-12-11): the lead's row is locked until this save commits, so a second conversion
        // at the same moment finds the lead Converted and is refused below; without the lock both made an athlete.
        var result = OperationResult<Guid>.Fail("The conversion could not be saved. Please try again.");
        InTransaction(db, () =>
        {
            db.Database.ExecuteSql($"SELECT COUNT(*) FROM Leads WITH (UPDLOCK, HOLDLOCK) WHERE LeadId = {leadId}");
            result = Convert(db, model, leadId, lookups);
            return result.Succeeded;
        });
        return result;
    }

    /// <summary>The body of <see cref="ConvertToAthlete"/>, run under the lead's lock (it may run again on a transient retry).</summary>
    private OperationResult<Guid> Convert(BranchDbContext db, AthleteFormModel model, Guid leadId, TenantLookups lookups)
    {
        var lead = db.Leads.FirstOrDefault(l => l.LeadId == leadId);
        if (lead is null) return OperationResult<Guid>.Fail("Lead not found.");
        if (!LeadRules.CanConvert(lead.Status))
            return OperationResult<Guid>.Fail($"This lead is already {Labels.LeadStatus(lead.Status)} and cannot be converted.");

        var athlete = new Athlete();
        var errors = AthleteFormMapper.Apply(athlete, model, lookups, AppClock.Today, isNew: true);
        errors.AddRange(RegistrationPayment.Validate(model, lookups, AppClock.Today));
        if (OfferEligibility.Problem(db, lookups, model.PromoId, athleteId: null, leadId, membershipCharge: true, AppClock.Today) is { } offer && !errors.Contains(offer))
            errors.Add(offer);
        if (RegistrationPayment.LateProblem(Session, model) is { } late) errors.Add(late);
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        db.Athletes.Add(athlete);
        if (RegistrationPayment.Add(db, athlete, model, lookups, Session.UserId) is { } paid)
            Audit(db, AuditActions.PaymentRecord, nameof(Payment), paid.Payment.PaymentId, paid.AuditText);
        lead.Status = LeadStatuses.Converted;
        lead.ConvertedAthlete = athlete;
        Audit(db, AuditActions.ConvertLead, nameof(Lead), lead.LeadId, $"Converted to athlete {athlete.AthleteId}");
        EmailAutomationService.OnRegistered(db, Session, athlete);

        db.SaveChanges();
        return OperationResult<Guid>.Ok(athlete.AthleteId);
    }
}
