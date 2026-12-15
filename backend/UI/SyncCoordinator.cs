using NTA.APPLICATION.Services;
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
    private readonly PhotoService? _photos;
    private int _running;

    /// <param name="photos">Uploads photos taken here while offline before the rows are backed up (the athlete row then carries the address).</param>
    public SyncCoordinator(CloudSyncService sync, PhotoService? photos = null)
    {
        _sync = sync;
        _photos = photos;
    }

    public bool IsConfigured => _sync.IsConfigured;
    public bool IsRunning => _running == 1;

    public event Action? Started;
    public event Action<SyncRunReport>? Completed;
    /// <summary>The changes not yet backed up; null when they couldn't be counted (the button still works).</summary>
    public event Action<PendingChanges?>? PendingCounted;

    /// <summary>One cheap, read-only count of local changes not yet backed up, with the oldest one's time (e.g. at startup).</summary>
    public async void CountPending()
    {
        PendingChanges? pending;
        try { pending = await Task.Run(_sync.PendingSummary); }
        catch { pending = null; }
        PendingCounted?.Invoke(pending);
    }

    public async void RunNow()
    {
        if (Interlocked.Exchange(ref _running, 1) == 1) return;
        Started?.Invoke();
        SyncRunReport report;
        try
        {
            string? photos = null;
            if (_photos is not null)
            {
                try { photos = await Task.Run(() => _photos.UploadPendingAsync()); }
                catch (Exception ex) { photos = "offline photos not uploaded: " + ex.GetBaseException().Message; }
            }
            report = await Task.Run(() => _sync.SyncAsync());   // push, then download, then the licence (Lab 3)
            if (photos is not null)
                report = new SyncRunReport
                {
                    State = report.State, Pushed = report.Pushed, Downloaded = report.Downloaded, Pending = report.Pending,
                    Message = report.Message + " · " + photos, FinishedAtLocal = report.FinishedAtLocal
                };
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
