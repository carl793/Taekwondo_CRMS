using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Master;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Provider;

/// <summary>
/// Tenant onboarding and licensing (Provider Console → Tenants). Everything is written to the
/// LOCAL Master; clubs see it after "Sync Master to cloud". The provider never touches a club's
/// own records — only who the club is, its plan, its branches and its branch keys.
/// </summary>
public sealed partial class TenantAdminService
{
    private readonly MasterDatabases _databases;
    private readonly ProviderSession _session;

    public TenantAdminService(MasterDatabases databases, ProviderSession session)
    {
        _databases = databases;
        _session = session;
    }

    [GeneratedRegex("^[A-Z0-9][A-Z0-9-]{1,19}$")]
    private static partial Regex CodePattern();

    // ------------------------------------------------------------------ queries

    public List<TenantListItem> List()
    {
        using var db = _databases.Local();
        var subs = db.CompanySubscriptions.AsNoTracking().Where(s => s.IsActive).ToList();
        var branches = db.BranchDirectories.AsNoTracking().Where(b => b.IsActive)
            .GroupBy(b => b.CompanyId).Select(g => new { g.Key, Count = g.Count() }).ToList();
        return db.Companies.AsNoTracking().OrderBy(c => c.CompanyCode).ToList()
            .Select(c =>
            {
                var sub = subs.FirstOrDefault(s => s.CompanyId == c.CompanyId);
                return new TenantListItem
                {
                    CompanyId = c.CompanyId,
                    Code = c.CompanyCode,
                    Name = c.CompanyName,
                    Tier = sub?.Tier ?? "—",
                    PaidUntil = sub?.EndDate,
                    Status = StatusOf(sub, !c.IsActive),
                    Branches = branches.FirstOrDefault(b => b.Key == c.CompanyId)?.Count ?? 0
                };
            }).ToList();
    }

    public OperationResult<TenantDetail> Get(Guid companyId)
    {
        using var db = _databases.Local();
        var c = db.Companies.AsNoTracking().FirstOrDefault(x => x.CompanyId == companyId);
        if (c is null) return OperationResult<TenantDetail>.Fail("Tenant not found.");

        var history = db.CompanySubscriptions.AsNoTracking().Where(s => s.CompanyId == companyId)
            .OrderByDescending(s => s.IsActive).ThenByDescending(s => s.StartDate).ToList();
        var current = history.FirstOrDefault(s => s.IsActive);
        var cloud = db.CompanyDatabases.AsNoTracking().FirstOrDefault(d => d.CompanyId == companyId && d.IsActive);
        var branchRows = db.BranchDirectories.AsNoTracking().Where(b => b.CompanyId == companyId)
            .OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.BranchName).ToList();
        var keys = db.CompanySyncCredentials.AsNoTracking().Where(k => k.CompanyId == companyId)
            .OrderByDescending(k => k.IssuedAt).ToList();
        var maxBranches = current is null ? null
            : db.TierDefinitions.AsNoTracking().Where(t => t.Tier == current.Tier).Select(t => t.MaxBranches).FirstOrDefault();

        return OperationResult<TenantDetail>.Ok(new TenantDetail
        {
            CompanyId = c.CompanyId,
            Code = c.CompanyCode,
            Name = c.CompanyName,
            ContactEmail = c.ContactEmail,
            IsSuspended = !c.IsActive,
            Tier = current?.Tier ?? "—",
            MonthlyPrice = current?.MonthlyPrice ?? 0,
            PaidUntil = current?.EndDate,
            Status = StatusOf(current, !c.IsActive),
            MaxBranches = maxBranches,
            CloudServer = cloud?.ServerName,
            CloudDatabase = cloud?.DatabaseName,
            CloudCredentialKey = cloud?.CredentialKey,
            Branches = branchRows.Select(b => new BranchItem
            {
                BranchId = b.BranchId,
                Name = b.BranchName,
                Address = b.Address,
                IsMain = b.IsMainBranch,
                IsActive = b.IsActive,
                ActiveKeyHint = keys.FirstOrDefault(k => k.BranchId == b.BranchId && k.IsActive && k.RevokedAt == null)?.KeyHint
            }).ToList(),
            Keys = keys.Select(k => new KeyItem
            {
                CredentialId = k.CredentialId,
                BranchName = branchRows.FirstOrDefault(b => b.BranchId == k.BranchId)?.BranchName ?? "?",
                Hint = k.KeyHint,
                IssuedAt = k.IssuedAt,
                RevokedAt = k.RevokedAt,
                IsActive = k.IsActive && k.RevokedAt == null
            }).ToList(),
            History = history.Select(s => new SubscriptionItem
            {
                Tier = s.Tier, MonthlyPrice = s.MonthlyPrice, StartDate = s.StartDate, EndDate = s.EndDate, IsActive = s.IsActive
            }).ToList()
        });
    }

    // ------------------------------------------------------------------ onboarding

    /// <summary>
    /// Registers a club: company, its first subscription, its ONE cloud database and its Main
    /// branch (the first branch is always Main). Issue the Main branch's key afterwards.
    /// </summary>
    public OperationResult<Guid> Create(NewTenantModel m)
    {
        var errors = new List<string>();
        var code = (m.Code ?? "").Trim().ToUpperInvariant();
        if (!CodePattern().IsMatch(code)) errors.Add("Code: 2–20 characters, letters, digits and dashes (e.g. TENANT-A).");
        errors.AddIf(InputRules.Title(m.Name, "Club name", 200));
        errors.AddIf(InputRules.Email(m.ContactEmail, "Contact email", required: true));
        errors.AddIf(InputRules.Title(m.MainBranchName, "Main branch name", 150));
        errors.AddIf(InputRules.Address(m.MainBranchAddress, "Main branch address", 300));
        if (m.PaidUntil is { } paid && paid < Clock.Today) errors.Add("Paid until can't be in the past.");

        using var db = _databases.Local();
        var tier = db.TierDefinitions.AsNoTracking().FirstOrDefault(t => t.Tier == m.Tier);
        if (tier is null) errors.Add("Choose a tier.");
        else if (tier.MonthlyPrice > 0 && m.PaidUntil is null) errors.Add($"The {tier.Tier} plan is paid: enter the paid-until date.");
        if (db.Companies.Any(c => c.CompanyCode == code)) errors.Add($"Code {code} is already used.");

        var cloud = ResolveCloudDatabase(db, m.CloudCredentialKey, errors);
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        var today = Clock.Today;
        var company = new Company { CompanyCode = code, CompanyName = m.Name.Trim(), ContactEmail = m.ContactEmail.Trim() };
        db.Companies.Add(company);
        db.CompanySubscriptions.Add(new CompanySubscription
        {
            Company = company,
            Tier = tier!.Tier,
            MonthlyPrice = tier.MonthlyPrice,
            StartDate = today,
            EndDate = tier.MonthlyPrice > 0 ? m.PaidUntil : null
        });
        var database = new CompanyDatabase
        {
            Company = company,
            ServerName = cloud!.Value.Server,
            DatabaseName = cloud.Value.Database,
            CredentialKey = m.CloudCredentialKey.Trim()
        };
        db.CompanyDatabases.Add(database);
        db.BranchDirectories.Add(new BranchDirectory
        {
            Company = company,
            CompanyDatabase = database,
            BranchName = m.MainBranchName.Trim(),
            Address = string.IsNullOrWhiteSpace(m.MainBranchAddress) ? null : m.MainBranchAddress.Trim(),
            IsMainBranch = true
        });
        db.SaveChanges();
        ProviderLog.Add(db, _session, company.CompanyId, "TenantCreated", $"{code} {company.CompanyName} on {tier.Tier}");
        db.SaveChanges();
        return OperationResult<Guid>.Ok(company.CompanyId);
    }

    private (string Server, string Database)? ResolveCloudDatabase(MasterCrmDbContext db, string credentialKey, List<string> errors)
    {
        var key = credentialKey?.Trim() ?? "";
        if (key.Length == 0)
        {
            errors.Add("Enter the cloud database's connection-string name (e.g. CloudTenantA).");
            return null;
        }
        if (_databases.TenantCloudConnectionString(key) is not { Length: > 0 } cs)
        {
            errors.Add($"No connection string named '{key}' is configured on this PC (User Secrets → ConnectionStrings:{key}).");
            return null;
        }
        SqlConnectionStringBuilder parsed;
        try
        {
            parsed = new SqlConnectionStringBuilder(cs);
        }
        catch (ArgumentException)
        {
            errors.Add($"Connection string '{key}' is not valid.");
            return null;
        }
        if (db.CompanyDatabases.Any(d => d.ServerName == parsed.DataSource && d.DatabaseName == parsed.InitialCatalog))
        {
            errors.Add($"The cloud database {parsed.InitialCatalog} is already registered to a tenant.");
            return null;
        }
        return (parsed.DataSource, parsed.InitialCatalog);
    }

    // ------------------------------------------------------------------ subscription

    /// <summary>
    /// Same tier → renewal / correction of the current subscription's dates.
    /// Different tier → the current subscription is closed and a new one opens at the new tier's
    /// price (refused if the tenant has more active branches than the new tier allows).
    /// </summary>
    public OperationResult ChangeSubscription(Guid companyId, string tierCode, DateOnly startDate, DateOnly? paidUntil)
    {
        using var db = _databases.Local();
        var company = db.Companies.FirstOrDefault(c => c.CompanyId == companyId);
        if (company is null) return OperationResult.Fail("Tenant not found.");
        var tier = db.TierDefinitions.AsNoTracking().FirstOrDefault(t => t.Tier == tierCode);
        if (tier is null) return OperationResult.Fail("Choose a tier.");
        if (tier.MonthlyPrice > 0 && paidUntil is null) return OperationResult.Fail($"The {tier.Tier} plan is paid: enter the paid-until date.");
        var endDate = tier.MonthlyPrice > 0 ? paidUntil : null;
        if (endDate is { } end && end < startDate) return OperationResult.Fail("Paid-until can't be before the start date.");

        var activeBranches = db.BranchDirectories.Count(b => b.CompanyId == companyId && b.IsActive);
        if (tier.MaxBranches is { } limit && activeBranches > limit)
            return OperationResult.Fail($"{company.CompanyName} has {activeBranches} active branches; the {tier.Tier} plan allows {limit}. " +
                                        "Deactivate the extra branches first (their records are kept, read-only).");

        var current = db.CompanySubscriptions.FirstOrDefault(s => s.CompanyId == companyId && s.IsActive);
        if (current is not null && current.Tier == tier.Tier)
        {
            current.StartDate = startDate;
            current.EndDate = endDate;
            ProviderLog.Add(db, _session, companyId, "SubscriptionRenewed",
                $"{tier.Tier} {AppClock.FormatDate(startDate)} to {(endDate is null ? "open-ended" : AppClock.FormatDate(endDate))}");
            db.SaveChanges();
            return OperationResult.Ok();
        }

        // Close, then open: two saves in one transaction (one active subscription at a time).
        var strategy = db.Database.CreateExecutionStrategy();
        strategy.Execute(() =>
        {
            using var tx = db.Database.BeginTransaction();
            if (current is not null)
            {
                current.IsActive = false;
                var closeOn = startDate.AddDays(-1);
                if (current.EndDate is null || current.EndDate > closeOn)
                    current.EndDate = closeOn < current.StartDate ? current.StartDate : closeOn;
                db.SaveChanges();
            }
            db.CompanySubscriptions.Add(new CompanySubscription
            {
                CompanyId = companyId, Tier = tier.Tier, MonthlyPrice = tier.MonthlyPrice, StartDate = startDate, EndDate = endDate
            });
            ProviderLog.Add(db, _session, companyId, "SubscriptionChanged",
                $"{current?.Tier ?? "none"} → {tier.Tier} from {AppClock.FormatDate(startDate)}");
            db.SaveChanges();
            tx.Commit();
        });
        return OperationResult.Ok();
    }

    /// <summary>
    /// The club's own mailbox. Every email the club sends from the CRMS says "reply to" this address,
    /// so members' answers reach the club (the CRMS itself never receives email). Clubs get the
    /// change after "Sync Master to cloud"; their PCs show it from the next sign-in or send.
    /// </summary>
    public OperationResult ChangeContactEmail(Guid companyId, string? email)
    {
        var address = (email ?? "").Trim();
        if (InputRules.Email(address, "Contact email", required: true) is { } bad) return OperationResult.Fail(bad);
        using var db = _databases.Local();
        var company = db.Companies.FirstOrDefault(c => c.CompanyId == companyId);
        if (company is null) return OperationResult.Fail("Tenant not found.");
        if (company.ContactEmail == address) return OperationResult.Ok();
        var before = company.ContactEmail;
        company.ContactEmail = address;
        ProviderLog.Add(db, _session, companyId, "ContactEmailChanged", $"{company.CompanyName}: {before} → {address}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Suspension keeps every record; the club's app turns read-only at its next sign-in.</summary>
    public OperationResult SetSuspended(Guid companyId, bool suspended)
    {
        using var db = _databases.Local();
        var company = db.Companies.FirstOrDefault(c => c.CompanyId == companyId);
        if (company is null) return OperationResult.Fail("Tenant not found.");
        company.IsActive = !suspended;
        ProviderLog.Add(db, _session, companyId, suspended ? "TenantSuspended" : "TenantReinstated", company.CompanyName);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ branches & keys

    /// <summary>Adds a non-main branch, within the tier's branch limit. Its rows go to the tenant's one cloud database.</summary>
    public OperationResult<Guid> AddBranch(Guid companyId, string name, string? address)
    {
        if (InputRules.Title(name, "Branch name", 150) is { } badName) return OperationResult<Guid>.Fail(badName);
        if (InputRules.Address(address, "Address", 300) is { } badAddress) return OperationResult<Guid>.Fail(badAddress);
        using var db = _databases.Local();
        var main = db.BranchDirectories.AsNoTracking().FirstOrDefault(b => b.CompanyId == companyId && b.IsMainBranch);
        if (main is null) return OperationResult<Guid>.Fail("Tenant not found (or it has no Main branch).");
        if (LimitProblem(db, companyId, adding: 1) is { } problem) return OperationResult<Guid>.Fail(problem);
        if (db.BranchDirectories.Any(b => b.CompanyId == companyId && b.BranchName == name.Trim()))
            return OperationResult<Guid>.Fail($"This tenant already has a branch named {name.Trim()}.");

        var branch = new BranchDirectory
        {
            CompanyId = companyId,
            CompanyDatabaseId = main.CompanyDatabaseId,
            BranchName = name.Trim(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            IsMainBranch = false
        };
        db.BranchDirectories.Add(branch);
        db.SaveChanges();
        ProviderLog.Add(db, _session, companyId, "BranchAdded", branch.BranchName, branch.BranchId);
        db.SaveChanges();
        return OperationResult<Guid>.Ok(branch.BranchId);
    }

    public OperationResult SetBranchActive(Guid branchId, bool active)
    {
        using var db = _databases.Local();
        var branch = db.BranchDirectories.FirstOrDefault(b => b.BranchId == branchId);
        if (branch is null) return OperationResult.Fail("Branch not found.");
        if (branch.IsMainBranch && !active) return OperationResult.Fail("The Main branch can't be deactivated.");
        if (branch.IsActive == active) return OperationResult.Ok();
        if (active && LimitProblem(db, branch.CompanyId, adding: 1) is { } problem) return OperationResult.Fail(problem);
        branch.IsActive = active;
        ProviderLog.Add(db, _session, branch.CompanyId, active ? "BranchReactivated" : "BranchDeactivated", branch.BranchName, branchId);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    private static string? LimitProblem(MasterCrmDbContext db, Guid companyId, int adding)
    {
        var tier = db.CompanySubscriptions.AsNoTracking().Where(s => s.CompanyId == companyId && s.IsActive)
            .Select(s => s.Tier).FirstOrDefault() ?? SubscriptionTiers.Basic;
        var limit = db.TierDefinitions.AsNoTracking().Where(t => t.Tier == tier).Select(t => t.MaxBranches).FirstOrDefault();
        var active = db.BranchDirectories.Count(b => b.CompanyId == companyId && b.IsActive);
        return limit is { } max && active + adding > max
            ? $"The {tier} plan allows {max} branch(es) and this tenant already has {active}. Upgrade the plan first."
            : null;
    }

    /// <summary>
    /// Issues a NEW key for a branch (any previous key of that branch is revoked). The plain key is
    /// returned once for the club to enter at activation; Master keeps only its SHA-256 hash.
    /// </summary>
    public OperationResult<IssuedKey> IssueKey(Guid branchId)
    {
        using var db = _databases.Local();
        var branch = db.BranchDirectories.Include(b => b.Company).FirstOrDefault(b => b.BranchId == branchId);
        if (branch is null) return OperationResult<IssuedKey>.Fail("Branch not found.");
        if (!branch.IsActive) return OperationResult<IssuedKey>.Fail("Reactivate the branch before issuing a key.");

        var now = Clock.UtcNow;
        foreach (var old in db.CompanySyncCredentials.Where(k => k.BranchId == branchId && k.IsActive))
        {
            old.IsActive = false;
            old.RevokedAt = now;
        }
        var key = SyncKeys.Generate();
        db.CompanySyncCredentials.Add(new CompanySyncCredential
        {
            CompanyId = branch.CompanyId,
            BranchId = branchId,
            ApiKeyHash = SyncKeys.Hash(key),
            KeyHint = SyncKeys.Hint(key),
            IssuedAt = now
        });
        ProviderLog.Add(db, _session, branch.CompanyId, "KeyIssued", $"{branch.BranchName} key …{SyncKeys.Hint(key)}", branchId);
        db.SaveChanges();
        return OperationResult<IssuedKey>.Ok(new IssuedKey(branch.Company!.CompanyName, branch.BranchName, key));
    }

    public OperationResult RevokeKey(Guid credentialId)
    {
        using var db = _databases.Local();
        var key = db.CompanySyncCredentials.FirstOrDefault(k => k.CredentialId == credentialId);
        if (key is null) return OperationResult.Fail("Key not found.");
        if (!key.IsActive) return OperationResult.Ok();
        key.IsActive = false;
        key.RevokedAt = Clock.UtcNow;
        ProviderLog.Add(db, _session, key.CompanyId, "KeyRevoked", $"key …{key.KeyHint}", key.BranchId);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    // ------------------------------------------------------------------ cloud schema

    /// <summary>
    /// Creates / updates the tenant's cloud database schema (the same branch schema every branch
    /// uses). Needed once per tenant before its first sync, and after a release adds migrations.
    /// </summary>
    public OperationResult<string> ApplyCloudSchema(Guid companyId)
    {
        string credentialKey;
        using (var db = _databases.Local())
        {
            var cloud = db.CompanyDatabases.AsNoTracking().FirstOrDefault(d => d.CompanyId == companyId && d.IsActive);
            if (cloud is null) return OperationResult<string>.Fail("This tenant has no cloud database registered.");
            credentialKey = cloud.CredentialKey;
        }
        if (_databases.TenantCloudConnectionString(credentialKey) is not { Length: > 0 } cs)
            return OperationResult<string>.Fail($"Connection string '{credentialKey}' is not configured on this PC.");

        using var target = CrmsDbContextFactory.CreateBranchForSync(cs);
        var pending = target.Database.GetPendingMigrations().ToList();
        target.Database.Migrate();

        using (var db = _databases.Local())
        {
            ProviderLog.Add(db, _session, companyId, "CloudSchemaApplied", pending.Count == 0 ? "already up to date" : $"{pending.Count} migration(s)");
            db.SaveChanges();
        }
        return OperationResult<string>.Ok(pending.Count == 0
            ? "The cloud database schema was already up to date."
            : $"Applied {pending.Count} migration(s) to the cloud database.");
    }

    private static LicenceStatus StatusOf(CompanySubscription? sub, bool suspended) =>
        Entitlements.Status(new LicenceSnapshot(sub?.Tier ?? SubscriptionTiers.Basic, sub?.EndDate, suspended,
            new HashSet<string>(), new HashSet<string>()), Clock.Today);
}
