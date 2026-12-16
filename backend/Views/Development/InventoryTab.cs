using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Inventory (Manager and up): items on the left, the selected item's
/// movements on the right. Version 3 columns: Item · Category · In stock (with a "Reorder" chip) ·
/// Reorder at · Last movement; movements: Date · Type · Qty · After · Reason (who recorded it shows
/// when you point at the row).
/// </summary>
public partial class InventoryTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private Guid? _selected;
    private bool _binding;
    private int _movesVersion;
    private Guid? _movesFor;     // the item whose movements are shown (another item starts at page 1)

    internal InventoryTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Inventory.CanWrite;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.StyleGrid(gridMoves);
        UiKit.Primary(btnMove);
        UiKit.Secondary(btnAdd, btnEdit, btnToggle);
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        lblTitle.ForeColor = lblItem.ForeColor = UiKit.Ink;
        btnAdd.Enabled = _canWrite;

        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(InventoryItemRow.Item), "Item", 34),
            (nameof(InventoryItemRow.Category), "Category", 20),
            (nameof(InventoryItemRow.Stock), "In stock", 20),
            (nameof(InventoryItemRow.Threshold), "Reorder at", 13),
            (nameof(InventoryItemRow.LastMovement), "Last movement", 17));
        grid.CellFormatting += grid_CellFormatting;
        grid.CellPainting += grid_CellPainting;
        GridSkin.Drawn(grid, nameof(InventoryItemRow.Stock));   // the number and its chip keep their column's width
        UiKit.ShortDates(grid, nameof(InventoryItemRow.LastMovement));
        UiKit.ShortDates(gridMoves, nameof(StockMovementRow.Date));
        gridMoves.DataBindingComplete += (_, _) =>
        {
            UiKit.Columns(gridMoves,
                (nameof(StockMovementRow.Date), "Date", 17),
                (nameof(StockMovementRow.Type), "Type", 23),
                (nameof(StockMovementRow.Quantity), "Qty", 10),
                (nameof(StockMovementRow.StockAfter), "After", 11),
                (nameof(StockMovementRow.Reason), "Reason", 39));
            foreach (var name in new[] { nameof(StockMovementRow.Quantity), nameof(StockMovementRow.StockAfter) })
                if (gridMoves.Columns[name] is { } number)
                {
                    number.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    number.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
        };
        gridMoves.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && UiKit.RowAt<StockMovementRow>(gridMoves, e.RowIndex) is { } move)
                e.ToolTipText = (move.Reason.Length > 0 ? move.Reason + Environment.NewLine : "") + $"Recorded by {move.RecordedBy}";
        };
    }

    public override string HelpText =>
        "Stock is the sum of its movements; it is never typed. Record movement adds stock in, a discard, an adjustment or a " +
        "correction, with a reason, and the stock follows.\r\n" +
        "An item at or below its reorder level shows a Reorder chip. Switch off hides an item you no longer stock; its movements are kept.";

    public override string HelpNote => "Double-click an item to record a movement. Point at a movement to read its reason and who recorded it.";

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
                GridPager.Bind(grid, rows);
                if (!GridPager.Reveal(grid, r => ((InventoryItemRow)r).ItemId == _selected) && grid.Rows.Count > 0)
                    grid.CurrentCell = grid.Rows[0].Cells[nameof(InventoryItemRow.Item)];
            }
            finally { _binding = false; }
            var low = rows.Count(r => r.IsLow);
            lblCount.Text = $"{rows.Count} item(s)" + (low > 0 ? $" · {low} to reorder" : "");
            ShowItem();
        });
    }

    /// <summary>The chip beside the stock: "Reorder" when an active item is at or below its level, "Switched off" for a hidden one.</summary>
    private static string? StockChip(InventoryItemRow row) => !row.IsActive ? "Switched off" : row.IsLow ? "Reorder" : null;

    /// <summary>Classic look: the chip's word is written after the number instead.</summary>
    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (Skin.On || e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != nameof(InventoryItemRow.Stock)) return;
        if (UiKit.RowAt<InventoryItemRow>(grid, e.RowIndex) is { } row && StockChip(row) is { } chip)
        {
            e.Value = $"{row.Stock} ({chip.ToLowerInvariant()})";
            e.FormattingApplied = true;
        }
    }

    /// <summary>Skinned look: the number, then the chip in the same cell (clay for Reorder).</summary>
    private void grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (!Skin.On || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null || e.CellStyle is null) return;
        if (grid.Columns[e.ColumnIndex].DataPropertyName != nameof(InventoryItemRow.Stock)) return;
        if (UiKit.RowAt<InventoryItemRow>(grid, e.RowIndex) is not { } row || StockChip(row) is not { } chip) return;
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        // A selected row's text was already drawn by the skin (bold); otherwise draw the cell as usual first.
        if (!e.Handled) e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.Focus);
        var font = selected ? SkinFonts.Records((e.CellStyle.Font ?? grid.Font).SizeInPoints, bold: true) : e.CellStyle.Font ?? grid.Font;
        var text = TextRenderer.MeasureText(e.Graphics, row.Stock, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        var x = e.CellBounds.X + e.CellStyle.Padding.Left + text.Width + Skin.Px(grid, 10);
        GridSkin.ChipAt(grid, e.Graphics, x, e.CellBounds, chip, attention: chip == "Reorder");
        e.Handled = true;
    }

    private InventoryItemRow? Row => UiKit.SelectedRow<InventoryItemRow>(grid);

    private void grid_CurrentCellChanged(object? sender, EventArgs e) { if (!_binding) AfterGrid(ShowItem); }   // after the table's own change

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
        var another = row?.ItemId != _movesFor;
        _movesFor = row?.ItemId;
        if (row is null) { GridPager.Bind(gridMoves, new List<StockMovementRow>(), fromStart: true); return; }
        try
        {
            var moves = await Task.Run(() => _services.Inventory.Movements(row.ItemId));
            if (version == _movesVersion && !IsDisposed) GridPager.Bind(gridMoves, moves, fromStart: another);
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
