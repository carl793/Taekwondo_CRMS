using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOCUMENTS;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Promotion Tests (Manager and up). Tests on the left, the selected
/// test's participants on the right. Payment status is read live from each athlete's fee.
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
        UiKit.Primary(btnNew, btnAdd, btnCollect, btnResults);
        UiKit.Secondary(btnPay, btnAllowUnpaid, btnWithdraw, btnWaive, btnRefund, btnCorrect, btnEdit, btnPdf, btnExcel);
        UiKit.DangerButton(btnCancelEvent);
        lblTitle.ForeColor = lblEvent.ForeColor = lblMoney.ForeColor = UiKit.Ink;
        btnNew.Enabled = _canWrite;
        ShowDetail(null);
    }

    protected override void InitializeFilters() =>
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(PromotionTestStatuses.All, s => s), "All tests"));

    public override void RefreshData()
    {
        var status = UiKit.SelectedCode(cboStatus);
        LoadAsync(() => _services.PromotionTests.List(status), rows =>
        {
            _binding = true;
            try
            {
                gridEvents.DataSource = rows;
                if (gridEvents.Columns[nameof(PromotionTestItem.Test)] is { } c) c.FillWeight = 140;
                var index = Math.Max(0, rows.FindIndex(r => r.PromotionTestId == _selected));
                if (rows.Count > 0) gridEvents.CurrentCell = gridEvents.Rows[index].Cells[nameof(PromotionTestItem.Test)];
            }
            finally { _binding = false; }
            Select(rows.Count == 0 ? null : UiKit.SelectedRow<PromotionTestItem>(gridEvents)?.PromotionTestId);
        });
    }

    private void gridEvents_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (!_binding && UiKit.SelectedRow<PromotionTestItem>(gridEvents) is { } row && row.PromotionTestId != _selected) Select(row.PromotionTestId);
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
        _detail = d;
        lblEvent.Text = d?.Form.Name ?? "No test selected";
        lblInfo.Text = d is null ? "Choose a test on the left, or create one."
            : string.Join(" · ", new[] { d.When, d.Form.Venue ?? "", d.Status, d.Outcome, d.IsOpen ? $"Created by {d.CreatedBy}" : "" }.Where(s => s.Length > 0));
        lblMoney.Text = d is null ? "" : d.Form.FeeAmount == 0 && d.Money.Collected == 0 ? $"{d.Money.Active} participant(s) · free"
            : $"{d.Money.Active} participant(s) · {d.Money.Settled} settled · {d.Money.Owed} unpaid ({AppClock.FormatMoney(d.Money.Outstanding)}) · collected {AppClock.FormatMoney(d.Money.Collected)}" +
              (d.Money.Refunded > 0 ? $" · refunded {AppClock.FormatMoney(d.Money.Refunded)}" : "");
        grid.DataSource = d?.Participants ?? [];
        if (grid.Columns[nameof(PromotionParticipantRow.Note)] is { } note) note.FillWeight = 170;
        if (grid.Columns[nameof(PromotionParticipantRow.Athlete)] is { } athlete) athlete.FillWeight = 120;
        UpdateButtons();
    }

    private PromotionParticipantRow? Row => UiKit.SelectedRow<PromotionParticipantRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => UpdateButtons();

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
        btnEdit.Enabled = btnCancelEvent.Enabled = open;
        btnPdf.Enabled = btnExcel.Enabled = d?.Participants.Count > 0;
        btnWaive.Visible = btnRefund.Visible = btnCorrect.Visible = admin;
    }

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

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && EventForm.EditTest(FindForm()!, _services, d.Form)) RefreshData();
    }

    private void btnCancelEvent_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Cancel test", $"Cancel \"{d.Form.Name}\"? Reason *. Unpaid fees are cancelled; paid ones can be refunded by an Admin.", "Cancel test", danger: true);
        if (reason is null) return;
        var result = _services.PromotionTests.Cancel(d.Form.PromotionTestId!.Value, reason);
        Done(result, "Cancel test", result.Message);
    }

    private void btnPdf_Click(object? sender, EventArgs e) => Export(".pdf", TestListExport.ToPdf);

    private void btnExcel_Click(object? sender, EventArgs e) => Export(".xlsx", TestListExport.ToXlsx);

    private void Export(string extension, Func<TestListDocument, byte[]> build)
    {
        if (_detail is not { } d) return;
        var document = _services.PromotionTests.ListDocument(d.Form.PromotionTestId!.Value);
        if (UiKit.Check(FindForm(), document, "Export")) FileSaver.Save(FindForm(), document.Value!.FileName, extension, () => build(document.Value!));
    }
}
