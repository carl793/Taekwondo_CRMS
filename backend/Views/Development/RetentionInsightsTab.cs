using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Retention Insights (Lab 2 revision, 2026-12-03; Standard, Manager and up).
/// One loop, one pill per step:
///   Measure  — Evidence: each at-risk rule and retention email against the club's own leavers and stayers.
///   Decide   — Opportunities: situations in the data worth a response, with the numbers behind them.
///   Act      — Campaigns: a response to one opportunity, emails drafted for review, results measured.
///   Learn    — What works: which kind of action brought flagged athletes back.
/// </summary>
public partial class RetentionInsightsTab : DataTabBase
{
    private const string Evidence = "evidence", Opportunities = "opportunities", Campaigns = "campaigns", Works = "works";

    private readonly AppServices _services;
    private readonly bool _canWrite;
    private string _view = Evidence;
    private string _summary = "";

    internal RetentionInsightsTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Campaigns.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnMain);
        UiKit.Secondary(btnSecond, btnThird, btnNew);
        lblSummary.ForeColor = UiKit.Muted;
        if (!Skin.On) txtDetails.BackColor = UiKit.Canvas;
        GridSkin.Chips(grid, nameof(EvidenceRow.Verdict), nameof(CampaignItem.Status));
        GridSkin.ChipAttention(grid, (rowIndex, column) =>
            (column == nameof(EvidenceRow.Verdict) && UiKit.RowAt<EvidenceRow>(grid, rowIndex)?.CanApply == true)
            || (column == nameof(CampaignItem.Status) && UiKit.RowAt<CampaignItem>(grid, rowIndex)?.StatusCode == CampaignStatuses.Active));
        grid.DataBindingComplete += (_, _) => Arrange();
        Pills.Set(flpView,
            [(Evidence, "1 Measure: Evidence"), (Opportunities, "2 Decide: Opportunities"), (Campaigns, "3 Act: Campaigns"), (Works, "4 Learn: What works")],
            Evidence, view =>
            {
                _view = (string)view!;
                RefreshData();
            });
    }

    public override string HelpText =>
        "How the club's retention work is backed by its own records, in four steps.\r\n" +
        "1 Measure: every at-risk rule and retention email is replayed against the past 12 months. A LEAVER is a membership period that " +
        "ended with no new period within 7 days; a STAYER renewed. The suggested setting is the one that flagged the most leavers and the " +
        "fewest stayers. An Admin at the Main branch can apply it (it is recorded in the audit log with the evidence).\r\n" +
        "2 Decide: situations in the data worth a response (renewals due, a plan renewing less, a weak lead source, lapsed members, a slow month, " +
        "several flags for the same reason), each with its numbers.\r\n" +
        "3 Act: a campaign answers one opportunity. Starting it fixes the group's earlier rate (the baseline), can hold back a random 20% to compare " +
        "with, and drafts one email per person for review in Leads → Emails. Nothing is sent automatically.\r\n" +
        "4 Learn: campaign results against the baseline, and which kind of logged action brought flagged athletes back.";

    public override string? HelpNote => _summary.Length > 0 ? _summary : null;

    public override void RefreshData()
    {
        var view = _view;
        LoadAsync<object>(() => view switch
        {
            Evidence => _services.Insights.Evidence(),
            Opportunities => _services.Insights.Opportunities(),
            Campaigns => LoadCampaigns(),
            _ => _services.Insights.ActionEffectiveness()
        }, data =>
        {
            if (view != _view) return;
            switch (data)
            {
                case EvidenceSummary s:
                    GridPager.Bind(grid, s.Rows);
                    lblSummary.Text = s.Text;
                    lblCount.Text = $"{s.Rows.Count} rules and emails · {s.Rows.Count(r => r.CanApply)} with a suggestion you can apply";
                    break;
                case List<OpportunityItem> o:
                    GridPager.Bind(grid, o);
                    lblSummary.Text = o.Count == 0
                        ? "Nothing in the data calls for a campaign right now."
                        : "Found in the club's records today. Select one to read the numbers, then Create campaign to respond and measure the result.";
                    lblCount.Text = $"{o.Count} opportunit{(o.Count == 1 ? "y" : "ies")}";
                    break;
                case List<CampaignItem> c:
                    GridPager.Bind(grid, c);
                    lblSummary.Text = "Each campaign is compared with its group's own rate before it started (and with the held-back group, if one was kept).";
                    lblCount.Text = $"{c.Count} campaign{(c.Count == 1 ? "" : "s")} · {c.Count(x => x.StatusCode == CampaignStatuses.Active)} running";
                    break;
                case List<ActionEffectRow> w:
                    GridPager.Bind(grid, w);
                    lblSummary.Text = "Flags that have closed, by what staff logged on them. \"Came back\" can be one last visit; \"Kept\" counts athletes still members 30 days after their flag closed.";
                    lblCount.Text = $"{w.Sum(x => x.Flags)} closed flags";
                    break;
            }
            var summary = data is EvidenceSummary es ? es.Text : _summary;
            if (summary != _summary)
            {
                _summary = summary;
                OnHelpChanged();
            }
            ShowDetails();
        });
    }

    private List<CampaignItem> LoadCampaigns()
    {
        _services.Campaigns.Refresh();   // ends campaigns whose measuring window is over
        return _services.Campaigns.List();
    }

    private void Arrange()
    {
        switch (_view)
        {
            case Evidence:
                UiKit.Columns(grid,
                    (nameof(EvidenceRow.Rule), "Rule or email", 20), (nameof(EvidenceRow.Current), "Now", 9), (nameof(EvidenceRow.Suggestion), "Suggested", 14),
                    (nameof(EvidenceRow.Finding), "What the data shows", 35), (nameof(EvidenceRow.Sample), "Based on", 11), (nameof(EvidenceRow.Verdict), "Verdict", 11));
                break;
            case Opportunities:
                UiKit.Columns(grid,
                    (nameof(OpportunityItem.Title), "Opportunity", 22), (nameof(OpportunityItem.Finding), "What the data shows", 44),
                    (nameof(OpportunityItem.Size), "Who", 15), (nameof(OpportunityItem.Suggestion), "Suggested response", 19));
                break;
            case Campaigns:
                UiKit.Columns(grid,
                    (nameof(CampaignItem.Name), "Name", 20), (nameof(CampaignItem.Goal), "Goal", 15), (nameof(CampaignItem.Status), "Status", 10),
                    (nameof(CampaignItem.Dates), "Runs", 16), (nameof(CampaignItem.Targets), "Who", 13), (nameof(CampaignItem.Result), "Result", 15),
                    (nameof(CampaignItem.Baseline), "Before", 11));
                break;
            default:
                UiKit.Columns(grid,
                    (nameof(ActionEffectRow.Action), "What staff did", 30), (nameof(ActionEffectRow.Flags), "Closed flags", 15),
                    (nameof(ActionEffectRow.Recovered), "Came back", 15), (nameof(ActionEffectRow.Kept), "Still a member 30 days later", 25), (nameof(ActionEffectRow.Rate), "Kept", 15));
                break;
        }
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(ShowDetails);

    /// <summary>The selected row in full, and the buttons that fit it.</summary>
    private void ShowDetails()
    {
        btnMain.Visible = _view != Works;
        btnSecond.Visible = btnThird.Visible = false;
        btnNew.Visible = _view == Campaigns && _canWrite;   // QA round: plan one from scratch, not only from an opportunity
        switch (_view)
        {
            case Evidence:
                var rule = UiKit.SelectedRow<EvidenceRow>(grid);
                btnMain.Text = "Apply suggestion";
                btnMain.Enabled = rule is { CanApply: true };
                txtDetails.Text = rule is null ? "Select a rule to see how its suggestion was worked out."
                    : $"{rule.Rule}: now {rule.Current}, suggested {rule.Suggestion}.\r\n\r\n{rule.Details}" +
                      (rule.Suggested is not null && !rule.CanApply && rule.Verdict != "Keep"
                          ? "\r\n\r\nOnly an Admin at the Main branch can apply it (the rules are the same for the whole club)." : "");
                break;
            case Opportunities:
                var o = UiKit.SelectedRow<OpportunityItem>(grid);
                btnMain.Text = "Create campaign";
                btnMain.Enabled = _canWrite && o is not null;
                txtDetails.Text = o?.Details ?? "Select an opportunity to read the numbers behind it.";
                break;
            case Campaigns:
                var c = UiKit.SelectedRow<CampaignItem>(grid);
                var detail = c is null ? null : _services.Campaigns.Detail(c.CampaignId).Value;
                btnMain.Text = detail?.CanEnd == true ? "End and keep results" : "Start campaign";
                btnMain.Enabled = detail is { CanStart: true } or { CanEnd: true };
                btnSecond.Visible = btnThird.Visible = true;
                btnSecond.Text = "Open emails";
                btnSecond.Enabled = detail is { StatusCode: CampaignStatuses.Active } && _services.Session.CanRead(NTA.DOMAIN.Licensing.Features.Emails);
                btnThird.Text = "Cancel campaign";
                btnThird.Enabled = detail?.CanCancel == true;
                txtDetails.Text = detail is null
                    ? "Plan a campaign with New campaign, from an opportunity (step 2), or from a finding on the Reports page. Select one to see its basis and result."
                    : Describe(detail);
                break;
            default:
                txtDetails.Text = "Each closed flag counts once under every kind of action logged on it. A flag closes by itself when the athlete checks in, " +
                                  "renews or pays (came back), or when they cancel (not counted here). Kept = still a member 30 days after the flag closed " +
                                  "(or today, if that is sooner): one visit before leaving is not a success. Compare each action with \"No action logged\". " +
                                  "The more actions are logged with their kind, the clearer this gets.";
                break;
        }
    }

    private static string Describe(CampaignDetail d)
    {
        var people = string.Join("\r\n", d.Targets.Take(40).Select(t => $"  {t.Name} · {t.Group}" +
            (t.Email.Length > 0 ? $" · email: {t.Email}" : "") + (t.Outcome.Length > 0 ? $" · {t.Outcome}" : "") + (t.On.Length > 0 ? $" ({t.On})" : "")));
        if (d.Targets.Count > 40) people += $"\r\n  …and {d.Targets.Count - 40} more";
        return $"{d.Name} · {d.Goal} · {d.Status} · {AppClock.FormatDate(d.StartDate)} – {AppClock.FormatDate(d.EndDate)}, measured for {d.MeasureDays} days\r\n" +
               $"Who: {d.Audience}\r\nOffer: {d.Promo}\r\n\r\n" +
               $"Result: {d.Result.Text}\r\nBaseline: {d.Baseline}\r\n\r\nBased on: {d.Basis}\r\n\r\n{d.History}\r\n\r\nEmail: {d.Subject}\r\n\r\nPeople ({d.Targets.Count}):\r\n{people}";
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && btnMain.Visible && btnMain.Enabled && _view == Opportunities) btnMain_Click(sender, e);
    }

    private void btnMain_Click(object? sender, EventArgs e)
    {
        var owner = FindForm();
        switch (_view)
        {
            case Evidence when UiKit.SelectedRow<EvidenceRow>(grid) is { CanApply: true } rule:
                if (!UiKit.Confirm(owner, $"Set \"{rule.Rule}\" from {rule.Current} to {rule.Suggestion}?\r\n\r\nWhy: {rule.Finding}\r\n\r\n" +
                                          "This changes the rule for the whole club and is recorded in the audit log with this evidence.", "Apply suggestion")) return;
                if (UiKit.Check(owner, _services.Insights.ApplySuggestion(rule.RuleType), "Apply suggestion")) RefreshData();
                break;
            case Opportunities when UiKit.SelectedRow<OpportunityItem>(grid) is { } o:
                if (CampaignWizardForm.FromOpportunity(owner!, _services, o) is null) return;
                Created(owner);
                break;
            case Campaigns when UiKit.SelectedRow<CampaignItem>(grid) is { } c:
                if (c.StatusCode == CampaignStatuses.Draft)
                {
                    if (!UiKit.Confirm(owner, $"Start \"{c.Name}\"?\r\n\r\nThe group's rate before today is fixed as the baseline, a random 20% is held back if you chose that, " +
                                              "and one email draft per person goes to Leads → Emails for review. Nothing is sent automatically.", "Start campaign")) return;
                    var started = _services.Campaigns.Start(c.CampaignId);
                    if (UiKit.Check(owner, started, "Start campaign"))
                    {
                        UiKit.ShowInfo(owner, started.Value!, "Campaign started");
                        RefreshData();
                    }
                }
                else if (c.StatusCode == CampaignStatuses.Active)
                {
                    if (!UiKit.Confirm(owner, $"End \"{c.Name}\" now? Each person's outcome is kept as it is today. (A campaign also ends by itself when its measuring window is over.)", "End campaign")) return;
                    if (UiKit.Check(owner, _services.Campaigns.End(c.CampaignId), "End campaign")) RefreshData();
                }
                break;
        }
    }

    /// <summary>Campaigns → New campaign: planned from scratch (who, offer, message), saved as a draft.</summary>
    private void btnNew_Click(object? sender, EventArgs e)
    {
        var owner = FindForm();
        if (CampaignWizardForm.New(owner!, _services) is not null) Created(owner);
    }

    private void Created(Form? owner)
    {
        UiKit.ShowInfo(owner, "The campaign is saved as a draft. Select it and click Start campaign when you are ready: that finds its group again, " +
                              "fixes the baseline and drafts the emails for review.", "Campaign created");
        if (_view == Campaigns) RefreshData();
        else Pills.Select(flpView, Campaigns, raise: true);
    }

    /// <summary>Campaigns: the Emails tab, where the drafts are reviewed and sent.</summary>
    private void btnSecond_Click(object? sender, EventArgs e) =>
        UiKit.ShowInfo(FindForm(), "The campaign's emails are in Leads & Inquiries → Emails, under \"Draft - Pending Review\" (email type: Campaign). Review and send them there.", "Campaign emails");

    private void btnThird_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<CampaignItem>(grid) is not { } c) return;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Cancel campaign", $"Cancel \"{c.Name}\"? Reason * (its unsent drafts are discarded)", "Cancel campaign");
        if (reason is not null && UiKit.Check(FindForm(), _services.Campaigns.Cancel(c.CampaignId, reason), "Cancel campaign")) RefreshData();
    }
}
