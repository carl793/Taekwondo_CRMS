using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Operations (Admin): the two queues that need an Admin, side by side —
/// override requests (denied check-ins staff asked to let in; Approve or Reject) and open feedback.
/// </summary>
public partial class OperationsTab : DataTabBase
{
    private const string ReviewColumn = "colReview";
    private const string ResolveColumn = "colResolve";
    private const string UnderReviewColumn = "colUnderReview";
    private readonly AppServices _services;

    internal OperationsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(gridDenied);
        UiKit.StyleGrid(gridFeedback);
        lblDeniedTitle.ForeColor = lblFeedbackTitle.ForeColor = UiKit.Ink;
        gridDenied.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && gridDenied.Columns[e.ColumnIndex].Name == ReviewColumn) e.Value = "Review";
        };
        gridFeedback.CellFormatting += gridFeedback_CellFormatting;
        Resize += (_, _) => pnlLeft.Width = Math.Max(420, (ClientSize.Width - pnlSplit.Width) / 2);
    }

    public override void RefreshData() =>
        LoadAsync(() => _services.Operations.Queue(), queue =>
        {
            gridDenied.DataSource = queue.DeniedCheckIns;
            HideColumns(gridDenied, nameof(AttendanceListItem.Status), nameof(AttendanceListItem.RecordedBy));
            if (gridDenied.Columns[nameof(AttendanceListItem.Override)] is { } req) { req.HeaderText = "Request"; req.FillWeight = 170; }
            UiKit.ActionColumn(gridDenied, ReviewColumn, "Action", 70);
            lblDeniedCount.Text = queue.DeniedCheckIns.Count == 0 ? "No override requests waiting." : $"{queue.DeniedCheckIns.Count} request(s) waiting for a decision";

            gridFeedback.DataSource = queue.OpenFeedback;
            HideColumns(gridFeedback, nameof(FeedbackListItem.FiledBy), nameof(FeedbackListItem.RecordedBy));
            UiKit.ActionColumn(gridFeedback, UnderReviewColumn, "", 96);
            UiKit.ActionColumn(gridFeedback, ResolveColumn, "Action", 70);
            var complaints = queue.OpenFeedback.Count(f => f.Type == FeedbackTypes.Complaint);
            lblFeedbackCount.Text = queue.OpenFeedback.Count == 0 ? "Nothing waiting."
                : $"{queue.OpenFeedback.Count} open entr{(queue.OpenFeedback.Count == 1 ? "y" : "ies")} · {complaints} complaint(s)";
            ShowFeedbackDetail();
        });

    private static void HideColumns(DataGridView grid, params string[] columns)
    {
        foreach (var name in columns)
            if (grid.Columns[name] is { } col) col.Visible = false;
    }

    // ---- Override requests ---------------------------------------------------------------

    private void gridDenied_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (gridDenied.Columns[e.ColumnIndex].Name != ReviewColumn || UiKit.RowAt<AttendanceListItem>(gridDenied, e.RowIndex) is not { } row) return;
        if (OverrideReviewForm.Open(FindForm()!, _services, row)) RefreshData();
    }

    // ---- Open feedback ------------------------------------------------------------------

    private void gridFeedback_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || UiKit.RowAt<FeedbackListItem>(gridFeedback, e.RowIndex) is not { } row) return;
        var column = gridFeedback.Columns[e.ColumnIndex].Name;
        if (column == ResolveColumn) e.Value = "Resolve";
        else if (column == UnderReviewColumn) e.Value = row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending) ? "Under review" : "";
    }

    private void gridFeedback_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<FeedbackListItem>(gridFeedback, e.RowIndex) is not { } row) return;
        var column = gridFeedback.Columns[e.ColumnIndex].Name;
        if (column == ResolveColumn)
        {
            if (ResolveFeedbackForm.Open(FindForm()!, _services, row)) RefreshData();
        }
        else if (column == UnderReviewColumn && row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending))
        {
            var notes = ReasonPromptForm.Ask(FindForm()!, "Start review", "What is being reviewed? * (who you will talk to, what you are checking). Kept with the entry.", "Under review");
            if (notes is not null && UiKit.Check(FindForm(), _services.Feedback.MarkUnderReview(row.FeedbackId, notes), "Feedback")) RefreshData();
        }
    }

    private void gridFeedback_CurrentCellChanged(object? sender, EventArgs e) => ShowFeedbackDetail();

    private void ShowFeedbackDetail()
    {
        var row = UiKit.SelectedRow<FeedbackListItem>(gridFeedback);
        txtFeedback.Text = row is null
            ? "Select an entry to read it."
            : $"{row.Type} about {row.About} — filed by {row.FiledBy} on {row.Date} (recorded by {row.RecordedBy})\r\n\r\n{row.Description}" +
              (row.ReviewSummary.Length > 0 ? $"\r\n\r\n{row.ReviewSummary}" : "");
    }
}
