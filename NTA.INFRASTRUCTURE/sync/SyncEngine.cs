using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NTA.DOMAIN.Common;

namespace NTA.INFRASTRUCTURE.sync;

/// <summary>
/// Who is writing through sync. The API builds it from the branch's key, never from the request.
/// Null writer = the data owner itself (the Provider Console pushing its own Master).
/// </summary>
public sealed record SyncWriter(Guid BranchId, bool IsMainBranch);

/// <summary>
/// Schema-driven row sync, built on the EF model so new tables and columns sync without
/// hand-written mapping.
///   Client: ReadChanges → (push) → MarkSynced.
///   Server: Apply (upsert by primary key, last-write-wins on UpdatedAt, single-writer checks).
/// Columns marked [LocalOnly] are never sent or overwritten.
/// </summary>
public static class SyncEngine
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ---------------------------------------------------------------- shared helpers

    /// <summary>Sync-tracked tables, parents before children, so foreign keys always resolve in the cloud.</summary>
    public static List<IEntityType> TablesInDependencyOrder(DbContext db)
    {
        var types = db.Model.GetEntityTypes()
            .Where(t => typeof(ISyncTracked).IsAssignableFrom(t.ClrType) && !t.IsOwned())
            .ToList();
        var ordered = new List<IEntityType>();
        var visiting = new HashSet<IEntityType>();

        void Visit(IEntityType t)
        {
            if (ordered.Contains(t) || !visiting.Add(t)) return;
            foreach (var fk in t.GetForeignKeys())
                if (fk.PrincipalEntityType != t && types.Contains(fk.PrincipalEntityType))
                    Visit(fk.PrincipalEntityType);
            ordered.Add(t);
        }

        foreach (var t in types.OrderBy(t => t.ClrType.Name)) Visit(t);
        return ordered;
    }

    /// <summary>
    /// Tables this database pushes: everything sync-tracked, except club-wide (IMainOwned) tables
    /// at a non-main branch — those are Main's, and only arrive here as read-only copies.
    /// </summary>
    public static List<IEntityType> PushableTables(DbContext db, bool isMainBranch) =>
        TablesInDependencyOrder(db)
            .Where(t => isMainBranch || !typeof(IMainOwned).IsAssignableFrom(t.ClrType))
            .ToList();

    private static bool IsLocalOnly(IProperty p) => p.PropertyInfo?.GetCustomAttribute<LocalOnlyAttribute>() is not null;

    private static bool IsSyncedColumn(IProperty p) =>
        p.PropertyInfo is not null && p.Name != nameof(ISyncTracked.SyncedAt) && !IsLocalOnly(p);

    private static IProperty KeyOf(IEntityType type) =>
        type.FindPrimaryKey()?.Properties is { Count: 1 } props && props[0].ClrType == typeof(Guid)
            ? props[0]
            : throw new InvalidOperationException($"{type.ClrType.Name} must have a single Guid primary key to sync.");

    private static readonly MethodInfo ReadMethod = typeof(SyncEngine).GetMethod(nameof(ReadTyped), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo CountMethod = typeof(SyncEngine).GetMethod(nameof(CountTyped), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo LoadMethod = typeof(SyncEngine).GetMethod(nameof(LoadTyped), BindingFlags.NonPublic | BindingFlags.Static)!;

    // ---------------------------------------------------------------- client side

    /// <summary>Rows that need pushing (including soft-deleted ones), oldest first.</summary>
    public static List<object> ReadChanges(DbContext db, IEntityType type, int max) =>
        (List<object>)ReadMethod.MakeGenericMethod(type.ClrType).Invoke(null, [db, max])!;

    public static int CountPending(DbContext db, IEnumerable<IEntityType> tables) =>
        tables.Sum(t => (int)CountMethod.MakeGenericMethod(t.ClrType).Invoke(null, [db])!);

    private static List<object> ReadTyped<T>(DbContext db, int max) where T : class =>
        Pending(db.Set<T>()).OrderBy(e => EF.Property<DateTime>(e, nameof(IAuditable.CreatedAt))).Take(max).ToList<object>();

    private static int CountTyped<T>(DbContext db) where T : class => Pending(db.Set<T>()).Count();

    /// <summary>
    /// How many rows wait for the cloud, and when the oldest of them was last changed (UTC; null when none wait).
    /// One query per table, as <see cref="CountPending"/>.
    /// </summary>
    public static (int Count, DateTime? OldestUtc) PendingSummary(DbContext db, IEnumerable<IEntityType> tables)
    {
        var count = 0;
        DateTime? oldest = null;
        foreach (var table in tables)
        {
            var (n, first) = ((int, DateTime?))SummaryMethod.MakeGenericMethod(table.ClrType).Invoke(null, [db])!;
            count += n;
            if (first is { } d && (oldest is null || d < oldest)) oldest = d;
        }
        return (count, oldest);
    }

    private static readonly MethodInfo SummaryMethod = typeof(SyncEngine).GetMethod(nameof(SummaryTyped), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static (int, DateTime?) SummaryTyped<T>(DbContext db) where T : class
    {
        var row = Pending(db.Set<T>())
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Oldest = g.Min(e => EF.Property<DateTime?>(e, nameof(IAuditable.UpdatedAt))) })
            .FirstOrDefault();
        return row is null ? (0, null) : (row.Count, row.Oldest);
    }

    private static IQueryable<T> Pending<T>(DbSet<T> set) where T : class =>
        set.IgnoreQueryFilters().AsNoTracking().Where(e =>
            EF.Property<DateTime?>(e, nameof(ISyncTracked.SyncedAt)) == null ||
            EF.Property<DateTime?>(e, nameof(IAuditable.UpdatedAt)) > EF.Property<DateTime?>(e, nameof(ISyncTracked.SyncedAt)));

    /// <summary>All synced scalar column values of an entity, by property name.</summary>
    public static Dictionary<string, object?> ToRow(IEntityType type, object entity) =>
        type.GetProperties()
            .Where(IsSyncedColumn)
            .ToDictionary(p => p.Name, p => p.PropertyInfo!.GetValue(entity));

    public static Guid KeyValue(IEntityType type, object entity) => (Guid)KeyOf(type).PropertyInfo!.GetValue(entity)!;

    /// <summary>
    /// Marks pushed rows as synced: SyncedAt = UpdatedAt, but only for rows NOT edited since
    /// they were read (UpdatedAt &lt;= readStartedUtc). A row edited mid-push stays pending and
    /// goes up in the next run. Raw SQL so the audit interceptor doesn't bump UpdatedAt.
    /// </summary>
    public static int MarkSynced(DbContext db, IEntityType type, IReadOnlyList<Guid> ids, DateTime readStartedUtc)
    {
        if (ids.Count == 0) return 0;
        var table = type.GetTableName()!;
        var schema = type.GetSchema() ?? "dbo";
        var key = KeyOf(type).GetColumnName();
        var marked = 0;
        foreach (var chunk in ids.Chunk(500))
        {
            var parameters = new List<object> { readStartedUtc };
            var placeholders = new List<string>();
            foreach (var id in chunk)
            {
                placeholders.Add($"{{{parameters.Count}}}");
                parameters.Add(id);
            }
            var sql = $"UPDATE [{schema}].[{table}] SET [SyncedAt] = [UpdatedAt] " +
                      $"WHERE [UpdatedAt] <= {{0}} AND [{key}] IN ({string.Join(",", placeholders)})";
            marked += db.Database.ExecuteSqlRaw(sql, parameters);
        }
        return marked;
    }

    // ---------------------------------------------------------------- server side

    public sealed class SyncRejectedException(string message) : Exception(message);

    /// <summary>
    /// Upserts one table's rows into the target context in a single SaveChanges (one transaction).
    /// Accepts only sync-tracked entities of THIS context's model, and only known, synced columns.
    /// Single writer: club-wide rows only from the Main branch; day-to-day rows only from the
    /// branch they belong to (checked on the incoming AND the stored row).
    /// </summary>
    public static SyncPushResponse Apply(DbContext db, SyncPushRequest request, SyncWriter? writer)
    {
        var type = db.Model.GetEntityTypes().FirstOrDefault(t =>
                       t.ClrType.Name == request.Entity && typeof(ISyncTracked).IsAssignableFrom(t.ClrType))
                   ?? throw new SyncRejectedException($"Entity '{request.Entity}' can't be synced.");
        var isMainOwned = typeof(IMainOwned).IsAssignableFrom(type.ClrType);
        var isBranchOwned = typeof(IBranchOwned).IsAssignableFrom(type.ClrType);
        if (writer is { IsMainBranch: false } && isMainOwned)
            throw new SyncRejectedException($"{request.Entity} is club-wide data: only the Main branch can send it.");

        var keyProp = KeyOf(type);
        var props = type.GetProperties().Where(p => p.PropertyInfo is not null).ToDictionary(p => p.Name);

        var incoming = new List<(Guid Id, Dictionary<string, object?> Values)>();
        foreach (var row in request.Rows)
        {
            if (!row.TryGetValue(keyProp.Name, out var keyElement))
                throw new SyncRejectedException($"{request.Entity} row is missing its key '{keyProp.Name}'.");
            var values = new Dictionary<string, object?>();
            foreach (var (name, element) in row)
                if (props.TryGetValue(name, out var p) && IsSyncedColumn(p))
                    values[name] = element.Deserialize(p.ClrType, Json);

            if (writer is not null && isBranchOwned &&
                !(values.TryGetValue(nameof(IBranchOwned.BranchId), out var rowBranch) && rowBranch is Guid g && g == writer.BranchId))
                throw new SyncRejectedException($"{request.Entity} row belongs to another branch (or has no BranchId).");

            incoming.Add((keyElement.GetGuid(), values));
        }

        var ids = incoming.Select(r => r.Id).Distinct().ToList();
        var existing = (Dictionary<Guid, object>)LoadMethod.MakeGenericMethod(type.ClrType).Invoke(null, [db, keyProp.Name, ids])!;
        var receivedAt = DateTime.UtcNow;
        var result = new SyncPushResponse();

        foreach (var (id, values) in incoming)
        {
            values[nameof(ISyncTracked.SyncedAt)] = receivedAt;   // cloud copy: when it arrived
            if (existing.TryGetValue(id, out var current))
            {
                if (writer is not null && isBranchOwned && ((IBranchOwned)current).BranchId != writer.BranchId)
                    throw new SyncRejectedException($"{request.Entity} {id} is stored for another branch.");
                var currentUpdated = (DateTime)props[nameof(IAuditable.UpdatedAt)].PropertyInfo!.GetValue(current)!;
                if (values.TryGetValue(nameof(IAuditable.UpdatedAt), out var u) && u is DateTime incomingUpdated && incomingUpdated < currentUpdated)
                {
                    result.SkippedOlder++;
                    continue;
                }
                db.Entry(current).CurrentValues.SetValues(values);
            }
            else
            {
                var entity = Activator.CreateInstance(type.ClrType)!;
                foreach (var (name, value) in values) props[name].PropertyInfo!.SetValue(entity, value);
                db.Add(entity);
                existing[id] = entity;
            }
            result.Applied++;
        }

        db.SaveChanges();
        return result;
    }

    // ---------------------------------------------------------------- download (Lab 3)

    private static readonly MethodInfo PullMethod = typeof(SyncEngine).GetMethod(nameof(PullTyped), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>
    /// Server side of a download: rows whose cloud arrival time (SyncedAt) is at or after <paramref name="sinceUtc"/>,
    /// ordered by (SyncedAt, key), skipping the first <paramref name="skip"/> rows that arrived exactly at sinceUtc
    /// (a pushed batch shares one arrival time, so a time alone can't page through it). Soft-deleted rows are
    /// included, so deletions travel too. <paramref name="excludeBranch"/> leaves out one branch's own rows.
    /// </summary>
    public static (List<Dictionary<string, object?>> Rows, List<DateTime> Cursors, bool HasMore) ReadForPull(
        DbContext db, IEntityType type, DateTime sinceUtc, int skip, Guid? excludeBranch, int max)
    {
        var keyName = KeyOf(type).Name;
        var page = (List<object>)PullMethod.MakeGenericMethod(type.ClrType).Invoke(null, [db, sinceUtc, skip, excludeBranch, keyName, max + 1])!;
        var hasMore = page.Count > max;
        if (hasMore) page.RemoveAt(page.Count - 1);
        var syncedAt = type.FindProperty(nameof(ISyncTracked.SyncedAt))!.PropertyInfo!;
        return (page.Select(e => ToRow(type, e)).ToList(), page.Select(e => (DateTime)syncedAt.GetValue(e)!).ToList(), hasMore);
    }

    private static List<object> PullTyped<T>(DbContext db, DateTime since, int skip, Guid? excludeBranch, string keyName, int take) where T : class
    {
        var query = db.Set<T>().IgnoreQueryFilters().AsNoTracking()
            .Where(e => EF.Property<DateTime?>(e, nameof(ISyncTracked.SyncedAt)) >= since);
        if (excludeBranch is { } own)
            query = query.Where(e => EF.Property<Guid>(e, nameof(IBranchOwned.BranchId)) != own);
        // Rows that arrived exactly at "since" are paged by position (skip); later ones all come after them.
        return query
            .OrderBy(e => EF.Property<DateTime?>(e, nameof(ISyncTracked.SyncedAt)))
            .ThenBy(e => EF.Property<Guid>(e, keyName))
            .Skip(skip).Take(take).ToList<object>();
    }

    /// <summary>The sync-tracked entity type of this model with the given CLR name, or null.</summary>
    public static IEntityType? FindSyncedType(DbContext db, string entity) =>
        db.Model.GetEntityTypes().FirstOrDefault(t => t.ClrType.Name == entity && typeof(ISyncTracked).IsAssignableFrom(t.ClrType) && !t.IsOwned());

    private static Dictionary<Guid, object> LoadTyped<T>(DbContext db, string keyName, List<Guid> ids) where T : class =>
        db.Set<T>().IgnoreQueryFilters()
            .Where(e => ids.Contains(EF.Property<Guid>(e, keyName)))
            .ToList()
            .ToDictionary(e => (Guid)db.Entry(e).Property(keyName).CurrentValue!, e => (object)e);
}
