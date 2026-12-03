namespace NTA_CRMS.UI;

/// <summary>
/// Base for the list tabs. Gives each tab:
///  • background loading (LoadAsync): database work runs off the UI thread, so a slow query
///    can never freeze the window; results from an older, superseded load are discarded;
///  • a debounced reload for type-to-search boxes;
///  • a guard so filter combos being filled during setup don't trigger a burst of queries.
/// </summary>
public class DataTabBase : UserControl
{
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private bool _initialized;
    private int _loadVersion;

    /// <summary>True while filters are being populated; reload requests are ignored.</summary>
    protected bool Loading { get; set; }

    public DataTabBase()
    {
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            RefreshData();
        };
        BackColor = UiKit.Canvas;
        Padding = new Padding(0, 8, 0, 0);
    }

    /// <summary>Called by the module the first time the tab is shown, and every time it is re-selected.</summary>
    public void Activate()
    {
        if (!_initialized)
        {
            Loading = true;
            try { InitializeFilters(); }
            finally { Loading = false; }
            _initialized = true;
        }
        else Reactivated();
        RefreshData();
    }

    /// <summary>Runs each time the tab is shown again (the first time runs <see cref="InitializeFilters"/> instead).</summary>
    protected virtual void Reactivated() { }

    /// <summary>Populate filter dropdowns (once).</summary>
    protected virtual void InitializeFilters() { }

    /// <summary>
    /// How this page works: shown in the card the "?" beside the page title opens. Null when the module's
    /// description is enough (the card then shows that).
    /// </summary>
    public virtual string? HelpText => null;

    /// <summary>A quieter line under <see cref="HelpText"/>, for a detail such as how a filter reads its dates.</summary>
    public virtual string? HelpNote => null;

    /// <summary>Raised when the help changed after a load (a note that reports the club's own settings).</summary>
    public event EventHandler? HelpChanged;

    protected void OnHelpChanged() => HelpChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Starts the page's main task (the dashboard's quick actions). False when the page has none.</summary>
    public virtual bool StartMainAction() => false;

    /// <summary>Re-query the service and rebind the grid (use LoadAsync).</summary>
    public virtual void RefreshData() { }

    /// <summary>
    /// Runs <paramref name="load"/> on a background thread, then <paramref name="bind"/> on the UI
    /// thread. Read every control value (filters) BEFORE calling — never inside <paramref name="load"/>.
    /// </summary>
    protected async void LoadAsync<T>(Func<T> load, Action<T> bind)
    {
        var version = ++_loadVersion;
        UseWaitCursor = true;
        Theme.Spinner.Begin(this);   // shown only if the load takes longer than 180 ms
        try
        {
            var result = await Task.Run(load);
            if (version != _loadVersion || IsDisposed) return;   // a newer load superseded this one
            bind(result);
        }
        catch (Exception ex)
        {
            if (version == _loadVersion && !IsDisposed)
                MessageBox.Show(FindForm(), "Couldn't load the list:\n\n" + ex.GetBaseException().Message,
                    "NTA Athlete CRMS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (version == _loadVersion && !IsDisposed)
            {
                UseWaitCursor = false;
                Theme.Spinner.End(this);
            }
        }
    }

    private readonly HashSet<Action> _afterGrid = new();

    /// <summary>
    /// Runs <paramref name="update"/> once a table has finished changing its current row. Use it for
    /// anything a table's CurrentCellChanged / SelectionChanged does to other controls: disabling the button
    /// that has the focus while the table is still changing its row moves the focus into the table, which
    /// then tries to change its row again (InvalidOperationException "reentrant call to the
    /// SetCurrentCellAddressCore function"; Angga, 2026-11-30, At-Risk → Log action, after the list reloaded).
    /// Several changes in a row run the same update once.
    /// </summary>
    protected void AfterGrid(Action update)
    {
        if (IsDisposed) return;
        if (!IsHandleCreated)
        {
            update();
            return;
        }
        if (!_afterGrid.Add(update)) return;
        BeginInvoke(() =>
        {
            _afterGrid.Remove(update);
            if (!IsDisposed) update();
        });
    }

    /// <summary>Hook filter controls' change events here.</summary>
    protected void FilterChanged(object? sender, EventArgs e)
    {
        if (Loading) return;
        if (sender is TextBox)
        {
            _debounce.Stop();
            _debounce.Start();
        }
        else
        {
            RefreshData();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _debounce.Dispose();
        base.Dispose(disposing);
    }
}
