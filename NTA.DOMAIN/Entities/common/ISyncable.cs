namespace NTA.DOMAIN.Common;

/// <summary>
/// Row is pushed to the cloud by the sync service. A row needs pushing when
/// SyncedAt IS NULL OR UpdatedAt &gt; SyncedAt. After a successful push the client sets
/// SyncedAt = UpdatedAt (raw SQL, so UpdatedAt is not bumped).
/// </summary>
public interface ISyncTracked : IAuditable
{
    DateTime? SyncedAt { get; set; }
}

/// <summary>Sync-tracked and soft-deleted (a hard delete could never reach the cloud; a flag can).</summary>
public interface ISyncable : ISyncTracked
{
    bool IsDeleted { get; set; }
}

/// <summary>
/// Club-wide data (users, branch list, catalogs, configuration, tenant audit). SINGLE WRITER:
/// only the Main branch may create or change these rows. Other branches hold read-only copies.
/// </summary>
public interface IMainOwned : ISyncable
{
}

/// <summary>
/// Day-to-day records. SINGLE WRITER: only the branch named in BranchId may create or change
/// the row. BranchId is stamped automatically on insert and never edited.
/// </summary>
public interface IBranchOwned : ISyncable
{
    Guid BranchId { get; set; }
}

/// <summary>
/// The column stays on the PC where it was written and is never sent to (or overwritten from)
/// the cloud — e.g. User.LastLoginAt, which every branch writes for its own logins.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class LocalOnlyAttribute : Attribute
{
}
