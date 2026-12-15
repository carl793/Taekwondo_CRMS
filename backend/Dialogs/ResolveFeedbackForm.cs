using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Admin-only Resolve action (spec 4.5): Resolved or Dismissed, with required notes. Opens on the outcome the screen's button chose.</summary>
public partial class ResolveFeedbackForm : Form
{
    private readonly AppServices _services;
    private readonly FeedbackListItem _entry;

    private ResolveFeedbackForm(AppServices services, FeedbackListItem entry, bool dismiss)
    {
        _services = services;
        _entry = entry;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        if (dismiss)
        {
            rdoDismissed.Checked = true;
            Text = "Dismiss Feedback / Complaint";
        }
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        txtEntry.Text = $"{entry.Type} about {entry.About} — filed by {entry.FiledBy} on {entry.Date}\r\n\r\n{entry.Description}";
    }

    internal static bool Open(IWin32Window owner, AppServices services, FeedbackListItem entry, bool dismiss = false)
    {
        using var form = new ResolveFeedbackForm(services, entry, dismiss);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        var outcome = rdoDismissed.Checked ? FeedbackStatuses.Dismissed : FeedbackStatuses.Resolved;
        if (!UiKit.Check(this, _services.Feedback.Resolve(_entry.FeedbackId, outcome, txtNotes.Text))) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
