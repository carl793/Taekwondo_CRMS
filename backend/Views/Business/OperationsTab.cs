using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Operations (Admin): the two queues that need an Admin, side by side —
/// override requests (denied check-ins staff asked to let in) and open feedback. Version 3: overrides
/// show Athlete · When · Reason · Requested by, with Approve and Reject as buttons for the selected
/// request; the feedback list matches the Feedback tab (Date · Type · About · Filed by · Status, the
/// entry in full under the table, Under review / Resolve / Dismiss).
/// </summary>
public partial class OperationsTab : DataTabBase
{
    private readonly AppServices _services;

    internal OperationsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(gridDenied);
        UiKit.StyleGrid(gridFeedback);
        UiKit.Primary(btnApprove);
        UiKit.DangerButton(btnReject);
        UiKit.Secondary(btnReview, btnResolve, btnDismiss);
        lblDeniedTitle.ForeColor = lblFeedbackTitle.ForeColor = UiKit.Ink;
        gridDenied.DataBindingComplete += (_, _) => UiKit.Columns(gridDenied,
            (nameof(AttendanceListItem.AthleteName), "Athlete", 26),
            (nameof(AttendanceListItem.CheckInDateTime), "When", 24),
            (nameof(AttendanceListItem.DenialReason), "Reason", 28),
            (nameof(AttendanceListItem.RequestedBy), "Requested by", 22));
        gridDenied.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && UiKit.RowAt<AttendanceListItem>(gridDenied, e.RowIndex) is { RequestNote.Length: > 0 } row)
                e.ToolTipText = $"{row.RequestedBy} asked: \"{row.RequestNote}\"";
        };
        gridFeedback.DataBindingComplete += (_, _) => UiKit.Columns(gridFeedback,
            (nameof(FeedbackListItem.Date), "Date", 15),
            (nameof(FeedbackListItem.Type), "Type", 18),
            (nameof(FeedbackListItem.About), "About", 22),
            (nameof(FeedbackListItem.FiledBy), "Filed by", 22),
            (nameof(FeedbackListItem.Status), "Status", 23));
        UiKit.ShortDates(gridFeedback, nameof(FeedbackListItem.Date));
        UiKit.ShortDates(gridDenied, nameof(AttendanceListItem.CheckInDateTime));
        Resize += (_, _) => pnlLeft.Width = Math.Max(420, (ClientSize.Width - pnlSplit.Width) / 2);
    }

    public override string HelpText =>
        "The two queues that need an Admin. Override requests are denied check-ins that staff asked an Admin to let in: Approve lets " +
        "the athlete in, Reject keeps them out, and either way the entry stays Denied with your name and reason.\r\n" +
        "Open feedback lists the pending and under-review entries, as on Payments & Feedback → Feedback & Complaints: Under review " +
        "records what is being checked; Resolve and Dismiss close an entry with resolution notes.";

    public override string HelpNote => "Point at a request to read what staff wrote; double-click it to see the whole request before deciding.";

    public override void RefreshData()
    {
        var keepDenied = UiKit.SelectedRow<AttendanceListItem>(gridDenied)?.AttendanceId;
        var keepFeedback = UiKit.SelectedRow<FeedbackListItem>(gridFeedback)?.FeedbackId;
        LoadAsync(() => _services.Operations.Queue(), queue =>
        {
            gridDenied.DataSource = queue.DeniedCheckIns;
            Reselect(gridDenied, r => (r as AttendanceListItem)?.AttendanceId == keepDenied && keepDenied is not null);
            lblDeniedCount.Text = queue.DeniedCheckIns.Count == 0 ? "No override requests waiting." : $"{queue.DeniedCheckIns.Count} request(s) waiting for a decision";

            gridFeedback.DataSource = queue.OpenFeedback;
            Reselect(gridFeedback, r => (r as FeedbackListItem)?.FeedbackId == keepFeedback && keepFeedback is not null);
            var complaints = queue.OpenFeedback.Count(f => f.Type == FeedbackTypes.Complaint);
            lblFeedbackCount.Text = queue.OpenFeedback.Count == 0 ? "Nothing waiting."
                : $"{queue.OpenFeedback.Count} open entr{(queue.OpenFeedback.Count == 1 ? "y" : "ies")} · {complaints} complaint(s)";
            UpdateDenied();
            ShowFeedbackDetail();
        });
    }

    private static void Reselect(DataGridView grid, Func<object?, bool> match)
    {
        if (grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => match(r.DataBoundItem)) is { } row)
            grid.CurrentCell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible) ?? grid.CurrentCell;
    }

    // ---- Override requests ---------------------------------------------------------------

    private AttendanceListItem? Request => UiKit.SelectedRow<AttendanceListItem>(gridDenied);

    private void gridDenied_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateDenied);   // after the table's own change

    private void UpdateDenied() => btnApprove.Enabled = btnReject.Enabled = Request is { OverrideRequested: true };

    private void btnApprove_Click(object? sender, EventArgs e) => Decide(approve: true);

    private void btnReject_Click(object? sender, EventArgs e) => Decide(approve: false);

    /// <summary>The same decision as the review dialog: the reason is required and recorded with the Admin's name.</summary>
    private void Decide(bool approve)
    {
        if (Request is not { OverrideRequested: true } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, approve ? "Approve override" : "Reject override",
            $"{row.AthleteName} was denied on {row.CheckInDateTime} ({row.DenialReason}). {row.RequestedBy} asked: \"{row.RequestNote}\"\n" +
            (approve ? "Approve lets the athlete in." : "Reject keeps the athlete out.") + " The entry stays Denied. Reason * (recorded with your name).",
            approve ? "Approve" : "Reject", danger: !approve);
        if (reason is not null && UiKit.Check(FindForm(), _services.Attendance.ReviewOverride(row.AttendanceId, approve, reason), "Override request")) RefreshData();
    }

    private void gridDenied_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AttendanceListItem>(gridDenied, e.RowIndex) is { OverrideRequested: true } row && OverrideReviewForm.Open(FindForm()!, _services, row)) RefreshData();
    }

    // ---- Open feedback ------------------------------------------------------------------

    private FeedbackListItem? Entry => UiKit.SelectedRow<FeedbackListItem>(gridFeedback);

    private static bool IsPending(FeedbackListItem row) => row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending);

    private void gridFeedback_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowFeedbackDetail);   // after the table's own change

    private void ShowFeedbackDetail()
    {
        var row = Entry;
        txtFeedback.Text = row is null
            ? "Select an entry to read it."
            : $"{row.Type} about {row.About} — filed by {row.FiledBy} on {row.Date} (recorded by {row.RecordedBy})\r\n\r\n{row.Description}" +
              (row.ReviewSummary.Length > 0 ? $"\r\n\r\n{row.ReviewSummary}" : "");
        btnReview.Enabled = row is not null && IsPending(row);
        btnResolve.Enabled = btnDismiss.Enabled = row is { IsOpen: true };
    }

    private void btnReview_Click(object? sender, EventArgs e)
    {
        if (Entry is not { } row || !IsPending(row)) return;
        var notes = ReasonPromptForm.Ask(FindForm()!, "Start review", "What is being reviewed? * (who you will talk to, what you are checking). Kept with the entry.", "Under review");
        if (notes is not null && UiKit.Check(FindForm(), _services.Feedback.MarkUnderReview(row.FeedbackId, notes), "Feedback")) RefreshData();
    }

    private void btnResolve_Click(object? sender, EventArgs e) => Settle(dismiss: false);

    private void btnDismiss_Click(object? sender, EventArgs e) => Settle(dismiss: true);

    private void Settle(bool dismiss)
    {
        if (Entry is { IsOpen: true } row && ResolveFeedbackForm.Open(FindForm()!, _services, row, dismiss)) RefreshData();
    }
}
