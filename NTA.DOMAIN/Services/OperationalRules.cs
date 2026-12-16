using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;

namespace NTA.DOMAIN.Services;

// Pure business rules for the data-collection modules. No EF / database dependency:
// the application layer loads the rows and passes them in.

public static class ContactRules
{
    /// <summary>
    /// Blank is valid (field is optional); anything typed must be a real address. Since the QA round (2026-12-16)
    /// this is the strict check of <see cref="InputRules.Email"/>: MailAddress accepted "name@club" (no ending)
    /// and misspelled providers such as "gmail.con", which can never be delivered.
    /// </summary>
    public static bool IsValidEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) || InputRules.Email(email) is null;
}

public static class MembershipRules
{
    /// <summary>Expiry = Start Date + plan duration. Never user-entered.</summary>
    public static DateOnly ComputeExpiry(DateOnly startDate, int durationMonths) => startDate.AddMonths(durationMonths);

    /// <summary>
    /// Period bought by a membership renewal paid on <paramref name="paidOn"/>. Renewing early
    /// stacks onto the current expiry (no days lost); after a lapse it starts on the payment date.
    /// </summary>
    public static (DateOnly Start, DateOnly End) RenewalPeriod(DateOnly? currentExpiry, DateOnly paidOn, int durationMonths)
    {
        var start = currentExpiry is { } expiry && expiry > paidOn ? expiry : paidOn;
        return (start, start.AddMonths(durationMonths));
    }

    /// <summary>
    /// Suspended is a manual Admin override and always wins. Otherwise the status is
    /// derived from the expiry date: Active only while the expiry date is in the future.
    /// </summary>
    public static string EffectiveStatus(string? storedStatus, DateOnly? expiryDate, DateOnly today)
    {
        if (storedStatus == MembershipStatuses.Suspended) return MembershipStatuses.Suspended;
        return expiryDate is { } expiry && expiry > today ? MembershipStatuses.Active : MembershipStatuses.Expired;
    }
}

public static class PricingRules
{
    public static bool IsPromoAvailable(bool isActive, DateOnly? validFrom, DateOnly? validTo, DateOnly today) =>
        isActive && (validFrom is null || validFrom <= today) && (validTo is null || today <= validTo);

    /// <summary>
    /// Why a promo can't be used on this charge, for this person, today (null = it can). QA round, 2026-12-16: a promo
    /// says who may use it. The facts come from the caller: whether the charge is a membership (enrolment or renewal),
    /// whether a running campaign sent this promo to the person (not held back), and when they used it before.
    /// </summary>
    public static string? PromoProblem(Promo promo, DateOnly today, bool membershipCharge, bool sentByCampaign, DateOnly? usedOn)
    {
        if (!IsPromoAvailable(promo.IsActive, promo.ValidFrom, promo.ValidTo, today)) return "The selected discount is not available today.";
        if (promo.MembershipOnly && !membershipCharge)
            return $"The selected discount ({promo.Name}) is for memberships only (enrolment and renewals).";
        if (promo.Eligibility == PromoEligibility.CampaignOnly && !sentByCampaign)
            return $"The selected discount ({promo.Name}) is only for the people a running campaign sent it to.";
        if (promo.OncePerPerson && usedOn is { } used)
            return $"The selected discount ({promo.Name}) can be used once per person, and this athlete used it on {used:MMM d, yyyy}.";
        return null;
    }

    /// <summary>Discount in pesos, rounded to centavos and never more than the list price.</summary>
    public static decimal Discount(decimal listPrice, string? discountType, decimal discountValue)
    {
        if (listPrice <= 0 || discountValue <= 0) return 0m;
        var raw = discountType switch
        {
            PromoDiscountTypes.Percentage => listPrice * Math.Min(discountValue, 100m) / 100m,
            PromoDiscountTypes.FixedAmount => discountValue,
            _ => 0m
        };
        return Math.Round(Math.Min(raw, listPrice), 2, MidpointRounding.AwayFromZero);
    }
}

public static class ChargeRules
{
    public static bool IsOverdue(string status, DateOnly? dueDate, DateOnly today) =>
        status == ChargeStatuses.Unpaid && dueDate is { } due && due < today;

    public static string DisplayStatus(string status, DateOnly? dueDate, DateOnly today) =>
        IsOverdue(status, dueDate, today) ? ChargeStatuses.Overdue : status;

    /// <summary>The displayed status, with a refunded payment shown as Refunded.</summary>
    public static string DisplayStatus(string status, DateOnly? dueDate, DateOnly today, bool refunded) =>
        refunded && status == ChargeStatuses.Paid ? ChargeStatuses.Refunded : DisplayStatus(status, dueDate, today);

    /// <summary>Fees raised by an event: they block that event, never the daily check-in.</summary>
    public static bool IsEventFee(string chargeType) =>
        chargeType is ChargeTypes.PromotionTest or ChargeTypes.Tournament;
}

/// <summary>Rules shared by promotion tests and tournaments.</summary>
public static class EventRules
{
    /// <summary>
    /// The event has begun: its date has passed, or it is today and its start time (or, with no
    /// start time, the day itself) has been reached. Fees are refundable only before this.
    /// </summary>
    public static bool HasCommenced(DateOnly eventDate, TimeOnly? startTime, DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        if (eventDate != today) return eventDate < today;
        return startTime is not { } start || TimeOnly.FromDateTime(localNow) >= start;
    }

    /// <summary>A cancelled event never took place, so its fees stay refundable.</summary>
    public static bool IsRefundable(bool eventCancelled, DateOnly eventDate, TimeOnly? startTime, DateTime localNow) =>
        eventCancelled || !HasCommenced(eventDate, startTime, localNow);

    /// <summary>The entry's payment status, read from its charge (see EventFeeStates).</summary>
    public static string FeeState(Charge? charge, bool refunded, bool entryActive, DateOnly today) => charge switch
    {
        null => EventFeeStates.NoFee,
        { Status: ChargeStatuses.Void } => entryActive ? EventFeeStates.Waived : EventFeeStates.Cancelled,
        _ => ChargeRules.DisplayStatus(charge.Status, charge.DueDate, today, refunded)
    };

    /// <summary>Nothing is owed: free, paid or waived.</summary>
    public static bool IsSettled(string feeState) =>
        feeState is EventFeeStates.NoFee or EventFeeStates.Paid or EventFeeStates.Waived;

    public static bool IsOwed(string feeState) => feeState is EventFeeStates.Unpaid or EventFeeStates.Overdue;

    /// <summary>The tournament status shown: an open roster is Upcoming (Not submitted once its date has passed);
    /// a submitted roster is Completed once its date has passed.</summary>
    public static string TournamentDisplay(string status, DateOnly eventDate, DateOnly today) => status switch
    {
        TournamentStatuses.Submitted when eventDate < today => TournamentStatuses.Completed,
        TournamentStatuses.Open when eventDate < today => TournamentStatuses.Missed,
        TournamentStatuses.Open => TournamentStatuses.Upcoming,
        _ => status
    };
}

/// <summary>An athlete's competition class for one event, and what is missing from it.</summary>
public sealed record Division(int Age, string? AgeCategory, string? WeightClass, string? Level, string Text, IReadOnlyList<string> Problems)
{
    public bool IsComplete => Problems.Count == 0;
}

public static class DivisionRules
{
    /// <summary>Women's / Men's, or Girls' / Boys' for athletes under 18 on the event date.</summary>
    public static string GenderWord(string gender, int age) => (gender == Genders.Female, age < AthleteRules.AdultAge) switch
    {
        (true, true) => "Girls'",
        (true, false) => "Women's",
        (false, true) => "Boys'",
        _ => "Men's"
    };

    /// <summary>
    /// "{AgeCategory} {GenderWord} {Level} - {WeightClass}". Always derived, from the age ON THE
    /// EVENT DATE, gender, weight and belt. A Poomsae-only entry has no weight class.
    /// </summary>
    public static Division Derive(
        DateOnly birthdate, string gender, decimal weightKg, string discipline, DateOnly eventDate, string? beltName, string? competitionLevel,
        IEnumerable<NTA.DOMAIN.Entities.Club.AgeCategory> ages, IEnumerable<NTA.DOMAIN.Entities.Club.WeightCategory> weights)
    {
        var problems = new List<string>();
        var age = AthleteRules.ComputeAge(birthdate, eventDate);
        var ageCategory = ages.FirstOrDefault(c => age >= c.MinAge && age <= c.MaxAge)?.Name;
        if (ageCategory is null) problems.Add($"No age category covers {age}");
        if (competitionLevel is null) problems.Add($"{beltName ?? "Belt"} has no competition level");
        string? weightClass = null;
        var needsWeight = discipline != Specializations.Poomsae;
        if (needsWeight)
        {
            weightClass = AthleteRules.FindWeightCategory(weightKg, gender, weights)?.Name;
            if (weightClass is null) problems.Add($"No weight class covers {weightKg:0.##} kg");
        }
        var text = $"{ageCategory ?? "?"} {GenderWord(gender, age)} {competitionLevel ?? "?"}" + (needsWeight ? $" - {weightClass ?? "?"}" : "");
        return new Division(age, ageCategory, weightClass, competitionLevel, text, problems);
    }
}

/// <summary>Plan cancellations: how much of a paid membership period is given back.</summary>
public static class RefundRules
{
    /// <summary>
    /// A period that hasn't started is refundable in full. A running one is refundable for its
    /// unused days (today counts as used), rounded to centavos. A finished one is not.
    /// </summary>
    public static decimal MembershipMaximum(decimal paid, DateOnly periodStart, DateOnly periodEnd, DateOnly today)
    {
        if (today < periodStart) return paid;
        if (periodEnd <= today || periodEnd <= periodStart) return 0m;
        var total = periodEnd.DayNumber - periodStart.DayNumber;
        var unused = periodEnd.DayNumber - today.AddDays(1).DayNumber;
        return unused <= 0 ? 0m : Math.Round(paid * unused / total, 2, MidpointRounding.ToZero);
    }
}

/// <summary>At-risk rules: what puts an athlete on the retention list.</summary>
public static class RetentionRules
{
    public const char ReasonSeparator = ',';
    public const char EpisodeSeparator = '|';

    public static string AbsenceEpisode(DateOnly since) => $"absent:{since:yyyyMMdd}";
    public static string LapseEpisode(DateOnly expiry) => $"expired:{expiry:yyyyMMdd}";
    public static string UnpaidEpisode(Guid chargeId) => $"unpaid:{chargeId:N}";
    public static string DropEpisode(DateOnly start) => $"drop:{start:yyyyMMdd}";

    // ---- Attendance drop (Lab 2 revision, 2026-12-03): each athlete against their own habit.
    /// <summary>The recent window: the last 2 weeks (today included).</summary>
    public const int DropRecentDays = 14;
    /// <summary>The usual rate is measured over up to 8 weeks before the recent window...</summary>
    public const int DropUsualWeeks = 8;
    /// <summary>...and needs at least 4 of them (newer athletes have no habit yet).</summary>
    public const int DropMinUsualWeeks = 4;
    /// <summary>Only athletes who usually train at least this often per week are compared.</summary>
    public const double DropMinUsualPerWeek = 1.0;
    /// <summary>A drop flag that closed is not opened again within this many days.</summary>
    public const int DropQuietDays = 28;

    /// <summary>
    /// Check-ins per week: usual (the up-to-8 weeks before the last 2) and recent (the last 2 weeks),
    /// as of a day. Null when there is less than 4 weeks of history before the recent window.
    /// </summary>
    public static (double Usual, double Recent)? AttendanceRates(IReadOnlyCollection<DateOnly> letInDays, DateOnly asOf, DateOnly enrolled)
    {
        var recentStart = asOf.AddDays(1 - DropRecentDays);
        var usualEnd = recentStart.AddDays(-1);
        var usualStart = recentStart.AddDays(-7 * DropUsualWeeks);
        if (enrolled > usualStart) usualStart = enrolled;
        var usualDays = usualEnd.DayNumber - usualStart.DayNumber + 1;
        if (usualDays < 7 * DropMinUsualWeeks) return null;
        var usual = letInDays.Count(d => d >= usualStart && d <= usualEnd) / (usualDays / 7.0);
        var recent = letInDays.Count(d => d >= recentStart && d <= asOf) / (DropRecentDays / 7.0);
        return (usual, recent);
    }

    /// <summary>True when a regular athlete's recent rate is below the given percent of their usual rate.</summary>
    public static bool IsDrop((double Usual, double Recent)? rates, int percent) =>
        rates is { } r && r.Usual >= DropMinUsualPerWeek && r.Recent < r.Usual * percent / 100.0;

    public static string[] Split(string? joined, char separator) =>
        string.IsNullOrEmpty(joined) ? [] : joined.Split(separator, StringSplitOptions.RemoveEmptyEntries);
}

public static class StockRules
{
    /// <summary>In adds, Discard removes; Adjustment and Correction carry their own sign.</summary>
    public static int Signed(string movementType, int quantity) => movementType switch
    {
        EquipmentMovementTypes.In => Math.Abs(quantity),
        EquipmentMovementTypes.Discard => -Math.Abs(quantity),
        _ => quantity
    };

    /// <summary>Every movement but a delivery needs a reason.</summary>
    public static bool NeedsReason(string movementType) => movementType != EquipmentMovementTypes.In;

    public static bool IsLow(int stock, int threshold) => stock <= threshold;
}

public readonly record struct CheckInEvaluation(bool IsAllowed, string? DenialReason);

public static class CheckInRules
{
    /// <summary>The status shown everywhere: Allowed, Allowed (override), Override pending or Denied.</summary>
    public static string DisplayStatus(string status, string? overrideStatus) =>
        status == AttendanceStatuses.Allowed ? AttendanceDisplayStatuses.Allowed
        : overrideStatus switch
        {
            OverrideStatuses.Approved => AttendanceDisplayStatuses.AllowedByOverride,
            OverrideStatuses.Requested => AttendanceDisplayStatuses.OverridePending,
            _ => AttendanceDisplayStatuses.Denied
        };

    /// <summary>
    /// System evaluation — never staff-chosen. Denied when membership is not Active
    /// (Expired or Suspended) and/or the athlete has an overdue unpaid charge.
    /// </summary>
    public static CheckInEvaluation Evaluate(string effectiveMembershipStatus, bool hasOverdueUnpaidCharge)
    {
        var membershipBlocked = effectiveMembershipStatus != MembershipStatuses.Active;
        return (membershipBlocked, hasOverdueUnpaidCharge) switch
        {
            (true, true) => new(false, DenialReasons.Both),
            (true, false) => new(false, DenialReasons.ExpiredMembership),
            (false, true) => new(false, DenialReasons.UnpaidBalance),
            _ => new(true, null)
        };
    }
}

public static class LeadRules
{
    public const string OtherInquiryReasonName = "Other";

    /// <summary>"Convert to Athlete" is offered regardless of trial history, unless Converted or Lost.</summary>
    public static bool CanConvert(string status) =>
        status != LeadStatuses.Converted && status != LeadStatuses.Lost;

    public static List<string> Validate(Lead lead, string? inquiryReasonName)
    {
        var errors = new List<string>();
        errors.AddIf(InputRules.PersonName(lead.FirstName, "First name"));
        errors.AddIf(InputRules.PersonName(lead.LastName, "Last name"));
        errors.AddIf(InputRules.PersonName(lead.GuardianName, "Guardian name", required: false, max: 200));
        if (string.IsNullOrWhiteSpace(lead.ContactNumber) && string.IsNullOrWhiteSpace(lead.Email))
            errors.Add("Enter at least one of Contact Number or Email.");
        errors.AddIf(InputRules.Phone(lead.ContactNumber, "Contact number"));
        errors.AddIf(InputRules.Email(lead.Email));
        if (!LeadSources.All.Contains(lead.Source)) errors.Add("Source is required.");
        if (lead.InquiryReasonId == Guid.Empty || inquiryReasonName is null) errors.Add("Inquiry reason is required.");
        if (string.Equals(inquiryReasonName, OtherInquiryReasonName, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(lead.InterestNotes))
            errors.Add("Interest notes are required when the inquiry reason is \"Other\".");
        else errors.AddIf(InputRules.Text(lead.InterestNotes, "Interest notes", 1000));
        if (lead.AssignedTo == Guid.Empty) errors.Add("Assigned To is required.");
        if (!LeadStatuses.All.Contains(lead.Status)) errors.Add("Status is not valid.");
        return errors;
    }
}

public static class TrialRules
{
    /// <summary>The lead's current trial = its most recently created session.</summary>
    public static TrialSession? Latest(IEnumerable<TrialSession> sessions) =>
        sessions.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.ScheduledAt).FirstOrDefault();

    public static bool IsActive(TrialSession? trial) => trial?.Status == TrialStatuses.Scheduled;

    /// <summary>
    /// Scheduled but the time has passed with no outcome recorded. Display-only prompt
    /// for staff — never auto-converted to NoShow (human-in-the-loop).
    /// </summary>
    public static bool IsOverdue(TrialSession trial, DateTime utcNow) =>
        trial.Status == TrialStatuses.Scheduled && trial.ScheduledAt < utcNow;

    /// <summary>Attended / NoShow / Reschedule / Cancel are only valid on a Scheduled trial.</summary>
    public static string? CannotActReason(TrialSession trial) =>
        trial.Status == TrialStatuses.Scheduled ? null : $"This trial is already {trial.Status} and can no longer be changed.";
}

public static class FeedbackRules
{
    /// <summary>Complaints can be about Desk Staff or Managers only — never an Admin.</summary>
    public static bool IsValidSubjectRole(string role) =>
        role == UserRoles.DeskStaff || role == UserRoles.Manager;

    public static bool IsOpen(string status) =>
        status == FeedbackStatuses.Pending || status == FeedbackStatuses.UnderReview;
}
