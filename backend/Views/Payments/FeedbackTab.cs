using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Payments;

/// <summary>
/// "Feedback & complaints" (mock + spec 4.3). Columns: Type · About · Status · Filed By · Date ·
/// Recorded By · Action. Admin sees "Resolve" (and "Under review" while Pending); everyone else
/// sees "Read-only" — the service enforces Admin regardless.
/// </summary>
public partial class FeedbackTab : DataTabBase
{
    private const string ResolveColumn = "colResolve";
    private const string ReviewColumn = "colReview";
    private readonly AppServices _services;

    internal FeedbackTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnLog);
        lblTitle.ForeColor = UiKit.Ink;
        grid.CellFormatting += grid_CellFormatting;
        lblAdminNote.Text = services.Session.IsAdmin
            ? "Resolving or dismissing requires resolution notes."
            : "Status is read-only for your role — only an Admin can review, resolve or dismiss.";
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboType, ListOption.WithAll(ListOption.FromCodes(FeedbackTypes.All, t => t), "All types"), null);
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(FeedbackStatuses.All, Labels.FeedbackStatus), "All statuses"), null);
    }

    public override void RefreshData()
    {
        var filter = new FeedbackFilter
        {
            Type = UiKit.SelectedCode(cboType),
            Status = UiKit.SelectedCode(cboStatus)
        };
        LoadAsync(() => _services.Feedback.List(filter), rows =>
        {
            grid.DataSource = rows;
            UiKit.ActionColumn(grid, ResolveColumn, "Action", 80);
            if (_services.Session.IsAdmin) UiKit.ActionColumn(grid, ReviewColumn, "", 100);
            lblCount.Text = $"Showing {rows.Count} entr{(rows.Count == 1 ? "y" : "ies")} · {rows.Count(r => r.IsOpen)} open";
            ShowDetails();
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (UiKit.RowAt<FeedbackListItem>(grid, e.RowIndex) is not { } row) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ResolveColumn)
        {
            var canResolve = _services.Session.IsAdmin && row.IsOpen;
            e.Value = canResolve ? "Resolve" : "Read-only";
            if (!canResolve && e.CellStyle is not null) e.CellStyle.ForeColor = UiKit.Muted;
        }
        else if (column == ReviewColumn)
        {
            e.Value = row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending) ? "Under review" : "";
        }
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<FeedbackListItem>(grid, e.RowIndex) is not { } row || !_services.Session.IsAdmin) return;
        var column = grid.Columns[e.ColumnIndex].Name;
        if (column == ResolveColumn && row.IsOpen)
        {
            if (ResolveFeedbackForm.Open(FindForm()!, _services, row)) RefreshData();
        }
        else if (column == ReviewColumn && row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending))
        {
            var notes = ReasonPromptForm.Ask(FindForm()!, "Start review", $"What is being reviewed? * (who you will talk to, what you are checking). Kept with the entry.", "Under review");
            if (notes is not null && UiKit.Check(FindForm(), _services.Feedback.MarkUnderReview(row.FeedbackId, notes), "Feedback")) RefreshData();
        }
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e) { }

    private void grid_SelectionChanged(object? sender, EventArgs e) => ShowDetails();

    /// <summary>The full description (and resolution) of the selected entry, under the table.</summary>
    private void ShowDetails()
    {
        var row = UiKit.SelectedRow<FeedbackListItem>(grid);
        txtDetails.Text = row is null
            ? "Select an entry to read its description."
            : $"{row.Type} about {row.About} — filed by {row.FiledBy} on {row.Date} (recorded by {row.RecordedBy})\r\n\r\n{row.Description}" +
              (row.ReviewSummary.Length > 0 ? $"\r\n\r\n{row.ReviewSummary}" : "") +
              (row.ResolutionSummary.Length > 0 ? $"\r\n\r\n{row.ResolutionSummary}" : "");
    }

    private void btnLog_Click(object sender, EventArgs e)
    {
        if (LogFeedbackForm.Open(FindForm()!, _services)) RefreshData();
    }
}
