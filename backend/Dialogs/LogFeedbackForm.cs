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
        : this(services, services.Feedback.SubjectStaffOptions(), services.Athletes.AthleteOptions()) { }

    /// <param name="staff">Who an entry can be about; <paramref name="athletes"/> the athlete choices (both read in the background by <see cref="Open"/>).</param>
    private LogFeedbackForm(AppServices services, IEnumerable<ListOption> staff, IEnumerable<ListOption> athletes)
    {
        _services = services;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);

        UiKit.Bind(cboType, ListOption.FromCodes(FeedbackTypes.All, t => t), FeedbackTypes.Complaint);
        UiKit.Prompt(cboSubject, "Select the staff member it is about");
        UiKit.Bind(cboSubject, staff);
        UiKit.MakeSearchable(cboAthlete);
        var choices = new List<ListOption> { new(null, "Anonymous / no athlete") };
        choices.AddRange(athletes);
        UiKit.Bind(cboAthlete, choices, null);
        cboAthlete.SelectedIndex = 0;

        lblNote.Text = $"Recorded by {services.Session.FullName}";
        PageHelp.Attach(btnHelp, "A new entry always starts as Pending; only an Admin reviews, resolves or dismisses it (Payments & Feedback → " +
            "Feedback & Complaints)." + Environment.NewLine +
            "About lists the desk staff and managers the entry concerns; Admins are never in it. Choose \"Anonymous / no athlete\" " +
            "when the person filing it does not want to be named. Who recorded it is set automatically.");
    }

    internal static bool Open(IWin32Window owner, AppServices services)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () => (staff: services.Feedback.SubjectStaffOptions(), athletes: services.Athletes.AthleteOptions()), out var data)) return false;
        using var form = new LogFeedbackForm(services, data.staff, data.athletes);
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
