namespace NTA_CRMS.UI;

/// <summary>
/// Turns a grid into a checkbox list over typed rows. The selection lives in a set of ids, so it
/// survives filtering, sorting, reloading and paging, and two people with the same name are never mixed up.
/// The list is shown ten rows a page (GridPager); "select all" ticks every row of the list, on every page.
/// </summary>
internal sealed class PickGrid<T> where T : class
{
    private const string PickColumn = "colPick";
    private readonly DataGridView _grid;
    private readonly Func<T, Guid> _id;
    private readonly Func<T, bool> _canPick;

    public PickGrid(DataGridView grid, Func<T, Guid> id, Func<T, bool>? canPick = null)
    {
        _grid = grid;
        _id = id;
        _canPick = canPick ?? (_ => true);
        UiKit.StyleGrid(grid);
        grid.CellFormatting += Formatting;
        grid.CellContentClick += (_, e) => { if (e.ColumnIndex >= 0 && grid.Columns[e.ColumnIndex].Name == PickColumn) Toggle(e.RowIndex); };
        grid.CellDoubleClick += (_, e) => { if (e.ColumnIndex >= 0 && grid.Columns[e.ColumnIndex].Name != PickColumn) Toggle(e.RowIndex); };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space || grid.CurrentRow is null) return;
            Toggle(grid.CurrentRow.Index);
            e.Handled = true;
        };
    }

    public HashSet<Guid> Picked { get; } = new();

    /// <summary>Raised after the selection changed.</summary>
    public event Action? Changed;

    /// <summary>Asked before a row is ticked (e.g. for a reason); false leaves it unticked.</summary>
    public Func<T, bool>? BeforePick { get; set; }

    public List<T> Rows { get; private set; } = new();

    public void Bind(List<T> rows)
    {
        Rows = rows;
        GridPager.Bind(_grid, rows);
        if (_grid.Columns[PickColumn] is null)
            _grid.Columns.Insert(0, new DataGridViewCheckBoxColumn
            {
                Name = PickColumn, HeaderText = "", Width = 34, AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable, Resizable = DataGridViewTriState.False
            });
        _grid.Columns[PickColumn]!.DisplayIndex = 0;
        _grid.Invalidate();
    }

    /// <summary>Ticks every row of the list (all pages) that can be picked.</summary>
    public void PickAllShown(Func<T, bool>? where = null)
    {
        foreach (var row in Rows.Where(r => _canPick(r) && (where?.Invoke(r) ?? true))) Picked.Add(_id(row));
        Refresh();
    }

    public void Clear()
    {
        Picked.Clear();
        Refresh();
    }

    public void Refresh()
    {
        _grid.Invalidate();
        Changed?.Invoke();
    }

    private void Toggle(int rowIndex)
    {
        if (UiKit.RowAt<T>(_grid, rowIndex) is not { } row) return;
        var id = _id(row);
        if (!Picked.Remove(id))
        {
            if (!_canPick(row)) return;
            if (BeforePick is not null && !BeforePick(row)) return;
            Picked.Add(id);
        }
        Refresh();
    }

    private void Formatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (UiKit.RowAt<T>(_grid, e.RowIndex) is not { } row) return;
        if (_grid.Columns[e.ColumnIndex].Name == PickColumn) e.Value = Picked.Contains(_id(row));
        else if (!_canPick(row) && e.CellStyle is not null) e.CellStyle.ForeColor = UiKit.Muted;
    }
}
