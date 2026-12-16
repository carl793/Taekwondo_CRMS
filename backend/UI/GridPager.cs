using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NTA_CRMS.UI;

/// <summary>
/// QA round (2026-12-16): a list shows at most ten rows at a time, with « ‹ Page 3 of 13 › » under it instead of an
/// endless scroll. The strip is added under the table by code, so no screen's designer file changes: below a docked
/// table it is docked too, under an anchored one it is placed and anchored the same way.
/// The table is bound to the page shown; the whole list stays here, so a tab's counts, "select all matching", the
/// column widths (GridSkin) and finding a kept row (<see cref="Reveal"/>) still work on every row, not only one page.
/// Filters start the list again at page 1 (<see cref="ToStart"/>); a reload after an edit keeps the page.
/// </summary>
internal sealed class GridPager : Panel
{
    public const int PageSize = 10;

    private static readonly ConditionalWeakTable<DataGridView, GridPager> Pagers = new();

    private readonly DataGridView _grid;
    private readonly Button _first, _previous, _next, _last;
    private readonly Label _page, _range;
    private readonly ToolTip _tips = new();
    private IList _all = Array.Empty<object>();
    private object? _shown;                 // the BindingList<T> the table is bound to (refilled for each page)
    private Action<int>? _fill;             // fills it with the rows from an index
    private int _index;                     // the page shown, from 0
    private bool _toStart;                  // the next list starts at page 1 (a filter changed)

    /// <summary>Raised after another page is shown and its first row selected (the athlete cards follow it; Payments clears it).</summary>
    public event Action? PageChanged;

    private GridPager(DataGridView grid)
    {
        _grid = grid;
        Name = grid.Name + "Pager";
        TabStop = false;
        BackColor = Color.Transparent;
        Height = StripHeight(grid);
        _first = Arrow("«", "First page", () => Go(0));
        _previous = Arrow("‹", "Previous page", () => Go(_index - 1));
        _next = Arrow("›", "Next page", () => Go(_index + 1));
        _last = Arrow("»", "Last page", () => Go(Pages - 1));
        _page = new Label { AutoSize = true, Name = Name + "Page", Text = "Page 1 of 1", Font = new Font(grid.Font, FontStyle.Bold), ForeColor = UiKit.Ink, BackColor = Color.Transparent };
        _range = new Label { AutoSize = true, Name = Name + "Range", Text = "", ForeColor = UiKit.Muted, BackColor = Color.Transparent };
        Controls.AddRange([_range, _first, _previous, _page, _next, _last]);
        UiKit.Secondary(_first, _previous, _next, _last);
        Layout += (_, _) => Arrange();
        Place();
        ShowState();
        grid.Disposed += (_, _) => _tips.Dispose();
    }

    private Button Arrow(string text, string tip, Action go)
    {
        var b = new Button
        {
            Text = text, Name = Name + tip.Replace(" ", ""), AccessibleName = tip, TabStop = true,
            Size = new Size(Theme.Skin.Px(_grid, 36), Theme.Skin.Px(_grid, 28)),
            Font = new Font(_grid.Font.FontFamily, 10.5f, FontStyle.Bold), UseMnemonic = false
        };
        b.Click += (_, _) => go();
        _tips.SetToolTip(b, tip);
        return b;
    }

    /// <summary>Docked under a docked table (above the panels docked below it), or placed under an anchored one.</summary>
    private void Place()
    {
        var parent = _grid.Parent ?? throw new InvalidOperationException("Attach the pager once the table is on its screen.");
        if (_grid.Dock == DockStyle.Fill)
        {
            Dock = DockStyle.Bottom;
            parent.Controls.Add(this);
            // Docking runs from the last control to the first: just after the filled controls, the strip is docked
            // after every other bottom panel, so it sits directly under the table.
            var lastFill = parent.Controls.Cast<Control>().Where(c => c != this && c.Dock == DockStyle.Fill).Max(c => parent.Controls.GetChildIndex(c));
            parent.Controls.SetChildIndex(this, lastFill + 1);
            return;
        }
        _grid.Height -= Height;
        Bounds = new Rectangle(_grid.Left, _grid.Bottom, _grid.Width, Height);
        var sides = _grid.Anchor & (AnchorStyles.Left | AnchorStyles.Right);
        Anchor = sides | ((_grid.Anchor & AnchorStyles.Bottom) != 0 ? AnchorStyles.Bottom : AnchorStyles.Top);
        parent.Controls.Add(this);
        parent.Controls.SetChildIndex(this, parent.Controls.GetChildIndex(_grid));
    }

    /// <summary>The range on the left; « ‹ Page 3 of 13 › » on the right.</summary>
    private void Arrange()
    {
        var gap = Theme.Skin.Px(this, 6);
        var middle = Height / 2;
        var x = ClientSize.Width;
        foreach (var c in new Control[] { _last, _next, _page, _previous, _first })
        {
            x -= c.Width;
            c.Location = new Point(x, middle - c.Height / 2);
            x -= gap;
        }
        _range.Location = new Point(Theme.Skin.Px(this, 2), middle - _range.Height / 2);
    }

    // ---- Public API --------------------------------------------------------------------------

    /// <summary>The strip's height (it is taken from the table's height under an anchored table).</summary>
    public static int StripHeight(Control near) => Theme.Skin.Px(near, 38);

    /// <summary>The table's pager, added under it the first time it is asked for.</summary>
    public static GridPager For(DataGridView grid) => Pagers.GetValue(grid, g => new GridPager(g));

    /// <summary>
    /// Shows <paramref name="rows"/> one page at a time: the page is kept (a reload after an edit), unless a filter changed
    /// or <paramref name="fromStart"/> (another list in the same table, e.g. another event's participants).
    /// </summary>
    public static void Bind<T>(DataGridView grid, IEnumerable<T> rows, bool fromStart = false)
    {
        var pager = For(grid);
        if (fromStart) pager._toStart = true;
        pager.Show(rows as List<T> ?? rows.ToList());
    }

    /// <summary>Every row of a paged table (null when the table isn't paged).</summary>
    public static IList? AllRows(DataGridView grid) => Pagers.TryGetValue(grid, out var pager) ? pager._all : null;

    /// <summary>The next list of every paged table inside <paramref name="scope"/> starts at page 1.</summary>
    public static void ToStart(Control? scope)
    {
        if (scope is null) return;
        foreach (var grid in Grids(scope))
            if (Pagers.TryGetValue(grid, out var pager)) pager._toStart = true;
    }

    /// <summary>The same, for the tab or dialog <paramref name="control"/> is on (a pill or a date range changed).</summary>
    public static void ToStartNear(Control control)
    {
        Control? scope = control;
        while (scope is not null && scope is not DataTabBase && scope is not Form) scope = scope.Parent;
        ToStart(scope);
    }

    /// <summary>Turns to the page with the first row that matches, and selects it. False when no row matches.</summary>
    public static bool Reveal(DataGridView grid, Func<object, bool> match)
    {
        if (!Pagers.TryGetValue(grid, out var pager)) return false;
        var at = -1;
        for (var i = 0; i < pager._all.Count; i++)
            if (pager._all[i] is { } row && match(row)) { at = i; break; }
        if (at < 0) return false;
        if (at / PageSize != pager._index) pager.Go(at / PageSize);
        var r = at % PageSize;
        if (r < grid.Rows.Count && grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible) is { } column)
            grid.CurrentCell = grid.Rows[r].Cells[column.Index];
        return true;
    }

    /// <summary>The rows on the page shown.</summary>
    public IEnumerable<T> Current<T>() => _all.Cast<T>().Skip(_index * PageSize).Take(PageSize);

    public int Count => _all.Count;
    public int Pages => Math.Max(1, (_all.Count + PageSize - 1) / PageSize);
    /// <summary>The page shown, from 1.</summary>
    public int PageNumber => _index + 1;

    // ---- Paging ------------------------------------------------------------------------------

    private void Show<T>(List<T> rows)
    {
        _all = rows;
        if (_shown is not BindingList<T> page || !ReferenceEquals(_grid.DataSource, page))
        {
            // One list per row type, refilled for each page: the table keeps its columns (no new data source).
            page = new BindingList<T> { AllowNew = false, AllowRemove = false };
            _shown = page;
            _grid.DataSource = page;
        }
        var shown = page;
        _fill = start =>
        {
            shown.RaiseListChangedEvents = false;
            shown.Clear();
            for (var i = start; i < Math.Min(rows.Count, start + PageSize); i++) shown.Add(rows[i]);
            shown.RaiseListChangedEvents = true;
            shown.ResetBindings();
        };
        if (_toStart) _index = 0;
        _toStart = false;
        _index = Math.Clamp(_index, 0, Pages - 1);
        _fill(_index * PageSize);
        ShowState();
    }

    private void Go(int index)
    {
        index = Math.Clamp(index, 0, Pages - 1);
        if (index == _index && _fill is not null && _grid.Rows.Count > 0) return;
        _index = index;
        _fill?.Invoke(_index * PageSize);
        ShowState();
        if (_grid.Visible && _grid.Rows.Count > 0 && _grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible) is { } column)
            _grid.CurrentCell = _grid.Rows[0].Cells[column.Index];
        PageChanged?.Invoke();
    }

    private void ShowState()
    {
        var count = _all.Count;
        _page.Text = $"Page {_index + 1} of {Pages}";
        var from = count == 0 ? 0 : _index * PageSize + 1;
        var to = Math.Min(count, (_index + 1) * PageSize);
        _range.Text = count == 0 ? "Nothing to show" : $"Showing {from:#,##0}–{to:#,##0} of {count:#,##0}";
        _first.Enabled = _previous.Enabled = _index > 0;
        _next.Enabled = _last.Enabled = _index < Pages - 1;
        PerformLayout();
    }

    private static IEnumerable<DataGridView> Grids(Control scope)
    {
        foreach (Control c in scope.Controls)
        {
            if (c is DataGridView grid) yield return grid;
            foreach (var inner in Grids(c)) yield return inner;
        }
    }
}
