using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NTA.APPLICATION.Cloud;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Sync;

/// <summary>
/// Lab 3, the download half of a sync (GET api/sync/pull), per table in dependency order:
///   - a non-Main branch receives the club-wide rows Main backed up (staff, branch list, catalogs, configuration);
///   - Main, with branch consolidation, receives the other branches' day-to-day rows as read-only copies.
/// Rows are saved exactly as the cloud holds them (no save rules, the sender's timestamps kept) and marked synced,
/// so they are never pushed back. Each table's cursor (the cloud's arrival time) is kept in SyncCursor, a little
/// behind the API's clock so rows still being written are fetched again next time (saving one again is harmless).
/// </summary>
public sealed class BranchDownload
{
    /// <summary>How far behind the API's clock a stored cursor stays.</summary>
    public static readonly TimeSpan Overlap = TimeSpan.FromMinutes(2);

    private readonly CrmsDatabases _databases;
    private readonly CloudApi _cloud;

    public BranchDownload(CrmsDatabases databases, CloudApi cloud)
    {
        _databases = databases;
        _cloud = cloud;
    }

    /// <summary>The tables this branch downloads (none at a Main branch without consolidation).</summary>
    public static List<IEntityType> Tables(DbContext db, bool isMain, bool consolidation) =>
        SyncEngine.TablesInDependencyOrder(db)
            .Where(t => isMain
                ? consolidation && typeof(IBranchOwned).IsAssignableFrom(t.ClrType)
                : typeof(IMainOwned).IsAssignableFrom(t.ClrType))
            .ToList();

    /// <summary>Downloads every table this branch receives. Returns the number of rows saved.</summary>
    public async Task<int> PullAsync(string key, bool isMain, bool consolidation, CancellationToken ct = default)
    {
        var total = 0;
        using var local = _databases.BranchForSync();
        foreach (var type in Tables(local, isMain, consolidation))
        {
            var name = type.ClrType.Name;
            var stored = local.SyncCursors.AsNoTracking().FirstOrDefault(c => c.Entity == name);
            var since = stored?.SinceUtc ?? DateTime.MinValue;
            var skip = 0;
            DateTime serverTime;
            while (true)
            {
                var page = await _cloud.PullAsync(key, name, since, skip, ct);
                serverTime = page.ServerTimeUtc;
                if (page.Rows.Count > 0)
                {
                    SyncEngine.Apply(local, new SyncPushRequest { Entity = name, Rows = page.Rows }, writer: null);
                    local.ChangeTracker.Clear();
                    // Synced at their own UpdatedAt, so they never count as local changes to push, even when the
                    // sending PC's clock was ahead of this one.
                    var key0 = type.FindPrimaryKey()!.Properties[0].Name;
                    SyncEngine.MarkSynced(local, type, page.Rows.Select(r => r[key0].GetGuid()).ToList(), DateTime.MaxValue);
                    total += page.Rows.Count;
                    var last = page.Cursors[^1];
                    var atLast = page.Cursors.Count(c => c == last);
                    skip = last == since ? skip + atLast : atLast;
                    since = last;
                }
                if (!page.HasMore || page.Rows.Count == 0) break;
            }
            // Keep the cursor a little behind the API's clock: a push still being written may carry an earlier time.
            var safe = DateTime.SpecifyKind(serverTime, DateTimeKind.Unspecified) - Overlap;
            var keep = since < safe ? since : safe;
            if (stored is null) local.SyncCursors.Add(new SyncCursor { Entity = name, SinceUtc = keep, UpdatedAt = DateTime.UtcNow });
            else
            {
                local.SyncCursors.Attach(stored);
                stored.SinceUtc = keep;
                stored.UpdatedAt = DateTime.UtcNow;
            }
            local.SaveChanges();
            local.ChangeTracker.Clear();
        }
        return total;
    }
}
