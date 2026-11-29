using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOCUMENTS;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Tournament Rosters (Manager and up). Events on the left, the
/// selected roster on the right, with every division derived and what still blocks submission.
/// </summary>
public partial class TournamentsTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private TournamentDetail? _detail;
    private Guid? _selected;
    private int _detailVersion;
    private bool _binding;

    internal TournamentsTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Tournaments.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.StyleGrid(gridEvents);
        UiKit.Primary(btnNew, btnAdd, btnCollect, btnSubmit);
        UiKit.Secondary(btnPay, btnAllowUnpaid, btnDiscipline, btnWithdraw, btnWaive, btnRefund, btnReopen, btnEdit, btnPdf, btnExcel, btnInternal);
        UiKit.DangerButton(btnCancelEvent);
        lblTitle.ForeColor = lblEvent.ForeColor = lblMoney.ForeColor = UiKit.Ink;
        btnNew.Enabled = _canWrite;
        ShowDetail(null);
    }

    protected override void InitializeFilters() =>
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(TournamentStatuses.Displayed, s => s), "All events"));

    public override void RefreshData()
    {
        var status = UiKit.SelectedCode(cboStatus);
        LoadAsync(() => _services.Tournaments.List(status), rows =>
        {
            _binding = true;
            try
            {
                gridEvents.DataSource = rows;
                if (gridEvents.Columns[nameof(TournamentItem.Tournament)] is { } c) c.FillWeight = 140;
                if (gridEvents.Columns[nameof(TournamentItem.Entries)] is { } n) n.FillWeight = 60;
                var index = Math.Max(0, rows.FindIndex(r => r.TournamentId == _selected));
                if (rows.Count > 0) gridEvents.CurrentCell = gridEvents.Rows[index].Cells[nameof(TournamentItem.Tournament)];
            }
            finally { _binding = false; }
            Select(rows.Count == 0 ? null : UiKit.SelectedRow<TournamentItem>(gridEvents)?.TournamentId);
        });
    }

    private void gridEvents_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (!_binding && UiKit.SelectedRow<TournamentItem>(gridEvents) is { } row && row.TournamentId != _selected) Select(row.TournamentId);
    }

    /// <summary>Loads one roster; a slower, older load never overwrites a newer choice.</summary>
    private async void Select(Guid? id)
    {
        _selected = id;
        var version = ++_detailVersion;
        if (id is not { } tournamentId) { ShowDetail(null); return; }
        try
        {
            var result = await Task.Run(() => _services.Tournaments.Get(tournamentId));
            if (version == _detailVersion && !IsDisposed) ShowDetail(result.Value);
        }
        catch (Exception ex)
        {
            if (version == _detailVersion && !IsDisposed) lblInfo.Text = "Couldn't load this roster: " + ex.GetBaseException().Message;
        }
    }

    private void ShowDetail(TournamentDetail? d)
    {
        _detail = d;
        lblEvent.Text = d?.Form.Name ?? "No tournament selected";
        lblInfo.Text = d is null ? "Choose an event on the left, or create one."
            : string.Join(" · ", new[]
            {
                d.When, d.Form.Venue ?? "", d.Form.Organizer ?? "",
                d.Form.RegistrationDeadline is { } deadline ? $"register by {AppClock.FormatDate(deadline)}{(d.DeadlinePassed && d.IsOpen ? " (passed)" : "")}" : "",
                d.DisplayStatus, d.Outcome
            }.Where(s => s.Length > 0));
        lblMoney.Text = d is null ? "" : d.Form.FeeAmount == 0 && d.Money.Collected == 0 ? $"{d.Money.Active} entr{(d.Money.Active == 1 ? "y" : "ies")} · free"
            : $"{d.Money.Active} entr{(d.Money.Active == 1 ? "y" : "ies")} · {d.Money.Settled} settled · {d.Money.Owed} unpaid ({AppClock.FormatMoney(d.Money.Outstanding)}) · collected {AppClock.FormatMoney(d.Money.Collected)}" +
              (d.Money.Refunded > 0 ? $" · refunded {AppClock.FormatMoney(d.Money.Refunded)}" : "");
        grid.DataSource = d?.Entries ?? [];
        if (grid.Columns[nameof(RosterEntryRow.Athlete)] is { } athlete) athlete.FillWeight = 120;
        if (grid.Columns[nameof(RosterEntryRow.Division)] is { } division) division.FillWeight = 200;
        if (grid.Columns[nameof(RosterEntryRow.Problems)] is { } problems) problems.FillWeight = 160;
        if (grid.Columns[nameof(RosterEntryRow.Age)] is { } age) age.FillWeight = 40;
        // The division text already says them; kept in the exports.
        foreach (var name in new[] { nameof(RosterEntryRow.Level), nameof(RosterEntryRow.WeightClass), nameof(RosterEntryRow.Gender) })
            if (grid.Columns[name] is { } column) column.Visible = false;
        UpdateButtons();
    }

    private RosterEntryRow? Row => UiKit.SelectedRow<RosterEntryRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        var (d, row, admin) = (_detail, Row, _services.Session.IsAdmin);
        var open = _canWrite && d is { IsOpen: true };
        var pays = _services.Session.CanWrite(Features.Payments);
        btnAdd.Enabled = open && !d!.HasCommenced;
        btnCollect.Enabled = pays && d?.Money.Owed > 0;
        btnSubmit.Enabled = open && d!.Money.Active > 0;
        btnPay.Enabled = pays && row is { IsOwed: true };
        btnAllowUnpaid.Enabled = open && row is { IsOwed: true, UnpaidAllowed: false };
        btnDiscipline.Enabled = open && row is { IsActive: true };
        btnWithdraw.Enabled = open && !d!.HasCommenced && row is { IsActive: true };
        btnWaive.Enabled = _canWrite && admin && row is { IsOwed: true };
        btnRefund.Enabled = admin && pays && (row is { CanRefund: true } || (d?.Status == TournamentStatuses.Cancelled && d.Money.Refundable > 0));
        btnReopen.Enabled = _canWrite && admin && d is { IsSubmitted: true, HasCommenced: false };
        btnEdit.Enabled = open;
        btnCancelEvent.Enabled = _canWrite && d is not null && d.Status != TournamentStatuses.Cancelled;
        btnPdf.Enabled = btnExcel.Enabled = btnInternal.Enabled = d?.Money.Active > 0;
        btnWaive.Visible = btnRefund.Visible = btnReopen.Visible = admin;
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<RosterEntryRow>(grid, e.RowIndex) is { } row && AthleteProfileForm.Open(FindForm()!, _services, row.AthleteId)) RefreshData();
    }

    private void Done(OperationResult result, string title, string? message = null)
    {
        if (!UiKit.Check(FindForm(), result, title)) return;
        if (message is not null) UiKit.ShowInfo(FindForm(), message, title);
        RefreshData();
    }

    private void btnNew_Click(object? sender, EventArgs e)
    {
        if (EventForm.NewTournament(FindForm()!, _services) is not { } id) return;
        _selected = id;
        UiKit.Select(cboStatus, null);
        RefreshData();
    }

    private void btnAdd_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && AddAthletesForm.ToTournament(FindForm()!, _services, d.Form.TournamentId!.Value, d.Form)) RefreshData();
    }

    private void btnCollect_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && CollectFeesForm.Open(FindForm()!, _services, d.Form.Name, d.Entries.Where(p => p.IsOwed).Select(p => p.FeeChargeId!.Value).ToList())) RefreshData();
    }

    private void btnSubmit_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        if (!UiKit.Confirm(FindForm(), $"Submit the roster of \"{d.Form.Name}\" with {d.Money.Active} athlete(s)?\n\nDivisions, ages and weights are fixed as they are now and the roster is locked. An Admin can reopen it before the event." +
                                       (d.DeadlinePassed ? "\n\nNote: the registration deadline has passed." : ""), "Submit roster")) return;
        var result = _services.Tournaments.Submit(d.Form.TournamentId!.Value);
        Done(result, "Submit roster", result.Message);
    }

    private void btnPay_Click(object? sender, EventArgs e)
    {
        if (Row is { IsOwed: true } row && RecordPaymentForm.Open(FindForm()!, _services, row.AthleteId, chargeId: row.FeeChargeId)) RefreshData();
    }

    private void btnAllowUnpaid_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d || Row is not { } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Allow unpaid", $"List {row.Athlete} on the submitted roster without paying? Reason * (kept with the entry and in the audit log). The fee stays unpaid.", "Allow");
        if (reason is not null) Done(_services.Tournaments.AllowUnpaid(d.Form.TournamentId!.Value, [row.RosterId], reason), "Allow unpaid");
    }

    private void btnDiscipline_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var answer = ChoiceReasonForm.Ask(FindForm()!, "Discipline", $"What does {row.Athlete} compete in? A Poomsae-only entry has no weight class.", "Discipline *",
            ListOption.FromCodes(Specializations.All, s => s), row.Discipline, reasonRequired: false);
        if (answer is not null) Done(_services.Tournaments.SetDiscipline(row.RosterId, (string)answer.Value), "Discipline");
    }

    private void btnWithdraw_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var paid = row.Payment == EventFeeStates.Paid;
        var answer = MoneyReasonForm.Ask(FindForm()!, "Withdraw athlete", $"Take {row.Athlete} off this roster?\n" +
            (paid ? "The fee was paid. It stays with the club unless an Admin refunds it before the event starts." : row.IsOwed ? "The unpaid fee is cancelled." : ""),
            "Withdraw", paid && _services.Session.IsAdmin ? row.Fee : null, danger: true);
        if (answer is not null) Done(_services.Tournaments.Withdraw(row.RosterId, answer.Reason, answer.Refund, answer.Method), "Withdraw athlete");
    }

    private void btnWaive_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Waive fee", $"Waive the {AppClock.FormatMoney(row.Fee)} fee of {row.Athlete}? Reason * (kept in the audit log).", "Waive fee");
        if (reason is not null) Done(_services.Tournaments.Waive(row.RosterId, reason), "Waive fee");
    }

    private void btnRefund_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var all = d.Entries.Where(p => p.CanRefund).ToList();
        if (d.Status == TournamentStatuses.Cancelled && all.Count > 1)
        {
            var total = all.Sum(p => p.Fee);
            var answer = MoneyReasonForm.Ask(FindForm()!, "Refund everyone", $"This tournament was cancelled. Refund all {all.Count} paid fees, {AppClock.FormatMoney(total)} in total?", "Refund all", total, refundAlways: true);
            if (answer is null) return;
            var result = _services.Refunds.RefundCancelledEvent(all.Select(p => p.FeeChargeId!.Value).ToList(), answer.Method, answer.Reason);
            Done(result, "Refund", result.Message);
            return;
        }
        if ((Row is { CanRefund: true } chosen ? chosen : all.FirstOrDefault()) is not { } row) return;
        var one = MoneyReasonForm.Ask(FindForm()!, "Refund fee", $"Give back the {AppClock.FormatMoney(row.Fee)} paid by {row.Athlete}? The refund is recorded today; the payment stays on record.", "Refund", row.Fee, refundAlways: true);
        if (one is not null) Done(_services.Refunds.RefundEventFee(row.FeeChargeId!.Value, one.Method, one.Reason), "Refund");
    }

    private void btnReopen_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Reopen roster", "Reopen the submitted roster? Reason *. Divisions are derived again and it must be submitted again.", "Reopen");
        if (reason is not null) Done(_services.Tournaments.Reopen(d.Form.TournamentId!.Value, reason), "Reopen roster");
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && EventForm.EditTournament(FindForm()!, _services, d.Form)) RefreshData();
    }

    private void btnCancelEvent_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Cancel tournament", $"Cancel \"{d.Form.Name}\"? Reason *. Unpaid fees are cancelled; paid ones can be refunded by an Admin.", "Cancel event", danger: true);
        if (reason is null) return;
        var result = _services.Tournaments.Cancel(d.Form.TournamentId!.Value, reason);
        Done(result, "Cancel tournament", result.Message);
    }

    private void btnPdf_Click(object? sender, EventArgs e) => Export(".pdf", RosterExport.ToPdf, false);

    private void btnExcel_Click(object? sender, EventArgs e) => Export(".xlsx", RosterExport.ToXlsx, false);

    private void btnInternal_Click(object? sender, EventArgs e) => Export(".pdf", RosterExport.ToPdf, true);

    private void Export(string extension, Func<RosterDocument, byte[]> build, bool internalCopy)
    {
        if (_detail is not { } d) return;
        if (!internalCopy && d.IsOpen && !UiKit.Confirm(FindForm(), "This roster is not submitted yet, so the file will say \"DRAFT, not submitted\". Export it anyway?", "Export")) return;
        var document = _services.Tournaments.Document(d.Form.TournamentId!.Value, internalCopy);
        if (UiKit.Check(FindForm(), document, "Export")) FileSaver.Save(FindForm(), document.Value!.FileName, extension, () => build(document.Value!));
    }
}
