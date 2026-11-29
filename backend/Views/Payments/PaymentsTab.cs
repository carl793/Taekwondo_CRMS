using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Payments;

/// <summary>
/// "Charges & payments" (mock + spec 4.1). Columns: Athlete Payee · Charge Type · Amount · Status ·
/// Due Date · Payment Date · Recorded By · Action. Actions: "Pay" on open charges; Admin "Void"
/// (paid row → voids the payment, charge back to Unpaid; open row → voids the charge).
/// </summary>
public partial class PaymentsTab : DataTabBase
{
    private const string PayColumn = "colPay";
    private const string VoidColumn = "colVoid";
    private const string RefundColumn = "colRefund";
    private readonly AppServices _services;

    internal PaymentsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnRecord);
        lblTitle.ForeColor = UiKit.Ink;
        grid.CellFormatting += grid_CellFormatting;
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(ChargeStatuses.Displayed, s => s), "All statuses"), null);
        // The plan's charge types, plus any type already on record (e.g. kept after a downgrade).
        UiKit.Bind(cboType, ListOption.WithAll(_services.Payments.ChargeTypeFilterOptions(), "All charge types"), null);
    }

    public override void RefreshData()
    {
        var filter = new ChargeFilter
        {
            Search = txtSearch.Text,
            Status = UiKit.SelectedCode(cboStatus),
            ChargeType = UiKit.SelectedCode(cboType),
            From = UiKit.CheckedDate(dtpFrom),
            To = UiKit.CheckedDate(dtpTo)
        };
        LoadAsync(() => (Rows: _services.Payments.List(filter), Total: _services.Payments.CountAll()), data =>
        {
            grid.DataSource = data.Rows;
            if (grid.Columns[nameof(ChargeListItem.Description)] is { } what) what.Visible = data.Rows.Any(r => r.Description.Length > 0);   // event fees only
            UiKit.ActionColumn(grid, PayColumn, "Action", 60);
            if (_services.Session.IsAdmin)   // the service enforces Admin too
            {
                UiKit.ActionColumn(grid, VoidColumn, "", 100);
                UiKit.ActionColumn(grid, RefundColumn, "", 70).Visible = data.Rows.Any(r => r.CanRefund);
            }
            // Totals of the rows shown (they follow every filter). Paid = money received; void = not money.
            var paid = data.Rows.Where(r => r.Status is ChargeStatuses.Paid or ChargeStatuses.Refunded).Sum(r => r.AmountValue);
            var refunded = data.Rows.Sum(r => r.RefundedValue);
            var open = data.Rows.Where(r => r.Status is ChargeStatuses.Unpaid or ChargeStatuses.Overdue).ToList();
            var overdue = open.Where(r => r.Status == ChargeStatuses.Overdue).Sum(r => r.AmountValue);
            lblCount.Text = $"Showing {data.Rows.Count} of {data.Total}  ·  Paid {AppClock.FormatMoney(paid)}" +
                            (refunded > 0 ? $" ({AppClock.FormatMoney(refunded)} refunded)" : "") + "  ·  " +
                            $"{open.Count} open: {AppClock.FormatMoney(open.Sum(r => r.AmountValue))}" +
                            (overdue > 0 ? $" ({AppClock.FormatMoney(overdue)} overdue)" : "");
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (UiKit.RowAt<ChargeListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == PayColumn) e.Value = row.IsOpen ? "Pay" : "—";
        else if (column == VoidColumn)
        {
            // A refunded payment is closed: it can't be voided too.
            e.Value = row.PaymentId is not null && row.RefundedValue == 0 ? "Void payment" : row.IsOpen ? "Void charge" : "";
            if (e.CellStyle is not null) e.CellStyle.ForeColor = UiKit.Danger;
        }
        else if (column == RefundColumn) e.Value = row.CanRefund ? "Refund" : "";
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<ChargeListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == PayColumn && row.IsOpen) Pay(row);
        else if (column == VoidColumn) Void(row);
        else if (column == RefundColumn && row.CanRefund) Refund(row);
    }

    /// <summary>An event fee whose athlete was withdrawn, or whose event was cancelled, before it started.</summary>
    private void Refund(ChargeListItem row)
    {
        var answer = MoneyReasonForm.Ask(FindForm()!, "Refund fee",
            $"Give back the {row.Amount} paid by {row.AthleteName} ({row.Description})? The refund is recorded today; the payment stays on record.", "Refund", row.AmountValue, refundAlways: true);
        if (answer is not null && UiKit.Check(FindForm(), _services.Refunds.RefundEventFee(row.ChargeId, answer.Method, answer.Reason), "Refund")) RefreshData();
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<ChargeListItem>(grid, e.RowIndex) is { IsOpen: true } row && grid.Columns[e.ColumnIndex] is not DataGridViewLinkColumn)
            Pay(row);
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) { }

    private void Pay(ChargeListItem row)
    {
        if (RecordPaymentForm.Open(FindForm()!, _services, row.AthleteId, chargeId: row.ChargeId)) RefreshData();
    }

    private void Void(ChargeListItem row)
    {
        if (row.PaymentId is { } paymentId)
        {
            if (row.RefundedValue > 0) return;
            var reason = ReasonPromptForm.Ask(FindForm()!, "Void payment",
                $"Void the {row.Amount} {row.ChargeType} payment for {row.AthleteName}?\n" +
                "Void reason * — the payment is kept for audit and the charge goes back to Unpaid so a corrected payment can be entered.",
                "Void payment", danger: true);
            if (reason is not null && UiKit.Check(FindForm(), _services.Payments.VoidPayment(paymentId, reason), "Void payment")) RefreshData();
        }
        else if (row.IsOpen)
        {
            var reason = ReasonPromptForm.Ask(FindForm()!, "Void charge",
                $"Void the {row.Amount} {row.ChargeType} charge for {row.AthleteName}? Use this when the charge was raised in error.\n" +
                "Void reason * — the charge is kept as Void for audit. A voided membership charge also takes back the membership period it covered.",
                "Void charge", danger: true);
            if (reason is not null && UiKit.Check(FindForm(), _services.Payments.VoidCharge(row.ChargeId, reason), "Void charge")) RefreshData();
        }
    }

    private void btnRecord_Click(object sender, EventArgs e)
    {
        if (RecordPaymentForm.Open(FindForm()!, _services)) RefreshData();
    }
}
