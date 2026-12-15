using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// An Admin decides an override request: Approve lets the athlete in, Reject keeps them out.
/// Either way the entry stays Denied (the system's evaluation) and the decision, the Admin's name
/// and reason are recorded and audited.
/// </summary>
public partial class OverrideReviewForm : Form
{
    private readonly AppServices _services;
    private readonly AttendanceListItem _row;

    private OverrideReviewForm(AppServices services, AttendanceListItem row)
    {
        _services = services;
        _row = row;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnApprove);
        UiKit.DangerButton(btnReject);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblInfo.Text = $"{row.AthleteName} was denied on {row.CheckInDateTime}.\r\nReason: {row.DenialReason}\r\n\r\n" +
                       $"Requested by {row.RequestedBy}: \"{row.RequestNote}\"";
    }

    /// <returns>True when a decision was saved.</returns>
    internal static bool Open(IWin32Window owner, AppServices services, AttendanceListItem row)
    {
        using var form = new OverrideReviewForm(services, row);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void btnApprove_Click(object? sender, EventArgs e) => Decide(approve: true);

    private void btnReject_Click(object? sender, EventArgs e) => Decide(approve: false);

    private void Decide(bool approve)
    {
        lblError.Text = "";
        var result = _services.Attendance.ReviewOverride(_row.AttendanceId, approve, txtReason.Text);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
