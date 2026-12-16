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

/// <summary>Athletes → Registration tab (spec 3.1 / 3.2).</summary>
public sealed class AthleteService : ServiceBase
{
    public AthleteService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<AthleteListItem> List(AthleteFilter filter)
    {
        if (!CanRead(Features.Registration)) return new();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();

        var query = db.Athletes.AsNoTracking();
        if (Clean(filter.Search) is { } q)
            query = query.Where(a => (a.FirstName + " " + a.LastName).Contains(q)
                                     || (a.ContactNumber != null && a.ContactNumber.Contains(q))
                                     || (a.Email != null && a.Email.Contains(q)));
        if (filter.BeltRankId is { } belt) query = query.Where(a => a.BeltRankId == belt);
        if (filter.AgeCategoryId is { } age) query = query.Where(a => a.AgeCategoryId == age);
        if (filter.WeightCategoryId is { } weight) query = query.Where(a => a.WeightCategoryId == weight);

        var rows = query.OrderByDescending(a => a.EnrollmentDate).ThenByDescending(a => a.CreatedAt).ToList()
            .Select(a => new { Athlete = a, Status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) });

        // Active/Expired is time-dependent, so the status filter runs on the effective value.
        if (filter.MembershipStatus is { } status) rows = rows.Where(r => r.Status == status);

        return rows.Select(r => new AthleteListItem
        {
            AthleteId = r.Athlete.AthleteId,
            IsSuspended = r.Status == MembershipStatuses.Suspended,
            Name = r.Athlete.FullName,
            BeltRank = lookups.BeltRankName(r.Athlete.BeltRankId),
            AgeCategory = lookups.AgeCategoryName(r.Athlete.AgeCategoryId),
            WeightCategory = lookups.WeightCategoryName(r.Athlete.WeightCategoryId),
            MembershipStatus = r.Status,
            MembershipExpiry = AppClock.FormatDate(r.Athlete.MembershipExpiryDate),
            Contact = r.Athlete.ContactNumber ?? r.Athlete.Email ?? "",
            Plan = lookups.PlanName(r.Athlete.MembershipPlanId),
            Enrolled = AppClock.FormatDate(r.Athlete.EnrollmentDate)
        }).ToList();
    }

    public int CountAll()
    {
        using var db = Databases.Branch();
        return db.Athletes.Count();
    }

    /// <summary>Searchable athlete dropdown source (check-in, payments, feedback).</summary>
    public List<ListOption> AthleteOptions()
    {
        using var db = Databases.Branch();
        var rows = db.Athletes.AsNoTracking()
            .OrderBy(a => a.FirstName).ThenBy(a => a.LastName)
            .Select(a => new { a.AthleteId, a.FirstName, a.LastName, a.EnrollmentDate, a.ContactNumber })
            .ToList();
        // Two athletes can share a name: their labels must still differ, because a picked or typed
        // label identifies the athlete (enrolment date + phone ending, or a short id).
        var shared = rows.GroupBy(a => $"{a.FirstName} {a.LastName}", StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return rows.Select(a =>
        {
            var name = $"{a.FirstName} {a.LastName}";
            if (!shared.Contains(name)) return new ListOption(a.AthleteId, name);
            var phone = a.ContactNumber is { Length: >= 4 } p ? "…" + p[^4..] : "#" + a.AthleteId.ToString("N")[..4].ToUpperInvariant();
            return new ListOption(a.AthleteId, $"{name} (enrolled {AppClock.FormatDate(a.EnrollmentDate)} · {phone})");
        }).ToList();
    }

    /// <summary>Blank registration with the spec's defaults.</summary>
    public AthleteFormModel NewAthlete(TenantLookups lookups)
    {
        var today = AppClock.Today;
        return new AthleteFormModel
        {
            BeltRankId = lookups.StartingBeltRankId,  // lowest SortOrder
            EnrollmentDate = today,
            MembershipStartDate = today,              // defaults to Enrollment Date
            EmailOptIn = false,
            PaymentDate = today,                      // "Received at" defaults to today
            // A walk-in: the promos for everyone (no campaign has sent this person anything yet).
            Offers = OfferEligibility.Choices(lookups, new OfferEligibility.Facts([], []), today)
        };
    }

    public OperationResult<AthleteFormModel> Get(Guid athleteId)
    {
        using var db = Databases.Branch();
        var a = db.Athletes.AsNoTracking().FirstOrDefault(x => x.AthleteId == athleteId);
        if (a is null) return OperationResult<AthleteFormModel>.Fail("Athlete not found.");

        return OperationResult<AthleteFormModel>.Ok(new AthleteFormModel
        {
            AthleteId = a.AthleteId,
            FirstName = a.FirstName,
            LastName = a.LastName,
            Birthdate = a.Birthdate,
            Gender = a.Gender,
            WeightKg = a.WeightKg,
            Specialization = a.Specialization,
            ContactNumber = a.ContactNumber,
            Email = a.Email,
            Address = a.Address,
            EmergencyContact = a.EmergencyContact,
            GuardianName = a.GuardianName,
            GuardianContactNumber = a.GuardianContactNumber,
            EmailOptIn = a.EmailOptIn,
            BeltRankId = a.BeltRankId,
            MembershipPlanId = a.MembershipPlanId,
            EnrollmentDate = a.EnrollmentDate,
            MembershipStartDate = a.MembershipStartDate ?? a.EnrollmentDate,
            StoredMembershipStatus = a.MembershipStatus,
            StoredMembershipExpiry = a.MembershipExpiryDate
        });
    }

    /// <summary>
    /// Live read-only values for the form (Age, categories, expiry, status). Pure — uses the
    /// same domain rules the save path uses, so what staff see is what gets stored.
    /// </summary>
    public static AthleteDerivedValues Derive(AthleteFormModel model, TenantLookups lookups)
    {
        var today = AppClock.Today;
        int? age = model.Birthdate is { } b && b <= today ? AthleteRules.ComputeAge(b, today) : null;

        string ageCategory = "Enter a birthdate";
        if (age is not null)
            ageCategory = lookups.AgeCategories.FirstOrDefault(c => age >= c.MinAge && age <= c.MaxAge)?.Name
                          ?? "No matching age category";

        string weightCategory = "Enter a weight";
        if (model.WeightKg is > 0 and var w)
            weightCategory = AthleteRules.FindWeightCategory(w, model.Gender, lookups.WeightCategories)?.Name
                             ?? "No matching weight category";

        // An existing athlete shows what was paid for; a new one, start + the chosen plan.
        DateOnly? expiry = model.AthleteId is not null ? model.StoredMembershipExpiry
            : lookups.Plan(model.MembershipPlanId) is { } plan ? MembershipRules.ComputeExpiry(model.MembershipStartDate, plan.DurationMonths)
            : null;

        // Membership payment preview (registration / conversion only).
        decimal? listPrice = null, amountDue = null;
        decimal discount = 0, change = 0;
        string? paymentProblem = null;
        if (model.AthleteId is null)
        {
            (listPrice, discount, amountDue) = RegistrationPayment.Quote(model, lookups);
            paymentProblem = RegistrationPayment.Problem(model, lookups, amountDue);
            if (amountDue is { } due && model.AmountTendered is { } tendered)
                change = Math.Max(0, PaymentRules.ComputeChange(due, tendered));
        }

        return new AthleteDerivedValues
        {
            ListPrice = listPrice,
            Discount = discount,
            AmountDue = amountDue,
            ChangeDue = change,
            PaymentProblem = paymentProblem,
            Age = age,
            AgeText = age is null ? (model.Birthdate > today ? "Birthdate is in the future" : "—") : $"{age} years old",
            RequiresGuardian = age is < AthleteRules.AdultAge,
            AgeCategory = ageCategory,
            WeightCategory = weightCategory,
            ExpiryDate = expiry,
            ExpiryText = expiry is null ? "Select a membership plan" : AppClock.FormatDate(expiry),
            MembershipStatus = expiry is null ? "—" : MembershipRules.EffectiveStatus(model.StoredMembershipStatus, expiry, today)
        };
    }

    /// <summary>
    /// Checks the athlete's own details (step 1 of an enrollment or a lead conversion) with the same mapping
    /// and rules the save uses. Nothing is written: the enrollment is saved only by <see cref="Register"/>
    /// (or the lead conversion), together with the membership and its payment.
    /// </summary>
    public OperationResult CheckDetails(AthleteFormModel model)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        var scratch = new Athlete();
        AthleteFormMapper.Apply(scratch, model, LoadLookups(), AppClock.Today, isNew: true);
        var errors = AthleteRules.ValidateDetails(scratch, AppClock.Today);
        return errors.Count == 0 ? OperationResult.Ok() : OperationResult.Fail(errors);
    }

    public OperationResult<Guid> Register(AthleteFormModel model)
    {
        if (DenyWrite<Guid>(Features.Registration) is { } locked) return locked;
        var lookups = LoadLookups();
        using var db = Databases.Branch();

        var athlete = new Athlete();
        var errors = AthleteFormMapper.Apply(athlete, model, lookups, AppClock.Today, isNew: true);
        errors.AddRange(RegistrationPayment.Validate(model, lookups, AppClock.Today));
        if (OfferEligibility.Problem(db, lookups, model.PromoId, athleteId: null, leadId: null, membershipCharge: true, AppClock.Today) is { } offer && !errors.Contains(offer))
            errors.Add(offer);
        if (RegistrationPayment.LateProblem(Session, model) is { } late) errors.Add(late);
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        // Athlete + membership charge + payment: one SaveChanges, one transaction.
        db.Athletes.Add(athlete);
        if (RegistrationPayment.Add(db, athlete, model, lookups, Session.UserId) is { } paid)
            Audit(db, AuditActions.PaymentRecord, nameof(Payment), paid.Payment.PaymentId, paid.AuditText);
        Audit(db, AuditActions.Create, nameof(Athlete), athlete.AthleteId, "Direct registration");
        EmailAutomationService.OnRegistered(db, Session, athlete);
        db.SaveChanges();
        return OperationResult<Guid>.Ok(athlete.AthleteId);
    }

    public OperationResult Update(AthleteFormModel model)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        if (Deny(UserRoles.Manager, "edit an existing athlete record") is { } denied) return denied;
        if (model.AthleteId is not { } id) return OperationResult.Fail("Athlete not found.");

        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == id);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");

        // Where the plan tracks promotion tests, a belt changes only through a test (or "Correct
        // belt", Admin): whatever the form sends is ignored.
        var beltBefore = athlete.BeltRankId;
        if (BeltIsLocked) model.BeltRankId = beltBefore;

        // Re-derives categories and expiry on EVERY save, not only at registration.
        var errors = AthleteFormMapper.Apply(athlete, model, lookups, AppClock.Today, isNew: false);
        if (errors.Count > 0) return OperationResult.Fail(errors);

        Audit(db, AuditActions.Update, nameof(Athlete), athlete.AthleteId,
            athlete.BeltRankId == beltBefore ? null : $"{athlete.FullName}: belt {lookups.BeltRankName(beltBefore)} → {lookups.BeltRankName(athlete.BeltRankId)}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ check-in QR code

    /// <summary>
    /// The athlete a scanned code belongs to. Only this branch's athletes check in here (like the manual list);
    /// a code of another branch, a replaced code, or anything that isn't an NTA athlete code is refused in words.
    /// </summary>
    public OperationResult<Guid> FindByQr(string? scanned)
    {
        if (!CanRead(Features.Attendance)) return OperationResult<Guid>.Fail("Attendance is not included in this club's plan.");
        if (AthleteQr.TryReadToken(scanned) is not { } token)
            return OperationResult<Guid>.Fail("That isn't an athlete check-in code from this system.");
        using var db = Databases.Branch();
        var id = db.Athletes.AsNoTracking().Where(a => a.QrToken == token).Select(a => (Guid?)a.AthleteId).FirstOrDefault();
        if (id is { } found) return OperationResult<Guid>.Ok(found);
        var elsewhere = db.Athletes.AsNoTracking().IgnoreQueryFilters().Any(a => a.QrToken == token && !a.IsDeleted);
        return OperationResult<Guid>.Fail(elsewhere
            ? "This code belongs to an athlete registered at another branch: they check in at their own branch."
            : "This code is not valid here: it may have been replaced by a newer one. Check the athlete in by name instead.");
    }

    /// <summary>The athlete's QR code: what it says and the picture (PNG). Issues one if this branch's athlete has none yet.</summary>
    public OperationResult<AthleteQrCode> QrCode(Guid athleteId, int pixelsPerModule = 8)
    {
        if (!CanRead(Features.Registration) && !CanRead(Features.AthleteRecords)) return OperationResult<AthleteQrCode>.Fail("Athlete records are not included in this club's plan.");
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult<AthleteQrCode>.Fail("Athlete not found.");
        var had = athlete.QrToken is not null;
        if (AthleteQr.Ensure(athlete, Session.BranchId) is not { } token)
            return OperationResult<AthleteQrCode>.Fail("This athlete's code is issued by their own branch; it shows here after that branch syncs.");
        if (!had) db.SaveChanges();
        return OperationResult<AthleteQrCode>.Ok(new AthleteQrCode(athlete.FullName, AthleteQr.Payload(token), AthleteQr.Png(token, pixelsPerModule)));
    }

    /// <summary>
    /// A lost or shared code: issues a new one (Manager+). The old code stops working at once on this branch's PCs,
    /// and in the cloud after the next Sync.
    /// </summary>
    public OperationResult ReplaceQr(Guid athleteId, string reason)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        if (Deny(UserRoles.Manager, "replace an athlete's QR code") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to replace a QR code (e.g. the card was lost).");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");
        athlete.QrToken = AthleteQr.NewToken();
        Audit(db, AuditActions.QrReplace, nameof(Athlete), athleteId, $"{athlete.FullName}: new check-in QR code, the old one no longer works. {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>The plan tracks promotion tests, so an existing athlete's belt isn't edited by hand.</summary>
    public bool BeltIsLocked => Session.CanRead(Features.PromotionTests);

    /// <summary>Admin: the recorded belt is wrong (e.g. entered wrongly at registration). Not a promotion: sessions keep counting.</summary>
    public OperationResult CorrectBelt(Guid athleteId, Guid? beltRankId, string reason)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "correct an athlete's belt") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to correct a belt.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        var lookups = LoadLookups();
        var belt = lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == beltRankId);
        if (belt is null) return OperationResult.Fail("Choose the correct belt.");
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");
        if (athlete.BeltRankId == belt.BeltRankId) return OperationResult.Fail($"{athlete.FullName} is already {belt.Name}.");
        if (db.PromotionTestParticipants.AsNoTracking().Where(p => p.AthleteId == athleteId && p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open)
                .Select(p => p.PromotionTest!.Name).FirstOrDefault() is { } test && athlete.BeltRankId == Enlisted(db, athleteId))
            return OperationResult.Fail($"{athlete.FullName} is entered in \"{test}\" with this belt. Withdraw them from the test first.");
        var before = lookups.BeltRankName(athlete.BeltRankId);
        athlete.BeltRankId = belt.BeltRankId;
        Audit(db, AuditActions.BeltCorrect, nameof(Athlete), athleteId, $"{athlete.FullName}: {before} → {belt.Name}. {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>
    /// Admin: the latest membership period was recorded with the wrong start date (e.g. at registration).
    /// The period keeps its length and moves to the new start; expiry follows. Audited with the reason.
    /// </summary>
    public OperationResult CorrectMembershipStart(Guid athleteId, DateOnly newStart, string reason)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "correct membership dates") is { } denied) return denied;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to correct membership dates.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");
        var periods = MembershipLedger.Periods(MembershipLedger.Charges(db, athleteId), lookups, athlete.MembershipPlanId);
        var latest = periods.OrderByDescending(p => p.EffectiveEnd).ThenByDescending(p => p.Start).FirstOrDefault();
        if (latest is null) return OperationResult.Fail($"{athlete.FullName} has no membership period to correct.");
        if (latest.IsCancelled) return OperationResult.Fail("The latest period was cancelled, so its dates can't be corrected.");
        if (newStart == latest.Start) return OperationResult.Fail("That is already the start date.");
        if (newStart < athlete.EnrollmentDate) return OperationResult.Fail($"The start can't be before the enrollment date ({AppClock.FormatDate(athlete.EnrollmentDate)}).");
        if (newStart > today.AddYears(1)) return OperationResult.Fail("The start can be at most a year ahead.");
        var previous = periods.Where(p => p != latest).OrderByDescending(p => p.EffectiveEnd).FirstOrDefault();
        if (previous is not null && newStart < previous.EffectiveEnd)
            return OperationResult.Fail($"The new start would overlap the previous period, which ends {AppClock.FormatDate(previous.EffectiveEnd)}.");
        var length = latest.End.DayNumber - latest.Start.DayNumber;
        var charge = latest.Charge;
        var before = $"{AppClock.FormatDate(latest.Start)} – {AppClock.FormatDate(latest.End)}";
        charge.PeriodStart = newStart;
        charge.PeriodEnd = newStart.AddDays(length);
        charge.DueDate = newStart;
        MembershipLedger.Apply(db, athlete, lookups, today);
        Audit(db, AuditActions.MembershipCorrect, nameof(Athlete), athleteId,
            $"{athlete.FullName}: membership period {before} → {AppClock.FormatDate(charge.PeriodStart)} – {AppClock.FormatDate(charge.PeriodEnd)}. {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    private static Guid? Enlisted(BranchDbContext db, Guid athleteId) =>
        db.PromotionTestParticipants.AsNoTracking()
            .Where(p => p.AthleteId == athleteId && p.Result == PromotionResults.Pending && p.PromotionTest!.Status == PromotionTestStatuses.Open)
            .Select(p => (Guid?)p.FromBeltRankId).FirstOrDefault();

    /// <summary>
    /// Birthdays move athletes between age categories, and memberships run out, without anyone editing
    /// them: refreshes the stored categories and membership status (run at start-up), so the stored
    /// columns never say Active for an expired member. Returns how many athletes changed.
    /// </summary>
    public static int RefreshCategories(CrmsDatabases databases)
    {
        if (databases.Identity is not { } identity) return 0;
        var today = AppClock.Today;
        using var db = databases.Branch();
        var ages = db.AgeCategories.AsNoTracking().ToList();
        var weights = db.WeightCategories.AsNoTracking().ToList();
        var moved = 0;
        foreach (var a in db.Athletes.Where(a => a.BranchId == identity.BranchId).ToList())
        {
            var (age, weight, status) = (a.AgeCategoryId, a.WeightCategoryId, a.MembershipStatus);
            AthleteRules.ApplyDerivedCategories(a, today, ages, weights);
            if (a.MembershipExpiryDate is not null) a.MembershipStatus = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);
            if (a.AgeCategoryId != age || a.WeightCategoryId != weight || a.MembershipStatus != status) moved++;
        }
        if (moved > 0) db.SaveChanges();
        return moved;
    }

    /// <summary>The athlete's open test and tournament entries, in words (asked about before suspending).</summary>
    public List<string> OpenEventEntries(Guid athleteId)
    {
        using var db = Databases.Branch();
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        return EventEntries.Open(db, athleteId, tracking: false).Select(e => e.Describe(localNow)).ToList();
    }

    /// <summary>
    /// Admin-only manual override to Suspended, or lifting it (status re-derived from expiry). When
    /// suspending, <paramref name="withdrawFromEvents"/> also takes the athlete off every open test and
    /// tournament that hasn't started (unpaid fees cancelled; paid ones stay, refundable by an Admin).
    /// </summary>
    public OperationResult SetSuspended(Guid athleteId, bool suspend, string? reason, bool withdrawFromEvents = false)
    {
        if (DenyWrite(Features.Registration) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "suspend or reinstate a membership") is { } denied) return denied;
        if (suspend && Clean(reason) is null) return OperationResult.Fail("A reason is required to suspend a membership.");
        if (Clean(reason) is { } given && InputRules.Reason(given) is { } badReason) return OperationResult.Fail(badReason);

        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult.Fail("Athlete not found.");

        var isSuspended = athlete.MembershipStatus == MembershipStatuses.Suspended;
        if (suspend == isSuspended)
            return OperationResult.Fail(suspend ? "This membership is already suspended." : "This membership is not suspended.");

        athlete.MembershipStatus = suspend
            ? MembershipStatuses.Suspended
            : MembershipRules.EffectiveStatus(null, athlete.MembershipExpiryDate, AppClock.Today);

        var withdrawn = new List<string>();
        if (suspend && withdrawFromEvents)
        {
            var localNow = AppClock.ToLocal(AppClock.UtcNow);
            foreach (var entry in EventEntries.Open(db, athleteId, tracking: true).Where(e => !e.HasCommenced(localNow)))
            {
                if (entry.Withdraw(db, Session, "Membership suspended: " + Clean(reason), refund: false, null) is { } problem) return OperationResult.Fail(problem);
                withdrawn.Add(entry.Outcome);
            }
        }
        Audit(db, suspend ? AuditActions.MembershipSuspend : AuditActions.MembershipReinstate,
            nameof(Athlete), athlete.AthleteId, Clean(reason) + (withdrawn.Count == 0 ? "" : $" ({string.Join("; ", withdrawn)})"));
        db.SaveChanges();
        return OperationResult.Ok();
    }
}

/// <summary>
/// First-time membership payment taken at registration (or lead conversion). The charge is
/// always Membership, priced by the selected plan minus an optional promo. Renewals and the
/// other charge types (promotion tests, tournaments, walk-ins) go through the Payments module.
/// </summary>
internal static class RegistrationPayment
{
    public static (decimal? ListPrice, decimal Discount, decimal? AmountDue) Quote(AthleteFormModel m, TenantLookups lookups)
    {
        if (lookups.Plan(m.MembershipPlanId)?.Price is not { } price) return (null, 0m, null);
        var promo = lookups.Promo(m.PromoId);
        var discount = promo is null ? 0m : PricingRules.Discount(price, promo.DiscountType, promo.DiscountValue);
        return (price, discount, price - discount);
    }

    /// <summary>Live, form-level problem (shown inline; a short tender also disables Save).</summary>
    public static string? Problem(AthleteFormModel m, TenantLookups lookups, decimal? amountDue)
    {
        var plan = lookups.Plan(m.MembershipPlanId);
        if (plan is null) return "Select a membership plan to see the amount due.";
        if (plan.Price is null) return $"The {plan.Name} plan has no price set yet. An Admin must set it first.";
        if (!m.CollectPaymentNow || amountDue is not { } due) return null;
        if (m.AmountTendered is not { } tendered || (tendered <= 0 && due > 0)) return "Enter the amount tendered.";
        return PaymentRules.IsFullySettled(due, tendered)
            ? null
            : $"Amount tendered is {AppClock.FormatMoney(due - tendered)} short. Partial payments are not allowed.";
    }

    /// <summary>The late-entry rule for the first payment (received-at not before enrollment; over 7 days back: Admin + reason).</summary>
    public static string? LateProblem(UserSession session, AthleteFormModel m) =>
        m.CollectPaymentNow ? PaymentService.LateEntryProblem(session, m.PaymentDate, m.EnrollmentDate, "the enrollment date", m.LateReason) : null;

    public static List<string> Validate(AthleteFormModel m, TenantLookups lookups, DateOnly today)
    {
        var errors = new List<string>();
        var plan = lookups.Plan(m.MembershipPlanId);
        if (plan is not null && plan.Price is null)
            errors.Add($"The {plan.Name} plan has no price set yet. An Admin must set it before registering on this plan.");

        if (m.PromoId is { } promoId)
        {
            var promo = lookups.Promo(promoId);
            if (promo is null || !PricingRules.IsPromoAvailable(promo.IsActive, promo.ValidFrom, promo.ValidTo, today))
                errors.Add("The selected discount is not available today.");
        }

        if (m.CollectPaymentNow && Quote(m, lookups).AmountDue is { } due)
        {
            if (!PaymentMethods.All.Contains(m.PaymentMethod ?? "")) errors.Add("Payment type is required.");
            if (m.PaymentDate > today) errors.Add("Received-at date cannot be in the future.");
            if (m.AmountTendered is not { } tendered || (tendered <= 0 && due > 0)) errors.Add("Amount tendered is required.");
            else if (!PaymentRules.IsFullySettled(due, tendered))
                errors.Add($"Amount tendered ({AppClock.FormatMoney(tendered)}) is less than the amount due ({AppClock.FormatMoney(due)}). Partial payments are not allowed.");
        }
        return errors;
    }

    /// <summary>
    /// Adds the membership charge (+ payment when collected now) to the athlete's unit of work.
    /// Returns the payment and its audit-log line, or null when nothing was collected.
    /// </summary>
    public static (Payment Payment, string AuditText)? Add(BranchDbContext db, Athlete athlete, AthleteFormModel m, TenantLookups lookups, Guid recordedBy)
    {
        var (listPrice, discount, amountDue) = Quote(m, lookups);
        if (amountDue is not { } due) return null;   // unpriced plan: Validate already blocked the save

        var charge = new Charge
        {
            ChargeType = ChargeTypes.Membership,
            Amount = due,
            DiscountAmount = discount,
            PromoId = discount > 0 ? m.PromoId : null,
            DueDate = m.MembershipStartDate,
            Status = m.CollectPaymentNow ? ChargeStatuses.Paid : ChargeStatuses.Unpaid,
            MembershipPlanId = m.MembershipPlanId,
            StandardPrice = listPrice,         // enrollment always uses the plan's catalog price
            PeriodStart = m.MembershipStartDate,
            PeriodEnd = athlete.MembershipExpiryDate
        };
        athlete.Charges.Add(charge);

        if (!m.CollectPaymentNow) return null;
        var tendered = m.AmountTendered!.Value;
        var payment = new Payment
        {
            Charge = charge,
            AmountDue = due,
            AmountTendered = tendered,
            ChangeGiven = PaymentRules.ComputeChange(due, tendered),
            PaymentMethod = m.PaymentMethod!,
            PaymentDate = m.PaymentDate,
            RecordedBy = recordedBy
        };
        db.Payments.Add(payment);
        var text = PaymentService.PaymentAuditText(PaymentService.ChargeLabel(charge, lookups), athlete.FullName, payment) +
                   $" · enrollment, membership {AppClock.FormatDate(charge.DueDate)} – {AppClock.FormatDate(athlete.MembershipExpiryDate)}" + PaymentService.LateNote(m.PaymentDate, m.LateReason);
        return (payment, text);
    }
}

/// <summary>
/// Copies form input onto an Athlete entity and applies every derived value. Shared by
/// direct registration, edits, and Lead → Athlete conversion so the rules can't drift.
/// </summary>
internal static class AthleteFormMapper
{
    public static List<string> Apply(Athlete athlete, AthleteFormModel m, TenantLookups lookups, DateOnly today, bool isNew)
    {
        var errors = new List<string>();

        athlete.FirstName = m.FirstName.Trim();
        athlete.LastName = m.LastName.Trim();
        athlete.Birthdate = m.Birthdate ?? default;
        athlete.Gender = m.Gender ?? "";
        athlete.WeightKg = m.WeightKg ?? 0;
        athlete.Specialization = m.Specialization ?? "";
        athlete.ContactNumber = Trim(m.ContactNumber);
        athlete.Email = Trim(m.Email);
        athlete.Address = Trim(m.Address);
        athlete.EmergencyContact = Trim(m.EmergencyContact);
        athlete.EmailOptIn = m.EmailOptIn;
        athlete.EnrollmentDate = m.EnrollmentDate;
        // Membership start, plan and expiry are set once at registration. Afterwards they follow the
        // periods paid for (renewal, void, cancellation, Admin correction): an edit can't grant time.
        if (isNew) athlete.MembershipStartDate = m.MembershipStartDate;

        var isMinor = athlete.Birthdate != default && AthleteRules.RequiresGuardian(athlete.Birthdate, today);
        // Guardian fields only apply to minors; for adults the form hides them, so nothing stale is kept.
        athlete.GuardianName = isMinor ? Trim(m.GuardianName) : null;
        athlete.GuardianContactNumber = isMinor ? Trim(m.GuardianContactNumber) : null;

        // Cross-tier references: validate against the Tenant-Shared catalog (no DB foreign key exists).
        if (m.BeltRankId is { } beltId && lookups.BeltRanks.Any(b => b.BeltRankId == beltId))
            athlete.BeltRankId = beltId;
        else
            athlete.BeltRankId = Guid.Empty;

        var plan = isNew ? lookups.Plan(m.MembershipPlanId) : null;
        if (isNew)
        {
            if (plan is not null && !plan.IsActive) errors.Add($"The \"{plan.Name}\" plan is no longer offered.");
            athlete.MembershipPlanId = plan?.PlanId;
        }

        if (m.EnrollmentDate > today) errors.Add("Enrollment date cannot be in the future.");

        // Derived, never typed: categories and membership expiry/status.
        AthleteRules.ApplyDerivedCategories(athlete, today, lookups.AgeCategories, lookups.WeightCategories);
        // Expiry = start + plan length for a new athlete; an existing one keeps what payments set.
        if (isNew) athlete.MembershipExpiryDate = plan is null ? null : MembershipRules.ComputeExpiry(m.MembershipStartDate, plan.DurationMonths);
        athlete.MembershipStatus = MembershipRules.EffectiveStatus(
            isNew ? null : athlete.MembershipStatus, athlete.MembershipExpiryDate, today);

        // Every athlete's first registration issues their check-in QR code (registration, lead conversion,
        // and the demo seeder, which registers through these same services).
        if (isNew) athlete.QrToken ??= AthleteQr.NewToken();

        errors.InsertRange(0, AthleteRules.Validate(athlete, today));
        return errors;
    }

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
