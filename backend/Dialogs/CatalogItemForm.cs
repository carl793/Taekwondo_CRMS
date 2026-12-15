using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// One editor for every catalog list. Each list shows only its own fields (stacked top to bottom);
/// CatalogService validates (ranges, overlaps, unique names) and audits the change.
/// </summary>
public partial class CatalogItemForm : Form
{
    private readonly AppServices _services;
    private readonly CatalogItemModel _model;
    private readonly bool _showSessions;
    private readonly bool _showDivisions;
    private readonly string? _existing;
    /// <summary>
    /// Fields this list uses. Tracked here because Control.Visible reads false for every control
    /// until the dialog is on screen, so it can't drive the layout in the constructor.
    /// </summary>
    private readonly HashSet<Control> _shown = new();

    private CatalogItemForm(AppServices services, CatalogItemModel model)
        : this(services, model, services.Catalog.ExistingSummary(model.Kind, model.Id)) { }

    /// <param name="existing">The list's other entries (read in the background by <see cref="Open"/>).</param>
    private CatalogItemForm(AppServices services, CatalogItemModel model, string? existing)
    {
        _services = services;
        _model = model;
        _existing = existing;
        _showSessions = services.Catalog.ShowsPromotionSessions;
        _showDivisions = services.Catalog.ShowsDivisions;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        Text = (model.Id is null ? "Add — " : "Edit — ") + CatalogKinds.Label(model.Kind);
        Configure();
        Fill();
        Arrange();
    }

    /// <summary>
    /// The skin gives the form its own fonts as it loads, wider than the designer's: the hint is measured again
    /// in the font it is shown in, and what is below it moves with it (2026-12-07: the belt and weight-class
    /// hints lost their last line).
    /// </summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var need = lblHint.GetPreferredSize(new Size(lblHint.Width, 0)).Height + 4;
        var grow = need - lblHint.Height;
        if (grow <= 0) return;
        lblHint.Height = need;
        lblError.Top += grow;
        btnSave.Top += grow;
        btnCancel.Top += grow;
        ClientSize = new Size(ClientSize.Width, ClientSize.Height + grow);
    }

    /// <returns>True when saved.</returns>
    internal static bool Open(IWin32Window owner, AppServices services, string kind, Guid? id)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () =>
            {
                var found = id is { } existing ? services.Catalog.Get(kind, existing) : OperationResult<CatalogItemModel>.Ok(services.Catalog.New(kind));
                return (found, others: found.Succeeded ? services.Catalog.ExistingSummary(kind, found.Value!.Id) : null);
            }, out var data)) return false;
        if (!UiKit.Check(owner, data.found, CatalogKinds.Label(kind))) return false;
        using var form = new CatalogItemForm(services, data.found.Value!, data.others);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    // ---- Which fields each list uses ----------------------------------------------------------

    private void Configure()
    {
        // The name row is part of every list (it was missing from the layout before).
        SetShown(true, lblName, txtName);
        lblName.Text = _model.Kind switch
        {
            CatalogKinds.Plans => "Plan name * (e.g. Monthly)",
            CatalogKinds.Promos => "Promo name *",
            CatalogKinds.Fees => "Fee",
            CatalogKinds.BeltRanks => "Belt name * (e.g. Yellow Belt)",
            CatalogKinds.AgeCategories => "Category name * (e.g. Seniors)",
            CatalogKinds.WeightCategories => "Weight class name * (e.g. Lightweight)",
            CatalogKinds.InquiryReasons => "Reason *",
            CatalogKinds.RiskRules => "Rule name *",
            _ => "Name *"
        };
        SetShown(false, lblCode, cboCode, lblAmount, numAmount, lblAmount2, numAmount2, lblNumber1, numNumber1,
            lblNumber2, numNumber2, chkNumber2None, lblDate1, dtpDate1, lblDate2, dtpDate2, chkActive);
        switch (_model.Kind)
        {
            case CatalogKinds.Plans:
                Money(lblAmount, numAmount, "Price for the whole period (₱) *");
                Whole(lblNumber1, numNumber1, "Duration (months) *", 1, 36);
                SetShown(true, chkActive);
                lblHint.Text = "A renewal adds this many months, starting from the current expiry if it hasn't passed.";
                break;
            case CatalogKinds.Promos:
                lblCode.Text = "Discount type *";
                UiKit.Bind(cboCode, [new ListOption(PromoDiscountTypes.Percentage, "Percentage off"), new ListOption(PromoDiscountTypes.FixedAmount, "Fixed amount off")]);
                cboCode.SelectedIndexChanged += (_, _) => PromoAmountLabel();
                SetShown(true, lblCode, cboCode, lblDate1, dtpDate1, lblDate2, dtpDate2, chkActive);
                Money(lblAmount, numAmount, "Discount *");
                lblHint.Text = "Leave a date unticked for no limit on that side. Staff see the promo only while it's switched on and within its dates.";
                break;
            case CatalogKinds.Fees:
                Money(lblAmount, numAmount, "Amount (₱) *");
                SetShown(true, chkActive);
                lblHint.Text = "Charged per occurrence. Switching a fee off stops new charges of this type.";
                break;
            case CatalogKinds.BeltRanks:
                Whole(lblNumber1, numNumber1, "Order (1 = first belt) *", 1, 99);
                if (_showSessions)
                {
                    Whole(lblNumber2, numNumber2, "Sessions before next test", 1, 500);
                    SetShown(true, chkNumber2None);
                }
                if (_showDivisions)
                {
                    lblCode.Text = "Competition level (tournament divisions)";
                    UiKit.Bind(cboCode, ListOption.WithAll(ListOption.FromCodes(CompetitionLevels.All, l => l), "Not set"));
                    SetShown(true, lblCode, cboCode);
                }
                lblHint.Text = "Belts are edited, never removed: athletes are linked to them." + (_showDivisions ? " A belt without a level can't be on a submitted roster." : "");
                break;
            case CatalogKinds.AgeCategories:
                Whole(lblNumber1, numNumber1, "From age *", 3, 120);
                Whole(lblNumber2, numNumber2, "To age (inclusive) *", 3, 120);
                lblHint.Text = "Ranges may not overlap. Saving re-classifies this branch's athletes by their current age.";
                break;
            case CatalogKinds.WeightCategories:
                Kilograms(lblAmount, numAmount, "From (kg) *", 999);
                Kilograms(lblAmount2, numAmount2, "To (kg, inclusive; 999 = and above) *", 999);
                if (_showDivisions)
                {
                    lblCode.Text = "For";
                    UiKit.Bind(cboCode, ListOption.WithAll(ListOption.FromCodes(Genders.All, g => g + " only"), "Everyone"));
                    SetShown(true, lblCode, cboCode);
                }
                lblHint.Text = "Ranges may not overlap; start a class 0.01 kg above the one below it." + (_showDivisions ? " A men's and a women's class may share a range." : "") +
                               " Saving re-classifies this branch's athletes by their recorded weight.";
                break;
            case CatalogKinds.RiskRules:
                var (minDays, maxDays) = NTA.APPLICATION.Services.CatalogService.RiskDays(_model.Code ?? "");
                Whole(lblNumber1, numNumber1, _model.Code switch
                {
                    RiskRuleTypes.AtRiskNoAttendance => "Days without a check-in *",
                    RiskRuleTypes.AtRiskNotRenewed => "Days after expiry without renewal *",
                    RiskRuleTypes.AtRiskStopAfter => "Stop flagging after this many days *",
                    RiskRuleTypes.AtRiskAttendanceDrop => "Flag below this % of usual attendance *",
                    _ => "Days after the due date *"
                }, minDays, maxDays);
                SetShown(true, chkActive);
                chkActive.Text = "Switched on (change it from the list)";
                lblHint.Text = _model.Code switch
                {
                    RiskRuleTypes.AtRiskNoAttendance => "Counted from the last check-in (or enrolment). Only athletes with an active membership are flagged. Clears at the next check-in.",
                    RiskRuleTypes.AtRiskNotRenewed => "Counted from the expiry date. Suspended athletes and members who cancelled are not flagged. Clears when the membership is renewed.",
                    RiskRuleTypes.AtRiskStopAfter => "Someone gone this long has left: their flag closes and they aren't flagged again. Switch it off to keep flagging without a limit.",
                    RiskRuleTypes.AtRiskAttendanceDrop => "Compares each athlete with their own habit: check-ins in the last 2 weeks against their usual weekly rate over the 8 weeks before. Only athletes who usually train at least once a week. Clears when attendance is back to usual.",
                    _ => "Membership and walk-in charges only; event fees are handled by their event. Clears when paid."
                };
                break;
            case CatalogKinds.InquiryReasons:
                Whole(lblNumber1, numNumber1, "Position in the list *", 1, 99);
                SetShown(true, chkActive);
                lblHint.Text = "Switched-off reasons stay on the leads that already use them.";
                break;
        }
        txtName.ReadOnly = _model.NameLocked;
        if (_model.NameLocked) txtName.BackColor = UiKit.Canvas;
        // Show the other entries so a free order / range is easy to pick.
        if (_existing is { Length: > 0 } existing)
            lblHint.Text = existing + "\r\n" + lblHint.Text;
    }

    private void Fill()
    {
        txtName.Text = _model.Name;
        if (_model.Code is { } code) UiKit.Select(cboCode, code);
        if (Uses(cboCode) && cboCode.SelectedIndex < 0 && cboCode.Items.Count > 0) cboCode.SelectedIndex = 0;
        SetValue(numAmount, _model.Amount);
        SetValue(numAmount2, _model.Amount2);
        SetValue(numNumber1, _model.Number1);
        SetValue(numNumber2, _model.Number2);
        if (_model.Kind == CatalogKinds.BeltRanks && _model.Id is not null) chkNumber2None.Checked = _model.Number2 is null;
        SetDate(dtpDate1, _model.Date1);
        SetDate(dtpDate2, _model.Date2);
        chkActive.Checked = _model.IsActive;
        // A new or edited entry's switch is set from the list (Switch on / off); keep it read-only here.
        chkActive.Enabled = false;
        if (_model.Id is null) SetShown(false, chkActive);
        PromoAmountLabel();
    }

    /// <summary>Stacks the visible rows from the top, then the hint, error and buttons.</summary>
    private void Arrange()
    {
        var y = 16;
        void Row(Control label, Control input, Control? label2 = null, Control? input2 = null, Control? below = null)
        {
            if (!Uses(input) && (input2 is null || !Uses(input2))) return;
            label.Top = y;
            input.Top = y + 20;
            if (label2 is not null) label2.Top = y;
            if (input2 is not null) input2.Top = y + 20;
            y += 54;
            if (below is not null && Uses(below))
            {
                below.Top = y - 8;
                y += 22;
            }
        }
        Row(lblName, txtName);
        Row(lblCode, cboCode);
        Row(lblAmount, numAmount, lblAmount2, numAmount2);
        Row(lblNumber1, numNumber1, lblNumber2, numNumber2, chkNumber2None);
        Row(lblDate1, dtpDate1, lblDate2, dtpDate2);
        if (Uses(chkActive)) { chkActive.Top = y; y += 30; }
        // The hint grows with its text (it lists the existing entries).
        lblHint.Height = TextRenderer.MeasureText(lblHint.Text, lblHint.Font, new Size(lblHint.Width, int.MaxValue), TextFormatFlags.WordBreak).Height + 4;
        lblHint.Top = y; y += lblHint.Height + 4;
        lblError.Top = y; y += lblError.Height + 6;
        btnSave.Top = btnCancel.Top = y;
        ClientSize = new Size(ClientSize.Width, y + btnSave.Height + 16);
    }

    // ---- Helpers ------------------------------------------------------------------------------

    private void SetShown(bool visible, params Control[] controls)
    {
        foreach (var c in controls)
        {
            c.Visible = visible;
            if (visible) _shown.Add(c); else _shown.Remove(c);
        }
    }

    private bool Uses(Control c) => _shown.Contains(c);

    private void Money(Label label, NumericUpDown num, string text)
    {
        label.Text = text;
        num.DecimalPlaces = 2;
        num.Minimum = 0;
        num.Maximum = 1_000_000;
        num.Increment = 50;
        SetShown(true, label, num);
    }

    private void Kilograms(Label label, NumericUpDown num, string text, int max)
    {
        label.Text = text;
        num.DecimalPlaces = 2;
        num.Minimum = 0;
        num.Maximum = max;
        num.Increment = 1;
        SetShown(true, label, num);
    }

    private void Whole(Label label, NumericUpDown num, string text, int min, int max)
    {
        label.Text = text;
        num.DecimalPlaces = 0;
        num.Minimum = min;
        num.Maximum = max;
        SetShown(true, label, num);
    }

    private static void SetValue(NumericUpDown num, decimal? value)
    {
        if (value is { } v) num.Value = Math.Clamp(v, num.Minimum, num.Maximum);
    }

    private static void SetDate(DateTimePicker picker, DateOnly? date)
    {
        picker.Checked = date is not null;
        if (date is { } d) UiKit.SetDate(picker, d);
    }

    private void PromoAmountLabel()
    {
        if (_model.Kind != CatalogKinds.Promos) return;
        var percent = UiKit.SelectedCode(cboCode) == PromoDiscountTypes.Percentage;
        lblAmount.Text = percent ? "Percent off *" : "Amount off (₱) *";
        numAmount.DecimalPlaces = percent ? 0 : 2;
        numAmount.Maximum = percent ? 100 : 1_000_000;
        numAmount.Increment = percent ? 5 : 50;
    }

    private void chkNumber2None_CheckedChanged(object? sender, EventArgs e) => numNumber2.Enabled = !chkNumber2None.Checked;

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        _model.Name = txtName.Text;
        _model.Code = Uses(cboCode) ? UiKit.SelectedCode(cboCode) : _model.Code;
        _model.Amount = Uses(numAmount) ? numAmount.Value : null;
        _model.Amount2 = Uses(numAmount2) ? numAmount2.Value : null;
        _model.Number1 = Uses(numNumber1) ? (int)numNumber1.Value : null;
        _model.Number2 = Uses(numNumber2) && !chkNumber2None.Checked ? (int)numNumber2.Value : null;
        _model.Date1 = Uses(dtpDate1) ? UiKit.CheckedDate(dtpDate1) : null;
        _model.Date2 = Uses(dtpDate2) ? UiKit.CheckedDate(dtpDate2) : null;
        var result = _services.Catalog.Save(_model);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        if (!string.IsNullOrEmpty(result.Value)) UiKit.ShowInfo(this, result.Value!, CatalogKinds.Label(_model.Kind));
        DialogResult = DialogResult.OK;
        Close();
    }
}
