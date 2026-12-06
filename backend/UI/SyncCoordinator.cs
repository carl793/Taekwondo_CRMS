using NTA.APPLICATION.Sync;

namespace NTA_CRMS.UI;

/// <summary>
/// Manual cloud backup: the push runs ONLY when staff click "Sync to cloud" (no timer, no
/// automatic run on reconnect). Work happens off the UI thread and never runs twice at once.
/// Everything is always saved locally first, so nothing is lost between backups.
/// </summary>
internal sealed class SyncCoordinator
{
    private readonly CloudSyncService _sync;
    private int _running;

    public SyncCoordinator(CloudSyncService sync) => _sync = sync;

    public bool IsConfigured => _sync.IsConfigured;
    public bool IsRunning => _running == 1;

    public event Action? Started;
    public event Action<SyncRunReport>? Completed;
    public event Action<int>? PendingCounted;

    /// <summary>One cheap, read-only count of local changes not yet backed up (e.g. at startup).</summary>
    public async void CountPending()
    {
        try
        {
            var pending = await Task.Run(_sync.CountPending);
            PendingCounted?.Invoke(pending);
        }
        catch
        {
            PendingCounted?.Invoke(-1);   // unknown; the button still works
        }
    }

    public async void RunNow()
    {
        if (Interlocked.Exchange(ref _running, 1) == 1) return;
        Started?.Invoke();
        SyncRunReport report;
        try
        {
            report = await Task.Run(() => _sync.SyncAsync());   // push, then download, then the licence (Lab 3)
        }
        catch (Exception ex)
        {
            report = new SyncRunReport { State = SyncState.Failed, Pending = -1, Message = ex.GetBaseException().Message };
        }
        finally
        {
            Interlocked.Exchange(ref _running, 0);
        }
        Completed?.Invoke(report);
    }
}
