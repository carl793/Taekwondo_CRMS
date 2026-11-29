using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Leads;

/// <summary>Email review queue (spec 2.7): drafted by the system, reviewed and sent by a person.</summary>
public partial class EmailsTab : DataTabBase
{
    private const string ReviewColumn = "colReview";
    private readonly AppServices _services;

    internal EmailsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        lblTitle.ForeColor = UiKit.Ink;
        UiKit.Secondary(btnSendAll);
        btnSendAll.Enabled = services.Session.CanWrite(NTA.DOMAIN.Licensing.Features.Emails);
        grid.CellFormatting += grid_CellFormatting;
    }

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(EmailStatuses.All, Labels.EmailStatus), "All statuses"),
            EmailStatuses.DraftPendingReview);   // default: what needs a human
        UiKit.Bind(cboTemplate, ListOption.WithAll(_services.Emails.TemplateOptions(), "All emails"), null);
    }

    public override void RefreshData()
    {
        var filter = new EmailFilter
        {
            Status = UiKit.SelectedCode(cboStatus),
            TemplateType = UiKit.SelectedCode(cboTemplate)
        };
        LoadAsync(() =>
        {
            // Pick up anything that became due since the last look.
            var run = _services.Trials.DraftDue();
            return (Rows: _services.Emails.List(filter), run.NoAddress);
        }, data =>
        {
            grid.DataSource = data.Rows;
            if (grid.Columns[nameof(EmailListItem.Note)] is { } note) note.FillWeight = 150;
            UiKit.ActionColumn(grid, ReviewColumn, "Action", 80);
            lblCount.Text = $"Showing {data.Rows.Count} email(s)" + (data.NoAddress > 0 ? $" · {data.NoAddress} more due, but no email address on file" : "");
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name != ReviewColumn || UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is not { } row) return;
        e.Value = row.Status == Labels.EmailStatus(EmailStatuses.DraftPendingReview) ? "Review" : "View";
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name == ReviewColumn && UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is { } row)
            Review(row);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is { } row && grid.Columns[e.ColumnIndex] is not DataGridViewLinkColumn)
            Review(row);
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) { }

    private async void btnSendAll_Click(object? sender, EventArgs e)
    {
        if (!UiKit.Confirm(FindForm(), "Send every approved email now? Emails whose reason no longer holds, or with no address, are left for you to check.", "Send all approved")) return;
        btnSendAll.Enabled = false;
        btnSendAll.Text = "Sending...";
        try
        {
            var result = await Task.Run(() => _services.EmailSender.SendAllApprovedAsync());
            UiKit.ShowInfo(FindForm(), result.Message, "Send all approved");
        }
        catch (Exception ex)
        {
            UiKit.ShowInfo(FindForm(), "Sending stopped: " + ex.GetBaseException().Message, "Send all approved");
        }
        finally
        {
            if (!IsDisposed)
            {
                btnSendAll.Enabled = true;
                btnSendAll.Text = "Send all approved";
                RefreshData();
            }
        }
    }

    private void Review(EmailListItem row)
    {
        if (EmailReviewForm.Open(FindForm()!, _services, row.EmailId)) RefreshData();
    }
}
