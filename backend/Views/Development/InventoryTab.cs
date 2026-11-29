using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Development;

/// <summary>Development &amp; Retention → Inventory (Manager and up): items on the left, the selected item's movements on the right.</summary>
public partial class InventoryTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private Guid? _selected;
    private bool _binding;
    private int _movesVersion;

    internal InventoryTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Inventory.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.StyleGrid(gridMoves);
        UiKit.Primary(btnMove, btnAdd);
        UiKit.Secondary(btnEdit, btnToggle);
        lblTitle.ForeColor = lblItem.ForeColor = UiKit.Ink;
        btnAdd.Enabled = _canWrite;
    }

    protected override void InitializeFilters() => BindCategories(null);

    private void BindCategories(string? selected) =>
        UiKit.Bind(cboCategory, ListOption.WithAll(_services.Inventory.Categories(), "All categories"), selected);

    public override void RefreshData()
    {
        var filter = new InventoryFilter { Search = txtSearch.Text, Category = UiKit.SelectedCode(cboCategory), LowOnly = chkLow.Checked, IncludeInactive = chkInactive.Checked };
        LoadAsync(() => _services.Inventory.List(filter), rows =>
        {
            _binding = true;
            try
            {
                grid.DataSource = rows;
                if (grid.Columns[nameof(InventoryItemRow.Item)] is { } c) c.FillWeight = 150;
                var index = Math.Max(0, rows.FindIndex(r => r.ItemId == _selected));
                if (rows.Count > 0) grid.CurrentCell = grid.Rows[index].Cells[nameof(InventoryItemRow.Item)];
            }
            finally { _binding = false; }
            var low = rows.Count(r => r.IsLow);
            lblCount.Text = $"{rows.Count} item(s)" + (low > 0 ? $" · {low} to reorder" : "");
            ShowItem();
        });
    }

    private InventoryItemRow? Row => UiKit.SelectedRow<InventoryItemRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) { if (!_binding) ShowItem(); }

    private async void ShowItem()
    {
        var row = Row;
        _selected = row?.ItemId;
        btnEdit.Enabled = btnToggle.Enabled = _canWrite && row is not null;
        btnToggle.Text = row is { IsActive: false } ? "Switch on" : "Switch off";
        btnMove.Enabled = _canWrite && row is { IsActive: true };
        lblItem.Text = row?.Item ?? "Movements";
        lblItemHint.Text = row is null ? "" : $"{row.Stock} in stock · reorder at {row.Threshold}" + (row.Notice.Length > 0 ? $" · {row.Notice}" : "");
        var version = ++_movesVersion;
        if (row is null) { gridMoves.DataSource = new List<StockMovementRow>(); return; }
        try
        {
            var moves = await Task.Run(() => _services.Inventory.Movements(row.ItemId));
            if (version == _movesVersion && !IsDisposed) gridMoves.DataSource = moves;
        }
        catch (Exception ex)
        {
            if (version == _movesVersion && !IsDisposed) lblItemHint.Text = "Couldn't load the movements: " + ex.GetBaseException().Message;
        }
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (_canWrite && UiKit.RowAt<InventoryItemRow>(grid, e.RowIndex) is { IsActive: true } row && StockMovementForm.Open(FindForm()!, _services, row)) RefreshData();
    }

    private void btnAdd_Click(object? sender, EventArgs e) => Edit(null);

    private void btnEdit_Click(object? sender, EventArgs e) { if (Row is { } row) Edit(row.ItemId); }

    private void Edit(Guid? id)
    {
        if (!InventoryItemForm.Open(FindForm()!, _services, id)) return;
        Loading = true;
        try { BindCategories(UiKit.SelectedCode(cboCategory)); }
        finally { Loading = false; }
        RefreshData();
    }

    private void btnMove_Click(object? sender, EventArgs e)
    {
        if (Row is { } row && StockMovementForm.Open(FindForm()!, _services, row)) RefreshData();
    }

    private void btnToggle_Click(object? sender, EventArgs e)
    {
        if (Row is not { } row) return;
        if (!UiKit.Confirm(FindForm(), row.IsActive ? $"Switch \"{row.Item}\" off? It is hidden from the list; its movements are kept." : $"Switch \"{row.Item}\" back on?", "Inventory")) return;
        if (UiKit.Check(FindForm(), _services.Inventory.SetActive(row.ItemId, !row.IsActive), "Inventory")) RefreshData();
    }
}
