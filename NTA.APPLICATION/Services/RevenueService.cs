using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → Revenue (Admin): the money side of the club, from what Payments and
/// Registration recorded. Nothing here writes; every figure is derived from Charge and Payment.
///   - Collected = the amount due of every live (not voided) payment received in the period, by
///     its received-at date (cash basis). Change handed back is never revenue.
///   - Discounts = promo discounts on those payments; list price = collected + discounts.
///   - Voided payments are listed and totalled separately and never counted.
///   - Refunds are totalled by the day they were given back; net = collected − refunds. The refunded
///     payment keeps its own date, so a past period's Collected never changes.
///   - Price changes = charges priced differently from the club catalog (see Charge.StandardPrice).
///   - Unpaid now = every open charge as of today (any date), with the overdue part.
/// The CRMS records income only, not expenses, so these figures are revenue, not profit.
/// </summary>
public sealed class RevenueService : ServiceBase
{
    /// <summary>The Transactions view lists at most this many payments (newest first).</summary>
    public const int TransactionLimit = 2000;

    public RevenueService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsAdmin(Features.Revenue);

    /// <summary>Staff who have recorded a payment (the "Recorded by" filter).</summary>
    public List<ListOption> StaffOptions()
    {
        if (!CanView) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        return db.Payments.AsNoTracking().Select(p => p.RecordedBy).Distinct().ToList()
            .Select(id => new ListOption(id, lookups.UserName(id)))
            .OrderBy(o => o.Label).ToList();
    }

    public RevenueReport Get(RevenueFilter filter)
    {
        if (!CanView) return new RevenueReport();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch(ConsolidationScope(filter.Branches));

        var query = db.Payments.AsNoTracking()
            .Include(p => p.Charge).ThenInclude(c => c!.Athlete)
            .AsQueryable();
        if (filter.From is { } from) query = query.Where(p => p.PaymentDate >= from);
        if (filter.To is { } to) query = query.Where(p => p.PaymentDate <= to);
        if (filter.ChargeType is { } type) query = query.Where(p => p.Charge!.ChargeType == type);
        if (filter.PaymentMethod is { } method) query = query.Where(p => p.PaymentMethod == method);
        if (filter.RecordedBy is { } by) query = query.Where(p => p.RecordedBy == by);
        var payments = query.ToList();
        var counted = payments.Where(p => !p.IsVoided).ToList();
        var voided = payments.Where(p => p.IsVoided).ToList();
        var priceChanged = counted.Where(p => IsPriceChanged(p)).ToList();

        // Money given back counts on the day it was given back: the payment stays in its own period.
        var refundQuery = db.Refunds.AsNoTracking()
            .Include(r => r.Payment).ThenInclude(p => p!.Charge).ThenInclude(c => c!.Athlete)
            .AsQueryable();
        if (filter.From is { } refundFrom) refundQuery = refundQuery.Where(r => r.RefundDate >= refundFrom);
        if (filter.To is { } refundTo) refundQuery = refundQuery.Where(r => r.RefundDate <= refundTo);
        if (filter.ChargeType is { } refundType) refundQuery = refundQuery.Where(r => r.Payment!.Charge!.ChargeType == refundType);
        if (filter.PaymentMethod is { } refundMethod) refundQuery = refundQuery.Where(r => r.RefundMethod == refundMethod);
        if (filter.RecordedBy is { } refundBy) refundQuery = refundQuery.Where(r => r.RecordedBy == refundBy);
        var refunds = refundQuery.ToList();

        // Unpaid balances are a position as of today: every open charge, whatever its date,
        // method or staff (an unpaid charge has neither). Only the charge-type filter applies.
        var openQuery = db.Charges.AsNoTracking().Where(c => c.Status == ChargeStatuses.Unpaid);
        if (filter.ChargeType is { } openType) openQuery = openQuery.Where(c => c.ChargeType == openType);
        var open = openQuery.Select(c => new { c.Amount, c.DueDate, c.Status }).ToList();
        var overdue = open.Where(c => ChargeRules.IsOverdue(c.Status, c.DueDate, today)).ToList();

        var collected = counted.Sum(p => p.AmountDue);
        var report = new RevenueReport
        {
            Collected = collected,
            Payments = counted.Count,
            Discounts = counted.Sum(p => p.Charge!.DiscountAmount),
            DiscountedPayments = counted.Count(p => p.Charge!.DiscountAmount > 0),
            ListTotal = counted.Sum(ListPrice),
            Voided = voided.Sum(p => p.AmountDue),
            VoidedPayments = voided.Count,
            PriceChanges = priceChanged.Count,
            PriceChangeDifference = priceChanged.Sum(p => ListPrice(p) - p.Charge!.StandardPrice!.Value),
            UnpaidNow = open.Sum(c => c.Amount),
            UnpaidCharges = open.Count,
            OverdueNow = overdue.Sum(c => c.Amount),
            OverdueCharges = overdue.Count,
            Refunded = refunds.Sum(r => r.Amount),
            Refunds = refunds.Count,
            View = filter.View
        };

        if (filter.View == RevenueViews.Transactions)
        {
            var ordered = payments.Select(p => (Date: p.PaymentDate, p.CreatedAt, Row: LedgerRow(p, lookups)))
                .Concat(refunds.Select(r => (Date: r.RefundDate, r.CreatedAt, Row: RefundRow(r, lookups))))
                .OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).Select(x => x.Row).ToList();
            report.Transactions.AddRange(ordered.Take(TransactionLimit));
            report.Truncated = ordered.Count > TransactionLimit;
            return report;
        }

        // One breakdown for payments and refunds together: each has a group, and groups have an order.
        var events = filter.View == RevenueViews.ByEvent ? EventNames(db) : new Dictionary<Guid, (Guid Id, string Name)>();
        (object Key, string Label, IComparable Order) Group(Charge charge, DateOnly date, string how, Guid staff)
        {
            switch (filter.View)
            {
                case RevenueViews.ByMonth:
                    var month = new DateOnly(date.Year, date.Month, 1);
                    return (month, month.ToString("MMMM yyyy"), -month.DayNumber);
                case RevenueViews.ByDay: return (date, date.ToString("ddd, ") + AppClock.FormatDate(date), -date.DayNumber);
                case RevenueViews.ByMethod: return (how, how, Array.IndexOf(PaymentMethods.All, how));
                case RevenueViews.ByStaff: return (staff, lookups.UserName(staff), lookups.UserName(staff));
                case RevenueViews.ByEvent:
                    return events.TryGetValue(charge.ChargeId, out var e) ? (e.Id, e.Name, "1" + e.Name)
                        : ChargeRules.IsEventFee(charge.ChargeType) ? (charge.ChargeType, $"{Labels.ChargeType(charge.ChargeType)} (no event)", "2" + charge.ChargeType)
                        : ("other", "Not an event fee", "3");
                default:
                    Guid? plan = charge.ChargeType == ChargeTypes.Membership ? charge.MembershipPlanId : null;
                    return ((charge.ChargeType, plan), TypeLabel(charge, lookups), Array.IndexOf(ChargeTypes.All, charge.ChargeType) * 1000L + Math.Min(PlanOrder(lookups, plan), 999));
            }
        }
        var groups = counted.Select(p => (Group: Group(p.Charge!, p.PaymentDate, p.PaymentMethod, p.RecordedBy), Payment: (Payment?)p, Refund: (Refund?)null))
            .Concat(refunds.Select(r => (Group: Group(r.Payment!.Charge!, r.RefundDate, r.RefundMethod, r.RecordedBy), Payment: (Payment?)null, Refund: (Refund?)r)))
            .GroupBy(x => x.Group.Key)
            .OrderBy(g => g.First().Group.Order);
        foreach (var g in groups)
            report.Breakdown.Add(BreakdownRow(g.First().Group.Label, g.Where(x => x.Payment is not null).Select(x => x.Payment!).ToList(),
                g.Where(x => x.Refund is not null).Select(x => x.Refund!).ToList(), collected));
        if (report.Breakdown.Count > 0)
            report.Breakdown.Add(BreakdownRow("Total", counted, refunds, collected, isTotal: true));
        return report;
    }

    /// <summary>Every event fee's event (by charge).</summary>
    private static Dictionary<Guid, (Guid Id, string Name)> EventNames(BranchDbContext db) =>
        db.PromotionTestParticipants.AsNoTracking().Where(p => p.FeeChargeId != null)
            .Select(p => new { ChargeId = p.FeeChargeId!.Value, Id = p.PromotionTestId, p.PromotionTest!.Name }).ToList()
            .Concat(db.TournamentRosters.AsNoTracking().Where(r => r.FeeChargeId != null)
                .Select(r => new { ChargeId = r.FeeChargeId!.Value, Id = r.TournamentId, r.Tournament!.Name }).ToList())
            .GroupBy(x => x.ChargeId).ToDictionary(g => g.Key, g => (g.First().Id, g.First().Name));

    /// <summary>"Membership · Monthly", "Walk-in", "Tournament": the type, never one event's name.</summary>
    private static string TypeLabel(Charge charge, TenantLookups lookups) =>
        charge.ChargeType == ChargeTypes.Membership ? PaymentService.ChargeLabel(charge, lookups) : Labels.ChargeType(charge.ChargeType);

    /// <summary>The price charged before any promo (Amount + DiscountAmount of the charge).</summary>
    private static decimal ListPrice(Payment p) => p.AmountDue + p.Charge!.DiscountAmount;

    private static bool IsPriceChanged(Payment p) =>
        p.Charge!.StandardPrice is { } standard && ListPrice(p) != standard;

    /// <summary>Membership plans in the catalog's order (shortest first); an unrecorded plan last.</summary>
    private static int PlanOrder(TenantLookups lookups, Guid? planId)
    {
        if (planId is null) return int.MaxValue;
        var index = lookups.MembershipPlans.ToList().FindIndex(p => p.PlanId == planId);
        return index < 0 ? int.MaxValue - 1 : index;
    }

    private static RevenueBreakdownRow BreakdownRow(string label, List<Payment> rows, List<Refund> refunds, decimal total, bool isTotal = false)
    {
        var collected = rows.Sum(p => p.AmountDue);
        var refunded = refunds.Sum(r => r.Amount);
        return new RevenueBreakdownRow
        {
            Group = label,
            Payments = rows.Count,
            ListPrice = AppClock.FormatMoney(rows.Sum(ListPrice)),
            Discounts = AppClock.FormatMoney(rows.Sum(p => p.Charge!.DiscountAmount)),
            Collected = AppClock.FormatMoney(collected),
            Share = total > 0 ? (collected / total).ToString("0.0%") : "—",
            Refunded = refunded > 0 ? AppClock.FormatMoney(refunded) : "",
            Net = AppClock.FormatMoney(collected - refunded),
            CollectedValue = collected,
            RefundedValue = refunded,
            IsTotal = isTotal
        };
    }

    private static RevenueLedgerRow LedgerRow(Payment p, TenantLookups lookups)
    {
        var charge = p.Charge!;
        var notes = new List<string>();
        if (p.IsVoided) notes.Add($"Voided by {lookups.UserName(p.VoidedBy)}: {p.VoidReason}");
        if (IsPriceChanged(p)) notes.Add($"Price changed: club price {AppClock.FormatMoney(charge.StandardPrice)}");
        if (charge.DiscountAmount > 0) notes.Add("Promo: " + (lookups.Promo(charge.PromoId)?.Name ?? "discount"));
        var entered = DateOnly.FromDateTime(AppClock.ToLocal(p.CreatedAt));
        if (entered > p.PaymentDate) notes.Add($"Entered later, on {AppClock.FormatDate(entered)}");
        return new RevenueLedgerRow
        {
            PaymentId = p.PaymentId,
            IsVoided = p.IsVoided,
            Received = AppClock.FormatDate(p.PaymentDate),
            Athlete = charge.Athlete?.FullName ?? "",
            Charge = PaymentService.ChargeLabel(charge, lookups),
            ListPrice = AppClock.FormatMoney(ListPrice(p)),
            Discount = charge.DiscountAmount > 0 ? AppClock.FormatMoney(charge.DiscountAmount) : "",
            Amount = AppClock.FormatMoney(p.AmountDue),
            Method = p.PaymentMethod,
            RecordedBy = lookups.UserName(p.RecordedBy),
            Status = p.IsVoided ? "Voided (not counted)" : "Counted",
            Notes = string.Join(" · ", notes)
        };
    }

    private static RevenueLedgerRow RefundRow(Refund r, TenantLookups lookups)
    {
        var charge = r.Payment!.Charge!;
        return new RevenueLedgerRow
        {
            PaymentId = r.PaymentId,
            IsRefund = true,
            Received = AppClock.FormatDate(r.RefundDate),
            Athlete = charge.Athlete?.FullName ?? "",
            Charge = PaymentService.ChargeLabel(charge, lookups),
            Amount = "−" + AppClock.FormatMoney(r.Amount),
            Method = r.RefundMethod,
            RecordedBy = lookups.UserName(r.RecordedBy),
            Status = "Refund",
            Notes = $"{Labels.RefundKind(r.Kind)}: {r.Reason} · paid {AppClock.FormatDate(r.Payment.PaymentDate)}"
        };
    }
}
