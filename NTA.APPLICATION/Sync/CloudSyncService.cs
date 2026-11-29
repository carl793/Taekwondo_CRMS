using System.Net.NetworkInformation;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Sync;

public enum SyncState { NotConfigured, Offline, Synced, Failed }

public sealed class SyncRunReport
{
    public SyncState State { get; init; }
    public int Pushed { get; init; }
    public int Pending { get; init; }
    public string Message { get; init; } = "";
    public DateTime FinishedAtLocal { get; init; } = DateTime.Now;
}

/// <summary>
/// Manual cloud backup ("Sync to cloud"): pushes this branch's local changes through NTA.API
/// with the branch's own key. Local is the source of truth — the app works fully offline, and
/// anything not yet pushed stays pending (SyncedAt IS NULL OR UpdatedAt &gt; SyncedAt) until the
/// next successful run. Inserts, edits and soft deletes all travel the same way.
/// Single writer: Main pushes club-wide tables + its own records; other branches push only
/// their own records (Main's club-wide data reaches them by download — Branch Management).
/// </summary>
public sealed class CloudSyncService
{
    private const int BatchSize = 500;
    private const int MaxBatchesPerTable = 200;

    private readonly CrmsDatabases _databases;
    private readonly CloudApi _cloud;
    private readonly LicenceService _licences;

    public CloudSyncService(CrmsDatabases databases, CloudApi cloud, LicenceService licences)
    {
        _databases = databases;
        _cloud = cloud;
        _licences = licences;
    }

    public bool IsConfigured => _cloud.IsConfigured && _databases.IsActivated;

    public int CountPending()
    {
        using var db = _databases.Branch();
        return SyncEngine.CountPending(db, SyncEngine.PushableTables(db, IsMain));
    }

    public async Task<SyncRunReport> PushAsync(CancellationToken ct = default)
    {
        if (!IsConfigured)
            return new SyncRunReport { State = SyncState.NotConfigured, Pending = SafeCountPending(), Message = "Cloud sync not configured" };
        if (!NetworkInterface.GetIsNetworkAvailable())
            return new SyncRunReport { State = SyncState.Offline, Pending = SafeCountPending(), Message = "No network connection" };

        var key = _licences.SyncKey();
        if (key is null)
            return new SyncRunReport { State = SyncState.NotConfigured, Pending = SafeCountPending(), Message = "This workstation is not activated" };

        var pushed = 0;
        try
        {
            using var db = _databases.Branch();
            foreach (var type in SyncEngine.PushableTables(db, IsMain))
            {
                for (var batch = 0; batch < MaxBatchesPerTable; batch++)
                {
                    var readStarted = DateTime.UtcNow;
                    var rows = SyncEngine.ReadChanges(db, type, BatchSize);
                    if (rows.Count == 0) break;

                    await _cloud.PushAsync(key, type.ClrType.Name, rows.Select(r => SyncEngine.ToRow(type, r)).ToList(), ct);

                    // Only after the cloud confirmed the batch; rows edited meanwhile stay pending.
                    SyncEngine.MarkSynced(db, type, rows.Select(r => SyncEngine.KeyValue(type, r)).ToList(), readStarted);
                    pushed += rows.Count;
                    if (rows.Count < BatchSize) break;
                }
            }
            return new SyncRunReport { State = SyncState.Synced, Pushed = pushed, Pending = SafeCountPending(), Message = "Synced" };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new SyncRunReport { State = SyncState.Offline, Pushed = pushed, Pending = SafeCountPending(), Message = "Cloud unreachable — will retry" };
        }
        catch (CloudApiException ex)
        {
            return new SyncRunReport { State = SyncState.Failed, Pushed = pushed, Pending = SafeCountPending(), Message = ex.Message };
        }
    }

    private bool IsMain => _databases.Identity?.IsMainBranch ?? false;

    private int SafeCountPending()
    {
        try { return CountPending(); } catch { return -1; }
    }
}
