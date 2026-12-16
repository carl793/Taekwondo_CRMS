using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOCUMENTS;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Promotion Tests (Manager and up). Tests on the left, the selected
/// test's participants on the right. Payment status is read live from each athlete's fee.
/// Version 3 groups the buttons: the test's main steps (Add athletes, Collect fees, Record results)
/// with a "More" menu for the test itself (Edit, participant lists, Cancel), and under the table the
/// buttons for the selected athlete (Pay, Allow unpaid, Withdraw; Admins: Waive fee, Refund, Correct result).
/// </summary>
public partial class PromotionTestsTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private PromotionTestDetail? _detail;
    private Guid? _selected;
    private int _detailVersion;
    private bool _binding;

    internal PromotionTestsTab(AppServices services)
    {
        _services = services;
        _canWrite = services.PromotionTests.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.StyleGrid(gridEvents);
        UiKit.Primary(btnResults);   // the one main step (Angga, 2026-11-30)
        UiKit.GrowToFit(lblInfo, pnlEvent, lblInfo.Height);   // the event line takes a second line when it needs one
        UiKit.Secondary(btnAdd, btnCollect);
        UiKit.Secondary(btnNew, btnMore, btnPay, btnAllowUnpaid, btnWithdraw, btnWaive, btnRefund, btnCorrect);
        GridSkin.Chips(grid, nameof(PromotionParticipantRow.Payment), nameof(PromotionParticipantRow.Result));
        gridEvents.DataBindingComplete += (_, _) => UiKit.Columns(gridEvents,
            (nameof(PromotionTestItem.Test), "Test", 40), (nameof(PromotionTestItem.Date), "Date", 17),
            (nameof(PromotionTestItem.Athletes), "Athletes", 19), (nameof(PromotionTestItem.Status), "Status", 24));
        UiKit.ShortDates(gridEvents, nameof(PromotionTestItem.Date));
        if (Skin.On) Skin.Icon(btnMore, Icons.Down);
        MenuSkin.Apply(mnuMore);
        lblTitle.ForeColor = lblEvent.ForeColor = lblMoney.ForeColor = UiKit.Ink;
        btnNew.Enabled = _canWrite;
        ShowDetail(null);
    }

    public override string HelpText =>
        "Enlist many athletes at once, collect their fees, and record every result in one form. Payment is read live from each " +
        "athlete's fee, so this page and Payments always agree.\r\n" +
        "Add athletes, Collect fees and Record results are the test's main steps; More holds Edit test, the participant lists " +
        "(PDF, Excel) and Cancel test. The buttons under the table act on the selected athlete: Pay, Allow unpaid (tested without " +
        "paying, with a reason), Withdraw, and for Admins Waive fee, Refund and Correct result.";

    public override string HelpNote =>
        "Double-click an athlete to open their profile. A passed result moves the athlete up to the belt they tested for.";

    protected override void InitializeFilters() =>
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(PromotionTestStatuses.All, PromotionTestStatuses.Label), "All tests"));

    public override void RefreshData()
    {
        var status = UiKit.SelectedCode(cboStatus);
        LoadAsync(() => _services.PromotionTests.List(status), rows =>
        {
            _binding = true;
            try
            {
                GridPager.Bind(gridEvents, rows);
                if (!GridPager.Reveal(gridEvents, r => ((PromotionTestItem)r).PromotionTestId == _selected) && gridEvents.Rows.Count > 0)
                    gridEvents.CurrentCell = gridEvents.Rows[0].Cells[nameof(PromotionTestItem.Test)];
            }
            finally { _binding = false; }
            Select(rows.Count == 0 ? null : UiKit.SelectedRow<PromotionTestItem>(gridEvents)?.PromotionTestId);
        });
    }

    private void gridEvents_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (!_binding && UiKit.SelectedRow<PromotionTestItem>(gridEvents) is { } row && row.PromotionTestId != _selected) AfterGrid(() => Select(row.PromotionTestId));
    }

    /// <summary>Loads one test's participants; a slower, older load never overwrites a newer choice.</summary>
    private async void Select(Guid? id)
    {
        _selected = id;
        var version = ++_detailVersion;
        if (id is not { } testId) { ShowDetail(null); return; }
        try
        {
            var result = await Task.Run(() => _services.PromotionTests.Get(testId));
            if (version == _detailVersion && !IsDisposed) ShowDetail(result.Value);
        }
        catch (Exception ex)
        {
            if (version == _detailVersion && !IsDisposed) lblInfo.Text = "Couldn't load this test: " + ex.GetBaseException().Message;
        }
    }

    private void ShowDetail(PromotionTestDetail? d)
    {
        var another = d?.Form.PromotionTestId != _detail?.Form.PromotionTestId;
        _detail = d;
        lblEvent.Text = d?.Form.Name ?? "No test selected";
        lblInfo.Text = d is null ? "Choose a test on the left, or create one."
            : string.Join(" · ", new[] { d.When, d.Form.Venue ?? "", PromotionTestStatuses.Label(d.Status), d.Outcome, d.IsOpen ? $"Created by {d.CreatedBy}" : "" }.Where(s => s.Length > 0));
        lblMoney.Text = d is null ? "" : d.Form.FeeAmount == 0 && d.Money.Collected == 0 ? $"{d.Money.Active} participant(s) · free"
            : $"{d.Money.Active} participant(s) · {d.Money.Settled} settled · {d.Money.Owed} unpaid ({AppClock.FormatMoney(d.Money.Outstanding)}) · collected {AppClock.FormatMoney(d.Money.Collected)}" +
              (d.Money.Refunded > 0 ? $" · refunded {AppClock.FormatMoney(d.Money.Refunded)}" : "");
        GridPager.Bind(grid, d?.Participants ?? [], fromStart: another);
        if (grid.Columns[nameof(PromotionParticipantRow.Note)] is { } note) note.FillWeight = 170;
        if (grid.Columns[nameof(PromotionParticipantRow.Athlete)] is { } athlete) athlete.FillWeight = 120;
        UpdateButtons();
    }

    private PromotionParticipantRow? Row => UiKit.SelectedRow<PromotionParticipantRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void UpdateButtons()
    {
        var (d, row, admin) = (_detail, Row, _services.Session.IsAdmin);
        var open = _canWrite && d is { IsOpen: true };
        var pays = _services.Session.CanWrite(Features.Payments);
        btnAdd.Enabled = open;
        btnCollect.Enabled = pays && d?.Money.Owed > 0;
        btnResults.Enabled = open && d!.CanRecordResults && d.Money.Active > 0;
        btnPay.Enabled = pays && row is { IsOwed: true };
        btnAllowUnpaid.Enabled = open && row is { IsOwed: true, UnpaidAllowed: false };
        btnWithdraw.Enabled = open && !d!.HasCommenced && row is { IsActive: true };
        btnWaive.Enabled = _canWrite && admin && d is not null && d.Status != PromotionTestStatuses.Cancelled && row is { IsOwed: true };
        btnRefund.Enabled = admin && pays && (row is { CanRefund: true } || (d?.Status == PromotionTestStatuses.Cancelled && d.Money.Refundable > 0));
        btnCorrect.Enabled = _canWrite && admin && d is { IsCompleted: true } && row is not null && PromotionResults.Recordable.Contains(row.ResultCode);
        mnuEdit.Enabled = mnuCancelEvent.Enabled = open;
        mnuPdf.Enabled = mnuExcel.Enabled = d?.Participants.Count > 0;
        btnMore.Enabled = d is not null;
        btnWaive.Visible = btnRefund.Visible = btnCorrect.Visible = admin;
    }

    private void btnMore_Click(object? sender, EventArgs e) => MenuSkin.ShowUnder(mnuMore, btnMore);

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<PromotionParticipantRow>(grid, e.RowIndex) is { } row && AthleteProfileForm.Open(FindForm()!, _services, row.AthleteId)) RefreshData();
    }

    private void Done(OperationResult result, string title, string? message = null)
    {
        if (!UiKit.Check(FindForm(), result, title)) return;
        if (message is not null) UiKit.ShowInfo(FindForm(), message, title);
        RefreshData();
    }

    private void btnNew_Click(object? sender, EventArgs e)
    {
        if (EventForm.NewTest(FindForm()!, _services) is not { } id) return;
        _selected = id;
        UiKit.Select(cboStatus, null);
        RefreshData();
    }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && AddAthletesForm.ToTest(FindForm()!, _services, d.Form.PromotionTestId!.Value, d.Form)) RefreshData();
    }

    private void btnCollect_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && CollectFeesForm.Open(FindForm()!, _services, d.Form.Name, d.Participants.Where(p => p.IsOwed).Select(p => p.FeeChargeId!.Value).ToList())) RefreshData();
    }

    private void btnResults_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && RecordResultsForm.Open(FindForm()!, _services, d.Form.PromotionTestId!.Value, d)) RefreshData();
    }

    private void btnPay_Click(object? sender, EventArgs e)
    {
        if (Row is { IsOwed: true } row && RecordPaymentForm.Open(FindForm()!, _services, row.AthleteId, chargeId: row.FeeChargeId)) RefreshData();
    }

    private void btnAllowUnpaid_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d || Row is not { } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Allow unpaid", $"Let {row.Athlete} be tested without paying? Reason * (kept with the entry and in the audit log). The fee stays unpaid.", "Allow");
        if (reason is not null) Done(_services.PromotionTests.AllowUnpaid(d.Form.PromotionTestId!.Value, [row.ParticipantId], reason), "Allow unpaid");
    }

    private void btnWithdraw_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var paid = row.Payment == EventFeeStates.Paid;
        var answer = MoneyReasonForm.Ask(FindForm()!, "Withdraw athlete", $"Take {row.Athlete} off this test?\n" +
            (paid ? "The fee was paid. It stays with the club unless an Admin refunds it before the test starts." : row.IsOwed ? "The unpaid fee is cancelled." : ""),
            "Withdraw", paid && _services.Session.IsAdmin ? row.Fee : null, danger: true);
        if (answer is not null) Done(_services.PromotionTests.Withdraw(row.ParticipantId, answer.Reason, answer.Refund, answer.Method), "Withdraw athlete");
    }

    private void btnWaive_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Waive fee", $"Waive the {AppClock.FormatMoney(row.Fee)} fee of {row.Athlete}? Reason * (kept in the audit log).", "Waive fee");
        if (reason is not null) Done(_services.PromotionTests.Waive(row.ParticipantId, reason), "Waive fee");
    }

    private void btnRefund_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var all = d.Participants.Where(p => p.CanRefund).ToList();
        if (d.Status == PromotionTestStatuses.Cancelled && all.Count > 1)
        {
            var total = all.Sum(p => p.Fee);
            var answer = MoneyReasonForm.Ask(FindForm()!, "Refund everyone", $"This test was cancelled. Refund all {all.Count} paid fees, {AppClock.FormatMoney(total)} in total?", "Refund all", total, refundAlways: true);
            if (answer is null) return;
            var result = _services.Refunds.RefundCancelledEvent(all.Select(p => p.FeeChargeId!.Value).ToList(), answer.Method, answer.Reason);
            Done(result, "Refund", result.Message);
            return;
        }
        if ((Row is { CanRefund: true } chosen ? chosen : all.FirstOrDefault()) is not { } row) return;
        var one = MoneyReasonForm.Ask(FindForm()!, "Refund fee", $"Give back the {AppClock.FormatMoney(row.Fee)} paid by {row.Athlete}? The refund is recorded today; the payment stays on record.", "Refund", row.Fee, refundAlways: true);
        if (one is not null) Done(_services.Refunds.RefundEventFee(row.FeeChargeId!.Value, one.Method, one.Reason), "Refund");
    }

    private void btnCorrect_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var answer = ChoiceReasonForm.Ask(FindForm()!, "Correct result",
            $"{row.Athlete} was recorded as {row.ResultCode}. Changing to or from Passed also changes the belt, only if nothing has happened to it since.",
            "Correct result *", PromotionResults.Recordable.Where(r => r != row.ResultCode).Select(r => new ListOption(r, r)));
        if (answer is not null) Done(_services.PromotionTests.CorrectResult(row.ParticipantId, (string)answer.Value, answer.Reason), "Correct result");
    }

    private void mnuEdit_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && EventForm.EditTest(FindForm()!, _services, d.Form)) RefreshData();
    }

    private void mnuCancelEvent_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Cancel test", $"Cancel \"{d.Form.Name}\"? Reason *. Unpaid fees are cancelled; paid ones can be refunded by an Admin.", "Cancel test", danger: true);
        if (reason is null) return;
        var result = _services.PromotionTests.Cancel(d.Form.PromotionTestId!.Value, reason);
        Done(result, "Cancel test", result.Message);
    }

    private void mnuPdf_Click(object? sender, EventArgs e) => Export(".pdf", TestListExport.ToPdf);

    private void mnuExcel_Click(object? sender, EventArgs e) => Export(".xlsx", TestListExport.ToXlsx);

    private void Export(string extension, Func<TestListDocument, byte[]> build)
    {
        if (_detail is not { } d) return;
        var document = _services.PromotionTests.ListDocument(d.Form.PromotionTestId!.Value);
        if (UiKit.Check(FindForm(), document, "Export")) FileSaver.Save(FindForm(), document.Value!.FileName, extension, () => build(document.Value!));
    }
}
