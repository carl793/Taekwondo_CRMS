using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Services;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Payments tab (mock "Charges & payments"): the collection point for recurring members —
/// membership renewals and walk-ins, and every event fee raised by a promotion test or tournament —
/// after first enrollment. No partial payments anywhere. Void is Admin-only and always kept for audit.
/// </summary>
public sealed class PaymentService : ServiceBase
{
    public PaymentService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<ChargeListItem> List(ChargeFilter filter)
    {
        if (!CanRead(Features.Payments)) return new();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();

        var query = db.Charges.AsNoTracking();
        if (filter.ChargeType is { } type) query = query.Where(c => c.ChargeType == type);
        if (Clean(filter.Search) is { } q)
            query = query.Where(c => (c.Athlete!.FirstName + " " + c.Athlete.LastName).Contains(q) || (c.Description != null && c.Description.Contains(q)));
        // Speed (2026-12-07): the stored status narrows the rows before they are read. A displayed Unpaid or
        // Overdue charge is stored Unpaid, Paid or Refunded is stored Paid; the displayed status is still worked out below.
        if (StoredStatus(filter.Status) is { } stored) query = query.Where(c => c.Status == stored);

        var refundable = Session.IsAdmin ? RefundableEventFees(db) : new HashSet<Guid>();
        // One query that reads only what the list shows (it used to load whole charges, athletes, payments and
        // refunds in three queries): the athlete's name, and the live payment with what was given back of it.
        // The athlete join is an inner join, as with the old Include: a charge of a removed athlete is not listed.
        var rows = query.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.ChargeId)
            .Select(c => new ChargeRow(c.ChargeId, c.AthleteId, c.Status, c.DueDate, c.CreatedAt, c.ChargeType, c.Description,
                c.Amount, c.MembershipPlanId, c.Athlete!.FirstName, c.Athlete.LastName,
                c.Payments.Where(p => !p.IsVoided).OrderBy(p => p.PaymentId)
                    .Select(p => new PaymentRow(p.PaymentId, p.PaymentDate, p.RecordedBy, p.Refunds.Count(), p.Refunds.Sum(x => (decimal?)x.Amount) ?? 0m))
                    .FirstOrDefault()))
            .ToList()
            .Select(c =>
            {
                var payment = c.Payment;
                var display = ChargeRules.DisplayStatus(c.Status, c.DueDate, today, payment?.Refunds > 0);
                var rangeDate = payment?.PaymentDate ?? c.DueDate ?? DateOnly.FromDateTime(AppClock.ToLocal(c.CreatedAt));
                return (Charge: c, Payment: payment, Display: display, RangeDate: rangeDate);
            });

        if (filter.Status is { } status)
            rows = status switch
            {
                ChargeFilter.AnyOpen => rows.Where(r => r.Display is ChargeStatuses.Unpaid or ChargeStatuses.Overdue),
                ChargeFilter.AnyPaid => rows.Where(r => r.Display is ChargeStatuses.Paid or ChargeStatuses.Refunded),
                _ => rows.Where(r => r.Display == status)
            };
        if (filter.From is { } from) rows = rows.Where(r => r.RangeDate >= from);
        if (filter.To is { } to) rows = rows.Where(r => r.RangeDate <= to);

        return rows.Select(r => new ChargeListItem
        {
            ChargeId = r.Charge.ChargeId,
            AthleteId = r.Charge.AthleteId,
            PaymentId = r.Payment?.PaymentId,
            IsOpen = r.Charge.Status == ChargeStatuses.Unpaid,
            CanRefund = r.Payment is { Refunds: 0 } && refundable.Contains(r.Charge.ChargeId),
            RefundedValue = r.Payment is { Refunds: > 0 } refunded ? refunded.Refunded : 0m,
            AthleteName = $"{r.Charge.FirstName} {r.Charge.LastName}".Trim(),   // as Athlete.FullName
            ChargeType = Labels.ChargeType(r.Charge.ChargeType),
            Description = r.Charge.Description ?? "",
            Amount = AppClock.FormatMoney(r.Charge.Amount),
            AmountValue = r.Charge.Amount,
            Status = r.Display,
            DueDate = AppClock.FormatDate(r.Charge.DueDate),
            PaymentDate = r.Payment is null ? "" : AppClock.FormatDate(r.Payment.PaymentDate),
            RecordedBy = r.Payment is null ? "" : lookups.UserName(r.Payment.RecordedBy),
            For = Describe(r.Charge.ChargeType, r.Charge.MembershipPlanId, r.Charge.Description, lookups)
        }).ToList();
    }

    /// <summary>The columns of a charge the Payments list reads.</summary>
    private sealed record ChargeRow(Guid ChargeId, Guid AthleteId, string Status, DateOnly? DueDate, DateTime CreatedAt, string ChargeType,
        string? Description, decimal Amount, Guid? MembershipPlanId, string FirstName, string LastName, PaymentRow? Payment);

    /// <summary>A charge's live payment, with how many refunds it had and how much they gave back.</summary>
    private sealed record PaymentRow(Guid PaymentId, DateOnly PaymentDate, Guid RecordedBy, int Refunds, decimal Refunded);

    /// <summary>The stored status every charge shown under a status filter has (null: no narrowing).</summary>
    private static string? StoredStatus(string? displayed) => displayed switch
    {
        ChargeFilter.AnyOpen or ChargeStatuses.Unpaid or ChargeStatuses.Overdue => ChargeStatuses.Unpaid,
        ChargeFilter.AnyPaid or ChargeStatuses.Paid or ChargeStatuses.Refunded => ChargeStatuses.Paid,
        ChargeStatuses.Void => ChargeStatuses.Void,
        _ => null
    };

    /// <summary>"Membership · Quarterly" (the plan), "Promotion test · December promotion test" (the event), or the kind alone ("Walk-in").</summary>
    internal static string Describe(Charge charge, NTA.APPLICATION.Lookups.TenantLookups lookups) =>
        Describe(charge.ChargeType, charge.MembershipPlanId, charge.Description, lookups);

    private static string Describe(string chargeType, Guid? planId, string? description, NTA.APPLICATION.Lookups.TenantLookups lookups) =>
        DescribeParts(chargeType, planId, description, lookups) is var (kind, detail) && detail is not null ? $"{kind} · {detail}" : kind;

    /// <summary>The kind of charge and what it is for (the plan, or the event), when known.</summary>
    internal static (string Kind, string? Detail) DescribeParts(Charge charge, NTA.APPLICATION.Lookups.TenantLookups lookups) =>
        DescribeParts(charge.ChargeType, charge.MembershipPlanId, charge.Description, lookups);

    private static (string Kind, string? Detail) DescribeParts(string chargeType, Guid? planId, string? text, NTA.APPLICATION.Lookups.TenantLookups lookups)
    {
        if (chargeType == ChargeTypes.Membership)
            return ("Membership", lookups.PlanName(planId) is var plan && plan != "—" ? plan : null);
        var description = text?.Trim();
        if (string.IsNullOrEmpty(description)) return (Labels.ChargeType(chargeType), null);
        // Event fees are described "Promotion test: <event>" or "Tournament: <event>" (EventFees.Describe).
        var colon = description.IndexOf(": ", StringComparison.Ordinal);
        return colon > 0 ? (description[..colon], description[(colon + 2)..]) : (Labels.ChargeType(chargeType), description);
    }

    /// <summary>
    /// Charge types a NEW charge can be raised for here: membership and walk-ins. Promotion-test
    /// and tournament fees are raised only by enlisting an athlete in the event, so every one of
    /// them belongs to an entry. Paying an existing open charge is never blocked.
    /// </summary>
    public List<string> ChargeableTypes() => [ChargeTypes.Membership, ChargeTypes.WalkIn];

    /// <summary>Event fees of withdrawn entries and cancelled events that may still be given back.</summary>
    private static HashSet<Guid> RefundableEventFees(BranchDbContext db)
    {
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        var tests = db.PromotionTestParticipants.AsNoTracking()
            .Where(p => p.FeeChargeId != null && (p.Result == PromotionResults.Withdrawn || p.PromotionTest!.Status == PromotionTestStatuses.Cancelled))
            .Select(p => new { Id = p.FeeChargeId!.Value, p.PromotionTest!.EventDate, p.PromotionTest.StartTime, Cancelled = p.PromotionTest.Status == PromotionTestStatuses.Cancelled }).ToList();
        var rosters = db.TournamentRosters.AsNoTracking()
            .Where(r => r.FeeChargeId != null && (r.Status == RosterStatuses.Withdrawn || r.Tournament!.Status == TournamentStatuses.Cancelled))
            .Select(r => new { Id = r.FeeChargeId!.Value, r.Tournament!.EventDate, r.Tournament.StartTime, Cancelled = r.Tournament.Status == TournamentStatuses.Cancelled }).ToList();
        return tests.Concat(rosters).Where(x => EventRules.IsRefundable(x.Cancelled, x.EventDate, x.StartTime, localNow)).Select(x => x.Id).ToHashSet();
    }

    /// <summary>"Charge type" filter: the types this plan uses, plus any type already on record (kept after a downgrade).</summary>
    public List<ListOption> ChargeTypeFilterOptions()
    {
        var types = ChargeableTypes();
        if (CanRead(Features.PromotionTests)) types.Add(ChargeTypes.PromotionTest);
        if (CanRead(Features.TournamentRosters)) types.Add(ChargeTypes.Tournament);
        using (var db = Databases.Branch())
            types.AddRange(db.Charges.AsNoTracking().Select(c => c.ChargeType).Distinct().ToList());
        return ChargeTypes.All.Where(types.Contains).Select(t => new ListOption(t, Labels.ChargeType(t))).ToList();
    }

    public int CountAll()
    {
        using var db = Databases.Branch();
        return db.Charges.Count();
    }

    /// <summary>Open charges and this athlete's priced charge types, once an athlete is chosen.</summary>
    public OperationResult<PaymentContext> GetContext(Guid athleteId)
    {
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var athlete = db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult<PaymentContext>.Fail("Athlete not found.");

        var open = db.Charges.AsNoTracking()
            .Where(c => c.AthleteId == athleteId && c.Status == ChargeStatuses.Unpaid)
            .OrderBy(c => c.DueDate).ThenBy(c => c.CreatedAt)
            .ToList()
            .Select(c => new OpenChargeItem
            {
                ChargeId = c.ChargeId,
                Amount = c.Amount,
                Label = $"{c.Description ?? Labels.ChargeType(c.ChargeType)} — {AppClock.FormatMoney(c.Amount)}" +
                        (c.DueDate is { } d ? $" (due {AppClock.FormatDate(d)}{(ChargeRules.IsOverdue(c.Status, d, today) ? ", OVERDUE" : "")})" : ""),
                Kind = DescribeParts(c, lookups).Kind,
                For = Describe(c, lookups),
                IsOverdue = c.DueDate is { } due && ChargeRules.IsOverdue(c.Status, due, today)
            }).ToList();

        var plan = lookups.Plan(athlete.MembershipPlanId);
        // Membership: the athlete's current plan first (the usual renewal), then every other plan on
        // offer. A renewal stacks onto an active membership; another plan switches the athlete to it.
        var types = new List<ChargeTypeOption>();
        foreach (var p in lookups.MembershipPlans.Where(p => p.IsActive || p.PlanId == plan?.PlanId)
                     .OrderBy(p => p.PlanId == plan?.PlanId ? 0 : 1))
        {
            var current = p.PlanId == plan?.PlanId;
            types.Add(new ChargeTypeOption
            {
                Key = MembershipKey(p.PlanId),
                ChargeType = ChargeTypes.Membership,
                PlanId = p.PlanId,
                PlanName = p.Name,
                DurationMonths = p.DurationMonths,
                IsCurrentPlan = current,
                Price = p.Price,
                Label = $"Membership — {p.Name} — {(p.Price is { } price ? AppClock.FormatMoney(price) : "price not set")}" +
                        (current ? (p.IsActive ? " (current plan)" : " (current plan, no longer offered)") : plan is null ? "" : $" (switch from {plan.Name})")
            });
        }
        var chargeable = ChargeableTypes();
        foreach (var type in new[] { ChargeTypes.PromotionTest, ChargeTypes.Tournament, ChargeTypes.WalkIn }.Where(chargeable.Contains))
        {
            var fee = lookups.FeeFor(type);
            types.Add(new ChargeTypeOption
            {
                Key = type,
                ChargeType = type,
                Price = fee,
                Label = $"{FeeLabel(type)} — {(fee is { } f ? AppClock.FormatMoney(f) : "price not set")}"
            });
        }

        return OperationResult<PaymentContext>.Ok(new PaymentContext
        {
            AthleteId = athleteId,
            OpenCharges = open,
            ChargeTypes = types,
            MembershipPlanName = plan?.Name,
            MembershipPlanPrice = plan?.Price,
            MembershipExpiry = athlete.MembershipExpiryDate,
            PlanDurationMonths = plan?.DurationMonths,
            FeeAmounts = chargeable.Where(t => lookups.FeeFor(t) is not null).ToDictionary(t => t, t => lookups.FeeFor(t)!.Value),
            Offers = OfferEligibility.Choices(lookups, OfferEligibility.Load(db, athleteId, leadId: null, today), today)
        });
    }

    /// <summary>The audit-log line of a payment: what, for whom, how much, how.</summary>
    internal static string PaymentAuditText(string chargeLabel, string athleteName, Payment p) =>
        $"{chargeLabel} for {athleteName}: {AppClock.FormatMoney(p.AmountDue)} {p.PaymentMethod.ToLowerInvariant()}, received {AppClock.FormatDate(p.PaymentDate)} " +
        $"(tendered {AppClock.FormatMoney(p.AmountTendered)}, change {AppClock.FormatMoney(p.ChangeGiven)})";

    /// <summary>"Membership · Monthly", "Walk-in", ... (the plan comes from the charge itself).</summary>
    internal static string ChargeLabel(Charge charge, TenantLookups lookups) =>
        charge.ChargeType == ChargeTypes.Membership
            ? $"{Labels.ChargeType(charge.ChargeType)} · {(lookups.Plan(charge.MembershipPlanId)?.Name ?? "plan not recorded")}"
            : charge.Description ?? Labels.ChargeType(charge.ChargeType);

    /// <summary>The "Charge type" option key of a membership plan.</summary>
    public static string MembershipKey(Guid planId) => $"{ChargeTypes.Membership}:{planId}";

    private static string FeeLabel(string type) => type switch
    {
        ChargeTypes.PromotionTest => "Promotion test fee",
        ChargeTypes.Tournament => "Tournament registration fee",
        ChargeTypes.WalkIn => "Walk-in session",
        _ => Labels.ChargeType(type)
    };

    /// <summary>Price − promo discount, using the same rule as enrollment.</summary>
    public static (decimal Discount, decimal AmountDue) Quote(decimal listPrice, Guid? promoId, TenantLookups lookups)
    {
        var promo = lookups.Promo(promoId);
        var discount = promo is null ? 0m : PricingRules.Discount(listPrice, promo.DiscountType, promo.DiscountValue);
        return (discount, listPrice - discount);
    }

    /// <summary>
    /// Records a full payment against an existing open charge, or creates a new charge and pays
    /// it in the same transaction. Amount due, discount and change are computed here, never
    /// trusted from the form. A NEW Membership charge is a renewal and extends the membership.
    /// </summary>
    public OperationResult<PaymentReceipt> RecordPayment(PaymentFormModel model)
    {
        if (DenyWrite<PaymentReceipt>(Features.Payments) is { } locked) return locked;
        var lookups = LoadLookups();
        var today = AppClock.Today;
        var errors = new List<string>();
        if (model.AthleteId is not { } athleteId) return OperationResult<PaymentReceipt>.Fail("Select an athlete.");
        if (!PaymentMethods.All.Contains(model.PaymentMethod ?? "")) errors.Add("Payment type is required.");
        if (model.AmountTendered is not { } tendered || tendered < 0) errors.Add("Amount tendered is required.");
        if (model.PaymentDate > today) errors.Add("Received-at date cannot be in the future.");

        using var db = Databases.Branch();
        // Two desks at once (NFR scan, 2026-12-11): the athlete's row is locked until this save commits. A second renewal
        // at the same moment then reads the first one's new expiry and buys the next period, as two renewals in a row do;
        // without the lock both bought the same period (10 of 10 in the test).
        var result = OperationResult<PaymentReceipt>.Fail("The payment could not be saved. Please try again.");
        InTransaction(db, () =>
        {
            db.Database.ExecuteSql($"SELECT COUNT(*) FROM Athletes WITH (UPDLOCK, HOLDLOCK) WHERE AthleteId = {athleteId}");
            result = Record(db, model, athleteId, [.. errors], lookups, today);
            return result.Succeeded;
        });
        return result;
    }

    /// <summary>The body of <see cref="RecordPayment"/>, run under the athlete's lock (it may run again on a transient retry).</summary>
    private OperationResult<PaymentReceipt> Record(BranchDbContext db, PaymentFormModel model, Guid athleteId, List<string> errors, TenantLookups lookups, DateOnly today)
    {
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        if (athlete is null) return OperationResult<PaymentReceipt>.Fail("Athlete not found.");

        Charge? charge;
        DateOnly? extendedTo = null;
        MembershipPlan? renewalPlan = null;
        if (model.ExistingChargeId is { } chargeId)
        {
            charge = db.Charges.FirstOrDefault(c => c.ChargeId == chargeId && c.AthleteId == athleteId);
            if (charge is null) errors.Add("The selected charge does not belong to this athlete.");
            else if (charge.Status != ChargeStatuses.Unpaid) errors.Add($"The selected charge is already {charge.Status}.");
            else if (LateEntryProblem(Session, model.PaymentDate, AppClock.ToLocalDate(charge.CreatedAt), "the charge was raised", model.LateReason) is { } late) errors.Add(late);
        }
        else
        {
            var type = model.NewChargeType ?? "";
            if (!ChargeTypes.All.Contains(type)) errors.Add("Charge type is required.");
            else if (!ChargeableTypes().Contains(type))
                errors.Add($"A {FeeLabel(type).ToLowerInvariant()} can't be raised here: it is raised when the athlete is added to the event. Open charges already on record can still be paid.");
            if (model.NewChargeAmount is not > 0) errors.Add("The charge price must be greater than zero.");
            // Who may use the promo (QA round): campaign-only promos need a running campaign that sent it to this athlete,
            // membership-only promos a membership charge, once-per-person promos no earlier use.
            if (OfferEligibility.Problem(db, lookups, model.PromoId, athleteId, leadId: null, type == ChargeTypes.Membership, today) is { } offer)
                errors.Add(offer);

            if (LateEntryProblem(Session, model.PaymentDate, athlete.EnrollmentDate, "the athlete enrolled", model.LateReason) is { } late) errors.Add(late);
            var (discount, due) = Quote(model.NewChargeAmount ?? 0, model.PromoId, lookups);
            charge = new Charge
            {
                AthleteId = athleteId,
                ChargeType = type,
                Amount = due,
                DiscountAmount = discount,
                PromoId = discount > 0 ? model.PromoId : null,
                DueDate = model.PaymentDate,          // raised and settled at the desk
                Status = ChargeStatuses.Unpaid,
                StandardPrice = type == ChargeTypes.Membership ? lookups.Plan(athlete.MembershipPlanId)?.Price : lookups.FeeFor(type)
            };

            // Membership renewal on the chosen plan (default: the current one). It stacks onto an active
            // membership (no days lost) or starts on the received-at date after a lapse.
            if (type == ChargeTypes.Membership)
            {
                var current = lookups.Plan(athlete.MembershipPlanId);
                var chosen = model.MembershipPlanId is { } planId ? lookups.Plan(planId) : current;
                if (chosen is null)
                    errors.Add(model.MembershipPlanId is null ? "Choose the membership plan to renew on." : "The selected membership plan was not found.");
                else if (!chosen.IsActive && chosen.PlanId != current?.PlanId)
                    errors.Add($"The \"{chosen.Name}\" plan is no longer offered.");
                else
                {
                    var (start, end) = MembershipRules.RenewalPeriod(athlete.MembershipExpiryDate, model.PaymentDate, chosen.DurationMonths);
                    charge.DueDate = start;
                    charge.PeriodStart = start;
                    charge.PeriodEnd = end;
                    charge.MembershipPlanId = chosen.PlanId;
                    charge.StandardPrice = chosen.Price;
                    renewalPlan = chosen;
                    extendedTo = end;
                }
            }
        }

        if (charge is not null && model.AmountTendered is { } t && !PaymentRules.IsFullySettled(charge.Amount, t))
            errors.Add($"Amount tendered ({AppClock.FormatMoney(t)}) is less than the amount due ({AppClock.FormatMoney(charge.Amount)}). Partial payments are not allowed.");

        if (errors.Count > 0) return OperationResult<PaymentReceipt>.Fail(errors);

        if (model.ExistingChargeId is null)
        {
            db.Charges.Add(charge!);
            // Staff may change a price (e.g. a tournament with its own entrance fee); the change is
            // kept in the audit log and flagged on the Revenue tab.
            var listPrice = charge!.Amount + charge.DiscountAmount;
            if (charge.StandardPrice is { } standard && listPrice != standard)
                Audit(db, AuditActions.PriceChange, nameof(Charge), charge.ChargeId,
                    $"{ChargeLabel(charge, lookups)} for {athlete.FullName}: club price {AppClock.FormatMoney(standard)}, charged {AppClock.FormatMoney(listPrice)}");
        }
        var payment = new Payment
        {
            Charge = charge,
            AmountDue = charge!.Amount,
            AmountTendered = model.AmountTendered!.Value,
            ChangeGiven = PaymentRules.ComputeChange(charge.Amount, model.AmountTendered.Value),
            PaymentMethod = model.PaymentMethod!,
            PaymentDate = model.PaymentDate,
            RecordedBy = Session.UserId
        };
        db.Payments.Add(payment);
        charge.Status = ChargeStatuses.Paid;

        // The athlete's start / plan / expiry always describe the latest paid period, so an edit of
        // the athlete (expiry = start + plan length) stays consistent with what was paid.
        string? planChangedFrom = null;
        if (extendedTo is { } newExpiry)
        {
            athlete.MembershipStartDate = charge.DueDate;
            athlete.MembershipExpiryDate = newExpiry;
            if (renewalPlan is not null && renewalPlan.PlanId != athlete.MembershipPlanId)
            {
                planChangedFrom = lookups.Plan(athlete.MembershipPlanId)?.Name ?? "no plan";
                athlete.MembershipPlanId = renewalPlan.PlanId;
            }
            athlete.MembershipStatus = MembershipRules.EffectiveStatus(athlete.MembershipStatus, newExpiry, today);
        }
        Audit(db, AuditActions.PaymentRecord, nameof(Payment), payment.PaymentId,
            PaymentAuditText(ChargeLabel(charge, lookups), athlete.FullName, payment) +
            (model.ExistingChargeId is null ? "" : " · open charge paid") +
            (extendedTo is { } until ? $" · membership {AppClock.FormatDate(charge.DueDate)} – {AppClock.FormatDate(until)}" : "") +
            (planChangedFrom is null ? "" : $" · plan changed from {planChangedFrom} to {renewalPlan!.Name}") +
            LateNote(model.PaymentDate, model.LateReason));

        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Payments_ChargeId") == true)
        {
            // Unique filtered index: at most one live payment per charge (e.g. two desks at once).
            return OperationResult<PaymentReceipt>.Fail("This charge was just paid from another workstation. Refresh and check the list.");
        }

        return OperationResult<PaymentReceipt>.Ok(new PaymentReceipt
        {
            PaymentId = payment.PaymentId,
            AmountDue = payment.AmountDue,
            AmountTendered = payment.AmountTendered,
            ChangeGiven = payment.ChangeGiven,
            MembershipExtendedTo = extendedTo,
            PlanChangedTo = planChangedFrom is null ? null : renewalPlan!.Name
        });
    }

    /// <summary>
    /// Admin-only (spec 4.2). The payment is kept (IsVoided) for audit, and the charge reverts to
    /// Unpaid so a corrected payment can be recorded against the same charge.
    /// </summary>
    public OperationResult VoidPayment(Guid paymentId, string reason)
    {
        if (DenyWrite(Features.Payments) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "void a payment") is { } denied) return denied;
        if (Clean(reason) is not { } cleanReason) return OperationResult.Fail("A void reason is required.");
        if (InputRules.Reason(cleanReason) is { } badReason) return OperationResult.Fail(badReason);

        OperationResult result = OperationResult.Fail("The payment could not be voided. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            // Locked: a refund of the same payment from another PC waits, then sees the void (and vice versa).
            LockPayment(db, paymentId);
            var payment = db.Payments.Include(p => p.Charge).FirstOrDefault(p => p.PaymentId == paymentId);
            if (payment is null) { result = OperationResult.Fail("Payment not found."); return false; }
            if (payment.IsVoided) { result = OperationResult.Fail("This payment has already been voided."); return false; }
            if (db.Refunds.Any(r => r.PaymentId == paymentId)) { result = OperationResult.Fail("This payment was refunded, so it can't be voided."); return false; }
            if (payment.Charge is { ChargeType: ChargeTypes.Membership, CancelledOn: { } cancelledOn })
            {
                result = OperationResult.Fail($"This membership period was cancelled on {AppClock.FormatDate(cancelledOn)}. Voiding the payment would turn a cancelled period into a debt, so it is not allowed.");
                return false;
            }
            payment.IsVoided = true;
            payment.VoidReason = cleanReason;
            payment.VoidedBy = Session.UserId;
            payment.Charge!.Status = ChargeStatuses.Unpaid;
            Audit(db, AuditActions.PaymentVoid, nameof(Payment), payment.PaymentId, cleanReason);
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    /// <summary>Holds the payment row until the transaction ends (void and refund are serialized).</summary>
    internal static void LockPayment(BranchDbContext db, Guid paymentId) =>
        db.Database.ExecuteSqlInterpolated($"SELECT PaymentId FROM Payments WITH (UPDLOCK, HOLDLOCK) WHERE PaymentId = {paymentId}");

    // ------------------------------------------------------------------ late entries

    /// <summary>Payments may be entered up to this many days after they were received; older ones need an Admin and a reason.</summary>
    public const int LateDays = 7;

    /// <summary>Why this received-at date can't be used, or null.</summary>
    internal static string? LateEntryProblem(UserSession session, DateOnly paidOn, DateOnly earliest, string earliestWhat, string? reason)
    {
        if (paidOn < earliest) return $"Received-at date can't be before {earliestWhat} ({AppClock.FormatDate(earliest)}).";
        if (paidOn >= AppClock.Today.AddDays(-LateDays)) return null;
        if (!session.IsAdmin) return $"A payment received more than {LateDays} days ago can only be recorded by an Admin, with a reason.";
        return string.IsNullOrWhiteSpace(reason) ? $"Say why this payment is recorded more than {LateDays} days after it was received." : null;
    }

    internal static string LateNote(DateOnly paidOn, string? reason) =>
        paidOn < AppClock.Today.AddDays(-LateDays) && !string.IsNullOrWhiteSpace(reason) ? $" · recorded late: {reason.Trim()}" : "";

    /// <summary>
    /// Admin-only (mock "Void" on an unpaid charge): the charge was raised in error. It is kept
    /// with Status = Void. If it was the athlete's latest membership charge, the membership
    /// period it granted is taken back (expiry returns to where that period started).
    /// </summary>
    public OperationResult VoidCharge(Guid chargeId, string reason)
    {
        if (DenyWrite(Features.Payments) is { } locked) return locked;
        if (Deny(UserRoles.Admin, "void a charge") is { } denied) return denied;
        if (Clean(reason) is not { } cleanReason) return OperationResult.Fail("A void reason is required.");
        if (InputRules.Reason(cleanReason) is { } badReason) return OperationResult.Fail(badReason);

        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var charge = db.Charges.Include(c => c.Athlete).FirstOrDefault(c => c.ChargeId == chargeId);
        if (charge is null) return OperationResult.Fail("Charge not found.");
        if (charge.Status != ChargeStatuses.Unpaid)
            return OperationResult.Fail(charge.Status == ChargeStatuses.Paid
                ? "This charge is paid. Void its payment first (it then becomes Unpaid)."
                : "This charge is already void.");
        if (ActiveEntry(db, chargeId) is { } eventName)
            return OperationResult.Fail($"This fee belongs to an athlete entered in \"{eventName}\". Withdraw the athlete from the event (or waive the fee there) instead.");

        charge.Status = ChargeStatuses.Void;
        var details = cleanReason;

        // The period it bought is taken back: the athlete's dates follow the periods that are left.
        if (charge.ChargeType == ChargeTypes.Membership && charge.Athlete is { } athlete)
        {
            var (planBefore, expiryBefore) = (athlete.MembershipPlanId, athlete.MembershipExpiryDate);
            if (MembershipLedger.Apply(db, athlete, lookups, AppClock.Today))
            {
                if (athlete.MembershipPlanId != planBefore) details += $" (plan returned to {lookups.PlanName(athlete.MembershipPlanId)})";
                if (athlete.MembershipExpiryDate != expiryBefore) details += $" (membership expiry returned to {AppClock.FormatDate(athlete.MembershipExpiryDate)})";
            }
        }

        Audit(db, AuditActions.ChargeVoid, nameof(Charge), charge.ChargeId, details);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>The event whose active entry this fee belongs to, if any.</summary>
    private static string? ActiveEntry(BranchDbContext db, Guid chargeId) =>
        db.PromotionTestParticipants.AsNoTracking()
            .Where(p => p.FeeChargeId == chargeId && p.Result != PromotionResults.Withdrawn && p.Result != PromotionResults.Absent && p.PromotionTest!.Status != PromotionTestStatuses.Cancelled)
            .Select(p => p.PromotionTest!.Name).FirstOrDefault()
        ?? db.TournamentRosters.AsNoTracking()
            .Where(r => r.FeeChargeId == chargeId && r.Status == RosterStatuses.Listed && r.Tournament!.Status != TournamentStatuses.Cancelled)
            .Select(r => r.Tournament!.Name).FirstOrDefault();

    // ------------------------------------------------------------------ collecting many event fees

    /// <summary>The unpaid event fees among these charges, for the "Collect fees" form.</summary>
    public List<FeeToCollectRow> FeesToCollect(IReadOnlyList<Guid> chargeIds)
    {
        if (!CanRead(Features.Payments)) return new();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        return db.Charges.AsNoTracking().Include(c => c.Athlete)
            .Where(c => c.Status == ChargeStatuses.Unpaid).WhereIn(c => c.ChargeId, chargeIds).ToList()
            .OrderBy(c => c.Athlete!.LastName).ThenBy(c => c.Athlete!.FirstName)
            .Select(c => new FeeToCollectRow
            {
                ChargeId = c.ChargeId,
                AmountValue = c.Amount,
                Athlete = c.Athlete!.FullName,
                Description = c.Description ?? Labels.ChargeType(c.ChargeType),
                Amount = AppClock.FormatMoney(c.Amount),
                DueDate = AppClock.FormatDate(c.DueDate),
                Status = ChargeRules.DisplayStatus(c.Status, c.DueDate, today)
            }).ToList();
    }

    /// <summary>
    /// Records many event-fee payments in one transaction (one Payment per charge, one shared
    /// BatchId): all or nothing. The whole amount must be tendered; each payment's tendered equals
    /// its due except the last, which carries the change, so tendered − change = due on every row.
    /// </summary>
    public OperationResult<CollectFeesReceipt> CollectFees(CollectFeesModel m)
    {
        if (DenyWrite<CollectFeesReceipt>(Features.Payments) is { } locked) return locked;
        var lookups = LoadLookups();
        var errors = new List<string>();
        var ids = m.ChargeIds.Distinct().ToList();
        if (ids.Count == 0) errors.Add("Tick at least one fee.");
        if (!PaymentMethods.All.Contains(m.PaymentMethod ?? "")) errors.Add("Payment type is required.");
        if (m.PaymentDate > AppClock.Today) errors.Add("Received-at date cannot be in the future.");
        if (m.AmountTendered is not { } tendered || tendered < 0) errors.Add("Amount tendered is required.");
        if (errors.Count > 0) return OperationResult<CollectFeesReceipt>.Fail(errors);

        using var db = Databases.Branch();
        var charges = db.Charges.Include(c => c.Athlete).WhereIn(c => c.ChargeId, ids).ToList()
            .OrderBy(c => c.Athlete!.LastName).ThenBy(c => c.Athlete!.FirstName).ToList();
        if (charges.Count != ids.Count) return OperationResult<CollectFeesReceipt>.Fail("One of these fees was not found. Refresh and try again.");
        if (charges.FirstOrDefault(c => !ChargeRules.IsEventFee(c.ChargeType)) is { } wrong)
            return OperationResult<CollectFeesReceipt>.Fail($"{wrong.Athlete!.FullName}: only event fees can be collected together.");
        var earliest = charges.Max(c => AppClock.ToLocalDate(c.CreatedAt));
        if (LateEntryProblem(Session, m.PaymentDate, earliest, "the fees were raised", m.LateReason) is { } late) return OperationResult<CollectFeesReceipt>.Fail(late);
        var closed = charges.Where(c => c.Status != ChargeStatuses.Unpaid).ToList();
        if (closed.Count > 0)
            return OperationResult<CollectFeesReceipt>.Fail(closed.Select(c => $"{c.Athlete!.FullName}: already {c.Status.ToLowerInvariant()}.").Prepend("Nothing was saved. Refresh and check:"));

        var total = charges.Sum(c => c.Amount);
        if (!PaymentRules.IsFullySettled(total, m.AmountTendered!.Value))
            return OperationResult<CollectFeesReceipt>.Fail($"Amount tendered ({AppClock.FormatMoney(m.AmountTendered)}) is less than the total due ({AppClock.FormatMoney(total)}). Partial payments are not allowed.");
        var change = PaymentRules.ComputeChange(total, m.AmountTendered.Value);
        var batch = Guid.NewGuid();
        foreach (var charge in charges)
        {
            var last = charge == charges[^1];
            var payment = new Payment
            {
                Charge = charge,
                AmountDue = charge.Amount,
                AmountTendered = charge.Amount + (last ? change : 0m),
                ChangeGiven = last ? change : 0m,
                PaymentMethod = m.PaymentMethod!,
                PaymentDate = m.PaymentDate,
                RecordedBy = Session.UserId,
                BatchId = batch
            };
            db.Payments.Add(payment);
            charge.Status = ChargeStatuses.Paid;
            Audit(db, AuditActions.PaymentRecord, nameof(Payment), payment.PaymentId,
                PaymentAuditText(ChargeLabel(charge, lookups), charge.Athlete!.FullName, payment) + $" · collected together ({charges.Count} fees, {AppClock.FormatMoney(total)})" + LateNote(m.PaymentDate, m.LateReason));
        }
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Payments_ChargeId") == true)
        {
            // Another desk paid one of them first: the whole batch was refused, so say who.
            using var now = Databases.Branch();
            var paid = now.Charges.AsNoTracking().Include(c => c.Athlete).Where(c => c.Status == ChargeStatuses.Paid).WhereIn(c => c.ChargeId, ids).ToList();
            return OperationResult<CollectFeesReceipt>.Fail(paid.Select(c => $"{c.Athlete!.FullName}: just paid from another workstation.")
                .Prepend("Nothing was saved. Refresh and try again:"));
        }
        return OperationResult<CollectFeesReceipt>.Ok(new CollectFeesReceipt(batch, charges.Count, total, m.AmountTendered.Value, change));
    }
}
