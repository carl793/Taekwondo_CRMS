using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Revenue (Admin): what the club collected, by received-at date, with
/// discounts, voids, price changes and unpaid balances. Every figure comes from the payments
/// recorded in Registration and Payments; nothing is entered here. Filters: period, charge type,
/// payment type and the staff member who recorded the payment. "Show" picks the breakdown, or
/// every payment (Transactions) for auditing.
/// </summary>
public partial class RevenueTab : DataTabBase
{
    private const string Custom = "custom";
    private readonly AppServices _services;
    private readonly ToolTip _tip = new();
    private bool _settingPeriod;

    internal RevenueTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnClear);
        lblTitle.ForeColor = UiKit.Ink;
        lblSubtitle.Text = "Money recorded in Registration and Payments, by the date it was received. The CRMS records income only (no expenses), so this is revenue, not profit.";
        flpTiles.Resize += (_, _) => SizeTiles();
        grid.CellFormatting += grid_CellFormatting;
        Disposed += (_, _) => _tip.Dispose();
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboPeriod,
        [
            new ListOption("today", "Today"), new ListOption("7d", "Last 7 days"), new ListOption("month", "This month"),
            new ListOption("lastmonth", "Last month"), new ListOption("year", "This year"), new ListOption("all", "All time"),
            new ListOption(Custom, "Custom range")
        ], "month");
        ApplyPeriod("month");
        UiKit.Bind(cboType, ListOption.WithAll(_services.Payments.ChargeTypeFilterOptions(), "All charge types"));
        UiKit.Bind(cboMethod, ListOption.WithAll(ListOption.FromCodes(PaymentMethods.All, m => m), "All payment types"));
        UiKit.Bind(cboStaff, ListOption.WithAll(_services.Revenue.StaffOptions(), "All staff"));
        UiKit.Bind(cboView,
        [
            new ListOption(RevenueViews.ByType, "By charge type and plan"), new ListOption(RevenueViews.ByMonth, "By month"),
            new ListOption(RevenueViews.ByDay, "By day"), new ListOption(RevenueViews.ByMethod, "By payment type"),
            new ListOption(RevenueViews.ByStaff, "By staff member"), new ListOption(RevenueViews.Transactions, "Transactions (every payment)")
        ], RevenueViews.ByType);
        // Events exist from the Standard plan.
        if (_services.Session.CanRead(NTA.DOMAIN.Licensing.Features.PromotionTests) || _services.Session.CanRead(NTA.DOMAIN.Licensing.Features.TournamentRosters))
            cboView.Items.Insert(5, new ListOption(RevenueViews.ByEvent, "By event"));
    }

    public override void RefreshData()
    {
        var filter = new RevenueFilter
        {
            From = UiKit.CheckedDate(dtpFrom),
            To = UiKit.CheckedDate(dtpTo),
            ChargeType = UiKit.SelectedCode(cboType),
            PaymentMethod = UiKit.SelectedCode(cboMethod),
            RecordedBy = UiKit.SelectedGuid(cboStaff),
            View = UiKit.SelectedCode(cboView) ?? RevenueViews.ByType
        };
        lblViewHint.Text = filter.View switch
        {
            RevenueViews.ByType => "Membership is split by the plan each period was bought on.",
            RevenueViews.Transactions => "Every payment, voided ones included (never counted). Notes flag voids, price changes, promos and late entries.",
            RevenueViews.ByStaff => "Who recorded the money: use it to check each staff member's cash.",
            RevenueViews.ByEvent => "Promotion test and tournament fees, by the event they belong to.",
            _ => ""
        };
        LoadAsync(() => _services.Revenue.Get(filter), report =>
        {
            BuildTiles(report);
            if (report.View == RevenueViews.Transactions)
            {
                grid.DataSource = report.Transactions;
                if (grid.Columns[nameof(RevenueLedgerRow.Notes)] is { } notes) notes.FillWeight = 240;
                if (grid.Columns[nameof(RevenueLedgerRow.Charge)] is { } charge) charge.FillWeight = 140;
                lblCount.Text = report.Truncated
                    ? $"Showing the newest {RevenueService.TransactionLimit:#,##0} payments. Narrow the period to see older ones."
                    : $"Showing {report.Transactions.Count - report.Refunds} payment(s) · {report.VoidedPayments} voided (not counted)" +
                      (report.Refunds > 0 ? $" · {report.Refunds} refund(s)" : "");
            }
            else
            {
                grid.DataSource = report.Breakdown;
                if (grid.Columns[nameof(RevenueBreakdownRow.Group)] is { } group)
                {
                    group.HeaderText = report.View switch
                    {
                        RevenueViews.ByMonth => "Month",
                        RevenueViews.ByDay => "Day",
                        RevenueViews.ByMethod => "Payment type",
                        RevenueViews.ByStaff => "Recorded by",
                        RevenueViews.ByEvent => "Event",
                        _ => "Charge type · plan"
                    };
                    group.FillWeight = 160;
                }
                // Shown only when money was given back in the period.
                foreach (var name in new[] { nameof(RevenueBreakdownRow.Refunded), nameof(RevenueBreakdownRow.Net) })
                    if (grid.Columns[name] is { } column) column.Visible = report.Refunds > 0;
                lblCount.Text = filter.From > filter.To
                    ? "The \"Received from\" date is after the \"To\" date: nothing can match."
                    : report.Payments == 0 ? "No payments received in this period." : $"{report.Payments} payment(s) received in this period";
            }
        });
    }

    // ---------------------------------------------------------------- tiles

    private void BuildTiles(RevenueReport r)
    {
        flpTiles.SuspendLayout();
        foreach (var old in flpTiles.Controls.Cast<Control>().ToList()) old.Dispose();
        Tile("Collected", Money(r.Collected), $"{r.Payments} paid · list {Money(r.ListTotal)}",
            "Money received in the period: the amount due of every payment that was not voided. Change handed back is not counted.");
        Tile("Discounts given", Money(r.Discounts), r.DiscountedPayments == 0 ? "No promos used" : $"Promos on {r.DiscountedPayments} payment(s)",
            "Promo discounts on the payments above. List price = collected + discounts.");
        Tile("Voided", Money(r.Voided), r.VoidedPayments == 0 ? "No voided payments" : $"{r.VoidedPayments} payment(s), not counted",
            "Payments an Admin voided. They are kept for audit and never counted as collected.");
        Tile("Refunded", Money(r.Refunded), r.Refunds == 0 ? "No refunds" : $"{r.Refunds} refund(s) · net {Money(r.Net)}",
            "Money given back in the period, by refund date. The refunded payment keeps its own date. Net = collected − refunded.");
        Tile("Price changes", r.PriceChanges.ToString("#,##0"),
            r.PriceChanges == 0 ? "All charged at the club price" : $"{Signed(r.PriceChangeDifference)} against club prices",
            "Charges priced differently from the Catalog (plan price or fee). Each one is in the audit log; Show → Transactions lists them.");
        Tile("Unpaid now", Money(r.UnpaidNow),
            r.UnpaidCharges == 0 ? "Nothing owed today" : $"{r.UnpaidCharges} open · {Money(r.OverdueNow)} overdue",
            "Every open charge right now, whatever the period (only the charge-type filter applies).");
        SizeTiles();
        flpTiles.ResumeLayout();
    }

    private void Tile(string title, string value, string note, string tip)
    {
        var panel = new Panel { Height = 76, Margin = new Padding(0, 0, 10, 0), BackColor = UiKit.Canvas, BorderStyle = BorderStyle.FixedSingle };
        var lblTile = new Label { Text = title, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = UiKit.Ink, Location = new Point(10, 6), AutoSize = true };
        var lblValue = new Label { Text = value, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = UiKit.Ink, Location = new Point(8, 24), AutoSize = true };
        var lblNote = new Label { Text = note, ForeColor = UiKit.Muted, Font = new Font("Segoe UI", 8.25F), Location = new Point(10, 54), AutoSize = true };
        panel.Controls.AddRange([lblTile, lblValue, lblNote]);
        _tip.SetToolTip(panel, tip);
        foreach (Control child in panel.Controls) _tip.SetToolTip(child, tip);
        flpTiles.Controls.Add(panel);
    }

    /// <summary>Tiles share the row's width evenly.</summary>
    private void SizeTiles()
    {
        var tiles = flpTiles.Controls.Cast<Control>().ToList();
        if (tiles.Count == 0) return;
        var width = (flpTiles.ClientSize.Width - 10 * (tiles.Count - 1) - 2) / tiles.Count;
        foreach (var t in tiles)
        {
            t.Width = Math.Max(150, width);
            t.Margin = new Padding(0, 0, t == tiles[^1] ? 0 : 10, 0);
        }
    }

    private static string Money(decimal amount) => AppClock.FormatMoney(amount);

    private static string Signed(decimal amount) =>
        amount < 0 ? "−" + AppClock.FormatMoney(-amount) : "+" + AppClock.FormatMoney(amount);

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.CellStyle is null) return;
        if (UiKit.RowAt<RevenueBreakdownRow>(grid, e.RowIndex) is { IsTotal: true })
            e.CellStyle.Font = new Font(grid.Font, FontStyle.Bold);
        else if (UiKit.RowAt<RevenueLedgerRow>(grid, e.RowIndex) is { IsVoided: true })
            e.CellStyle.ForeColor = UiKit.Muted;
        else if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && grid.Columns[e.ColumnIndex].DataPropertyName == nameof(RevenueBreakdownRow.Refunded) && e.Value is "")
            e.Value = "—";
    }

    // ---------------------------------------------------------------- period

    private void cboPeriod_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (Loading || _settingPeriod) return;
        ApplyPeriod(UiKit.SelectedCode(cboPeriod));
        RefreshData();
    }

    /// <summary>Sets the From / To pickers for a quick period ("Custom range" leaves them as they are).</summary>
    private void ApplyPeriod(string? code)
    {
        if (code is null or Custom) return;
        var today = AppClock.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        (DateOnly? from, DateOnly? to) = code switch
        {
            "today" => (today, today),
            "7d" => (today.AddDays(-6), today),
            "lastmonth" => (monthStart.AddMonths(-1), monthStart.AddDays(-1)),
            "year" => (new DateOnly(today.Year, 1, 1), today),
            "all" => ((DateOnly?)null, (DateOnly?)null),
            _ => (monthStart, today)
        };
        _settingPeriod = true;
        try
        {
            SetPicker(dtpFrom, from);
            SetPicker(dtpTo, to);
        }
        finally
        {
            _settingPeriod = false;
        }
    }

    private static void SetPicker(DateTimePicker picker, DateOnly? date)
    {
        if (date is { } d) UiKit.SetDate(picker, d);
        picker.Checked = date is not null;
    }

    /// <summary>Editing a date by hand turns the period into "Custom range".</summary>
    private void Date_ValueChanged(object? sender, EventArgs e)
    {
        if (Loading || _settingPeriod) return;
        _settingPeriod = true;
        try { UiKit.Select(cboPeriod, Custom); }
        finally { _settingPeriod = false; }
        RefreshData();
    }

    private void btnClear_Click(object? sender, EventArgs e)
    {
        Loading = true;
        try
        {
            UiKit.Select(cboPeriod, "month");
            ApplyPeriod("month");
            cboType.SelectedIndex = cboMethod.SelectedIndex = cboStaff.SelectedIndex = 0;
            UiKit.Select(cboView, RevenueViews.ByType);
        }
        finally
        {
            Loading = false;
        }
        RefreshData();
    }
}
