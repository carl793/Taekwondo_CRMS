using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;

namespace NTA_CRMS.Dialogs;

/// <summary>Admin-only Resolve action (spec 4.5): Resolved or Dismissed, with required notes.</summary>
public partial class ResolveFeedbackForm : Form
{
    private readonly AppServices _services;
    private readonly FeedbackListItem _entry;

    private ResolveFeedbackForm(AppServices services, FeedbackListItem entry)
    {
        _services = services;
        _entry = entry;
        InitializeComponent();
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        txtEntry.Text = $"{entry.Type} about {entry.About} — filed by {entry.FiledBy} on {entry.Date}\r\n\r\n{entry.Description}";
    }

    internal static bool Open(IWin32Window owner, AppServices services, FeedbackListItem entry)
    {
        using var form = new ResolveFeedbackForm(services, entry);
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
