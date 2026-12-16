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
/// Development &amp; Retention → Tournament Rosters (Manager and up). Events on the left, the
/// selected roster on the right, with every division derived and what still blocks submission.
/// Version 3: columns Athlete · Belt · Division · Discipline · Payment · Problems (a count chip; pointing
/// at it lists them). The buttons are grouped as on Promotion Tests: the event's main steps (Add
/// athletes, Collect fees, Submit roster) with a "More" menu for the event itself, and under the
/// table the buttons for the selected athlete.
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
        UiKit.Primary(btnSubmit);   // the one main step (Angga, 2026-11-30)
        UiKit.GrowToFit(lblInfo, pnlEvent, lblInfo.Height);   // the event line takes a second line when it needs one
        UiKit.Secondary(btnAdd, btnCollect);
        UiKit.Secondary(btnNew, btnMore, btnPay, btnAllowUnpaid, btnDiscipline, btnWithdraw, btnWaive, btnRefund);
        if (Skin.On) Skin.Icon(btnMore, Icons.Down);
        MenuSkin.Apply(mnuMore);
        lblTitle.ForeColor = lblEvent.ForeColor = lblMoney.ForeColor = UiKit.Ink;
        btnNew.Enabled = _canWrite;

        GridSkin.Chips(grid, nameof(RosterEntryRow.Payment), nameof(RosterEntryRow.Problems));
        gridEvents.DataBindingComplete += (_, _) => UiKit.Columns(gridEvents,
            (nameof(TournamentItem.Tournament), "Tournament", 40), (nameof(TournamentItem.Date), "Date", 17),
            (nameof(TournamentItem.Entries), "Entries", 17), (nameof(TournamentItem.Status), "Status", 26));
        UiKit.ShortDates(gridEvents, nameof(TournamentItem.Date));
        GridSkin.ChipAttention(grid, (rowIndex, column) => column == nameof(RosterEntryRow.Problems)
            && UiKit.RowAt<RosterEntryRow>(grid, rowIndex) is { IsActive: true } row && ProblemsOf(row).Any(Blocks));
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(RosterEntryRow.Athlete), "Athlete", 120),
            (nameof(RosterEntryRow.Belt), "Belt", 70),
            (nameof(RosterEntryRow.Division), "Division", 180),
            (nameof(RosterEntryRow.Discipline), "Discipline", 85),
            (nameof(RosterEntryRow.Payment), "Payment", 115),   // room for the "● Overdue" chip
            (nameof(RosterEntryRow.Problems), "Problems", 90));
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != nameof(RosterEntryRow.Problems)
                || UiKit.RowAt<RosterEntryRow>(grid, e.RowIndex) is not { } row) return;
            e.Value = ProblemCount(row);
            e.FormattingApplied = true;
        };
        grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != nameof(RosterEntryRow.Problems)
                || UiKit.RowAt<RosterEntryRow>(grid, e.RowIndex) is not { } row) return;
            e.ToolTipText = string.Join(Environment.NewLine, ProblemsOf(row));
        };
        ShowDetail(null);
    }

    public override string HelpText =>
        "Enlist many athletes at once. Each athlete's division is derived from age, gender, belt, weight and discipline; Problems " +
        "counts what still blocks the roster (point at it to read them). Submit roster fixes the divisions and locks the roster; an " +
        "Admin can reopen it before the event.\r\n" +
        "Add athletes, Collect fees and Submit roster are the event's main steps; More holds Edit event, the roster files (PDF, Excel, " +
        "internal copy), Reopen roster and Cancel event. The buttons under the table act on the selected athlete: Pay, Allow unpaid, " +
        "Discipline, Withdraw, and for Admins Waive fee and Refund.";

    public override string HelpNote =>
        "Double-click an athlete to open their profile. The official roster files say DRAFT until the roster is submitted.";

    /// <summary>The entry's problems and notes, one by one (the service joins them with " · ").</summary>
    private static string[] ProblemsOf(RosterEntryRow row) =>
        row.Problems.Length == 0 ? [] : row.Problems.Split(" · ", StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Notes (a membership date in brackets, an allowed unpaid fee, a withdrawal) do not block the roster.</summary>
    private static bool Blocks(string problem) =>
        !problem.StartsWith('(') && !problem.StartsWith("Unpaid allowed", StringComparison.Ordinal) && problem != "Withdrawn";

    /// <summary>"2 to fix" while something blocks the roster, otherwise "1 note"; "—" when there is nothing.</summary>
    private static string ProblemCount(RosterEntryRow row)
    {
        var all = ProblemsOf(row);
        if (all.Length == 0) return "—";
        var blocking = row.IsActive ? all.Count(Blocks) : 0;
        return blocking > 0 ? $"{blocking} to fix" : $"{all.Length} note{(all.Length == 1 ? "" : "s")}";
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
                GridPager.Bind(gridEvents, rows);
                if (!GridPager.Reveal(gridEvents, r => ((TournamentItem)r).TournamentId == _selected) && gridEvents.Rows.Count > 0)
                    gridEvents.CurrentCell = gridEvents.Rows[0].Cells[nameof(TournamentItem.Tournament)];
            }
            finally { _binding = false; }
            Select(rows.Count == 0 ? null : UiKit.SelectedRow<TournamentItem>(gridEvents)?.TournamentId);
        });
    }

    private void gridEvents_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (!_binding && UiKit.SelectedRow<TournamentItem>(gridEvents) is { } row && row.TournamentId != _selected) AfterGrid(() => Select(row.TournamentId));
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
        var another = d?.Form.TournamentId != _detail?.Form.TournamentId;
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
        // Age, gender, level, weight and weight class are in the division text (and in the exports).
        GridPager.Bind(grid, d?.Entries ?? [], fromStart: another);
        UpdateButtons();
    }

    private RosterEntryRow? Row => UiKit.SelectedRow<RosterEntryRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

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
        mnuReopen.Enabled = _canWrite && admin && d is { IsSubmitted: true, HasCommenced: false };
        mnuEdit.Enabled = open;
        mnuCancelEvent.Enabled = _canWrite && d is not null && d.Status != TournamentStatuses.Cancelled;
        mnuInternal.Enabled = d?.Money.Active > 0;
        // Submit roster is the screen's main step; once submitted it saves the organiser's file (PDF or Excel).
        var filed = d is not null && !d.IsOpen && d.Status != TournamentStatuses.Cancelled && d.Money.Active > 0;
        btnSubmit.Text = filed ? "Save roster file" : "Submit roster";
        if (filed) btnSubmit.Enabled = true;
        btnMore.Enabled = d is not null;
        btnWaive.Visible = btnRefund.Visible = mnuReopen.Visible = admin;
    }

    private void btnMore_Click(object? sender, EventArgs e) => MenuSkin.ShowUnder(mnuMore, btnMore);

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
        var id = d.Form.TournamentId!.Value;
        if (!d.IsOpen)
        {
            SaveRoster(id, submitted: false);   // already submitted: the button saves the file again
            return;
        }
        if (!UiKit.Confirm(FindForm(), $"Submit the roster of \"{d.Form.Name}\" with {d.Money.Active} athlete(s)?\n\nDivisions, ages and weights are fixed as they are now and the roster is locked. An Admin can reopen it before the event." +
                                       (d.DeadlinePassed ? "\n\nNote: the registration deadline has passed." : ""), "Submit roster")) return;
        var result = _services.Tournaments.Submit(id);
        if (!UiKit.Check(FindForm(), result, "Submit roster")) return;
        RefreshData();
        SaveRoster(id, submitted: true, result.Message);
    }

    /// <summary>
    /// The organiser's roster as a file, PDF or Excel, chosen here (Angga, 2026-11-30: one step instead of
    /// separate menu items). Right after submitting, the same question says it was submitted.
    /// </summary>
    private void SaveRoster(Guid tournamentId, bool submitted, string? message = null)
    {
        var pdf = new TaskDialogButton("Save as PDF");
        var excel = new TaskDialogButton("Save as Excel");
        var page = new TaskDialogPage
        {
            Caption = submitted ? "Roster submitted" : "Roster file",
            Heading = submitted ? "The roster is submitted and locked." : "Save the roster for the organiser",
            Text = (message is { Length: > 0 } ? message + "\n\n" : "") + "Save the roster file for the organiser now? You can save it again later with Save roster file.",
            Icon = submitted ? TaskDialogIcon.ShieldSuccessGreenBar : TaskDialogIcon.Information,
            DefaultButton = pdf,
            AllowCancel = true
        };
        page.Buttons.Add(pdf);
        page.Buttons.Add(excel);
        page.Buttons.Add(new TaskDialogButton("Not now"));
        var chosen = TaskDialog.ShowDialog(FindForm()!, page);
        if (chosen != pdf && chosen != excel) return;
        var document = _services.Tournaments.Document(tournamentId, internalCopy: false);
        if (!UiKit.Check(FindForm(), document, "Roster file")) return;
        if (chosen == pdf) FileSaver.Save(FindForm(), document.Value!.FileName, ".pdf", () => RosterExport.ToPdf(document.Value!));
        else FileSaver.Save(FindForm(), document.Value!.FileName, ".xlsx", () => RosterExport.ToXlsx(document.Value!));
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

    private void mnuReopen_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Reopen roster", "Reopen the submitted roster? Reason *. Divisions are derived again and it must be submitted again.", "Reopen");
        if (reason is not null) Done(_services.Tournaments.Reopen(d.Form.TournamentId!.Value, reason), "Reopen roster");
    }

    private void mnuEdit_Click(object? sender, EventArgs e)
    {
        if (_detail is { } d && EventForm.EditTournament(FindForm()!, _services, d.Form)) RefreshData();
    }

    private void mnuCancelEvent_Click(object? sender, EventArgs e)
    {
        if (_detail is not { } d) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Cancel tournament", $"Cancel \"{d.Form.Name}\"? Reason *. Unpaid fees are cancelled; paid ones can be refunded by an Admin.", "Cancel event", danger: true);
        if (reason is null) return;
        var result = _services.Tournaments.Cancel(d.Form.TournamentId!.Value, reason);
        Done(result, "Cancel tournament", result.Message);
    }

    private void mnuInternal_Click(object? sender, EventArgs e) => Export(".pdf", RosterExport.ToPdf, true);

    private void Export(string extension, Func<RosterDocument, byte[]> build, bool internalCopy)
    {
        if (_detail is not { } d) return;
        if (!internalCopy && d.IsOpen && !UiKit.Confirm(FindForm(), "This roster is not submitted yet, so the file will say \"DRAFT, not submitted\". Export it anyway?", "Export")) return;
        var document = _services.Tournaments.Document(d.Form.TournamentId!.Value, internalCopy);
        if (UiKit.Check(FindForm(), document, "Export")) FileSaver.Save(FindForm(), document.Value!.FileName, extension, () => build(document.Value!));
    }
}
