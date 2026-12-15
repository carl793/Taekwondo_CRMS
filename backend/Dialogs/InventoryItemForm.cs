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
        : this(services, model, services.Inventory.Categories()) { }

    /// <param name="categories">The category choices (read in the background by <see cref="Open"/>).</param>
    private InventoryItemForm(AppServices services, InventoryItemModel model, IEnumerable<ListOption> categories)
    {
        _services = services;
        _model = model;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        Text = model.ItemId is null ? "Add item" : "Edit item";
        cboCategory.DropDownStyle = ComboBoxStyle.DropDown;
        foreach (var c in categories) cboCategory.Items.Add(c.Label);
        txtName.Text = model.Name;
        cboCategory.Text = model.Category ?? "";
        numThreshold.Value = model.ReorderThreshold;
        lblOpening.Visible = numOpening.Visible = model.ItemId is null;
    }

    internal static bool Open(IWin32Window owner, AppServices services, Guid? itemId)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () => (
                found: itemId is { } id ? services.Inventory.Get(id) : OperationResult<InventoryItemModel>.Ok(new InventoryItemModel()),
                categories: services.Inventory.Categories()), out var data)) return false;
        if (!UiKit.Check(owner, data.found, "Inventory")) return false;
        using var form = new InventoryItemForm(services, data.found.Value!, data.categories);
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
