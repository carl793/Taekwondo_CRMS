using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Creates a campaign from an opportunity (Lab 2 revision): the goal, the people and the evidence come from the
/// opportunity and can't be changed here; staff choose the dates, the offer, the comparison group and the email.
/// Creating only saves a draft; starting it (on the tab) fixes the baseline and drafts the emails for review.
/// </summary>
public partial class CampaignForm : Form
{
    private readonly AppServices _services;
    private readonly OpportunityItem _opportunity;

    /// <param name="promos">The offer choices (read in the background by <see cref="Create"/>); null reads them here.</param>
    private CampaignForm(AppServices services, OpportunityItem opportunity, List<ListOption>? promos = null)
    {
        _services = services;
        _opportunity = opportunity;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblWho.ForeColor = UiKit.Muted;
        if (!Skin.On) txtBasis.BackColor = UiKit.Canvas;

        UiKit.Bind(cboGoal, ListOption.FromCodes(CampaignGoals.All, Labels.CampaignGoal), opportunity.Goal);
        UiKit.Bind(cboPromo, promos ?? services.Campaigns.PromoOptions());
        txtName.Text = opportunity.SuggestedName;
        txtBasis.Text = opportunity.Basis;
        var today = AppClock.Today;
        UiKit.SetDate(dtpStart, today);
        UiKit.SetDate(dtpEnd, today.AddDays(14));
        txtSubject.Text = opportunity.SuggestedSubject;
        txtBody.Text = opportunity.SuggestedBody;
        var people = opportunity.TargetIds.Count;
        chkHoldOut.Enabled = people >= NTA.APPLICATION.Services.CampaignService.MinForHoldOut;
        chkHoldOut.Checked = chkHoldOut.Enabled;
        if (!chkHoldOut.Enabled) chkHoldOut.Text += $" (needs {NTA.APPLICATION.Services.CampaignService.MinForHoldOut} or more)";
        lblWho.Text = $"Who: {opportunity.Size} · success: {Labels.CampaignGoal(opportunity.Goal).ToLowerInvariant()}\r\n" +
                      "Creating saves a draft. Starting it drafts one email per person for review in Leads → Emails; nothing is sent automatically.";
    }

    /// <summary>Opens the form; returns the new campaign's id, or null when cancelled.</summary>
    internal static Guid? Create(IWin32Window owner, AppServices services, OpportunityItem opportunity)
    {
        if (!Opening.Load(owner, services.Campaigns.PromoOptions, out var promos)) return null;
        using var form = new CampaignForm(services, opportunity, promos);
        return form.ShowDialog(owner) == DialogResult.OK ? form.SavedId : null;
    }

    private Guid SavedId { get; set; }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        var m = new CampaignModel
        {
            Name = txtName.Text,
            Goal = _opportunity.Goal,
            Basis = _opportunity.Basis,
            OpportunityCode = _opportunity.Code,
            Audience = _opportunity.Audience,
            PromoId = UiKit.Selected(cboPromo)?.Value as Guid?,
            Subject = txtSubject.Text,
            Body = txtBody.Text,
            StartDate = UiKit.ToDateOnly(dtpStart),
            EndDate = UiKit.ToDateOnly(dtpEnd),
            MeasureDays = (int)numMeasure.Value,
            HoldOut = chkHoldOut.Enabled && chkHoldOut.Checked,
            TargetIds = _opportunity.TargetIds
        };
        var result = _services.Campaigns.Create(m);
        if (!result.Succeeded)
        {
            lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(3));
            return;
        }
        SavedId = result.Value;
        DialogResult = DialogResult.OK;
        Close();
    }
}
