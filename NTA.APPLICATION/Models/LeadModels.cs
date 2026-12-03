using System.ComponentModel;

namespace NTA.APPLICATION.Models;

public sealed class LeadFilter
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Source { get; set; }
    public Guid? InquiryReasonId { get; set; }
    public Guid? AssignedTo { get; set; }
}

/// <summary>Row on the Leads list (spec 2.1).</summary>
public sealed class LeadListItem
{
    [Browsable(false)] public Guid LeadId { get; init; }
    [Browsable(false)] public bool CanConvert { get; init; }
    [Browsable(false)] public bool IsConverted { get; init; }

    public string Name { get; init; } = "";
    public string Contact { get; init; } = "";
    public string Source { get; init; } = "";
    [DisplayName("Inquiry Reason")] public string InquiryReason { get; init; } = "";
    public string Status { get; init; } = "";
    /// <summary>From the lead's most recent TrialSession: — / Scheduled · date / Overdue · date / Attended / No-Show / Cancelled.</summary>
    [DisplayName("Trial")] public string TrialStatus { get; init; } = "";
    [DisplayName("Assigned To")] public string AssignedTo { get; init; } = "";
    [DisplayName("Date Added")] public string DateAdded { get; init; } = "";
    /// <summary>The scheduled trial class still to come ("Overdue · …" once its time has passed), or "—".</summary>
    [DisplayName("Next trial")] public string NextTrial { get; init; } = "";
}

/// <summary>Add / Edit Lead form (spec 2.2) with the inline trial-booking section (2.3).</summary>
public sealed class LeadFormModel
{
    public Guid? LeadId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? GuardianName { get; set; }
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }
    public string? Source { get; set; }
    public Guid? InquiryReasonId { get; set; }
    public string? InterestNotes { get; set; }
    public Guid? AssignedTo { get; set; }
    public string Status { get; set; } = DOMAIN.Common.LeadStatuses.New;

    /// <summary>"Schedule a free trial class?" — only honoured when no active trial exists.</summary>
    public bool ScheduleTrial { get; set; }
    /// <summary>Local time.</summary>
    public DateTime? TrialScheduledAt { get; set; }

    // ---- Read-only context, filled by LeadService.Get ----
    public bool IsConverted { get; set; }
    public string? ConvertedAthleteName { get; set; }
    public string? DateAdded { get; set; }
    public TrialSummary? ActiveTrial { get; set; }
    public List<TrialHistoryItem> TrialHistory { get; set; } = new();
}

/// <summary>The lead's current Scheduled trial (latest TrialSession with Status = Scheduled).</summary>
public sealed class TrialSummary
{
    public Guid TrialId { get; init; }
    /// <summary>Local time.</summary>
    public DateTime ScheduledAt { get; init; }
    public bool IsOverdue { get; init; }
    public string BookedBy { get; init; } = "";
}

public sealed class TrialHistoryItem
{
    [Browsable(false)] public Guid TrialId { get; init; }
    [DisplayName("Scheduled For")] public string ScheduledAt { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Booked By")] public string BookedBy { get; init; } = "";
    [DisplayName("Booked On")] public string BookedOn { get; init; } = "";
    public string Note { get; init; } = "";
}

public sealed class TrialFilter
{
    /// <summary>A TrialStatuses code, "Overdue", or null for all.</summary>
    public string? Status { get; set; }
    public string? Search { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

/// <summary>Row on the Trial Bookings tab (spec 2.4).</summary>
public sealed class TrialListItem
{
    [Browsable(false)] public Guid TrialId { get; init; }
    [Browsable(false)] public Guid LeadId { get; init; }
    [Browsable(false)] public bool IsActionable { get; init; }

    [DisplayName("Lead Name")] public string LeadName { get; init; } = "";
    [DisplayName("Scheduled Date/Time")] public string ScheduledAt { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Booked By")] public string BookedBy { get; init; } = "";
    public string Note { get; init; } = "";
    /// <summary>The lead's number (or email) to call before the class.</summary>
    public string Contact { get; init; } = "";
}
