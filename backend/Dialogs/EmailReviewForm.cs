using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Human review of a system-drafted email (spec 2.7): edit, approve, and send through the cloud, or
/// record one sent by hand. Nothing is ever sent without a person pressing a button here (or
/// "Send all approved" in the list).
/// </summary>
public partial class EmailReviewForm : Form
{
    private readonly AppServices _services;
    private readonly EmailDetail _email;

    private EmailReviewForm(AppServices services, EmailDetail email)
    {
        _services = services;
        _email = email;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSend);
        UiKit.Secondary(btnClose, btnApprove, btnMarkSent);
        lblWarning.ForeColor = UiKit.Warning;
        UiKit.DangerButton(btnDiscard);

        lblRecipient.Text = $"To: {email.RecipientName}";
        lblMeta.Text = $"{email.TemplateType}  ·  {email.Status}  ·  " +
                       (string.IsNullOrWhiteSpace(email.RecipientEmail) ? "⚠ recipient has no email address on file" : email.RecipientEmail);
        lblFrom.Text = FromLine(services);
        if (email.Attachment is { } attachment) lblBody.Text = $"Body  ·  sent with {attachment}, shown under the text";
        txtSubject.Text = email.Subject;
        txtBody.Text = email.Body;
        txtSubject.ReadOnly = txtBody.ReadOnly = !email.CanEdit;
        btnApprove.Visible = email.CanApprove;
        btnMarkSent.Visible = email.CanMarkSent;
        btnDiscard.Visible = email.CanDiscard;
        btnSend.Visible = email.CanApprove || email.CanSend;
        btnSend.Enabled = email.Problem is null;
        btnSend.Text = email.CanApprove ? "Approve and send" : email.LastError is null ? "Send now" : "Retry";
        PageHelp.Attach(btnHelp, "This app only sends: members reply to the club's mailbox shown above, and staff answer them from there." + Environment.NewLine +
            "Approve and send sends the reviewed text now. \"Mark as Sent\" records an email you sent by hand, so the record stays accurate. " +
            "Nothing is ever sent without a person reviewing it." +
            (email.Attachment is null ? "" : Environment.NewLine + "The welcome email also shows the athlete's check-in QR code under this text (and attaches it as an image), " +
             "so they can check in by showing it at the desk."));
        lblWarning.Text = string.Join("  ", new[]
        {
            email.Problem is { } problem ? $"Can't be sent: {problem}." : "",
            email.Warning is { } warning ? $"Check: {warning} You may want to discard it." : "",
            email.LastError ?? ""
        }.Where(s => s.Length > 0));
    }

    /// <summary>How it goes out: the club's name as the sender, and the club's mailbox that receives the replies (outside this app).</summary>
    private static string FromLine(AppServices services) =>
        $"From: {services.Session.CompanyName}  ·  " + (services.EmailSender.ReplyTo is { } replyTo
            ? $"Replies go to: {replyTo}"
            : "Replies go to the club's contact email (shown once this PC reaches the cloud)");

    /// <summary>Approves first if needed, then sends. Asks when the reason for the email no longer holds.</summary>
    private async void btnSend_Click(object? sender, EventArgs e)
    {
        if (_email.CanApprove && !UiKit.Check(this, _services.Emails.Approve(_email.EmailId, txtSubject.Text, txtBody.Text), "Email")) return;
        var confirmed = false;
        if (_email.Warning is { } warning)
        {
            if (!UiKit.Confirm(this, $"{warning}\n\nSend it anyway?", "Email"))
            {
                DialogResult = DialogResult.OK;   // it may have been approved: let the list refresh
                return;
            }
            confirmed = true;
        }
        Enabled = false;
        UseWaitCursor = true;
        try
        {
            var result = await Task.Run(() => _services.EmailSender.SendAsync(_email.EmailId, confirmed));
            // The service found a reason to ask first (e.g. an earlier attempt may have gone out).
            if (result.Outcome == NTA.APPLICATION.Models.EmailSendOutcome.NeedsConfirmation && !confirmed
                && UiKit.Confirm(this, $"{result.Message}\n\nSend it anyway?", "Email"))
                result = await Task.Run(() => _services.EmailSender.SendAsync(_email.EmailId, confirmed: true));
            UiKit.ShowInfo(this, result.Message, result.Outcome == NTA.APPLICATION.Models.EmailSendOutcome.Sent ? "Email sent" : "Not sent");
        }
        catch (Exception ex)
        {
            UiKit.ShowInfo(this, "The email could not be sent: " + ex.GetBaseException().Message, "Not sent");
        }
        finally
        {
            UseWaitCursor = false;
            Enabled = true;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    internal static bool Open(IWin32Window owner, AppServices services, Guid emailId)
    {
        if (!Opening.Load(owner, () => services.Emails.Get(emailId), out var detail)) return false;
        if (!UiKit.Check(owner, detail, "Email")) return false;
        using var form = new EmailReviewForm(services, detail.Value!);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void Finish(OperationResult result)
    {
        if (!UiKit.Check(this, result, "Email")) return;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void btnApprove_Click(object sender, EventArgs e) =>
        Finish(_services.Emails.Approve(_email.EmailId, txtSubject.Text, txtBody.Text));

    private void btnMarkSent_Click(object sender, EventArgs e)
    {
        if (UiKit.Confirm(this, "Confirm you have sent this approved email to the recipient?"))
            Finish(_services.Emails.MarkSent(_email.EmailId));
    }

    private void btnDiscard_Click(object sender, EventArgs e)
    {
        if (UiKit.Confirm(this, "Discard this email? It will be kept in the log as Discarded."))
            Finish(_services.Emails.Discard(_email.EmailId));
    }
}
