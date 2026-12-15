using System.Globalization;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Collects many event fees at once: tick who is paying, enter one total tendered. One payment is
/// recorded per athlete, all or nothing. Opens with everyone who still owes ticked.
/// </summary>
public partial class CollectFeesForm : Form
{
    private readonly AppServices _services;
    private readonly PickGrid<FeeToCollectRow> _pick;

    private CollectFeesForm(AppServices services, string eventName, List<FeeToCollectRow> rows)
    {
        _services = services;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        Text = $"Collect fees: {eventName}";
        lblIntro.Text = "Untick anyone who is not paying now. Each fee is paid in full; one payment is recorded per athlete.";
        lblError.ForeColor = UiKit.Danger;
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel, btnAll, btnNone);
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), PaymentMethods.Cash);
        dtpDate.MaxDate = DateTime.Today;
        dtpDate.Value = DateTime.Today;
        _pick = new PickGrid<FeeToCollectRow>(grid, r => r.ChargeId);
        _pick.Changed += UpdateAmounts;
        _pick.Bind(rows);
        _pick.PickAllShown();
    }

    internal static bool Open(IWin32Window owner, AppServices services, string eventName, IReadOnlyList<Guid> chargeIds)
    {
        if (!Opening.Load(owner, () => services.Payments.FeesToCollect(chargeIds), out var rows)) return false;
        if (rows.Count == 0)
        {
            UiKit.ShowInfo(owner, "Nobody owes a fee for this event.", "Collect fees");
            return false;
        }
        using var form = new CollectFeesForm(services, eventName, rows);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private decimal Due => _pick.Rows.Where(r => _pick.Picked.Contains(r.ChargeId)).Sum(r => r.AmountValue);

    private decimal _tendered;

    private void UpdateAmounts()
    {
        var (due, tendered) = (Due, _tendered);
        lblPicked.Text = $"{_pick.Picked.Count} of {_pick.Rows.Count} selected";
        txtDue.Text = AppClock.FormatMoney(due);
        txtChange.Text = AppClock.FormatMoney(Math.Max(0, PaymentRules.ComputeChange(due, tendered)));
        lblError.Text = tendered > 0 && due > 0 && tendered < due ? $"{AppClock.FormatMoney(due - tendered)} short. Partial payments are not allowed." : "";
        btnSave.Enabled = due > 0 && tendered >= due;
    }

    private void Amount_Changed(object? sender, EventArgs e)
    {
        _tendered = numTendered.Value;
        UpdateAmounts();
    }

    /// <summary>NumericUpDown only commits Value on leave: read the typed text for live updates.</summary>
    private void Amount_KeyUp(object? sender, KeyEventArgs e)
    {
        if (decimal.TryParse(numTendered.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var typed)) _tendered = typed;
        UpdateAmounts();
    }

    private void btnAll_Click(object? sender, EventArgs e) => _pick.PickAllShown();

    private void btnNone_Click(object? sender, EventArgs e) => _pick.Clear();

    private void btnSave_Click(object? sender, EventArgs e)
    {
        if (!LateEntry.Ask(this, _services, UiKit.ToDateOnly(dtpDate), out var lateReason)) return;
        var result = _services.Payments.CollectFees(new CollectFeesModel
        {
            ChargeIds = _pick.Picked.ToList(), PaymentMethod = UiKit.SelectedCode(cboMethod), PaymentDate = UiKit.ToDateOnly(dtpDate), AmountTendered = _tendered,
            LateReason = lateReason
        });
        if (!result.Succeeded)
        {
            lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(4));
            return;
        }
        var r = result.Value!;
        UiKit.ShowInfo(this, $"{r.Payments} payment(s) recorded.\n\nTotal: {AppClock.FormatMoney(r.Total)}\nTendered: {AppClock.FormatMoney(r.Tendered)}\nChange due: {AppClock.FormatMoney(r.Change)}", "Payments recorded");
        DialogResult = DialogResult.OK;
        Close();
    }
}
