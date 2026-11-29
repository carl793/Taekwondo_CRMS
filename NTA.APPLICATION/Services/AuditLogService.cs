using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → Audit Logs (Admin). Merges this branch's own log (day-to-day changes:
/// overrides, voids, conversions…) with the club-wide log (staff, catalogs, configuration),
/// which is written only at the Main branch. A non-main branch reads its own log only.
/// </summary>
public sealed partial class AuditLogService : ServiceBase
{
    private const int MaxRows = 1000;

    public AuditLogService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<AuditListItem> List(AuditFilter filter)
    {
        if (!CanReadAsAdmin(Features.AuditLogs)) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        DateTime? from = filter.From is { } f ? AppClock.StartOfDayUtc(f) : null;
        DateTime? to = filter.To is { } t ? AppClock.StartOfDayUtc(t.AddDays(1)) : null;
        var search = Clean(filter.Search);

        var rows = new List<(DateTime At, Guid User, string Action, string Entity, string? Details, string Scope)>();
        if (filter.Scope is null or AuditScopes.Branch)
        {
            var q = db.AuditLogs.AsNoTracking().AsQueryable();
            if (from is { } a) q = q.Where(x => x.Timestamp >= a);
            if (to is { } b) q = q.Where(x => x.Timestamp < b);
            if (filter.UserId is { } u) q = q.Where(x => x.UserId == u);
            if (filter.Action is { } act) q = q.Where(x => x.ActionType == act);
            if (search is not null) q = q.Where(x => x.EntityAffected.Contains(search) || (x.Details != null && x.Details.Contains(search)));
            rows.AddRange(q.OrderByDescending(x => x.Timestamp).Take(MaxRows).ToList()
                .Select(x => (x.Timestamp, x.UserId, x.ActionType, x.EntityAffected, x.Details, AuditScopes.Branch)));
        }
        if (Session.IsMainBranch && filter.Scope is null or AuditScopes.Club)
        {
            var q = db.TenantAuditLogs.AsNoTracking().AsQueryable();
            if (from is { } a) q = q.Where(x => x.Timestamp >= a);
            if (to is { } b) q = q.Where(x => x.Timestamp < b);
            if (filter.UserId is { } u) q = q.Where(x => x.UserId == u);
            if (filter.Action is { } act) q = q.Where(x => x.ActionType == act);
            if (search is not null) q = q.Where(x => x.EntityAffected.Contains(search) || (x.Details != null && x.Details.Contains(search)));
            rows.AddRange(q.OrderByDescending(x => x.Timestamp).Take(MaxRows).ToList()
                .Select(x => (x.Timestamp, x.UserId, x.ActionType, x.EntityAffected, x.Details, AuditScopes.Club)));
        }

        return rows.OrderByDescending(r => r.At).Take(MaxRows).Select(r => new AuditListItem
        {
            TimestampUtc = r.At,
            When = AppClock.FormatDateTime(r.At),
            User = lookups.UserName(r.User),
            Action = Labels.AuditAction(r.Action),
            Record = Humanize(r.Entity),
            Details = r.Details ?? "",
            Scope = r.Scope
        }).ToList();
    }

    /// <summary>The action codes that occur in the visible logs, for the filter.</summary>
    public List<ListOption> ActionOptions()
    {
        if (!CanReadAsAdmin(Features.AuditLogs)) return new();
        using var db = Databases.Branch();
        var codes = db.AuditLogs.AsNoTracking().Select(x => x.ActionType).Distinct().ToList();
        if (Session.IsMainBranch) codes.AddRange(db.TenantAuditLogs.AsNoTracking().Select(x => x.ActionType).Distinct().ToList());
        return codes.Distinct().Select(c => new ListOption(c, Labels.AuditAction(c))).OrderBy(o => o.Label).ToList();
    }

    public List<ListOption> UserOptions() =>
        CanReadAsAdmin(Features.AuditLogs) ? LoadLookups().StaffFilterOptions() : new();

    /// <summary>"MembershipPlan" → "Membership Plan".</summary>
    public static string Humanize(string entity) => CapitalBoundary().Replace(entity, " $1").Trim();

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex CapitalBoundary();
}
