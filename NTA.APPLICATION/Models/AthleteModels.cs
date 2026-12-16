using System.ComponentModel;

namespace NTA.APPLICATION.Models;

public sealed class AthleteFilter
{
    public string? Search { get; set; }
    public Guid? BeltRankId { get; set; }
    public string? MembershipStatus { get; set; }
    public Guid? AgeCategoryId { get; set; }
    public Guid? WeightCategoryId { get; set; }
}

/// <summary>Row on the Registration list (spec 3.1).</summary>
public sealed class AthleteListItem
{
    [Browsable(false)] public Guid AthleteId { get; init; }
    [Browsable(false)] public bool IsSuspended { get; init; }

    public string Name { get; init; } = "";
    [DisplayName("Belt Rank")] public string BeltRank { get; init; } = "";
    [DisplayName("Age Category")] public string AgeCategory { get; init; } = "";
    [DisplayName("Weight Category")] public string WeightCategory { get; init; } = "";
    [DisplayName("Membership Status")] public string MembershipStatus { get; init; } = "";
    [DisplayName("Membership Expiry")] public string MembershipExpiry { get; init; } = "";
    public string Contact { get; init; } = "";
    /// <summary>The membership plan's name.</summary>
    public string Plan { get; init; } = "";
    /// <summary>Enrollment date.</summary>
    public string Enrolled { get; init; } = "";
}

/// <summary>
/// Add / Edit Athlete form (spec 3.2). Only user-entered fields live here — Age,
/// Age/Weight Category, Expiry and Status are computed (see AthleteDerivedValues).
/// </summary>
public sealed class AthleteFormModel
{
    public Guid? AthleteId { get; set; }
    /// <summary>Set when this registration is a Lead → Athlete conversion.</summary>
    public Guid? SourceLeadId { get; set; }

    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public DateOnly? Birthdate { get; set; }
    public string? Gender { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Specialization { get; set; }
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContact { get; set; }
    public string? GuardianName { get; set; }
    public string? GuardianContactNumber { get; set; }
    /// <summary>Defaults unchecked — explicit consent, never assumed.</summary>
    public bool EmailOptIn { get; set; }
    public Guid? BeltRankId { get; set; }
    public Guid? MembershipPlanId { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public DateOnly MembershipStartDate { get; set; }

    /// <summary>Read-only: the stored status, so the form knows about a Suspension.</summary>
    public string? StoredMembershipStatus { get; set; }

    // ---- Membership payment: first-time registration / lead conversion only ----
    /// <summary>False = "collect later": an Unpaid membership charge due on the start date is created instead.</summary>
    public bool CollectPaymentNow { get; set; } = true;
    /// <summary>Required (Admin) when the registration payment was received more than 7 days ago.</summary>
    public string? LateReason { get; set; }
    /// <summary>An existing athlete's expiry as paid for (shown, never edited in the form).</summary>
    public DateOnly? StoredMembershipExpiry { get; set; }
    public Guid? PromoId { get; set; }
    /// <summary>
    /// The promos this registration may use (QA round, 2026-12-16): the club's promos for everyone, plus those a running
    /// campaign sent to the lead being converted. Filled by the service; the save checks the chosen one again.
    /// </summary>
    public List<OfferChoice> Offers { get; set; } = new();
    public string? PaymentMethod { get; set; } = DOMAIN.Common.PaymentMethods.Cash;
    public decimal? AmountTendered { get; set; }
    /// <summary>"Received at": when the cash was actually received.</summary>
    public DateOnly PaymentDate { get; set; }
}

/// <summary>Values the form shows read-only, recalculated live as the inputs change.</summary>
public sealed class AthleteDerivedValues
{
    public int? Age { get; init; }
    public string AgeText { get; init; } = "";
    public bool RequiresGuardian { get; init; }
    public string AgeCategory { get; init; } = "";
    public string WeightCategory { get; init; } = "";
    public DateOnly? ExpiryDate { get; init; }
    public string ExpiryText { get; init; } = "";
    public string MembershipStatus { get; init; } = "";

    // ---- Membership payment (registration) ----
    public decimal? ListPrice { get; init; }
    public decimal Discount { get; init; }
    public decimal? AmountDue { get; init; }
    public decimal ChangeDue { get; init; }
    /// <summary>Blocking problem with the payment section (e.g. tendered short), or null.</summary>
    public string? PaymentProblem { get; init; }
}

public sealed class AttendanceFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

/// <summary>Row on the Attendance list (spec 3.3).</summary>
public sealed class AttendanceListItem
{
    [Browsable(false)] public Guid AttendanceId { get; init; }
    /// <summary>Denied, and staff asked an Admin to let the athlete in: an Admin can approve or reject.</summary>
    [Browsable(false)] public bool OverrideRequested { get; init; }
    /// <summary>Who asked for the override (a column on Business Management → Operations).</summary>
    [DisplayName("Requested by")] public string RequestedBy { get; init; } = "";
    [Browsable(false)] public string RequestNote { get; init; } = "";

    [DisplayName("Athlete Name")] public string AthleteName { get; init; } = "";
    [DisplayName("Check-in Date/Time")] public string CheckInDateTime { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Denial Reason")] public string DenialReason { get; init; } = "";
    [DisplayName("Override")] public string Override { get; init; } = "";
    [DisplayName("Recorded By")] public string RecordedBy { get; init; } = "";
    /// <summary>The denial reason and the override's state in one line ("Expired membership · override waiting").</summary>
    public string Note { get; init; } = "";
}

/// <summary>What the system will decide if this athlete checks in now (shown before saving).</summary>
/// <summary>An athlete's check-in QR code: what it says, and the picture (PNG).</summary>
public sealed record AthleteQrCode(string AthleteName, string Payload, byte[] Png);

public sealed class CheckInPreview
{
    public Guid AthleteId { get; init; }
    public string AthleteName { get; init; } = "";
    /// <summary>The athlete's photo address (null = none), so the desk can see who is checking in.</summary>
    public string? PhotoUrl { get; init; }
    public string MembershipStatus { get; init; } = "";
    public string MembershipExpiry { get; init; } = "";
    public int OverdueChargeCount { get; init; }
    public decimal OverdueAmount { get; init; }
    public bool WillBeAllowed { get; init; }
    public string DenialReason { get; init; } = "";
    /// <summary>Set when the athlete was already let in today: check-in is blocked (once a day).</summary>
    public string? CheckedInToday { get; init; }
    /// <summary>Information only: an earlier denied attempt today (the athlete may try again).</summary>
    public string? DeniedEarlierToday { get; init; }
}

public sealed class CheckInOutcome
{
    public Guid AttendanceId { get; init; }
    public bool IsAllowed { get; init; }
    public string DenialReason { get; init; } = "";
    public string CheckInTime { get; init; } = "";
}
