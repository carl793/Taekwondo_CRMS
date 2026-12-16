using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Services;

public sealed class BranchRow
{
    [Browsable(false)] public Guid BranchId { get; init; }
    public string Branch { get; init; } = "";
    public string Address { get; init; } = "";
    [DisplayName("Type")] public string Kind { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Last data received")] public string LastSync { get; init; } = "";
    [DisplayName("Staff")] public int Staff { get; init; }
}

public sealed class BranchRequestRow
{
    [Browsable(false)] public Guid RequestId { get; init; }
    [Browsable(false)] public string StatusCode { get; init; } = "";
    [Browsable(false)] public string Details { get; init; } = "";
    [DisplayName("Branch asked for")] public string Branch { get; init; } = "";
    [DisplayName("Requested by")] public string RequestedBy { get; init; } = "";
    public string Requested { get; init; } = "";
    public string Status { get; init; } = "";
    [DisplayName("Provider's answer")] public string Answer { get; init; } = "";
}

public sealed class BranchRequestModel
{
    public string BranchName { get; set; } = "";
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string Reason { get; set; } = "";
}

public sealed class BranchManagementView
{
    public List<BranchRow> Branches { get; init; } = new();
    public List<BranchRequestRow> Requests { get; init; } = new();
    /// <summary>Why a request can't be sent now (plan, limit, offline), or null.</summary>
    public string? CannotRequest { get; init; }
    /// <summary>"Live from the provider" or why the list is the copy saved on this PC.</summary>
    public string Source { get; init; } = "";
    public bool Online { get; init; }
}

/// <summary>
/// Lab 3: Business Management → Branch Management (Premium, Main branch, Admin). The club sees its branches (with when
/// each last sent its data) and asks the provider for a new one; only the Provider Console creates branches (D3).
/// Live data comes from NTA.API; offline, the branch list saved at this PC is shown and requests wait.
/// </summary>
public sealed class BranchManagementService : ServiceBase
{
    private readonly CloudApi _cloud;
    private readonly LicenceService _licences;

    public BranchManagementService(CrmsDatabases databases, UserSession session, CloudApi cloud, LicenceService licences) : base(databases, session)
    {
        _cloud = cloud;
        _licences = licences;
    }

    public bool CanView => CanReadAsAdmin(Features.BranchManagement);
    public bool CanWrite => CanView && Session.CanWrite(Features.BranchManagement);

    public async Task<BranchManagementView> LoadAsync(CancellationToken ct = default)
    {
        if (!CanView) return new BranchManagementView { CannotRequest = "Branch Management is not available to you.", Source = "" };
        var staff = StaffPerBranch();
        BranchOverview? live = null;
        string? problem = null;
        if (!_cloud.IsConfigured || _licences.SyncKey() is not { } key) problem = "The cloud is not configured on this PC.";
        else
        {
            try { live = await _cloud.GetBranchesAsync(key, ct); }
            catch (CloudApiException ex) { problem = ex.Message; }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { problem = "Offline: the provider can't be reached."; }
        }
        if (live is null)
        {
            using var db = Databases.Branch();
            return new BranchManagementView
            {
                Branches = db.Branches.AsNoTracking().OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.BranchName).ToList()
                    .Select(b => new BranchRow
                    {
                        BranchId = b.BranchId, Branch = b.BranchName, Address = b.Address ?? "", Kind = b.IsMainBranch ? "Main" : "Branch",
                        Status = b.IsActive ? "Active" : "Inactive", LastSync = "—", Staff = staff.GetValueOrDefault(b.BranchId)
                    }).ToList(),
                CannotRequest = problem,
                Source = $"{problem} Showing the branches saved on this PC.",
                Online = false
            };
        }
        return new BranchManagementView
        {
            Branches = live.Branches.Select(b => new BranchRow
            {
                BranchId = b.BranchId, Branch = b.BranchName, Address = b.Address ?? "", Kind = b.IsMainBranch ? "Main" : "Branch",
                Status = b.IsActive ? "Active" : "Inactive",
                LastSync = b.LastSyncUtc is { } at ? AppClock.FormatDateTime(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : "Not yet",
                Staff = staff.GetValueOrDefault(b.BranchId)
            }).ToList(),
            Requests = live.Requests.Select(r => new BranchRequestRow
            {
                RequestId = r.RequestId, StatusCode = r.Status, Branch = r.BranchName, RequestedBy = r.RequestedBy,
                Requested = AppClock.FormatDate(DateTime.SpecifyKind(r.RequestedAt, DateTimeKind.Utc)), Status = r.Status,
                Answer = r.Status == BranchRequestStatuses.Pending ? "Waiting for the provider" : r.DecisionNote ?? (r.Status == BranchRequestStatuses.Approved ? "Approved" : ""),
                Details = $"{r.BranchName}" + (r.Address is { } a ? $", {a}" : "") + (r.ContactNumber is { } n ? $" · {n}" : "") +
                          $"\r\nRequested by {r.RequestedBy} on {AppClock.FormatDateTime(DateTime.SpecifyKind(r.RequestedAt, DateTimeKind.Utc))}\r\n\r\nWhy: {r.Reason}" +
                          (r.DecidedAt is { } d ? $"\r\n\r\n{r.Status} on {AppClock.FormatDateTime(DateTime.SpecifyKind(d, DateTimeKind.Utc))}" + (r.DecisionNote is { } note ? $": {note}" : "") : "") +
                          (r.Status == BranchRequestStatuses.Approved
                              ? "\r\n\r\nThe provider gives the new branch's key to the club. Install the app at the branch's PC and activate it with that key: " +
                                "it downloads the club's staff and catalogs from the cloud. Assign staff to the branch in People."
                              : "")
            }).ToList(),
            CannotRequest = CanWrite ? live.CannotRequest : "Branch Management is read-only right now.",
            Source = $"From the provider, {AppClock.FormatDateTime(AppClock.UtcNow)}" + (live.MaxBranches is { } max ? $" · your plan allows {max} branch(es)" : " · your plan has no branch limit"),
            Online = true
        };
    }

    private Dictionary<Guid, int> StaffPerBranch()
    {
        using var db = Databases.Branch();
        return db.Users.AsNoTracking().Where(u => u.IsActive && u.BranchId != null).GroupBy(u => u.BranchId!.Value)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
    }

    /// <summary>Sends the request to the provider; it is recorded in the club audit log.</summary>
    public async Task<OperationResult> RequestAsync(BranchRequestModel m, CancellationToken ct = default)
    {
        if (DenyAdminWrite(Features.BranchManagement, "request a branch") is { } denied) return denied;
        var errors = new List<string>();
        if (Clean(m.BranchName) is not { Length: >= 2 }) errors.Add("Branch name: 2 to 150 characters.");
        else errors.AddIf(InputRules.Title(m.BranchName, "Branch name", 150));
        errors.AddIf(InputRules.Address(m.Address, "Address", 300));
        errors.AddIf(InputRules.Phone(m.ContactNumber, "Contact number"));
        if (Clean(m.Reason) is not { } reason) errors.Add("Say why the club needs this branch (the provider reads it).");
        else errors.AddIf(InputRules.Text(reason, "Reason", 1000, minLetters: 3));
        if (errors.Count > 0) return OperationResult.Fail(errors);
        if (!_cloud.IsConfigured || _licences.SyncKey() is not { } key) return OperationResult.Fail("The cloud is not configured on this PC.");
        BranchRequestInfo sent;
        try
        {
            sent = await _cloud.RequestBranchAsync(key, new BranchRequestCreate
            {
                BranchName = m.BranchName.Trim(), Address = Clean(m.Address), ContactNumber = Clean(m.ContactNumber),
                Reason = m.Reason.Trim(), RequestedBy = Session.FullName
            }, ct);
        }
        catch (CloudApiException ex) { return OperationResult.Fail(ex.Message); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return OperationResult.Fail("The provider can't be reached right now (offline). Nothing was sent; try again later."); }

        using var db = Databases.Branch();
        ClubAudit(db, AuditActions.BranchRequest, "BranchRequest", sent.RequestId, $"{sent.BranchName}: {sent.Reason}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CancelAsync(Guid requestId, string branchName, CancellationToken ct = default)
    {
        if (DenyAdminWrite(Features.BranchManagement, "withdraw a branch request") is { } denied) return denied;
        if (!_cloud.IsConfigured || _licences.SyncKey() is not { } key) return OperationResult.Fail("The cloud is not configured on this PC.");
        try { await _cloud.CancelBranchRequestAsync(key, requestId, ct); }
        catch (CloudApiException ex) { return OperationResult.Fail(ex.Message); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { return OperationResult.Fail("The provider can't be reached right now (offline)."); }
        using var db = Databases.Branch();
        ClubAudit(db, AuditActions.BranchRequestCancel, "BranchRequest", requestId, $"{branchName}: withdrawn");
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
