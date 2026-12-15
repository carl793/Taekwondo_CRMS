using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// "Opening..." while a dialog's data is read in the background (<see cref="Opening.Load{T}"/>). It appears only
/// when the read takes longer than a moment, closes itself as soon as the data is there, and keeps the window
/// behind it painted (SQL Server waiting for memory used to freeze the whole window instead). After 3 seconds it
/// says the database is slow. Cancel gives up waiting: the dialog doesn't open, and the read is left to finish
/// on its own and dropped (reads only; nothing is saved).
/// </summary>
public partial class OpeningForm : Form
{
    private readonly Task _task;
    private readonly System.Windows.Forms.Timer _slow = new() { Interval = 3000 };

    internal OpeningForm(Task task, string what)
    {
        _task = task;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.Secondary(btnCancel);
        lblWhat.Text = what;
        lblSlow.Visible = false;
        _slow.Tick += (_, _) =>
        {
            _slow.Stop();
            lblSlow.Visible = true;
        };
        Shown += (_, _) =>
        {
            pnlSpin.UseWaitCursor = true;
            Spinner.Begin(pnlSpin);
            _slow.Start();
            _task.ContinueWith(_ =>
            {
                try { if (IsHandleCreated && !IsDisposed) BeginInvoke(Done); }
                catch (InvalidOperationException) { /* closed meanwhile */ }
            }, TaskScheduler.Default);
            if (_task.IsCompleted) Done();
        };
        FormClosed += (_, _) =>
        {
            _slow.Dispose();
            Spinner.End(pnlSpin);
        };
    }

    /// <summary>The data is there: close with OK (unless Cancel came first).</summary>
    private void Done()
    {
        if (IsDisposed || DialogResult != DialogResult.None) return;
        DialogResult = DialogResult.OK;
    }
}
