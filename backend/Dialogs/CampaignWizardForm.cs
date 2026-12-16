using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Retention Insights → plan a campaign (QA round, 2026-12-16; it replaces the Lab 2 revision's one-page form).
/// Five steps, one question each, like a mailing tool's campaign builder:
///   1 Basics  — why (the evidence), the goal (what counts as success), the dates, the comparison group;
///   2 Who     — every active member, members who match plain rules, leads, or athletes chosen one by one,
///               with a live count and "See who"; a rule is found again on the day the campaign starts;
///   3 Offer   — an optional offer (campaign-only offers can be used by these people only), or a new one;
///   4 Message — the email, with fields filled in per person;
///   5 Review  — everything in words; Save creates a DRAFT. Nothing is sent: starting it drafts emails for review.
/// It opens from an opportunity (its group is fixed), from a report finding (goal and group suggested by the
/// finding), or empty ("New campaign"). CampaignService validates everything again when it saves.
/// </summary>
public partial class CampaignWizardForm : Form
{
    private enum Source { New, Opportunity, Finding }

    private static readonly (string Title, string Hint)[] Steps =
    [
        ("1 Basics", "Why this campaign, what counts as success, and when it runs."),
        ("2 Who", "Who receives it. The count shows who matches today; a group of rules is found again on the day the campaign starts."),
        ("3 Offer", "An optional offer for these people, and who may use it."),
        ("4 Message", "The email each person gets. Every email becomes a draft for review in Leads → Emails: nothing is sent automatically."),
        ("5 Review", "Check the campaign, then save it as a draft. You start it later from the Campaigns list.")
    ];

    private readonly AppServices _services;
    private readonly Source _source;
    private readonly OpportunityItem? _opportunity;
    private readonly ReportFinding? _finding;
    private readonly CampaignPlannerChoices _choices;
    private readonly HashSet<Guid> _chosen = new();
    private readonly System.Windows.Forms.Timer _countTimer = new() { Interval = 350 };
    private List<CampaignOffer> _offers = new();
    private DateOnly? _offersFor;
    private AudiencePreview? _preview;
    private int _step, _furthest, _countVersion;
    private bool _filling, _whoTouched;
    private string _goal;
    private Guid _savedId;

    private CampaignWizardForm(AppServices services, Source source, CampaignPlannerChoices choices,
        OpportunityItem? opportunity = null, ReportFinding? finding = null, string? findingBasis = null)
    {
        _services = services;
        _source = source;
        _choices = choices;
        _opportunity = opportunity;
        _finding = finding;
        _goal = opportunity?.Goal ?? finding?.Goal ?? CampaignGoals.Renewal;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnNext);
        UiKit.Secondary(btnBack, btnCancel, btnChoose, btnSeeWho, btnNewOffer, btnSuggested);
        lblError.ForeColor = UiKit.Danger;
        lblStepHint.ForeColor = lblGoalHint.ForeColor = lblBasicsHint.ForeColor = lblWhoText.ForeColor = lblOfferHint.ForeColor = lblFields.ForeColor = UiKit.Muted;
        if (!Skin.On) txtReview.BackColor = UiKit.Canvas;
        _countTimer.Tick += (_, _) => { _countTimer.Stop(); Count(); };
        Disposed += (_, _) => _countTimer.Dispose();

        _filling = true;
        UiKit.Bind(cboGoal, ListOption.FromCodes(CampaignGoals.All, Labels.CampaignGoal), _goal);
        UiKit.Bind(cboMembership,
        [
            new ListOption(AudienceMemberships.Active, "Active now"),
            new ListOption(AudienceMemberships.Ending, "Ending within the next"),
            new ListOption(AudienceMemberships.Ended, "Ended within the last"),
            new ListOption(AudienceMemberships.Any, "Active or ended")
        ]);
        UiKit.Bind(cboPlan, choices.Plans);
        UiKit.Bind(cboBelt, choices.Belts);
        UiKit.Bind(cboAge, choices.AgeGroups);
        UiKit.Bind(cboLeadStatus, choices.LeadStatuses);
        UiKit.Bind(cboLeadSource, choices.LeadSources);
        var today = AppClock.Today;
        UiKit.SetDate(dtpStart, today);
        UiKit.SetDate(dtpEnd, today.AddDays(14));
        chkHoldOut.Checked = true;
        btnNewOffer.Visible = choices.CanAddOffers;
        lblBasicsHint.Text = "Saving creates a draft: nothing is sent. Starting the campaign later fixes the group's earlier rate as the baseline " +
                             "(what would likely happen anyway) and drafts one email per person for review in Leads → Emails. " +
                             "Holding back a random fifth shows what the campaign itself changed.";
        lblFields.Text = "Filled in for each person: {FirstName} · {ClubName} · {OfferName} · {OfferValue} (\"20% off\") · {OfferEnds} (the last day to use it) · " +
                         "{PromoLine} (the offer in one sentence, or nothing when there is no offer).";

        switch (source)
        {
            case Source.Opportunity:
                txtName.Text = opportunity!.SuggestedName;
                txtBasis.Text = opportunity.Basis;
                txtSubject.Text = opportunity.SuggestedSubject;
                txtBody.Text = opportunity.SuggestedBody;
                cboGoal.Enabled = false;
                txtBasis.ReadOnly = true;
                foreach (Control c in pnlWho.Controls) c.Visible = c == lblFixed || c == pnlCount;
                lblFixed.Text = $"This campaign answers the opportunity \"{opportunity.Title}\". Its people were found when it was spotted ({opportunity.Size}) " +
                                "and stay as they are.";
                break;
            case Source.Finding:
                txtName.Text = finding!.SuggestedName ?? "";
                txtBasis.Text = findingBasis ?? $"{finding.Title}. {finding.Evidence}";
                cboGoal.Enabled = false;
                txtBasis.ReadOnly = true;
                ShowRule(finding.Audience ?? CampaignService.AudienceFor(_goal));
                (txtSubject.Text, txtBody.Text) = CampaignService.DefaultText(_goal);
                break;
            default:
                ShowRule(CampaignService.AudienceFor(_goal));
                (txtSubject.Text, txtBody.Text) = CampaignService.DefaultText(_goal);
                break;
        }
        if (txtBasis.ReadOnly && !Skin.On) txtBasis.BackColor = UiKit.Canvas;
        _filling = false;
        GoalHint();
        LeadsFollowGoal();
        Pills.Set(flpSteps, Steps.Select((s, i) => ((object?)i, s.Title)), 0, step => Pick((int)step!));
        ShowStep(0);
        Shown += (_, _) => Count();
    }

    // ---- Entry points -----------------------------------------------------------------------

    /// <summary>Retention Insights → Opportunities → Create campaign. Returns the draft's id, or null when cancelled.</summary>
    internal static Guid? FromOpportunity(IWin32Window owner, AppServices services, OpportunityItem opportunity) =>
        Open(owner, services, choices => new CampaignWizardForm(services, Source.Opportunity, choices, opportunity: opportunity));

    /// <summary>Retention Insights → Campaigns → New campaign.</summary>
    internal static Guid? New(IWin32Window owner, AppServices services) =>
        Open(owner, services, choices => new CampaignWizardForm(services, Source.New, choices));

    /// <summary>Reports → Flagged in this report → Plan campaign: the finding's goal and group, and the report as the evidence.</summary>
    internal static Guid? FromFinding(IWin32Window owner, AppServices services, ReportFinding finding, ReportData report) =>
        Open(owner, services, choices => new CampaignWizardForm(services, Source.Finding, choices, finding: finding,
            findingBasis: $"Report {report.Period} ({report.Branch}), flagged: {finding.Title}. {finding.Evidence} Rule: {finding.Rule}"));

    private static Guid? Open(IWin32Window owner, AppServices services, Func<CampaignPlannerChoices, CampaignWizardForm> build)
    {
        if (!Opening.Load(owner, services.Campaigns.PlannerChoices, out var choices)) return null;
        using var form = build(choices);
        return form.ShowDialog(owner) == DialogResult.OK ? form._savedId : null;
    }

    // ---- Steps ------------------------------------------------------------------------------

    private Panel[] Pages => [pnlBasics, pnlWho, pnlOffer, pnlMessage, pnlReview];

    private void ShowStep(int step)
    {
        _step = step;
        _furthest = Math.Max(_furthest, step);
        for (var i = 0; i < Pages.Length; i++) Pages[i].Visible = i == step;
        lblStepHint.Text = Steps[step].Hint;
        Pills.Select(flpSteps, step);
        btnBack.Enabled = step > 0;
        btnNext.Text = step == Steps.Length - 1 ? "Save draft" : "Next ›";
        lblError.Text = "";
        switch (step)
        {
            case 1:
                Count();
                break;
            case 2:
                LoadOffers();
                break;
            case 4:
                txtReview.Text = Review();
                break;
        }
    }

    /// <summary>A step pill was clicked: any step already reached (moving on still checks the step left).</summary>
    private void Pick(int step)
    {
        if (step == _step) return;
        if (step > _furthest || (step > _step && !CheckStep(_step)))
        {
            Pills.Select(flpSteps, _step);
            return;
        }
        ShowStep(step);
    }

    private void btnBack_Click(object? sender, EventArgs e)
    {
        if (_step > 0) ShowStep(_step - 1);
    }

    private void btnNext_Click(object? sender, EventArgs e)
    {
        if (!CheckStep(_step)) return;
        if (_step < Steps.Length - 1) ShowStep(_step + 1);
        else Save();
    }

    /// <summary>The quick checks before moving on (the service checks everything again when saving).</summary>
    private bool CheckStep(int step)
    {
        var problems = new List<string>();
        switch (step)
        {
            case 0:
                if (txtBasis.Text.Trim().Length == 0) problems.Add("Say why: the evidence this campaign answers.");
                if (txtName.Text.Trim().Length == 0) problems.Add("Give the campaign a name.");
                if (UiKit.ToDateOnly(dtpStart) < AppClock.Today) problems.Add("The start date can't be in the past.");
                if (UiKit.ToDateOnly(dtpEnd) < UiKit.ToDateOnly(dtpStart)) problems.Add("The end date can't be before the start date.");
                break;
            case 1:
                if (_source != Source.Opportunity && optChosen.Checked && _chosen.Count == 0) problems.Add("Choose at least one athlete.");
                else if (_preview is { Count: 0 }) problems.Add("Nobody matches this group today: widen the rules.");
                else if (_preview is { Count: > CampaignService.MaxTargets } big)
                    problems.Add($"At most {CampaignService.MaxTargets} people per campaign ({big.Count} match): narrow the group.");
                break;
            case 3:
                if (txtSubject.Text.Trim().Length == 0) problems.Add("Write the email's subject.");
                if (txtBody.Text.Trim().Length == 0) problems.Add("Write the email.");
                break;
        }
        lblError.Text = string.Join(Environment.NewLine, problems);
        return problems.Count == 0;
    }

    // ---- 1 Basics ---------------------------------------------------------------------------

    private void cboGoal_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_filling || UiKit.SelectedCode(cboGoal) is not { } goal || goal == _goal) return;
        var (oldSubject, oldBody) = CampaignService.DefaultText(_goal);
        _goal = goal;
        // The suggested wording follows the goal, unless it was changed by hand.
        if (txtSubject.Text == oldSubject && txtBody.Text == oldBody) (txtSubject.Text, txtBody.Text) = CampaignService.DefaultText(goal);
        if (!_whoTouched) ShowRule(CampaignService.AudienceFor(goal));
        GoalHint();
        LeadsFollowGoal();
        Count();
    }

    private void GoalHint() =>
        lblGoalHint.Text = $"Success: the person {CampaignService.SuccessText(_goal)}, within the days measured from the start." +
                           (_goal == CampaignGoals.Conversion ? " Goes to leads." : " Goes to athletes.");

    private void Dates_Changed(object? sender, EventArgs e)
    {
        if (_filling) return;
        _offersFor = null;   // the offers valid on the first day are read again
        CountSoon();
    }

    // ---- 2 Who ------------------------------------------------------------------------------

    private AudienceRule ReadRule()
    {
        if (optLeads.Checked)
            return new AudienceRule { Kind = AudienceKinds.Leads, LeadStatus = UiKit.SelectedCode(cboLeadStatus), LeadSource = UiKit.SelectedCode(cboLeadSource) };
        if (optChosen.Checked) return new AudienceRule { Kind = AudienceKinds.Chosen };
        if (!optMembers.Checked) return new AudienceRule { Kind = AudienceKinds.Everyone };
        return new AudienceRule
        {
            Kind = AudienceKinds.Members,
            Membership = UiKit.SelectedCode(cboMembership) ?? AudienceMemberships.Active,
            Days = (int)numDays.Value,
            PlanId = UiKit.SelectedGuid(cboPlan),
            BeltRankId = UiKit.SelectedGuid(cboBelt),
            AgeCategoryId = UiKit.SelectedGuid(cboAge),
            MinMonths = chkMinMonths.Checked ? (int)numMinMonths.Value : null,
            NoCheckInDays = chkNoCheckIn.Checked ? (int)numNoCheckIn.Value : null,
            AtRiskOnly = chkAtRisk.Checked,
            BirthdayMonth = chkBirthday.Checked
        };
    }

    private void ShowRule(AudienceRule r)
    {
        var was = _filling;
        _filling = true;
        try
        {
            optEveryone.Checked = r.Kind == AudienceKinds.Everyone;
            optMembers.Checked = r.Kind == AudienceKinds.Members;
            optLeads.Checked = r.Kind == AudienceKinds.Leads;
            optChosen.Checked = r.Kind == AudienceKinds.Chosen;
            UiKit.Select(cboMembership, r.Membership);
            numDays.Value = Math.Clamp(r.Days, (int)numDays.Minimum, (int)numDays.Maximum);
            UiKit.Select(cboPlan, r.PlanId);
            UiKit.Select(cboBelt, r.BeltRankId);
            UiKit.Select(cboAge, r.AgeCategoryId);
            chkMinMonths.Checked = r.MinMonths is not null;
            if (r.MinMonths is { } months) numMinMonths.Value = Math.Clamp(months, (int)numMinMonths.Minimum, (int)numMinMonths.Maximum);
            chkNoCheckIn.Checked = r.NoCheckInDays is not null;
            if (r.NoCheckInDays is { } quiet) numNoCheckIn.Value = Math.Clamp(quiet, (int)numNoCheckIn.Minimum, (int)numNoCheckIn.Maximum);
            chkAtRisk.Checked = r.AtRiskOnly;
            chkBirthday.Checked = r.BirthdayMonth;
            UiKit.Select(cboLeadStatus, r.LeadStatus);
            UiKit.Select(cboLeadSource, r.LeadSource);
        }
        finally { _filling = was; }
        EnableWho();
    }

    /// <summary>Leads only for a campaign to convert leads; athletes for every other goal.</summary>
    private void LeadsFollowGoal()
    {
        if (_source == Source.Opportunity) return;
        var leads = _goal == CampaignGoals.Conversion;
        optLeads.Enabled = leads;
        optEveryone.Enabled = optMembers.Enabled = optChosen.Enabled = !leads;
        if (leads && !optLeads.Checked) ShowRule(new AudienceRule { Kind = AudienceKinds.Leads });
        else if (!leads && optLeads.Checked) ShowRule(CampaignService.AudienceFor(_goal));
        EnableWho();
    }

    private void EnableWho()
    {
        pnlRules.Enabled = optMembers.Checked;
        pnlLeads.Enabled = optLeads.Checked;
        btnChoose.Enabled = optChosen.Checked;
        var days = UiKit.SelectedCode(cboMembership) is AudienceMemberships.Ending or AudienceMemberships.Ended;
        numDays.Enabled = lblDays.Enabled = days;
        numMinMonths.Enabled = chkMinMonths.Checked;
        numNoCheckIn.Enabled = chkNoCheckIn.Checked;
        lblChosen.Text = _chosen.Count == 0 ? "nobody chosen yet" : $"{_chosen.Count} chosen";
    }

    private void Who_Changed(object? sender, EventArgs e)
    {
        if (_filling) return;
        if (sender is RadioButton { Checked: false }) return;   // the radio being unticked: its partner raises the change
        _whoTouched = true;
        EnableWho();
        CountSoon();
    }

    private void btnChoose_Click(object? sender, EventArgs e)
    {
        if (PeopleListForm.Choose(this, _services, _chosen) is not { } picked) return;
        _chosen.Clear();
        _chosen.UnionWith(picked);
        _whoTouched = true;
        EnableWho();
        Count();
    }

    private void btnSeeWho_Click(object? sender, EventArgs e)
    {
        if (!Opening.Load(this, () => Preview(), out var preview)) return;
        if (UiKit.Check(this, preview, "Who matches")) PeopleListForm.ShowList(this, preview.Value!);
    }

    private void CountSoon()
    {
        _countTimer.Stop();
        _countTimer.Start();
    }

    /// <summary>The live count, worked out in the background (only the latest answer is shown).</summary>
    private async void Count()
    {
        var version = ++_countVersion;
        lblCount.Text = "Counting…";
        var preview = await Task.Run(Preview);
        if (version != _countVersion || IsDisposed) return;
        _preview = preview.Succeeded ? preview.Value : null;
        if (_preview is null)
        {
            lblCount.Text = preview.ErrorText;
            return;
        }
        lblCount.Text = _preview.Summary;
        lblWhoText.Text = _source == Source.Opportunity
            ? "The opportunity's group, as it was found."
            : _preview.Text + (ReadRule().IsLive ? ". The group is found again on the day the campaign starts." : ".");
        var enough = _preview.Count >= CampaignService.MinForHoldOut;
        chkHoldOut.Enabled = enough;
        chkHoldOut.Text = enough ? "Hold back a random 20% (no email, no offer) to compare with"
            : $"Hold back a random 20% to compare with (needs {CampaignService.MinForHoldOut} or more people)";
    }

    private OperationResult<AudiencePreview> Preview()
    {
        var start = UiKit.ToDateOnly(dtpStart);
        if (_source == Source.Opportunity)
        {
            var o = _opportunity!;
            var rule = o.Audience == EmailRecipientTypes.Lead ? new AudienceRule { Kind = AudienceKinds.Leads } : new AudienceRule { Kind = AudienceKinds.Chosen };
            return _services.Campaigns.Preview(rule, start, o.TargetIds);
        }
        var r = ReadRule();
        return _services.Campaigns.Preview(r, start, r.Kind == AudienceKinds.Chosen ? _chosen : null);
    }

    // ---- 3 Offer ----------------------------------------------------------------------------

    private void LoadOffers(Guid? select = null)
    {
        var start = UiKit.ToDateOnly(dtpStart);
        var keep = select ?? UiKit.SelectedGuid(cboOffer);
        if (_offersFor != start || select is not null)
        {
            if (!Opening.Load(this, () => _services.Campaigns.OfferChoices(start), out var offers)) return;
            _offers = offers;
            _offersFor = start;
        }
        UiKit.Bind(cboOffer, ListOption.WithAll(_offers.Select(o => new ListOption(o.Id, o.Label)), "No offer"), keep);
        if (cboOffer.SelectedIndex < 0) cboOffer.SelectedIndex = 0;
        lblOfferHint.Text = "\"Campaign people only\" offers can be used only by this campaign's people (not those held back), while it runs: " +
                            "staff see them at registration and at the payment counter for those people only. Offers for everyone can be used by anyone." +
                            (_choices.CanAddOffers ? "" : "\r\nOffers are added by an Admin at the Main branch (Business → Catalog → Promos).");
        OfferDetails();
    }

    private void cboOffer_SelectedIndexChanged(object? sender, EventArgs e) => OfferDetails();

    private CampaignOffer? SelectedOffer() => UiKit.SelectedGuid(cboOffer) is { } id ? _offers.FirstOrDefault(o => o.Id == id) : null;

    private void OfferDetails()
    {
        if (SelectedOffer() is not { } offer)
        {
            lblOfferDetails.Text = "No offer: the email is a reminder or an invitation only.";
            return;
        }
        var end = UiKit.ToDateOnly(dtpEnd);
        var notes = new List<string> { $"{offer.Label}. {offer.Terms}." };
        notes.Add(offer.ValidTo is { } to
            ? to < end ? $"It ends on {AppClock.FormatDate(to)}, before the campaign ends ({AppClock.FormatDate(end)}): end the campaign by then, or choose another offer."
                : $"Valid until {AppClock.FormatDate(to)}."
            : "No end date: it stays usable after the campaign unless it is switched off.");
        if (!offer.CampaignOnly) notes.Add("Anyone can use it, not only this campaign's people. A campaign-only offer keeps it for them.");
        else if (chkHoldOut.Checked && chkHoldOut.Enabled) notes.Add("The people held back to compare with can't use it.");
        lblOfferDetails.Text = string.Join(Environment.NewLine, notes);
    }

    private void btnNewOffer_Click(object? sender, EventArgs e)
    {
        var name = txtName.Text.Trim().Length > 0 ? txtName.Text.Trim() : Labels.CampaignGoal(_goal);
        if (OfferForm.NewForCampaign(this, _services, _goal, name, UiKit.ToDateOnly(dtpStart), UiKit.ToDateOnly(dtpEnd)) is { } id) LoadOffers(id);
    }

    // ---- 4 Message --------------------------------------------------------------------------

    private void btnSuggested_Click(object? sender, EventArgs e)
    {
        var (subject, body) = _source == Source.Opportunity ? (_opportunity!.SuggestedSubject, _opportunity.SuggestedBody) : CampaignService.DefaultText(_goal);
        if (txtSubject.Text == subject && txtBody.Text == body) return;
        if (!UiKit.Confirm(this, "Replace the email with the suggested wording? What you wrote here will be lost.", "Suggested wording")) return;
        txtSubject.Text = subject;
        txtBody.Text = body;
    }

    // ---- 5 Review and save ------------------------------------------------------------------

    private string Review()
    {
        var nl = Environment.NewLine;
        var start = UiKit.ToDateOnly(dtpStart);
        var end = UiKit.ToDateOnly(dtpEnd);
        var rule = ReadRule();
        var who = _source == Source.Opportunity ? $"The opportunity's group: {_opportunity!.Size}"
            : rule.Kind == AudienceKinds.Chosen ? $"{_chosen.Count} chosen athlete{(_chosen.Count == 1 ? "" : "s")}"
            : _preview?.Text ?? "";
        var held = chkHoldOut.Enabled && chkHoldOut.Checked ? "a random 20% is held back (no email, no offer) to compare with" : "nobody is held back";
        var offer = SelectedOffer() is { } o ? $"{o.Label} ({o.Terms})" : "No offer";
        return $"CAMPAIGN{nl}{txtName.Text.Trim()}{nl}{nl}" +
               $"WHY{nl}{txtBasis.Text.Trim()}{nl}{nl}" +
               $"GOAL{nl}{Labels.CampaignGoal(_goal)}: success = the person {CampaignService.SuccessText(_goal)}, measured for {numMeasure.Value:0} days from the start.{nl}{nl}" +
               $"WHO{nl}{who}{nl}{_preview?.Summary ?? ""}" +
               (_source != Source.Opportunity && rule.IsLive ? $"{nl}The group is found again on the day it starts." : "") + $"{nl}When it starts, {held}.{nl}{nl}" +
               $"OFFER{nl}{offer}{nl}{nl}" +
               $"RUNS{nl}{AppClock.FormatDate(start)} to {AppClock.FormatDate(end)}{nl}{nl}" +
               $"EMAIL{nl}Subject: {txtSubject.Text.Trim()}{nl}{nl}{txtBody.Text.Trim()}{nl}{nl}" +
               "Saving creates a DRAFT. Nothing is sent: when you start it (Retention Insights → 3 Act: Campaigns → Start campaign), " +
               "one email per person is drafted for review in Leads → Emails.";
    }

    private void Save()
    {
        lblError.Text = "";
        var rule = ReadRule();
        var m = new CampaignModel
        {
            Name = txtName.Text,
            Goal = _goal,
            Basis = txtBasis.Text,
            PromoId = UiKit.SelectedGuid(cboOffer),
            Subject = txtSubject.Text,
            Body = txtBody.Text,
            StartDate = UiKit.ToDateOnly(dtpStart),
            EndDate = UiKit.ToDateOnly(dtpEnd),
            MeasureDays = (int)numMeasure.Value,
            HoldOut = chkHoldOut.Enabled && chkHoldOut.Checked,
            FindingCode = _finding?.Code
        };
        if (_source == Source.Opportunity)
        {
            m.OpportunityCode = _opportunity!.Code;
            m.Audience = _opportunity.Audience;
            m.TargetIds = _opportunity.TargetIds;
        }
        else
        {
            m.Rule = rule;
            m.Audience = rule.RecipientType;
            if (rule.Kind == AudienceKinds.Chosen) m.TargetIds = _chosen.ToList();
        }
        var result = _services.Campaigns.Create(m);
        if (!result.Succeeded)
        {
            lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(3));
            return;
        }
        _savedId = result.Value;
        DialogResult = DialogResult.OK;
        Close();
    }
}
