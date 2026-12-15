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
    /// <summary>Lab 3: rows received from the club's cloud database (Main's data at a branch; branches' copies at Main).</summary>
    public int Downloaded { get; init; }
    public int Pending { get; init; }
    public string Message { get; init; } = "";
    public DateTime FinishedAtLocal { get; init; } = DateTime.Now;
}

/// <summary>
/// Changes on this PC that the cloud doesn't have yet: how many, and when the oldest of them was made (UTC).
/// The sidebar's backup line and the reminder at log-out are worded from it.
/// </summary>
public sealed record PendingChanges(int Count, DateTime? OldestUtc)
{
    /// <summary>A backup is overdue when a change has waited this long.</summary>
    public static readonly TimeSpan OverdueAfter = TimeSpan.FromDays(1);

    public bool IsOverdue(DateTime nowUtc) => Count > 0 && OldestUtc is { } o && nowUtc - o >= OverdueAfter;

    /// <summary>"1 change" / "1,234 changes".</summary>
    public string Changes => Count == 1 ? "1 change" : $"{Count:#,##0} changes";

    /// <summary>The sidebar line: up to date, waiting since today, or not backed up for N days.</summary>
    public string Line(DateTime nowUtc)
    {
        if (Count <= 0) return "Cloud backup: up to date";
        if (!IsOverdue(nowUtc)) return $"Cloud backup: {Changes} not backed up";
        var days = (int)Math.Floor((nowUtc - OldestUtc!.Value).TotalDays);
        return $"Not backed up for {days} day{(days == 1 ? "" : "s")}: {Changes}";
    }
}

/// <summary>
/// Manual cloud backup ("Sync to cloud"): pushes this branch's local changes through NTA.API
/// with the branch's own key. Local is the source of truth — the app works fully offline, and
/// anything not yet pushed stays pending (SyncedAt IS NULL OR UpdatedAt &gt; SyncedAt) until the
/// next successful run. Inserts, edits and soft deletes all travel the same way.
/// Single writer: Main pushes club-wide tables + its own records; other branches push only
/// their own records. Lab 3: SyncAsync then downloads (BranchDownload) and refreshes the licence.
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

    /// <summary>The changes waiting for the cloud, with the oldest one's time (read-only, one query per table).</summary>
    public PendingChanges PendingSummary()
    {
        using var db = _databases.Branch();
        var (count, oldest) = SyncEngine.PendingSummary(db, SyncEngine.PushableTables(db, IsMain));
        return new PendingChanges(count, oldest);
    }

    public int CountPending()
    {
        using var db = _databases.Branch();
        return SyncEngine.CountPending(db, SyncEngine.PushableTables(db, IsMain));
    }

    /// <summary>
    /// Lab 3, the Sync button: refresh the licence (plan, features, and at Main the club's branch list, so a new branch
    /// is backed up in the same run), push this branch's changes, then download what this branch receives.
    /// A failed licence check or download doesn't undo the push.
    /// </summary>
    public async Task<SyncRunReport> SyncAsync(CancellationToken ct = default)
    {
        var refresh = IsConfigured ? await _licences.RefreshAsync(ct) : null;
        var push = await PushAsync(ct);
        if (push.State != SyncState.Synced) return push;
        var key = _licences.SyncKey()!;
        try
        {
            var licence = _licences.LoadLocal();
            var consolidation = licence is { IsMainBranch: true } && licence.ToSnapshot().GrantedFeatures.Contains(NTA.DOMAIN.Licensing.Features.Consolidation);
            var download = new BranchDownload(_databases, _cloud);
            var downloaded = await download.PullAsync(key, IsMain, consolidation, ct);
            var note = "";
            // Lab 3: a new branch's own Admin, created at its set-up, becomes one of Main's staff accounts.
            if (IsMain && licence is not null)
            {
                var (adopted, heldBack) = await download.AdoptBranchStaffAsync(key, licence.BranchId, ct);
                downloaded += adopted;
                if (adopted > 0) note += $"; {adopted} new branch staff account(s) added to People";
                if (heldBack > 0) note += $"; {heldBack} branch staff account(s) not taken in yet (branch not listed, or email already used here)";
            }
            return new SyncRunReport
            {
                State = SyncState.Synced, Pushed = push.Pushed, Downloaded = downloaded, Pending = SafeCountPending(),
                Message = "Synced" + note + (refresh is null or { Refreshed: true } ? "" : " (" + refresh.Message + ")")
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new SyncRunReport { State = SyncState.Offline, Pushed = push.Pushed, Pending = SafeCountPending(), Message = "Backed up, but the download couldn't finish: cloud unreachable" };
        }
        catch (CloudApiException ex)
        {
            return new SyncRunReport { State = SyncState.Failed, Pushed = push.Pushed, Pending = SafeCountPending(), Message = "Backed up, but the download was refused: " + ex.Message };
        }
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
