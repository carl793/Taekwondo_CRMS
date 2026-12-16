using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;

namespace NTA.DOMAIN.Services;

/// <summary>
/// Pure business rules for athletes. No EF / database dependency — callers pass in
/// the Tenant-Shared lookup rows they already loaded.
/// </summary>
public static class AthleteRules
{
    public const int AdultAge = 18;

    /// <summary>Age in whole years, always computed from Birthdate (never typed).</summary>
    public static int ComputeAge(DateOnly birthdate, DateOnly today)
    {
        var age = today.Year - birthdate.Year;
        if (birthdate > today.AddYears(-age)) age--;
        return age;
    }

    public static bool RequiresGuardian(DateOnly birthdate, DateOnly today) =>
        ComputeAge(birthdate, today) < AdultAge;

    /// <summary>
    /// Returns validation errors (empty = valid). Mirrors the Add Athlete field list:
    /// Guardian fields are required only when the athlete is under 18.
    /// </summary>
    public static List<string> Validate(Athlete athlete, DateOnly today)
    {
        var errors = Personal(athlete, today);
        errors.AddRange(Membership(athlete));
        errors.AddRange(Guardian(athlete, today));
        return errors;
    }

    /// <summary>
    /// The athlete's own details only (step 1 of an enrollment): everything <see cref="Validate"/> checks
    /// except the membership plan and its dates, with the same messages.
    /// </summary>
    public static List<string> ValidateDetails(Athlete athlete, DateOnly today)
    {
        var errors = Personal(athlete, today);
        errors.AddRange(Guardian(athlete, today));
        return errors;
    }

    private static List<string> Personal(Athlete athlete, DateOnly today)
    {
        var errors = new List<string>();

        errors.AddIf(InputRules.PersonName(athlete.FirstName, "First name"));
        errors.AddIf(InputRules.PersonName(athlete.LastName, "Last name"));
        errors.AddIf(InputRules.Birthdate(athlete.Birthdate, today));
        if (!Genders.All.Contains(athlete.Gender)) errors.Add("Gender is required.");
        errors.AddIf(InputRules.WeightKg(athlete.WeightKg));
        if (!Specializations.All.Contains(athlete.Specialization)) errors.Add("Specialization is required.");
        errors.AddIf(InputRules.Phone(athlete.ContactNumber, "Contact number"));
        errors.AddIf(InputRules.EmergencyContact(athlete.EmergencyContact));
        errors.AddIf(InputRules.Email(athlete.Email));
        errors.AddIf(InputRules.Address(athlete.Address));
        if (athlete.BeltRankId == Guid.Empty) errors.Add("Belt rank is required.");
        return errors;
    }

    private static List<string> Membership(Athlete athlete)
    {
        var errors = new List<string>();
        if (athlete.MembershipPlanId is null || athlete.MembershipPlanId == Guid.Empty) errors.Add("Membership plan is required.");
        if (athlete.EnrollmentDate == default) errors.Add("Enrollment date is required.");
        if (athlete.MembershipStartDate is null) errors.Add("Membership start date is required.");
        return errors;
    }

    private static List<string> Guardian(Athlete athlete, DateOnly today)
    {
        var errors = new List<string>();
        var minor = athlete.Birthdate != default && RequiresGuardian(athlete.Birthdate, today);
        if (minor && string.IsNullOrWhiteSpace(athlete.GuardianName))
            errors.Add("Guardian name is required for athletes under 18.");
        else errors.AddIf(InputRules.PersonName(athlete.GuardianName, "Guardian name", required: false, max: 200));
        if (minor && string.IsNullOrWhiteSpace(athlete.GuardianContactNumber))
            errors.Add("Guardian contact number is required for athletes under 18.");
        else errors.AddIf(InputRules.Phone(athlete.GuardianContactNumber, "Guardian contact number"));

        return errors;
    }

    public static Guid? DeriveAgeCategoryId(DateOnly birthdate, DateOnly today, IEnumerable<AgeCategory> categories)
    {
        var age = ComputeAge(birthdate, today);
        return categories.FirstOrDefault(c => age >= c.MinAge && age <= c.MaxAge)?.AgeCategoryId;
    }

    /// <summary>The athlete's weight class: one for their gender if the club has it, else a shared one.</summary>
    public static WeightCategory? FindWeightCategory(decimal weightKg, string? gender, IEnumerable<WeightCategory> categories) =>
        categories.Where(c => weightKg >= c.MinWeight && weightKg <= c.MaxWeight && (c.Gender is null || c.Gender == gender))
            .OrderBy(c => c.Gender is null)
            .FirstOrDefault();

    public static Guid? DeriveWeightCategoryId(decimal weightKg, string? gender, IEnumerable<WeightCategory> categories) =>
        FindWeightCategory(weightKg, gender, categories)?.WeightCategoryId;

    /// <summary>
    /// Re-derives both categories. Call on EVERY save where WeightKg or Birthdate
    /// may have changed, not only at registration.
    /// </summary>
    public static void ApplyDerivedCategories(
        Athlete athlete, DateOnly today,
        IEnumerable<AgeCategory> ageCategories, IEnumerable<WeightCategory> weightCategories)
    {
        athlete.AgeCategoryId = DeriveAgeCategoryId(athlete.Birthdate, today, ageCategories);
        athlete.WeightCategoryId = DeriveWeightCategoryId(athlete.WeightKg, athlete.Gender, weightCategories);
    }

    /// <summary>
    /// Progress toward the next belt. A session is a day the athlete was let in (allowed, or by an
    /// approved override) since the last promotion. It never expires; it resets only because a
    /// promotion moves LastPromotionDate forward.
    /// </summary>
    public static PromotionProgress GetPromotionProgress(int sessionsSinceLastPromotion, int requiredSessions)
    {
        var displayed = Math.Min(sessionsSinceLastPromotion, requiredSessions);
        return new PromotionProgress(displayed, requiredSessions, sessionsSinceLastPromotion >= requiredSessions);
    }

    /// <summary>
    /// The next belt: the smallest order above the current one (orders may have gaps), or null at
    /// the top. Never "current order + 1".
    /// </summary>
    public static BeltRank? NextBelt(BeltRank? current, IEnumerable<BeltRank> belts) =>
        current is null ? null : belts.Where(b => b.SortOrder > current.SortOrder).OrderBy(b => b.SortOrder).FirstOrDefault();
}

/// <summary>Displayed count is capped at Required (never shows e.g. 55/50).</summary>
public readonly record struct PromotionProgress(int DisplayedCount, int Required, bool IsEligible)
{
    public override string ToString() => $"{DisplayedCount}/{Required}";
}

public static class PaymentRules
{
    /// <summary>Live change computation for the payment form.</summary>
    public static decimal ComputeChange(decimal amountDue, decimal amountTendered) => amountTendered - amountDue;

    /// <summary>No partial payments: tendered must cover the full amount due.</summary>
    public static bool IsFullySettled(decimal amountDue, decimal amountTendered) => amountTendered >= amountDue;
}
