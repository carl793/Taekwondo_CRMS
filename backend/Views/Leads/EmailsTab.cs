using System.Drawing.Drawing2D;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Leads;

/// <summary>
/// Email review queue (spec 2.7): drafted by the system, reviewed and sent by a person.
/// Version 3: status pills, and the columns Recipient (with a Lead or Athlete tag) · Email · Status ·
/// Drafted · Note. Review opens on double-click or with the Review button.
/// </summary>
public partial class EmailsTab : DataTabBase
{
    private readonly AppServices _services;

    internal EmailsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        grid.CellPainting += PaintRecipient;   // before the skin's own cell painting
        GridSkin.Drawn(grid, "Recipient");   // the name and its tag keep their column's width
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnReview);
        UiKit.Secondary(btnSendAll);
        btnSendAll.Enabled = services.Session.CanWrite(NTA.DOMAIN.Licensing.Features.Emails);
        grid.CellFormatting += grid_CellFormatting;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            ("Recipient", "Recipient", 26), ("Email", "Email", 25), ("Status", "Status", 12), ("GeneratedDate", "Drafted", 20), ("Note", "Note", 22));
        UpdateButtons();
    }

    public override string HelpText =>
        "System-drafted emails: trial reminders, no-show follow-ups, membership and absence reminders, and the ones your club set up. " +
        "A person reviews, edits and sends every one; nothing is sent automatically.\r\n" +
        "Review (or a double-click) opens the email: approve and send it, or mark it as sent when you sent it by hand. " +
        "Send all approved sends every approved email at once; any whose reason no longer holds, or with no address, is left for you to check.";

    protected override void InitializeFilters()
    {
        var statuses = new List<(object? Value, string Text)> { (null, "All") };
        statuses.AddRange(EmailStatuses.All.Select(s => ((object?)s, Short(s))));
        Pills.Set(flpStatus, statuses, EmailStatuses.DraftPendingReview, _ =>   // default: what needs a person
        {
            if (!Loading) RefreshData();
        });
        UiKit.Bind(cboTemplate, ListOption.WithAll(_services.Emails.TemplateOptions(), "All emails"), null);
    }

    private static string Short(string status) => status == EmailStatuses.DraftPendingReview ? "To review" : Labels.EmailStatus(status);

    public override void RefreshData()
    {
        var filter = new EmailFilter
        {
            Status = Pills.Selected(flpStatus) as string,
            TemplateType = UiKit.SelectedCode(cboTemplate)
        };
        LoadAsync(() =>
        {
            // Pick up anything that became due since the last look.
            var run = _services.Trials.DraftDue();
            return (Rows: _services.Emails.List(filter), run.NoAddress);
        }, data =>
        {
            GridPager.Bind(grid, data.Rows);
            lblCount.Text = $"Showing {data.Rows.Count} email(s)" + (data.NoAddress > 0 ? $" · {data.NoAddress} more due, but no email address on file" : "");
            UpdateButtons();
        });
    }

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<EmailListItem>(grid);
        btnReview.Enabled = row is not null;
        btnReview.Text = row is null || row.StatusCode == EmailStatuses.DraftPendingReview ? "Review" : "View";
    }

    /// <summary>The draft status reads "To review" in the table too (the stored status is unchanged).</summary>
    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != "Status") return;
        if (UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is { StatusCode: EmailStatuses.DraftPendingReview })
        {
            e.Value = "To review";
            e.FormattingApplied = true;
        }
    }

    /// <summary>The recipient's name with a small Lead or Athlete tag after it.</summary>
    private void PaintRecipient(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (!Skin.On || e.Graphics is null || e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != "Recipient") return;
        if (UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is not { } row) return;
        var look = Look.Current;
        var s = Skin.Scale(grid);
        var g = e.Graphics;
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        if (!selected) e.PaintBackground(e.CellBounds, false);
        var tagFont = SkinFonts.Records(7.5f, bold: true);
        var tag = row.RecipientType;
        var tagWidth = TextRenderer.MeasureText(tag, tagFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + (int)(14 * s);
        var x = e.CellBounds.X + e.CellStyle!.Padding.Left + GridSkin.TextLeft;   // in line with the header
        var nameWidth = Math.Max(0, e.CellBounds.Width - tagWidth - (int)(18 * s));
        var font = SkinFonts.Records(9.25f, bold: selected);
        var measured = Math.Min(nameWidth, TextRenderer.MeasureText(row.Recipient, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + 2);
        TextRenderer.DrawText(g, row.Recipient, font, new Rectangle(x, e.CellBounds.Y, measured, e.CellBounds.Height), look.Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        var height = (int)(18 * s);
        var chip = new Rectangle(x + measured + (int)(8 * s), e.CellBounds.Y + (e.CellBounds.Height - height) / 2, tagWidth, height);
        if (chip.Right < e.CellBounds.Right)
        {
            var smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Painters.Fill(g, chip, height / 2f, look.ChipBg.A > 0 ? look.ChipBg : look.Floor);
            Depth.Inner(g, chip, height / 2f, look.InsetSm, s);
            g.SmoothingMode = smoothing;
            TextRenderer.DrawText(g, tag, tagFont, chip, look.Ink2,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
        e.Handled = true;
    }

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<EmailListItem>(grid, e.RowIndex) is { } row) Review(row);
    }

    private void btnReview_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<EmailListItem>(grid) is { } row) Review(row);
    }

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
