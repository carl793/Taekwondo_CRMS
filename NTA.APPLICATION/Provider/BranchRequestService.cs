using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Provider;

/// <summary>One branch request in the Provider Console's inbox.</summary>
public sealed class BranchRequestItem
{
    [Browsable(false)] public Guid RequestId { get; init; }
    [Browsable(false)] public Guid CompanyId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";
    [Browsable(false)] public string Details { get; init; } = "";

    public string Club { get; init; } = "";
    [DisplayName("Plan")] public string Tier { get; init; } = "";
    [DisplayName("Branch asked for")] public string BranchName { get; init; } = "";
    [DisplayName("Requested by")] public string RequestedBy { get; init; } = "";
    [DisplayName("Requested")] public string RequestedAt { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Branches now")] public string Branches { get; init; } = "";
}

/// <summary>
/// Lab 3, Provider Console → Branch requests. Clubs send requests through NTA.API into the CLOUD Master, so this reads
/// and decides them there directly (the console already reaches the cloud Master for "Sync Master to cloud").
///   Approve: creates the branch and its key in the local Master (the usual AddBranch + IssueKey, with the plan's branch
///            limit), publishes Master to the cloud so the key works at once, then marks the request approved.
///   Decline: with a reason the club sees in Branch Management.
/// </summary>
public sealed class BranchRequestService
{
    private readonly MasterDatabases _databases;
    private readonly ProviderSession _session;

    public BranchRequestService(MasterDatabases databases, ProviderSession session)
    {
        _databases = databases;
        _session = session;
    }

    public bool IsConfigured => _databases.HasCloud;

    /// <summary>The requests (pending first), or the reason they can't be read.</summary>
    public OperationResult<List<BranchRequestItem>> List(bool pendingOnly)
    {
        if (!IsConfigured) return OperationResult<List<BranchRequestItem>>.Fail("The cloud Master connection (MasterCloud) is not configured.");
        try
        {
            using var cloud = _databases.CloudForSync();
            cloud.Database.Migrate();   // a cloud Master from before Lab 3 gets the table
            var query = cloud.BranchRequests.AsNoTracking().Include(r => r.Company).AsQueryable();
            if (pendingOnly) query = query.Where(r => r.Status == BranchRequestStatuses.Pending);
            var requests = query.ToList();
            var companyIds = requests.Select(r => r.CompanyId).Distinct().ToList();
            var tiers = cloud.CompanySubscriptions.AsNoTracking().Where(s => companyIds.Contains(s.CompanyId) && s.IsActive)
                .ToList().GroupBy(s => s.CompanyId).ToDictionary(g => g.Key, g => g.First().Tier);
            var limits = cloud.TierDefinitions.AsNoTracking().ToDictionary(t => t.Tier, t => t.MaxBranches);
            var active = cloud.BranchDirectories.AsNoTracking().Where(b => companyIds.Contains(b.CompanyId) && b.IsActive)
                .GroupBy(b => b.CompanyId).Select(g => new { g.Key, N = g.Count() }).ToList().ToDictionary(x => x.Key, x => x.N);
            return OperationResult<List<BranchRequestItem>>.Ok(requests
                .OrderBy(r => r.Status == BranchRequestStatuses.Pending ? 0 : 1).ThenByDescending(r => r.RequestedAt)
                .Select(r =>
                {
                    var tier = tiers.GetValueOrDefault(r.CompanyId, "—");
                    var limit = limits.GetValueOrDefault(tier);
                    var now = active.GetValueOrDefault(r.CompanyId);
                    return new BranchRequestItem
                    {
                        RequestId = r.RequestId, CompanyId = r.CompanyId, StatusCode = r.Status,
                        Club = r.Company is { } c ? $"{c.CompanyName} ({c.CompanyCode})" : "?",
                        Tier = tier, BranchName = r.BranchName, RequestedBy = r.RequestedBy,
                        RequestedAt = r.RequestedAt.ToLocalTime().ToString("MMM d, yyyy h:mm tt"),
                        Status = r.Status, Branches = $"{now} of {(limit is { } m ? m.ToString() : "unlimited")}",
                        Details =
                            $"{r.BranchName}" + (r.Address is { } a ? $", {a}" : "") + (r.ContactNumber is { } n ? $" · {n}" : "") + "\r\n" +
                            $"Requested by {r.RequestedBy} on {r.RequestedAt.ToLocalTime():MMM d, yyyy h:mm tt}\r\n\r\nWhy: {r.Reason}" +
                            (r.DecidedAt is { } d ? $"\r\n\r\n{r.Status} on {d.ToLocalTime():MMM d, yyyy h:mm tt}" + (r.DecidedBy is { } by ? $" by {by}" : "") +
                                                    (r.DecisionNote is { } note ? $": {note}" : "") : "")
                    };
                }).ToList());
        }
        catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or DbUpdateException)
        {
            return OperationResult<List<BranchRequestItem>>.Fail("The cloud Master couldn't be read: " + ex.GetBaseException().Message);
        }
    }

    /// <summary>
    /// Approves a pending request: the branch and its key are created (local Master), Master is published to the cloud,
    /// and the request is marked approved. Returns the new key, shown once, for the club to enter at the branch's PC.
    /// </summary>
    public OperationResult<IssuedKey> Approve(Guid requestId, string? note)
    {
        if (!IsConfigured) return OperationResult<IssuedKey>.Fail("The cloud Master connection (MasterCloud) is not configured.");
        DOMAIN.Entities.Master.BranchRequest request;
        using (var cloud = _databases.CloudForSync())
        {
            request = cloud.BranchRequests.AsNoTracking().FirstOrDefault(r => r.RequestId == requestId)!;
            if (request is null) return OperationResult<IssuedKey>.Fail("Request not found.");
            if (request.Status != BranchRequestStatuses.Pending) return OperationResult<IssuedKey>.Fail($"This request is already {request.Status.ToLowerInvariant()}.");
        }

        var tenants = new TenantAdminService(_databases, _session);
        // A branch of this name already in the local Master: an earlier approval created it but couldn't reach the cloud.
        Guid branchId;
        using (var local = _databases.Local())
        {
            if (!local.Companies.Any(c => c.CompanyId == request.CompanyId)) return OperationResult<IssuedKey>.Fail("This club isn't in the local Master.");
            var existing = local.BranchDirectories.AsNoTracking().FirstOrDefault(b => b.CompanyId == request.CompanyId && b.BranchName == request.BranchName && !b.IsMainBranch);
            if (existing is not null) branchId = existing.BranchId;
            else
            {
                var added = tenants.AddBranch(request.CompanyId, request.BranchName, request.Address);
                if (!added.Succeeded) return OperationResult<IssuedKey>.Fail(added.Errors);
                branchId = added.Value;
            }
        }
        var key = tenants.IssueKey(branchId);
        if (!key.Succeeded) return OperationResult<IssuedKey>.Fail(key.Errors);

        var published = new MasterSyncService(_databases).PushToCloud();
        if (!published.Succeeded)
            return OperationResult<IssuedKey>.Fail($"The branch and its key were created in the local Master, but publishing to the cloud failed ({published.Message}). " +
                                                   "Approve the request again once the cloud is reachable; a fresh key will be issued.");

        using (var cloud = _databases.CloudForSync())
        {
            var row = cloud.BranchRequests.First(r => r.RequestId == requestId);
            row.Status = BranchRequestStatuses.Approved;
            row.DecidedAt = DateTime.UtcNow;
            row.DecidedBy = _session.Email;
            row.DecisionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            row.CreatedBranchId = branchId;
            cloud.SaveChanges();
        }
        using (var local = _databases.Local())
        {
            ProviderLog.Add(local, _session, request.CompanyId, "BranchRequestApproved", request.BranchName, branchId);
            local.SaveChanges();
        }
        return key;
    }

    public OperationResult Decline(Guid requestId, string reason)
    {
        if (!IsConfigured) return OperationResult.Fail("The cloud Master connection (MasterCloud) is not configured.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("A reason is required: the club sees it.");
        Guid companyId;
        string name;
        using (var cloud = _databases.CloudForSync())
        {
            var row = cloud.BranchRequests.FirstOrDefault(r => r.RequestId == requestId);
            if (row is null) return OperationResult.Fail("Request not found.");
            if (row.Status != BranchRequestStatuses.Pending) return OperationResult.Fail($"This request is already {row.Status.ToLowerInvariant()}.");
            row.Status = BranchRequestStatuses.Declined;
            row.DecidedAt = DateTime.UtcNow;
            row.DecidedBy = _session.Email;
            row.DecisionNote = reason.Trim().Length > 1000 ? reason.Trim()[..1000] : reason.Trim();
            cloud.SaveChanges();
            (companyId, name) = (row.CompanyId, row.BranchName);
        }
        using (var local = _databases.Local())
        {
            ProviderLog.Add(local, _session, companyId, "BranchRequestDeclined", $"{name}: {reason.Trim()}");
            local.SaveChanges();
        }
        return OperationResult.Ok();
    }
}
