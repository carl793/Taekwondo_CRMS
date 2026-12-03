using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Adds or edits an inventory item. Stock is never typed here, except the first count of a new item.</summary>
public partial class InventoryItemForm : Form
{
    private readonly AppServices _services;
    private readonly InventoryItemModel _model;

    private InventoryItemForm(AppServices services, InventoryItemModel model)
    {
        _services = services;
        _model = model;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        Text = model.ItemId is null ? "Add item" : "Edit item";
        cboCategory.DropDownStyle = ComboBoxStyle.DropDown;
        foreach (var c in services.Inventory.Categories()) cboCategory.Items.Add(c.Label);
        txtName.Text = model.Name;
        cboCategory.Text = model.Category ?? "";
        numThreshold.Value = model.ReorderThreshold;
        lblOpening.Visible = numOpening.Visible = model.ItemId is null;
    }

    internal static bool Open(IWin32Window owner, AppServices services, Guid? itemId)
    {
        var model = new InventoryItemModel();
        if (itemId is { } id)
        {
            var found = services.Inventory.Get(id);
            if (!UiKit.Check(owner, found, "Inventory")) return false;
            model = found.Value!;
        }
        using var form = new InventoryItemForm(services, model);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        _model.Name = txtName.Text;
        _model.Category = cboCategory.Text;
        _model.ReorderThreshold = (int)numThreshold.Value;
        _model.OpeningStock = (int)numOpening.Value;
        var result = _services.Inventory.Save(_model);
        if (!result.Succeeded) { lblError.Text = result.ErrorText; return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
