using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Revenue (Admin): what the club collected, by received-at date, with
/// discounts, voids, price changes and unpaid balances. Every figure comes from the payments
/// recorded in Registration and Payments; nothing is entered here. Filters: period, charge type,
/// payment type and the staff member who recorded the payment. "Show" picks the breakdown, or
/// every payment (Transactions) for auditing. Version 3: the six figures are one KPI strip (each
/// explains itself when you point at it) above the table, which is unchanged.
/// </summary>
public partial class RevenueTab : DataTabBase
{
    private const string Custom = "custom";
    private readonly AppServices _services;
    private readonly ToolTip _tip = new();
    private bool _settingPeriod;
    private DateRange? _dates;
    private string? _viewHint;
    private Font? _bold;

    internal RevenueTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnClear);
        if (Skin.On) Skin.SetRole(lblStripTitle, Role.Eyebrow);
        flpTiles.Resize += (_, _) => KpiStrip.Even(flpTiles);
        grid.CellFormatting += grid_CellFormatting;
        Disposed += (_, _) =>
        {
            _tip.Dispose();
            _bold?.Dispose();
        };
    }

    public override string HelpText =>
        "Money recorded in Registration and Payments, by the date it was received. The CRMS records income only (no expenses), so " +
        "this is revenue, not profit.\r\n" +
        "The period and the filters apply to the numbers and the table, except Unpaid now, which is every open charge today. Point at a " +
        "number to read how it is counted. Show picks the breakdown, or every payment (Transactions) for auditing.";

    /// <summary>What the chosen breakdown shows.</summary>
    public override string? HelpNote => _viewHint;

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboPeriod,
        [
            new ListOption("today", "Today"), new ListOption("7d", "Last 7 days"), new ListOption("month", "This month"),
            new ListOption("lastmonth", "Last month"), new ListOption("year", "This year"), new ListOption("all", "All time"),
            new ListOption(Custom, "Custom range")
        ], "month");
        _dates = DateRange.Attach(btnDates, DatesPicked);
        ApplyPeriod("month");
        UiKit.Bind(cboType, ListOption.WithAll(_services.Payments.ChargeTypeFilterOptions(), "All charge types"));
        UiKit.Bind(cboMethod, ListOption.WithAll(ListOption.FromCodes(PaymentMethods.All, m => m), "All payment types"));
        UiKit.Bind(cboStaff, ListOption.WithAll(_services.Revenue.StaffOptions(), "All staff"));
        // Lab 3 (D4): Main, with branch consolidation, sees this branch, all branches or one branch (as in Reports).
        if (_services.Revenue.ConsolidationOptions() is { Count: > 0 } branches)
        {
            UiKit.Bind(cboBranches, branches);
            cboBranches.Visible = true;
        }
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
            From = _dates?.From,
            To = _dates?.To,
            ChargeType = UiKit.SelectedCode(cboType),
            PaymentMethod = UiKit.SelectedCode(cboMethod),
            RecordedBy = UiKit.SelectedGuid(cboStaff),
            View = UiKit.SelectedCode(cboView) ?? RevenueViews.ByType,
            Branches = _services.Revenue.ConsolidationBranches(UiKit.SelectedCode(cboBranches))
        };
        var hint = filter.View switch
        {
            RevenueViews.ByType => "Membership is split by the plan each period was bought on.",
            RevenueViews.Transactions => "Every payment, voided ones included (never counted). Notes flag voids, price changes, promos and late entries.",
            RevenueViews.ByStaff => "Who recorded the money: use it to check each staff member's cash.",
            RevenueViews.ByEvent => "Promotion test and tournament fees, by the event they belong to.",
            _ => null
        };
        if (hint != _viewHint)
        {
            _viewHint = hint;
            OnHelpChanged();
        }
        LoadAsync(() => _services.Revenue.Get(filter), report =>
        {
            BuildTiles(report);
            if (report.View == RevenueViews.Transactions)
            {
                GridPager.Bind(grid, report.Transactions);
                if (grid.Columns[nameof(RevenueLedgerRow.Notes)] is { } notes) notes.FillWeight = 240;
                if (grid.Columns[nameof(RevenueLedgerRow.Charge)] is { } charge) charge.FillWeight = 140;
                lblCount.Text = report.Truncated
                    ? $"Showing the newest {RevenueService.TransactionLimit:#,##0} payments. Narrow the period to see older ones."
                    : $"Showing {report.Transactions.Count - report.Refunds} payment(s) · {report.VoidedPayments} voided (not counted)" +
                      (report.Refunds > 0 ? $" · {report.Refunds} refund(s)" : "");
            }
            else
            {
                GridPager.Bind(grid, report.Breakdown);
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

    /// <summary>The six figures in one strip; each explains itself when you point at it.</summary>
    private void BuildTiles(RevenueReport r) => KpiStrip.Fill(flpTiles, _tip,
    [
        new("Collected", Money(r.Collected), $"{r.Payments} paid · list {Money(r.ListTotal)}",
            "Money received in the period: the amount due of every payment that was not voided. Change handed back is not counted."),
        new("Discounts given", Money(r.Discounts), r.DiscountedPayments == 0 ? "No promos used" : $"Promos on {r.DiscountedPayments} payment(s)",
            "Promo discounts on the payments above. List price = collected + discounts."),
        new("Voided", Money(r.Voided), r.VoidedPayments == 0 ? "No voided payments" : $"{r.VoidedPayments} payment(s), not counted",
            "Payments an Admin voided. They are kept for audit and never counted as collected."),
        new("Refunded", Money(r.Refunded), r.Refunds == 0 ? "No refunds" : $"{r.Refunds} refund(s) · net {Money(r.Net)}",
            "Money given back in the period, by refund date. The refunded payment keeps its own date. Net = collected − refunded."),
        new("Price changes", r.PriceChanges.ToString("#,##0"),
            r.PriceChanges == 0 ? "All charged at the club price" : $"{Signed(r.PriceChangeDifference)} against club prices",
            "Charges priced differently from the Catalog (plan price or fee). Each one is in the audit log; Show → Transactions lists them."),
        new("Unpaid now", Money(r.UnpaidNow),
            r.UnpaidCharges == 0 ? "Nothing owed today" : $"{r.UnpaidCharges} open · {Money(r.OverdueNow)} overdue",
            "Every open charge right now, whatever the period (only the charge-type filter applies).")
    ]);

    /// <summary>Whole pesos read without ".00" in the strip, as on Reports and in the version 3 design; centavos stay when there are any.</summary>
    private static string Money(decimal amount) => AppClock.FormatMoney(amount) is var money && money.EndsWith(".00") ? money[..^3] : money;

    private static string Signed(decimal amount) =>
        amount < 0 ? "−" + Money(-amount) : "+" + Money(amount);

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.CellStyle is null) return;
        if (UiKit.RowAt<RevenueBreakdownRow>(grid, e.RowIndex) is { IsTotal: true })
            e.CellStyle.Font = _bold ??= new Font(grid.Font, FontStyle.Bold);   // one font, not a new one on every paint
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

    /// <summary>Sets the date range for a quick period ("Custom range" leaves it as it is).</summary>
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
            _dates?.Set(from, to);
        }
        finally
        {
            _settingPeriod = false;
        }
    }

    /// <summary>Picking dates by hand turns the period into "Custom range".</summary>
    private void DatesPicked()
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
