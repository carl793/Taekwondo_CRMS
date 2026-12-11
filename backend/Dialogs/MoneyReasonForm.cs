using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>A required reason, with an optional refund (withdrawing a paid athlete, refunding fees).</summary>
public partial class MoneyReasonForm : Form
{
    private readonly bool _refundAlways;

    private MoneyReasonForm(string title, string prompt, string confirm, decimal? refundable, bool refundAlways, bool danger)
    {
        _refundAlways = refundAlways;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.FitPrompt(this, lblPrompt);   // a long question takes the lines it needs
        Text = title;
        lblPrompt.Text = prompt;
        btnOk.Text = confirm;
        lblError.ForeColor = UiKit.Danger;
        if (danger) UiKit.DangerButton(btnOk); else UiKit.Primary(btnOk);
        UiKit.Secondary(btnCancel);
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), PaymentMethods.Cash);
        chkRefund.Text = $"Refund {AppClock.FormatMoney(refundable)} now";
        chkRefund.Visible = refundable is not null && !refundAlways;
        lblMethod.Visible = cboMethod.Visible = refundable is not null;
        chkRefund.Checked = refundAlways;
        cboMethod.Enabled = refundAlways;
    }

    internal sealed record Answer(string Reason, bool Refund, string? Method);

    /// <param name="refundable">The amount an Admin may give back; null hides the refund.</param>
    /// <param name="refundAlways">The dialog IS a refund (no checkbox).</param>
    internal static Answer? Ask(IWin32Window owner, string title, string prompt, string confirm, decimal? refundable = null, bool refundAlways = false, bool danger = false)
    {
        using var form = new MoneyReasonForm(title, prompt, confirm, refundable, refundAlways, danger);
        return form.ShowDialog(owner) == DialogResult.OK
            ? new Answer(form.txtReason.Text.Trim(), form.chkRefund.Checked && refundable is not null, UiKit.SelectedCode(form.cboMethod))
            : null;
    }

    private void chkRefund_CheckedChanged(object? sender, EventArgs e) => cboMethod.Enabled = chkRefund.Checked || _refundAlways;

    private void btnOk_Click(object? sender, EventArgs e)
    {
        if (txtReason.Text.Trim().Length == 0)
        {
            lblError.Text = "A reason is required.";
            txtReason.Focus();
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
