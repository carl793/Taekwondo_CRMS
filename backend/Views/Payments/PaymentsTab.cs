using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Payments;

/// <summary>
/// Payments (version 3 design; spec 4.1 and 4.2): the charges list on the left and the payment counter,
/// always open, on the right. Columns: Athlete · For · Amount · Status · Due · Paid on (who recorded a
/// payment shows when you point at the row). Clicking an unpaid row loads it into the counter. Void
/// (Admin) acts on the selected row: a paid row voids the payment and the charge goes back to Unpaid,
/// an open row voids the charge. Refund (Admin) gives back an event fee whose entry was withdrawn or
/// whose event was cancelled. The services enforce every rule again.
/// </summary>
public partial class PaymentsTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly ToolTip _tips;
    private DateRange? _dates;

    internal PaymentsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        components ??= new System.ComponentModel.Container();
        _tips = new ToolTip(components);
        UiKit.StyleGrid(grid);
        // As after a reload, no row is picked until someone clicks one: not after a page turn either.
        GridPager.For(grid).PageChanged += () =>
        {
            grid.CurrentCell = null;
            grid.ClearSelection();
        };
        UiKit.DangerButton(btnVoid);
        UiKit.Secondary(btnRefund);
        if (Skin.On)
        {
            Skin.Icon(txtSearch, Icons.Search);
            lblCount.Font = SkinFonts.Records(9.25f);
        }
        btnVoid.Visible = services.Session.IsAdmin;   // the service enforces Admin too
        UiKit.EndBefore(lblCount, btnRefund, btnVoid);   // the totals never run under the buttons
        UiKit.ShortDates(grid, nameof(ChargeListItem.DueDate), nameof(ChargeListItem.PaymentDate));
        grid.CellToolTipTextNeeded += grid_CellToolTipTextNeeded;
        grid.DataBindingComplete += (_, _) => ShowColumns();
        counter.Saved += (_, _) =>
        {
            counter.Begin();
            RefreshData();
        };
    }

    public override string HelpText =>
        "Enrollment collects an athlete's first membership payment. This counter takes renewals and every other charge, " +
        "always in full: there are no partial payments.";

    public override string HelpNote =>
        "Click an unpaid row to pay it at the counter. The date filter looks at the payment date for paid charges and at the due date for unpaid ones.";

    protected override void InitializeFilters()
    {
        Pills.Set(flpStatus, new List<(object? Value, string Text)> { (null, "All"), (ChargeFilter.AnyOpen, "Unpaid"), (ChargeFilter.AnyPaid, "Paid") },
            ChargeFilter.AnyOpen, _ => RefreshData());
        // The plan's charge types, plus any type already on record (e.g. kept after a downgrade).
        UiKit.Bind(cboType, ListOption.WithAll(_services.Payments.ChargeTypeFilterOptions(), "All charge types"), null);
        _dates = DateRange.Attach(btnDates, RefreshData);
        counter.Start(_services);
        counter.Begin();
    }

    /// <summary>Back on the tab: an untouched counter picks up athletes enrolled meanwhile (and today's date).</summary>
    protected override void Reactivated()
    {
        if (counter.Idle) counter.Begin();
    }

    public override void RefreshData()
    {
        var status = Pills.Selected(flpStatus) as string;
        var filter = new ChargeFilter
        {
            Search = txtSearch.Text,
            Status = status,
            ChargeType = UiKit.SelectedCode(cboType),
            From = _dates?.From,
            To = _dates?.To
        };
        var keep = UiKit.SelectedRow<ChargeListItem>(grid)?.ChargeId;
        LoadAsync(() => (Rows: _services.Payments.List(filter), Total: _services.Payments.CountAll()), data =>
        {
            GridPager.Bind(grid, data.Rows);
            if (keep is not { } id || !GridPager.Reveal(grid, r => ((ChargeListItem)r).ChargeId == id))
            {
                // No row is picked until someone clicks one: the counter shows only what was clicked.
                grid.CurrentCell = null;
                grid.ClearSelection();
            }
            lblCount.Text = Totals(status, data.Rows);
            _tips.SetToolTip(lblCount, $"Showing {data.Rows.Count} of {data.Total} charges. The totals follow every filter: paid is money received, a void charge is not money.");
            UpdateActions();
        });
    }

    /// <summary>The version 3 columns. "Paid on" is left out while only unpaid charges are shown.</summary>
    private void ShowColumns()
    {
        var columns = new List<(string, string, float)>
        {
            (nameof(ChargeListItem.AthleteName), "Athlete", 130),
            (nameof(ChargeListItem.For), "For", 175),
            (nameof(ChargeListItem.Amount), "Amount", 95),
            (nameof(ChargeListItem.Status), "Status", 85),
            (nameof(ChargeListItem.DueDate), "Due", 70)
        };
        if (!Equals(Pills.Selected(flpStatus), ChargeFilter.AnyOpen)) columns.Add((nameof(ChargeListItem.PaymentDate), "Paid on", 75));
        UiKit.Columns(grid, columns.ToArray());
        if (grid.Columns[nameof(ChargeListItem.Amount)] is { } amount)
        {
            amount.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            amount.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    /// <summary>The totals of the rows shown, in the words of the chosen pill.</summary>
    private static string Totals(string? status, List<ChargeListItem> rows)
    {
        static string Money(decimal amount) => AppClock.FormatMoney(amount);
        var paidRows = rows.Where(r => r.Status is ChargeStatuses.Paid or ChargeStatuses.Refunded).ToList();
        var paid = paidRows.Sum(r => r.AmountValue);
        var refunded = rows.Sum(r => r.RefundedValue);
        var open = rows.Where(r => r.Status is ChargeStatuses.Unpaid or ChargeStatuses.Overdue).ToList();
        var openTotal = open.Sum(r => r.AmountValue);
        var overdue = open.Where(r => r.Status == ChargeStatuses.Overdue).Sum(r => r.AmountValue);
        var overdueText = overdue > 0 ? $" · {Money(overdue)} overdue" : "";
        var refundedText = refunded > 0 ? $" · {Money(refunded)} refunded" : "";
        return status switch
        {
            ChargeFilter.AnyOpen => $"{open.Count} open · {Money(openTotal)}{overdueText}",
            ChargeFilter.AnyPaid => $"{paidRows.Count} paid · {Money(paid)}{refundedText}",
            _ => $"{rows.Count} shown · {Money(paid)} paid{refundedText} · {Money(openTotal)} open{overdueText}"
        };
    }

    private void grid_CellToolTipTextNeeded(object? sender, DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if (UiKit.RowAt<ChargeListItem>(grid, e.RowIndex) is not { } row) return;
        e.ToolTipText = row.PaymentId is not null
            ? $"{row.For} · paid {row.PaymentDate}, recorded by {row.RecordedBy}" + (row.RefundedValue > 0 ? $" · {AppClock.FormatMoney(row.RefundedValue)} refunded" : "")
            : row.IsOpen ? $"{row.For} · click to pay it at the counter" : row.For;
    }

    private void grid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<ChargeListItem>(grid, e.RowIndex) is { IsOpen: true } row) Pay(row);
    }

    private void grid_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || UiKit.SelectedRow<ChargeListItem>(grid) is not { IsOpen: true } row) return;
        e.Handled = true;
        Pay(row);
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(UpdateActions);   // after the table's own change

    /// <summary>An unpaid row goes into the counter, ready for the amount tendered.</summary>
    private void Pay(ChargeListItem row)
    {
        counter.Begin(row.AthleteId, chargeId: row.ChargeId);
        counter.FocusInput();
    }

    /// <summary>Void and Refund follow the selected row (Admins only; the service checks again).</summary>
    private void UpdateActions()
    {
        var admin = _services.Session.IsAdmin;
        var row = UiKit.SelectedRow<ChargeListItem>(grid);
        btnVoid.Text = row is { PaymentId: not null } ? "Void payment" : "Void charge";
        // A refunded payment is closed: it can't be voided too.
        btnVoid.Enabled = row is not null && (row.PaymentId is not null ? row.RefundedValue == 0 : row.IsOpen);
        btnRefund.Visible = admin && row is { CanRefund: true };
    }

    private void btnVoid_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<ChargeListItem>(grid) is not { } row) return;
        if (row.PaymentId is { } paymentId)
        {
            if (row.RefundedValue > 0) return;
            var reason = ReasonPromptForm.Ask(FindForm()!, "Void payment",
                $"Void the {row.Amount} {row.ChargeType} payment for {row.AthleteName}?\n" +
                "Void reason * — the payment is kept for audit and the charge goes back to Unpaid so a corrected payment can be entered.",
                "Void payment", danger: true);
            if (reason is not null && UiKit.Check(FindForm(), _services.Payments.VoidPayment(paymentId, reason), "Void payment")) Changed(row);
        }
        else if (row.IsOpen)
        {
            var reason = ReasonPromptForm.Ask(FindForm()!, "Void charge",
                $"Void the {row.Amount} {row.ChargeType} charge for {row.AthleteName}? Use this when the charge was raised in error.\n" +
                "Void reason * — the charge is kept as Void for audit. A voided membership charge also takes back the membership period it covered.",
                "Void charge", danger: true);
            if (reason is not null && UiKit.Check(FindForm(), _services.Payments.VoidCharge(row.ChargeId, reason), "Void charge")) Changed(row);
        }
    }

    /// <summary>An event fee whose athlete was withdrawn, or whose event was cancelled, before it started.</summary>
    private void btnRefund_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<ChargeListItem>(grid) is not { CanRefund: true } row) return;
        var answer = MoneyReasonForm.Ask(FindForm()!, "Refund fee",
            $"Give back the {row.Amount} paid by {row.AthleteName} ({row.Description})? The refund is recorded today; the payment stays on record.", "Refund", row.AmountValue, refundAlways: true);
        if (answer is not null && UiKit.Check(FindForm(), _services.Refunds.RefundEventFee(row.ChargeId, answer.Method, answer.Reason), "Refund")) Changed(row);
    }

    /// <summary>After a void or refund: the list, and the counter if it holds that athlete's charges.</summary>
    private void Changed(ChargeListItem row)
    {
        counter.Forget(row.AthleteId);
        RefreshData();
    }

    /// <summary>The dashboard's "Take payment" opens a new payment at the counter.</summary>
    public override bool StartMainAction()
    {
        counter.Begin();
        counter.FocusInput();
        return true;
    }
}
