using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Master;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>
/// The provider's database (developer-owned). A local copy is edited through the Provider Console
/// and pushed to the cloud copy, which NTA.API reads to authenticate branches and hand out licences.
/// Super-admin accounts are ASP.NET Identity users (local only, never synced).
/// </summary>
public class MasterCrmDbContext
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>
{
    public MasterCrmDbContext(DbContextOptions<MasterCrmDbContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanySubscription> CompanySubscriptions => Set<CompanySubscription>();
    public DbSet<CompanyDatabase> CompanyDatabases => Set<CompanyDatabase>();
    public DbSet<BranchDirectory> BranchDirectories => Set<BranchDirectory>();
    public DbSet<CompanySyncCredential> CompanySyncCredentials => Set<CompanySyncCredential>();
    public DbSet<SystemLog> SystemLogs => Set<SystemLog>();
    public DbSet<TierDefinition> TierDefinitions => Set<TierDefinition>();
    public DbSet<Feature> Features => Set<Feature>();
    public DbSet<TierFeature> TierFeatures => Set<TierFeature>();
    /// <summary>Lab 3, cloud-only (see BranchRequest).</summary>
    public DbSet<BranchRequest> BranchRequests => Set<BranchRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<BranchRequest>(e =>
        {
            e.HasKey(x => x.RequestId);
            e.Property(x => x.RequestedBy).HasMaxLength(150).IsRequired();
            e.Property(x => x.BranchName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Address).HasMaxLength(300);
            e.Property(x => x.ContactNumber).HasMaxLength(50);
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.DecidedBy).HasMaxLength(200);
            e.Property(x => x.DecisionNote).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.Status });
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BranchRequests_Status", "[Status] IN ('Pending','Approved','Declined','Cancelled')");
                t.HasCheckConstraint("CK_BranchRequests_Declined", "[Status] <> 'Declined' OR NULLIF(LTRIM(RTRIM([DecisionNote])), '') IS NOT NULL");
            });
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Company>(e =>
        {
            e.HasKey(x => x.CompanyId);
            e.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ContactEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.CompanyCode).IsUnique();
        });

        builder.Entity<CompanySubscription>(e =>
        {
            e.HasKey(x => x.SubscriptionId);
            e.Property(x => x.Tier).HasMaxLength(20).IsRequired();
            e.Property(x => x.MonthlyPrice).HasPrecision(10, 2);
            // Exactly one current subscription per company.
            e.HasIndex(x => x.CompanyId).IsUnique().HasFilter("[IsActive] = 1 AND [IsDeleted] = 0");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CompanySubscriptions_Tier", "[Tier] IN ('Basic','Standard','Premium')");
                t.HasCheckConstraint("CK_CompanySubscriptions_Price", "[MonthlyPrice] >= 0");
                t.HasCheckConstraint("CK_CompanySubscriptions_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
            });

            e.HasOne(x => x.Company)
                .WithMany(x => x.Subscriptions)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CompanyDatabase>(e =>
        {
            e.HasKey(x => x.CompanyDatabaseId);
            e.Property(x => x.ServerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.DatabaseName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CredentialKey).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.ServerName, x.DatabaseName }).IsUnique();

            e.HasOne(x => x.Company)
                .WithMany(x => x.Databases)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BranchDirectory>(e =>
        {
            e.HasKey(x => x.BranchId);
            e.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Address).HasMaxLength(500);
            e.HasIndex(x => new { x.CompanyId, x.BranchName }).IsUnique();
            // One Main branch per company.
            e.HasIndex(x => x.CompanyId).IsUnique().HasFilter("[IsMainBranch] = 1");

            e.HasOne(x => x.Company)
                .WithMany(x => x.Branches)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Many branches share their tenant's one cloud database.
            e.HasOne(x => x.CompanyDatabase)
                .WithMany()
                .HasForeignKey(x => x.CompanyDatabaseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CompanySyncCredential>(e =>
        {
            e.HasKey(x => x.CredentialId);
            e.Property(x => x.ApiKeyHash).HasMaxLength(128).IsRequired();
            e.Property(x => x.KeyHint).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.ApiKeyHash).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.IsActive });

            e.HasOne(x => x.Company)
                .WithMany(x => x.SyncCredentials)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SystemLog>(e =>
        {
            e.HasKey(x => x.LogId);
            e.Property(x => x.LogType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasIndex(x => x.Timestamp);
            e.HasIndex(x => new { x.CompanyId, x.Timestamp });

            e.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TierDefinition>(e =>
        {
            e.HasKey(x => x.TierDefinitionId);
            e.Property(x => x.Tier).HasMaxLength(20).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.MonthlyPrice).HasPrecision(10, 2);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => x.Tier).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TierDefinitions_Tier", "[Tier] IN ('Basic','Standard','Premium')");
                t.HasCheckConstraint("CK_TierDefinitions_Price", "[MonthlyPrice] >= 0");
                t.HasCheckConstraint("CK_TierDefinitions_MaxBranches", "[MaxBranches] IS NULL OR [MaxBranches] >= 1");
            });
        });

        builder.Entity<Feature>(e =>
        {
            e.HasKey(x => x.FeatureId);
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.Property(x => x.Module).HasMaxLength(100).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Code).IsUnique();
        });

        builder.Entity<TierFeature>(e =>
        {
            e.HasKey(x => x.TierFeatureId);
            e.HasIndex(x => new { x.TierDefinitionId, x.FeatureId }).IsUnique();

            e.HasOne(x => x.TierDefinition)
                .WithMany(x => x.Features)
                .HasForeignKey(x => x.TierDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Feature)
                .WithMany()
                .HasForeignKey(x => x.FeatureId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.ApplyGlobalConventions();
    }
}
