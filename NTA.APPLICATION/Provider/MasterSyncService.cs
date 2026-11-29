using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Provider;

public sealed record MasterSyncReport(bool Succeeded, int Pushed, int Pending, string Message);

/// <summary>
/// "Sync Master to cloud": pushes the local Master's changes (tenants, subscriptions, branches,
/// keys, tier library, provider log) to the cloud Master that NTA.API reads — the same
/// changed-rows engine the clubs use (last-write-wins on UpdatedAt; rows edited mid-push stay
/// pending). The provider owns both databases, so this goes direct, not through the API.
/// The cloud Master's schema is brought up to date first.
/// </summary>
public sealed class MasterSyncService
{
    private const int BatchSize = 500;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly MasterDatabases _databases;

    public MasterSyncService(MasterDatabases databases) => _databases = databases;

    public bool IsConfigured => _databases.HasCloud;

    public int CountPending()
    {
        using var local = _databases.Local();
        return SyncEngine.CountPending(local, SyncEngine.TablesInDependencyOrder(local));
    }

    public MasterSyncReport PushToCloud()
    {
        if (!IsConfigured) return new(false, 0, SafeCount(), "The cloud Master connection (MasterCloud) is not configured.");
        var pushed = 0;
        try
        {
            using var local = _databases.Local();
            using var cloud = _databases.CloudForSync();
            cloud.Database.Migrate();

            foreach (var type in SyncEngine.TablesInDependencyOrder(local))
            {
                while (true)
                {
                    var readStarted = DateTime.UtcNow;
                    var rows = SyncEngine.ReadChanges(local, type, BatchSize);
                    if (rows.Count == 0) break;

                    var request = new SyncPushRequest
                    {
                        Entity = type.ClrType.Name,
                        Rows = rows.Select(r => SyncEngine.ToRow(type, r)
                                .ToDictionary(kv => kv.Key, kv => JsonSerializer.SerializeToElement(kv.Value, Json)))
                            .ToList()
                    };
                    SyncEngine.Apply(cloud, request, writer: null);   // the owner pushing its own data
                    cloud.ChangeTracker.Clear();
                    SyncEngine.MarkSynced(local, type, rows.Select(r => SyncEngine.KeyValue(type, r)).ToList(), readStarted);
                    pushed += rows.Count;
                    if (rows.Count < BatchSize) break;
                }
            }
            return new(true, pushed, SafeCount(), pushed == 0 ? "Cloud Master already up to date." : $"Pushed {pushed} change(s) to the cloud Master.");
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or Microsoft.Data.SqlClient.SqlException or SyncEngine.SyncRejectedException)
        {
            return new(false, pushed, SafeCount(), "Sync stopped: " + ex.GetBaseException().Message);
        }
    }

    private int SafeCount()
    {
        try { return CountPending(); } catch { return -1; }
    }
}
