using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → At-Risk &amp; Retention (Manager and up). Opening it checks the rules;
/// a flag closes by itself when the athlete comes back or renews. Staff log what they did, or
/// dismiss a flag with a reason.
/// </summary>
public partial class RetentionTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;

    internal RetentionTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Retention.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAction);
        UiKit.Secondary(btnEmail, btnProfile, btnDismiss);
        lblTitle.ForeColor = UiKit.Ink;
        txtDetails.BackColor = UiKit.Canvas;
    }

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
            grid.DataSource = data.Rows;
            if (grid.Columns[nameof(RetentionFlagItem.Reason)] is { } reason) reason.FillWeight = 220;
            if (grid.Columns[nameof(RetentionFlagItem.Athlete)] is { } athlete) athlete.FillWeight = 120;
            if (grid.Columns[nameof(RetentionFlagItem.DaysAbsent)] is { } days) days.FillWeight = 60;
            lblSubtitle.Height = 40;
            lblSubtitle.Text = data.Rules + "\r\nA flag closes by itself when the athlete checks in, renews or pays. Everything else is a person's decision.";
            lblCount.Text = $"Showing {data.Rows.Count} · {data.Counts.Open} with no action yet · {data.Counts.ActionTaken} being handled";
            ShowDetails();
        });
    }

    private RetentionFlagItem? Row => UiKit.SelectedRow<RetentionFlagItem>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => ShowDetails();

    private void ShowDetails()
    {
        var row = Row;
        txtDetails.Text = row is null ? "Select an athlete to read what was done." : $"{row.Athlete}\r\n{row.Details}";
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
        var notes = ReasonPromptForm.Ask(FindForm()!, "Log action", $"What did you do about {row.Athlete}? * (e.g. called the parent, agreed on a new schedule)", "Log action");
        if (notes is not null && UiKit.Check(FindForm(), _services.Retention.LogAction(row.FlagId, notes), "Log action")) RefreshData();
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
