using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Records one stock movement. The service refuses any that would make the stock negative.</summary>
public partial class StockMovementForm : Form
{
    private readonly AppServices _services;
    private readonly InventoryItemRow _item;

    private StockMovementForm(AppServices services, InventoryItemRow item)
    {
        _services = services;
        _item = item;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblItem.Text = $"{item.Item} · {item.Stock} in stock";
        dtpDate.MaxDate = DateTime.Today;
        dtpDate.Value = DateTime.Today;
        UiKit.Bind(cboType, ListOption.FromCodes(EquipmentMovementTypes.All, Labels.MovementType), EquipmentMovementTypes.In);
        ShowHint();
    }

    internal static bool Open(IWin32Window owner, AppServices services, InventoryItemRow item)
    {
        using var form = new StockMovementForm(services, item);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private string Type => UiKit.SelectedCode(cboType) ?? EquipmentMovementTypes.In;

    private void cboType_SelectedIndexChanged(object? sender, EventArgs e) => ShowHint();

    private void numQuantity_ValueChanged(object? sender, EventArgs e) => ShowHint();

    private void ShowHint()
    {
        var after = _item.StockValue + StockRules.Signed(Type, (int)numQuantity.Value);
        lblReason.Text = StockRules.NeedsReason(Type) ? "Reason *" : "Reason";
        lblHint.Text = Type switch
        {
            EquipmentMovementTypes.In => "Delivered or bought.",
            EquipmentMovementTypes.Discard => "Damaged, lost or given away.",
            EquipmentMovementTypes.Adjustment => "A counted difference: a minus sign takes stock away.",
            _ => "Corrects an earlier entry: a minus sign takes stock away."
        } + (numQuantity.Value != 0 ? $" Stock becomes {after}." : "");
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        var result = _services.Inventory.Move(new StockMovementModel
        {
            ItemId = _item.ItemId, MovementType = Type, Quantity = (int)numQuantity.Value, Reason = txtReason.Text, MovementDate = UiKit.ToDateOnly(dtpDate)
        });
        if (!result.Succeeded) { lblError.Text = result.ErrorText; return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
