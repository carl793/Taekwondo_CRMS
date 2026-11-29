using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ValueGeneration;
using NTA.DOMAIN.Common;

namespace NTA.INFRASTRUCTURE.data;

internal static class ModelBuilderConventions
{
    /// <summary>
    /// Applies the ERD's global conventions to every entity in the model:
    /// sequential (COMB) GUID primary keys; for sync-tracked entities a sync-scan index;
    /// for branch-owned entities a BranchId index; and for ISyncable entities an
    /// IsDeleted default plus a soft-delete query filter.
    /// Call at the END of OnModelCreating.
    /// </summary>
    public static void ApplyGlobalConventions(this ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            var clr = entityType.ClrType;
            var pk = entityType.FindPrimaryKey();

            if (pk is { Properties.Count: 1 } && pk.Properties[0].ClrType == typeof(Guid))
            {
                builder.Entity(clr).Property(pk.Properties[0].Name)
                    .ValueGeneratedOnAdd()
                    .HasValueGenerator<SequentialGuidValueGenerator>();
            }

            // Supports the sync scan: SyncedAt IS NULL OR UpdatedAt > SyncedAt.
            if (typeof(ISyncTracked).IsAssignableFrom(clr))
                builder.Entity(clr).HasIndex(nameof(ISyncTracked.SyncedAt), nameof(IAuditable.UpdatedAt));

            // Consolidated (all-branch) queries in the tenant's cloud database filter / group by branch.
            if (typeof(IBranchOwned).IsAssignableFrom(clr))
                builder.Entity(clr).HasIndex(nameof(IBranchOwned.BranchId));

            if (typeof(ISyncable).IsAssignableFrom(clr))
            {
                builder.Entity(clr).Property(nameof(ISyncable.IsDeleted)).HasDefaultValue(false);

                // Soft-deleted rows are hidden from normal queries; the sync service
                // uses IgnoreQueryFilters() so deletions still get pushed.
                var param = Expression.Parameter(clr, "e");
                var body = Expression.Not(Expression.Property(param, nameof(ISyncable.IsDeleted)));
                builder.Entity(clr).HasQueryFilter(Expression.Lambda(body, param));
            }
        }
    }
}
