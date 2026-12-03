using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Payments;

/// <summary>
/// "Feedback & complaints" (version 3 design; spec 4.3–4.5). Columns: Date · Type · About · Filed by ·
/// Status; the selected entry is shown in full under the table (with who recorded it). Under review,
/// Resolve and Dismiss act on the selected entry and are shown to Admins only; the service enforces
/// Admin regardless.
/// </summary>
public partial class FeedbackTab : DataTabBase
{
    private readonly AppServices _services;

    internal FeedbackTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnLog);
        UiKit.Secondary(btnReview, btnResolve, btnDismiss);
        btnReview.Visible = btnResolve.Visible = btnDismiss.Visible = services.Session.IsAdmin;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(FeedbackListItem.Date), "Date", 90),
            (nameof(FeedbackListItem.Type), "Type", 90),
            (nameof(FeedbackListItem.About), "About", 150),
            (nameof(FeedbackListItem.FiledBy), "Filed by", 150),
            (nameof(FeedbackListItem.Status), "Status", 100));
    }

    public override string HelpText =>
        "Every compliment, suggestion and complaint, kept apart from payments. The athlete (optional) is who filed it; " +
        "About is the staff member or manager it concerns (Admins are never in that list).\r\n" +
        "Only an Admin moves an entry to Under review, resolves it or dismisses it, always with notes. Other roles log entries " +
        "and follow their status.";

    public override string HelpNote => "Select an entry to read it in full under the table, with its review and resolution notes.";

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
        var keep = UiKit.SelectedRow<FeedbackListItem>(grid)?.FeedbackId;
        LoadAsync(() => _services.Feedback.List(filter), rows =>
        {
            grid.DataSource = rows;
            if (keep is { } id && grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => (r.DataBoundItem as FeedbackListItem)?.FeedbackId == id) is { } again)
                grid.CurrentCell = again.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible) ?? grid.CurrentCell;
            lblCount.Text = $"Showing {rows.Count} entr{(rows.Count == 1 ? "y" : "ies")} · {rows.Count(r => r.IsOpen)} open";
            ShowDetails();
        });
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);   // after the table's own change

    private FeedbackListItem? Row => UiKit.SelectedRow<FeedbackListItem>(grid);

    private bool IsPending(FeedbackListItem row) => row.Status == Labels.FeedbackStatus(FeedbackStatuses.Pending);

    /// <summary>The full description (and review and resolution) of the selected entry, under the table; the buttons follow it.</summary>
    private void ShowDetails()
    {
        var row = Row;
        txtDetails.Text = row is null
            ? "Select an entry to read its description."
            : $"{row.Type} about {row.About} — filed by {row.FiledBy} on {row.Date} (recorded by {row.RecordedBy})\r\n\r\n{row.Description}" +
              (row.ReviewSummary.Length > 0 ? $"\r\n\r\n{row.ReviewSummary}" : "") +
              (row.ResolutionSummary.Length > 0 ? $"\r\n\r\n{row.ResolutionSummary}" : "");
        btnReview.Enabled = row is not null && IsPending(row);
        btnResolve.Enabled = btnDismiss.Enabled = row is { IsOpen: true };
    }

    private void btnReview_Click(object? sender, EventArgs e)
    {
        if (!_services.Session.IsAdmin || Row is not { } row || !IsPending(row)) return;
        var notes = ReasonPromptForm.Ask(FindForm()!, "Start review", $"What is being reviewed? * (who you will talk to, what you are checking). Kept with the entry.", "Under review");
        if (notes is not null && UiKit.Check(FindForm(), _services.Feedback.MarkUnderReview(row.FeedbackId, notes), "Feedback")) RefreshData();
    }

    private void btnResolve_Click(object? sender, EventArgs e) => Settle(dismiss: false);

    private void btnDismiss_Click(object? sender, EventArgs e) => Settle(dismiss: true);

    /// <summary>Resolve or Dismiss: the same dialog (required notes), opened on the chosen outcome.</summary>
    private void Settle(bool dismiss)
    {
        if (!_services.Session.IsAdmin || Row is not { IsOpen: true } row) return;
        if (ResolveFeedbackForm.Open(FindForm()!, _services, row, dismiss)) RefreshData();
    }

    private void btnLog_Click(object? sender, EventArgs e)
    {
        if (LogFeedbackForm.Open(FindForm()!, _services)) RefreshData();
    }
}
