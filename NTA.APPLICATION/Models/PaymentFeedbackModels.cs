using System.ComponentModel;

namespace NTA.APPLICATION.Models;

public sealed class ChargeFilter
{
    /// <summary>Every open charge: Unpaid and Overdue (the Payments counter's "Unpaid" pill).</summary>
    public const string AnyOpen = "any-open";
    /// <summary>Every charge that was paid: Paid and Refunded (the "Paid" pill).</summary>
    public const string AnyPaid = "any-paid";

    /// <summary>Displayed status: Unpaid / Overdue / Paid / Refunded / Void, <see cref="AnyOpen"/>, <see cref="AnyPaid"/>, or null for all.</summary>
    public string? Status { get; set; }
    public string? ChargeType { get; set; }
    /// <summary>Range applies to Payment Date for paid charges, Due Date (or date raised) otherwise.</summary>
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Search { get; set; }
}

/// <summary>Row on the Payments list (mock "Charges & payments" + spec 4.1). One row per Charge.</summary>
public sealed class ChargeListItem
{
    [Browsable(false)] public Guid ChargeId { get; init; }
    [Browsable(false)] public Guid AthleteId { get; init; }
    /// <summary>The live (non-voided) payment, if any — target of the Admin "Void payment".</summary>
    [Browsable(false)] public Guid? PaymentId { get; init; }
    /// <summary>Unpaid / Overdue: can be paid ("Pay") or, by an Admin, voided as raised in error.</summary>
    [Browsable(false)] public bool IsOpen { get; init; }
    /// <summary>A paid event fee that an Admin may give back (withdrawn or cancelled, not started).</summary>
    [Browsable(false)] public bool CanRefund { get; init; }
    /// <summary>The part of this charge that was given back.</summary>
    [Browsable(false)] public decimal RefundedValue { get; init; }

    [DisplayName("Athlete Payee")] public string AthleteName { get; init; } = "";
    [DisplayName("Charge Type")] public string ChargeType { get; init; } = "";
    /// <summary>The event an event fee is for (the column is hidden when no row has one).</summary>
    [DisplayName("For")] public string Description { get; init; } = "";
    public string Amount { get; init; } = "";
    /// <summary>The amount as a number, for the list totals.</summary>
    [Browsable(false)] public decimal AmountValue { get; init; }
    public string Status { get; init; } = "";
    [DisplayName("Due Date")] public string DueDate { get; init; } = "";
    [DisplayName("Payment Date")] public string PaymentDate { get; init; } = "";
    [DisplayName("Recorded By")] public string RecordedBy { get; init; } = "";
    /// <summary>What the charge is for, in one line: "Membership · Quarterly", "Promotion test · December promotion test".</summary>
    public string For { get; init; } = "";
}

public sealed class OpenChargeItem
{
    public Guid ChargeId { get; init; }
    public decimal Amount { get; init; }
    public string Label { get; init; } = "";
    /// <summary>The kind of charge as the Payments list shows it: "Membership", "Promotion test", "Walk-in".</summary>
    public string Kind { get; init; } = "";
    /// <summary>What it is for, in one line: "Membership · Quarterly", "Promotion test · December promotion test".</summary>
    public string For { get; init; } = "";
    public bool IsOverdue { get; init; }
    public override string ToString() => Label;
}

/// <summary>A priced charge type for the "Charge type" dropdown, e.g. "Membership renewal — ₱1,200.00".</summary>
public sealed class ChargeTypeOption
{
    /// <summary>Unique per option: the charge type, or "Membership:{planId}" (one option per plan).</summary>
    public string Key { get; init; } = "";
    public string ChargeType { get; init; } = "";
    /// <summary>Membership options: the plan this renewal is bought on.</summary>
    public Guid? PlanId { get; init; }
    public string? PlanName { get; init; }
    public int? DurationMonths { get; init; }
    public bool IsCurrentPlan { get; init; }
    /// <summary>Club price (plan price for Membership, fee list otherwise). Null = not priced yet.</summary>
    public decimal? Price { get; init; }
    public string Label { get; init; } = "";
    public override string ToString() => Label;
}

/// <summary>Everything the Record Payment form needs once an athlete is picked.</summary>
public sealed class PaymentContext
{
    public Guid AthleteId { get; init; }
    public List<OpenChargeItem> OpenCharges { get; init; } = new();
    public List<ChargeTypeOption> ChargeTypes { get; init; } = new();
    public string? MembershipPlanName { get; init; }
    public decimal? MembershipPlanPrice { get; init; }
    public DateOnly? MembershipExpiry { get; init; }
    public int? PlanDurationMonths { get; init; }
    /// <summary>Club price list for WalkIn / PromotionTest / Tournament (Tenant-Shared ChargeFees).</summary>
    public Dictionary<string, decimal> FeeAmounts { get; init; } = new();
    /// <summary>The promos this athlete may use today (for everyone, or sent to them by a running campaign), QA round.</summary>
    public List<OfferChoice> Offers { get; init; } = new();
}

/// <summary>Record Payment form (mock "Record payment" + spec 4.2).</summary>
public sealed class PaymentFormModel
{
    public Guid? AthleteId { get; set; }
    /// <summary>Pay an existing open charge; null = create a new charge from the fields below.</summary>
    public Guid? ExistingChargeId { get; set; }
    public string? NewChargeType { get; set; }
    /// <summary>Membership renewal: the plan bought (null = the athlete's current plan). Another plan switches the athlete to it.</summary>
    public Guid? MembershipPlanId { get; set; }
    /// <summary>List price of the new charge (pre-filled from the club's prices, editable).</summary>
    public decimal? NewChargeAmount { get; set; }
    /// <summary>Optional promo for a NEW charge; the discount is stored on the charge.</summary>
    public Guid? PromoId { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? AmountTendered { get; set; }
    /// <summary>"Received at": when the cash was actually received.</summary>
    public DateOnly PaymentDate { get; set; }
    /// <summary>Required (Admin) when the payment was received more than 7 days ago.</summary>
    public string? LateReason { get; set; }
}

public sealed class PaymentReceipt
{
    public Guid PaymentId { get; init; }
    public decimal AmountDue { get; init; }
    public decimal AmountTendered { get; init; }
    public decimal ChangeGiven { get; init; }
    /// <summary>Set when the payment was a membership renewal: the new expiry date.</summary>
    public DateOnly? MembershipExtendedTo { get; init; }
    /// <summary>Set when the renewal switched the athlete to another plan: its name.</summary>
    public string? PlanChangedTo { get; init; }
}

public sealed class FeedbackFilter
{
    public string? Type { get; set; }
    public string? Status { get; set; }
}

/// <summary>Row on the Feedback & Complaints list (spec 4.3).</summary>
public sealed class FeedbackListItem
{
    [Browsable(false)] public Guid FeedbackId { get; init; }
    [Browsable(false)] public bool IsOpen { get; init; }
    [Browsable(false)] public string Description { get; init; } = "";
    [Browsable(false)] public string ResolutionSummary { get; init; } = "";
    /// <summary>Who moved it to Under Review, when, and why.</summary>
    [Browsable(false)] public string ReviewSummary { get; init; } = "";

    public string Type { get; init; } = "";
    public string About { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Filed By")] public string FiledBy { get; init; } = "";
    public string Date { get; init; } = "";
    [DisplayName("Recorded By")] public string RecordedBy { get; init; } = "";
}

/// <summary>Log Feedback/Complaint form (spec 4.4). Status is never part of the input.</summary>
public sealed class FeedbackFormModel
{
    public string? Type { get; set; }
    public Guid? SubjectStaffId { get; set; }
    /// <summary>Null = anonymous.</summary>
    public Guid? AthleteId { get; set; }
    public string Description { get; set; } = "";
}

public sealed class EmailFilter
{
    public string? Status { get; set; }
    public string? TemplateType { get; set; }
}

/// <summary>Row on the Emails tab (spec 2.7).</summary>
public sealed class EmailListItem
{
    [Browsable(false)] public Guid EmailId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";

    public string Recipient { get; init; } = "";
    [DisplayName("Recipient Type")] public string RecipientType { get; init; } = "";
    [DisplayName("Template Type")] public string TemplateType { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Generated Date")] public string GeneratedDate { get; init; } = "";
    /// <summary>When it was sent, why it failed, or why it can't be sent.</summary>
    public string Note { get; init; } = "";
    /// <summary>The recipient's address on file (the address it was sent to, once sent).</summary>
    public string Email { get; init; } = "";
}

public sealed class EmailDetail
{
    public Guid EmailId { get; init; }
    public string RecipientName { get; init; } = "";
    public string? RecipientEmail { get; init; }
    public string TemplateType { get; init; } = "";
    public string Status { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public bool CanEdit { get; init; }
    public bool CanApprove { get; init; }
    public bool CanSend { get; init; }
    public bool CanMarkSent { get; init; }
    public bool CanDiscard { get; init; }
    /// <summary>Why it can't be sent at all (no address, opted out), or null.</summary>
    public string? Problem { get; init; }
    /// <summary>The reason for it no longer holds (e.g. renewed since); it can still be sent on purpose.</summary>
    public string? Warning { get; init; }
    public string? LastError { get; init; }
    /// <summary>What travels with the email, e.g. the welcome email's check-in QR code (null = nothing).</summary>
    public string? Attachment { get; init; }
}

public enum EmailSendOutcome
{
    Sent,
    /// <summary>The cloud was unreachable or not set up: it stays Approved and can be sent later.</summary>
    NotSent,
    /// <summary>The cloud refused or the mail server failed (reason kept, retry possible).</summary>
    Failed,
    /// <summary>No answer came back: it may or may not have been sent. Retrying is safe.</summary>
    Unknown,
    /// <summary>It can't be sent (no address, opted out, not approved).</summary>
    Blocked,
    /// <summary>The reason for it no longer holds; ask before sending.</summary>
    NeedsConfirmation
}

public sealed record EmailSendResult(EmailSendOutcome Outcome, string Message);

public sealed record EmailBatchResult(int Sent, int Failed, int Skipped, string Message);
