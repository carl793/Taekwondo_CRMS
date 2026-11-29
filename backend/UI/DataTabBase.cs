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
        RefreshData();
    }

    /// <summary>Populate filter dropdowns (once).</summary>
    protected virtual void InitializeFilters() { }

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
            if (version == _loadVersion && !IsDisposed) UseWaitCursor = false;
        }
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
