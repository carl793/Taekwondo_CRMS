using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NTA.DOMAIN.Common;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>Thrown when a save would break the single-writer rule. Nothing is written.</summary>
public sealed class SingleWriterViolationException(string message) : InvalidOperationException(message);

/// <summary>
/// Thrown when a text is longer than its column holds (e.g. a 150-character first name for a 100-character column).
/// Nothing is written. The message names the field and its limit, so the screen can show it as it is.
/// </summary>
public sealed class FieldTooLongException(string message) : InvalidOperationException(message);

/// <summary>
/// Runs before every normal save (NOT on sync contexts, which must keep the sender's values):
///   1. Single writer: club-wide rows (IMainOwned) may only be changed at the Main branch, and
///      day-to-day rows (IBranchOwned) only by their own branch.
///   2. Stamps BranchId on new day-to-day rows from the context's branch identity.
///   3. Stamps CreatedAt / UpdatedAt (shared Clock), and turns deletes of ISyncable rows into
///      soft deletes so the deletion can still reach the cloud.
///   4. Text that doesn't fit its column stops the save with a plain message (FieldTooLongException) instead of
///      SQL Server's "String or binary data would be truncated", which also copied the typed text into the error log.
/// </summary>
public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Apply(DbContext? context)
    {
        if (context == null) return;

        if (context is BranchDbContext branchDb)
            EnforceOwnership(branchDb);
        EnforceLengths(context);

        var now = Clock.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Deleted && entry.Entity is ISyncable syncable)
            {
                // Never hard-delete a row that may need to sync.
                entry.State = EntityState.Modified;
                syncable.IsDeleted = true;
            }

            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default) entry.Entity.CreatedAt = now;
                if (entry.Entity.UpdatedAt == default) entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                // A change that only touches SyncedAt is the sync marking the row,
                // not a business edit — bumping UpdatedAt would make it look unsynced again.
                var onlySyncMarker = entry.Properties
                    .Where(p => p.IsModified)
                    .All(p => p.Metadata.Name == nameof(ISyncTracked.SyncedAt));

                if (!onlySyncMarker)
                    entry.Entity.UpdatedAt = now;
            }
        }
    }

    /// <summary>Every new or changed text must fit its column (the model's HasMaxLength).</summary>
    private static void EnforceLengths(DbContext db)
    {
        foreach (var entry in db.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            foreach (var property in entry.Properties)
            {
                if (property.CurrentValue is not string text || property.Metadata.GetMaxLength() is not { } max || text.Length <= max) continue;
                throw new FieldTooLongException(
                    $"{FieldName(property.Metadata.Name)} can be at most {max:N0} characters ({text.Length:N0} entered). Shorten it, then save again.");
            }
        }
    }

    /// <summary>"GuardianContactNumber" → "Guardian contact number".</summary>
    private static string FieldName(string property)
    {
        var words = new System.Text.StringBuilder(property.Length + 8);
        for (var i = 0; i < property.Length; i++)
        {
            var c = property[i];
            if (i > 0 && char.IsUpper(c)) words.Append(' ').Append(char.ToLowerInvariant(c));
            else words.Append(c);
        }
        return words.ToString();
    }

    private static void EnforceOwnership(BranchDbContext db)
    {
        foreach (var entry in db.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            if (entry.Entity is IMainOwned)
            {
                if (db.Identity is null)
                    throw new SingleWriterViolationException("This workstation is not activated yet, so club data can't be changed.");
                if (!db.Identity.IsMainBranch)
                    throw new SingleWriterViolationException(
                        "Club-wide data (staff accounts, catalogs, configuration) can only be changed at the Main branch. " +
                        "This branch receives Main's changes when it syncs.");
            }
            else if (entry.Entity is IBranchOwned owned)
            {
                if (db.Identity is null)
                    throw new SingleWriterViolationException("This workstation is not activated yet, so records can't be saved.");

                if (entry.State == EntityState.Added && owned.BranchId == Guid.Empty)
                    owned.BranchId = db.Identity.BranchId;
                else if (owned.BranchId != db.Identity.BranchId)
                    throw new SingleWriterViolationException("This record belongs to another branch and can't be changed here.");
            }
        }
    }
}
