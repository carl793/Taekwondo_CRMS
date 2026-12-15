using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Admin: cancels a membership, with what may be given back for each paid period (a period not
/// started: in full; the running one: its unused days). The Admin may refund less, or nothing.
/// </summary>
public partial class CancelMembershipForm : Form
{
    private readonly AppServices _services;
    private readonly MembershipCancellation _preview;
    private readonly Dictionary<Guid, NumericUpDown> _amounts = new();

    private CancelMembershipForm(AppServices services, MembershipCancellation preview)
    {
        _services = services;
        _preview = preview;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        Text = $"Cancel membership: {preview.Athlete}";
        lblIntro.Text = $"{preview.Athlete}, {preview.Plan} plan, currently until {preview.Expires}. Payments stay on record; refunds are recorded separately, today.";
        lblError.ForeColor = UiKit.Danger;
        UiKit.DangerButton(btnOk);
        UiKit.Secondary(btnCancel);
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), PaymentMethods.Cash);
        optFuture.Enabled = preview.HasFuturePeriod;
        chkKeepOwed.Text = $"Keep the unpaid {AppClock.FormatMoney(preview.UnpaidRunning)} of the current period as owed (otherwise it is cancelled)";
        chkKeepOwed.Visible = preview.UnpaidRunning > 0;
        lblEntries.Text = preview.OpenEntries.Count == 0 ? "No open test or tournament entries."
            : $"Open events ({preview.OpenEntries.Count}):\r\n" + string.Join("\r\n", preview.OpenEntries.Take(3)) + (preview.OpenEntries.Count > 3 ? $"\r\n…and {preview.OpenEntries.Count - 3} more" : "");
        var entriesTip = new ToolTip();
        Disposed += (_, _) => entriesTip.Dispose();
        entriesTip.SetToolTip(lblEntries, string.Join("\r\n", preview.OpenEntries));
        chkWithdraw.Visible = chkRefundEntries.Visible = preview.OpenEntries.Count > 0;
        BuildPeriods();
    }

    private void chkWithdraw_CheckedChanged(object? sender, EventArgs e) => chkRefundEntries.Enabled = chkWithdraw.Checked && !optFuture.Checked;

    internal static bool Open(IWin32Window owner, AppServices services, Guid athleteId)
    {
        if (!Opening.Load(owner, () => services.Refunds.PreviewMembership(athleteId), out var preview)) return false;
        if (!UiKit.Check(owner, preview, "Cancel membership")) return false;
        using var form = new CancelMembershipForm(services, preview.Value!);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void BuildPeriods()
    {
        pnlPeriods.SuspendLayout();
        pnlPeriods.Controls.Clear();
        _amounts.Clear();
        var y = 8;
        foreach (var p in _preview.Periods.Where(p => !optFuture.Checked || p.IsFuture))
        {
            pnlPeriods.Controls.Add(new Label { Text = p.Period, Location = new Point(10, y), AutoSize = true, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            pnlPeriods.Controls.Add(new Label { Text = p.Explanation, Location = new Point(10, y + 20), Size = new Size(310, 32), ForeColor = UiKit.Muted });
            if (p.MaximumRefund > 0)
            {
                var num = new NumericUpDown
                {
                    Location = new Point(400, y + 16), Width = 106, DecimalPlaces = 2, Maximum = p.MaximumRefund, ThousandsSeparator = true, Increment = 50, Value = p.MaximumRefund
                };
                num.ValueChanged += (_, _) => ShowTotal();
                pnlPeriods.Controls.Add(new Label { Text = "Refund ₱", Location = new Point(336, y + 19), AutoSize = true, ForeColor = UiKit.Ink });
                pnlPeriods.Controls.Add(num);
                _amounts[p.ChargeId] = num;
            }
            y += 58;
        }
        if (y == 8) pnlPeriods.Controls.Add(new Label { Text = "No paid period was found for this membership, so there is nothing to refund.", Location = new Point(10, 10), AutoSize = true, ForeColor = UiKit.Muted });
        pnlPeriods.ResumeLayout();
        ShowTotal();
    }

    private void ShowTotal()
    {
        var total = _amounts.Values.Sum(n => n.Value);
        lblTotal.Text = total > 0 ? $"To refund: {AppClock.FormatMoney(total)}" : "No refund";
        cboMethod.Enabled = total > 0;
    }

    private void opt_CheckedChanged(object? sender, EventArgs e)
    {
        // Only the renewal paid ahead: the athlete stays a member, so events and the current period are untouched.
        chkWithdraw.Enabled = chkKeepOwed.Enabled = !optFuture.Checked;
        chkRefundEntries.Enabled = chkWithdraw.Checked && !optFuture.Checked;
        BuildPeriods();
    }

    private void btnOk_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        var model = new CancelMembershipModel
        {
            AthleteId = _preview.AthleteId, FutureOnly = optFuture.Checked, Reason = txtReason.Text, RefundMethod = UiKit.SelectedCode(cboMethod),
            Refunds = _amounts.Where(a => a.Value.Value > 0).ToDictionary(a => a.Key, a => a.Value.Value),
            WithdrawFromEvents = chkWithdraw.Checked, RefundEventFees = chkRefundEntries.Checked, KeepUnpaidOwed = chkKeepOwed.Checked
        };
        if (txtReason.Text.Trim().Length > 0 && !UiKit.Confirm(this,
                $"{(optFuture.Checked ? "Cancel the renewal paid ahead" : "Cancel the membership. It ends today and check-in will be denied")}.\n\n{lblTotal.Text}.\n\nThis can't be undone (the athlete can renew again). Continue?", Text)) return;
        var result = _services.Refunds.CancelMembership(model);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
