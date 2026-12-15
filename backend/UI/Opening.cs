using System.Diagnostics.CodeAnalysis;
using NTA_CRMS.Dialogs;

namespace NTA_CRMS.UI;

/// <summary>
/// Reads what a dialog needs before it opens, on a background thread, so a slow database never freezes the
/// window. A read that finishes within 150 ms opens the dialog as before, with nothing in between; a slower
/// one shows "Opening..." (<see cref="OpeningForm"/>) with a Cancel button. The dialog itself is still built
/// and shown on the screen's thread, with the data handed to it.
/// Rule: the read must only read (no saving), and it must not touch any control.
/// </summary>
internal static class Opening
{
    private const int QuickMs = 150;

    /// <summary>
    /// Runs <paramref name="load"/> in the background and waits for it without freezing the window.
    /// False when the person cancelled the wait (then the dialog must not open). An error in the read comes
    /// out here, as it did when the read ran on the screen's thread.
    /// </summary>
    public static bool Load<T>(IWin32Window? owner, Func<T> load, [MaybeNullWhen(false)] out T value, string what = "Opening...")
    {
        var task = Task.Run(load);
        try { task.Wait(QuickMs); }
        catch (AggregateException) { /* comes out below */ }
        if (!task.IsCompleted)
        {
            using var wait = new OpeningForm(task, what);
            if (wait.ShowDialog(owner) != DialogResult.OK)
            {
                // Given up: whatever the read ends with is dropped (and observed, so it is never logged as unhandled).
                task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                value = default;
                return false;
            }
        }
        value = task.GetAwaiter().GetResult();
        return true;
    }
}
