using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Log Feedback / Complaint (spec 4.4). "About" lists Desk Staff and Managers only — Admins
/// are filtered out by the service query. Status is not an input: entries always start Pending.
/// </summary>
public partial class LogFeedbackForm : Form
{
    private readonly AppServices _services;

    private LogFeedbackForm(AppServices services)
    {
        _services = services;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);

        UiKit.Bind(cboType, ListOption.FromCodes(FeedbackTypes.All, t => t), FeedbackTypes.Complaint);
        UiKit.Prompt(cboSubject, "Select the staff member it is about");
        UiKit.Bind(cboSubject, services.Feedback.SubjectStaffOptions());
        UiKit.MakeSearchable(cboAthlete);
        var athletes = new List<ListOption> { new(null, "Anonymous / no athlete") };
        athletes.AddRange(services.Athletes.AthleteOptions());
        UiKit.Bind(cboAthlete, athletes, null);
        cboAthlete.SelectedIndex = 0;

        lblNote.Text = $"Recorded by {services.Session.FullName}";
        PageHelp.Attach(btnHelp, "A new entry always starts as Pending; only an Admin reviews, resolves or dismisses it (Payments & Feedback → " +
            "Feedback & Complaints)." + Environment.NewLine +
            "About lists the desk staff and managers the entry concerns; Admins are never in it. Choose \"Anonymous / no athlete\" " +
            "when the person filing it does not want to be named. Who recorded it is set automatically.");
    }

    internal static bool Open(IWin32Window owner, AppServices services)
    {
        using var form = new LogFeedbackForm(services);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        // Blank or "Anonymous / no athlete" = anonymous; anything else typed must match a real athlete.
        var athlete = UiKit.Selected(cboAthlete);
        if (athlete is null && !string.IsNullOrWhiteSpace(cboAthlete.Text))
        {
            UiKit.ShowInfo(this, "Pick the athlete from the list, or choose \"Anonymous / no athlete\".");
            return;
        }

        var result = _services.Feedback.Log(new FeedbackFormModel
        {
            Type = UiKit.SelectedCode(cboType),
            SubjectStaffId = UiKit.SelectedGuid(cboSubject),
            AthleteId = athlete?.Value as Guid?,
            Description = txtDescription.Text
        });
        if (!UiKit.Check(this, result)) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
