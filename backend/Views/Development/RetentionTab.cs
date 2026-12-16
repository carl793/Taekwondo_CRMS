using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → At-Risk &amp; Retention (Manager and up). Opening it checks the rules;
/// a flag closes by itself when the athlete comes back or renews. Staff log what they did, or
/// dismiss a flag with a reason. Version 3 columns: Athlete · Reason · Days away · Flagged · Status ·
/// Email · Last action; membership and last check-in are in the detail panel under the table.
/// </summary>
public partial class RetentionTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private string _rules = "";

    internal RetentionTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Retention.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAction);
        UiKit.Secondary(btnEmail, btnProfile, btnDismiss);
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        else txtDetails.BackColor = UiKit.Canvas;
        GridSkin.Chips(grid, nameof(RetentionFlagItem.Status), nameof(RetentionFlagItem.Email));
        GridSkin.ChipAttention(grid, (rowIndex, column) => column == nameof(RetentionFlagItem.Status)
            && UiKit.RowAt<RetentionFlagItem>(grid, rowIndex)?.Status == RetentionFlagStatuses.Open);
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(RetentionFlagItem.Athlete), "Athlete", 18),
            (nameof(RetentionFlagItem.Reason), "Reason", 30),
            (nameof(RetentionFlagItem.DaysAbsent), "Days away", 9),
            (nameof(RetentionFlagItem.Flagged), "Flagged", 14),
            (nameof(RetentionFlagItem.Status), "Status", 14),
            (nameof(RetentionFlagItem.Email), "Email", 11),
            (nameof(RetentionFlagItem.LastAction), "Last action", 17));
        UiKit.ShortDates(grid, nameof(RetentionFlagItem.Reason), nameof(RetentionFlagItem.Flagged), nameof(RetentionFlagItem.LastAction));
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.Value is not string text) return;
            var column = grid.Columns[e.ColumnIndex].DataPropertyName;
            // The same words as the filter ("No action yet") and the Emails tab ("To review").
            if (column == nameof(RetentionFlagItem.Status) && text == RetentionFlagStatuses.Open) { e.Value = "No action yet"; e.FormattingApplied = true; }
            else if (column == nameof(RetentionFlagItem.Email) && text == Labels.EmailStatus(EmailStatuses.DraftPendingReview)) { e.Value = "To review"; e.FormattingApplied = true; }
        };
    }

    public override string HelpText =>
        "Opening this page checks the club's at-risk rules: an athlete who stays away, or whose membership lapses, is flagged. A flag " +
        "closes by itself when the athlete checks in, renews or pays; everything else is a person's decision.\r\n" +
        "Log action records what kind of action was taken (a call, a message, a visit, an offer) and notes; the flag stays watched until the athlete is back. Dismiss closes " +
        "a flag with a reason (e.g. moved away), and it is not raised again for the same absence or lapse. Review email opens the reminder " +
        "drafted for the athlete.";

    /// <summary>The club's rules as they are set now (Business Management → Catalog → At-risk rules).</summary>
    public override string? HelpNote => _rules.Length > 0 ? _rules : null;

    protected override void InitializeFilters()
    {
        UiKit.Bind(cboStatus,
        [
            new ListOption(RetentionViews.Live, "Open and being handled"), new ListOption(RetentionFlagStatuses.Open, "No action yet"), new ListOption(RetentionFlagStatuses.ActionTaken, "Action taken"),
            new ListOption(RetentionFlagStatuses.Resolved, "Resolved"), new ListOption(RetentionFlagStatuses.Dismissed, "Dismissed"), new ListOption(RetentionViews.All, "All flags")
        ], RetentionViews.Live);
        UiKit.Bind(cboReason, ListOption.WithAll(RiskRuleTypes.AtRisk.Select(r => new ListOption(r, Labels.AtRiskRule(r))), "All reasons"));
    }

    public override void RefreshData()
    {
        var filter = new RetentionFilter { Status = UiKit.SelectedCode(cboStatus) ?? RetentionViews.Live, Reason = UiKit.SelectedCode(cboReason), Search = txtSearch.Text };
        LoadAsync(() =>
        {
            _services.Retention.Refresh();   // opens and closes flags by the club's rules
            return (Rows: _services.Retention.List(filter), Counts: _services.Retention.Counts(), Rules: _services.Retention.RulesText());
        }, data =>
        {
            GridPager.Bind(grid, data.Rows);
            if (_rules != data.Rules)
            {
                _rules = data.Rules;
                OnHelpChanged();
            }
            lblCount.Text = $"Showing {data.Rows.Count} · {data.Counts.Open} with no action yet · {data.Counts.ActionTaken} being handled";
            ShowDetails();
        });
    }

    private RetentionFlagItem? Row => UiKit.SelectedRow<RetentionFlagItem>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);   // after the table's own change

    /// <summary>The selected flag in full: last check-in and membership, then the reason and what was done.</summary>
    private void ShowDetails()
    {
        var row = Row;
        txtDetails.Text = row is null
            ? "Select an athlete to read what was done."
            : $"{row.Athlete} · last check-in: {row.LastCheckIn} · membership: {row.Membership}\r\n\r\n{row.Details}";
        btnAction.Enabled = btnDismiss.Enabled = _canWrite && row is { IsLive: true };
        btnProfile.Enabled = row is not null && _services.Session.CanRead(Features.AthleteRecords);
        btnEmail.Enabled = row?.EmailId is not null && _services.Session.CanRead(Features.Emails);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<RetentionFlagItem>(grid, e.RowIndex) is { IsLive: true } && _canWrite) btnAction_Click(sender, e);
    }

    private void btnAction_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        // Typed (Lab 2 revision): the club can later see which kind of action brings athletes back (Retention Insights).
        var answer = ChoiceReasonForm.Ask(FindForm()!, "Log action", $"What did you do about {row.Athlete}?", "Action *",
            NTA.APPLICATION.Services.RetentionService.ActionTypes(), RetentionActionTypes.Call,
            reasonLabel: "Notes * (e.g. called the parent, agreed on a new schedule)", reasonLength: 1000);
        if (answer is not null && UiKit.Check(FindForm(), _services.Retention.LogAction(row.FlagId, (string)answer.Value, answer.Reason), "Log action")) RefreshData();
    }

    private void btnDismiss_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Dismiss flag", $"Dismiss {row.Athlete}'s flag? Reason * (e.g. moved away). It isn't raised again for this same absence or lapse.", "Dismiss");
        if (reason is not null && UiKit.Check(FindForm(), _services.Retention.Dismiss(row.FlagId, reason), "Dismiss flag")) RefreshData();
    }

    private void btnProfile_Click(object? sender, EventArgs e)
    {
        if (Row is { } row && AthleteProfileForm.Open(FindForm()!, _services, row.AthleteId)) RefreshData();
    }

    private void btnEmail_Click(object? sender, EventArgs e)
    {
        if (Row?.EmailId is { } emailId && EmailReviewForm.Open(FindForm()!, _services, emailId)) RefreshData();
    }
}
