using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Common plumbing for the module services. Permission checks live HERE (server side),
/// so a hidden button is a convenience, never the only guard.
/// </summary>
public abstract class ServiceBase
{
    protected ServiceBase(CrmsDatabases databases, UserSession session)
    {
        Databases = databases;
        Session = session;
    }

    protected CrmsDatabases Databases { get; }
    protected UserSession Session { get; }

    public TenantLookups LoadLookups() => TenantLookups.Load(Databases);

    /// <summary>Returns a failure if the current user's role is below <paramref name="minimumRole"/>.</summary>
    protected OperationResult? Deny(string minimumRole, string action)
    {
        if (Session.HasAtLeast(minimumRole)) return null;
        var who = minimumRole == UserRoles.Admin ? "an Admin" : $"a {Labels.Role(minimumRole)} or higher";
        return OperationResult.Fail($"Only {who} can {action}.");
    }

    protected OperationResult<T>? Deny<T>(string minimumRole, string action) =>
        Deny(minimumRole, action) is { } denied ? OperationResult<T>.Fail(denied.Errors) : null;

    /// <summary>
    /// Locks #1 (tier) and #2 (branch type) for a CHANGE: returns a failure unless the feature is
    /// at Full access. Read-only access (lapsed subscription, non-main branch after a lapse,
    /// suspended tenant) still lets the screens show the records.
    /// </summary>
    protected OperationResult? DenyWrite(string featureCode)
    {
        var access = Session.Access(featureCode);
        if (access == FeatureAccess.Full) return null;
        var name = Features.Find(featureCode)?.Name ?? featureCode;
        return OperationResult.Fail(access == FeatureAccess.ReadOnly
            ? $"{name} is read-only right now ({Labels.LicenceStatus(Session.LicenceStatus)}). Records can be viewed but not changed."
            : $"{name} is not included in this club's plan.");
    }

    protected OperationResult<T>? DenyWrite<T>(string featureCode) =>
        DenyWrite(featureCode) is { } denied ? OperationResult<T>.Fail(denied.Errors) : null;

    /// <summary>Lists return nothing for a feature this session can't see at all.</summary>
    protected bool CanRead(string featureCode) => Session.CanRead(featureCode);

    /// <summary>Adds a branch-scoped audit row to the SAME unit of work as the change it describes.</summary>
    protected void Audit(BranchDbContext db, string action, string entity, Guid entityId, string? details = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = Session.UserId,
            ActionType = action,
            EntityAffected = entity,
            EntityId = entityId,
            Details = details is { Length: > 1000 } ? details[..1000] : details,
            Timestamp = AppClock.UtcNow
        });
    }

    /// <summary>
    /// Adds a CLUB-WIDE audit row (staff, catalogs, configuration — written at the Main branch
    /// only) to the same unit of work as the change it describes.
    /// </summary>
    protected void ClubAudit(BranchDbContext db, string action, string entity, Guid entityId, string? details = null)
    {
        db.TenantAuditLogs.Add(new TenantAuditLog
        {
            UserId = Session.UserId,
            ActionType = action,
            EntityAffected = entity,
            EntityId = entityId,
            Details = details is { Length: > 1000 } ? details[..1000] : details,
            Timestamp = AppClock.UtcNow
        });
    }

    /// <summary>Business Management screens: the feature must be visible AND the user an Admin.</summary>
    protected bool CanReadAsAdmin(string featureCode) => Session.IsAdmin && Session.CanRead(featureCode);

    /// <summary>A change on a Business Management screen: Admin role, then the tier / branch locks.</summary>
    protected OperationResult? DenyAdminWrite(string featureCode, string action) =>
        Deny(UserRoles.Admin, action) ?? DenyWrite(featureCode);

    protected OperationResult<T>? DenyAdminWrite<T>(string featureCode, string action) =>
        DenyAdminWrite(featureCode, action) is { } denied ? OperationResult<T>.Fail(denied.Errors) : null;

    /// <summary>Development &amp; Retention screens (from the Standard plan): Manager or Admin.</summary>
    protected bool CanReadAsManager(string featureCode) => Session.HasAtLeast(UserRoles.Manager) && Session.CanRead(featureCode);

    /// <summary>A change on a Manager screen: the role, then the tier / branch locks.</summary>
    protected OperationResult? DenyManagerWrite(string featureCode, string action) =>
        Deny(UserRoles.Manager, action) ?? DenyWrite(featureCode);

    protected OperationResult<T>? DenyManagerWrite<T>(string featureCode, string action) =>
        DenyManagerWrite(featureCode, action) is { } denied ? OperationResult<T>.Fail(denied.Errors) : null;

    /// <summary>
    /// Runs <paramref name="work"/> in one transaction that survives a transient retry: the change
    /// tracker is cleared first, so the work must load what it needs. Commits only when it returns true.
    /// </summary>
    protected static void InTransaction(BranchDbContext db, Func<bool> work) =>
        db.Database.CreateExecutionStrategy().Execute(() =>
        {
            db.ChangeTracker.Clear();
            using var tx = db.Database.BeginTransaction();
            if (work()) tx.Commit();
        });

    /// <summary>A unique index refused the save (e.g. another PC saved the same thing first).</summary>
    protected static bool IsDuplicate(DbUpdateException ex, string index) =>
        ex.InnerException?.Message.Contains(index) == true;

    protected static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    protected static string CleanRequired(string? value) => value?.Trim() ?? string.Empty;
}
