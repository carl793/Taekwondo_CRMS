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
        GridPager.ToStart(this);   // a filtered list starts at page 1 (a reload after an edit keeps its page)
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

    // ---- Keyboard shortcuts (the main window passes them to the open tab) -----------------------

    /// <summary>The page's own Add/New button, in this order of preference (Promotion Tests: New test, not Add athletes).</summary>
    private static readonly string[] NewButtonNames = ["btnNew", "btnRegister", "btnAddLead", "btnAdd", "btnLog", "btnCheckIn"];

    /// <summary>
    /// The button Ctrl+N presses: the page's Add/New button, only while it is shown and enabled, so the
    /// role, plan and read-only locks that hide or disable it also apply to the key.
    /// </summary>
    internal Button? NewButton =>
        NewButtonNames.Select(n => Controls.Find(n, true).FirstOrDefault()).OfType<Button>().FirstOrDefault(b => b.Visible && b.Enabled);

    /// <summary>The page's type-to-search box (Ctrl+F), when it has one that can be used.</summary>
    internal TextBox? SearchBox =>
        Controls.Find("txtSearch", true).OfType<TextBox>().FirstOrDefault(t => t.Visible && t.Enabled);

    /// <summary>
    /// F5 reloads the page; Ctrl+F goes to its search box; Ctrl+N presses its Add/New button;
    /// Esc in the search box clears it. True when the key was used.
    /// </summary>
    public bool HandleShortcut(Keys keys)
    {
        switch (keys)
        {
            case Keys.F5:
                RefreshData();
                return true;
            case Keys.Control | Keys.F when SearchBox is { } search:
                search.Focus();
                search.SelectAll();
                return true;
            case Keys.Control | Keys.N when NewButton is { } button:
                button.PerformClick();
                return true;
            case Keys.Escape when SearchBox is { Focused: true, TextLength: > 0 } search:
                search.Clear();
                return true;
            default:
                return false;
        }
    }

    /// <summary>The keys this page answers to, for its "How this page works" card.</summary>
    public string ShortcutText
    {
        get
        {
            var keys = new List<string> { "F5 reloads the page" };
            if (SearchBox is not null) keys.Add("Ctrl+F goes to the search box (Esc clears it)");
            if (NewButton is { } button) keys.Add($"Ctrl+N: {button.Text.Trim().TrimEnd('.')}");
            keys.Add("F1 opens or closes this card");
            return "Keys: " + string.Join(" · ", keys) + ".";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _debounce.Dispose();
        base.Dispose(disposing);
    }
}
