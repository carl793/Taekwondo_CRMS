using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Security;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Licensing;

/// <summary>One line of the set-up summary: what arrived from Main, and how many.</summary>
public sealed record ReceivedItem(string What, int Count);

/// <summary>What a new branch received from Main, shown on the first page of its set-up.</summary>
public sealed record OnboardingSummary(
    string CompanyName, string BranchName, IReadOnlyList<ReceivedItem> Received, IReadOnlyList<string> BuiltIn, int Records);

/// <summary>The branch's first Admin account, typed at its set-up.</summary>
public sealed class BranchAdminModel
{
    /// <summary>Chosen once per set-up window, so pressing the button again after a lost answer never makes a second account.</summary>
    public Guid UserId { get; init; } = Guid.NewGuid();
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

/// <summary>
/// Lab 3, a new branch's set-up (onboarding), between activation and the first sign-in. Decided with Angga on 2026-12-15:
///   - Seeded, nothing to type: the club's look-ups and settings are club-wide and Main's to decide (single writer), so a new
///     branch receives them from Main at activation (belts, age and weight categories, plans, fees, promos, email templates,
///     risk rules, inquiry reasons, the branch list). Payment methods and disciplines are fixed lists built into the app.
///   - Asked at the set-up: only what Main can't know, the branch's own Admin account (homed at this branch, so it signs
///     in here only). It is created in the cloud through api/onboarding/admin and downloaded at once; Main takes it into
///     People on its next Sync.
/// Required when the branch is new: not Main, no staff account has ever been homed here, and it has no records yet.
/// A branch already in use before this existed (records, signed in with a club-wide Admin) keeps working as before.
/// </summary>
public sealed class BranchOnboardingService
{
    private readonly CrmsDatabases _databases;
    private readonly CloudApi _cloud;
    private readonly LicenceService _licences;

    public BranchOnboardingService(CrmsDatabases databases, CloudApi cloud, LicenceService licences)
    {
        _databases = databases;
        _cloud = cloud;
        _licences = licences;
    }

    /// <summary>Whether this activated branch must be set up before anyone signs in.</summary>
    public static bool IsRequired(CrmsDatabases databases, BranchLicense? licence)
    {
        if (licence is not { IsMainBranch: false }) return false;
        using var db = databases.BranchForSync();
        var branchId = licence.BranchId;
        return !db.Users.IgnoreQueryFilters().Any(u => u.BranchId == branchId)
               && !db.Athletes.IgnoreQueryFilters().Any(a => a.BranchId == branchId)
               && !db.Leads.IgnoreQueryFilters().Any(l => l.BranchId == branchId);
    }

    public OnboardingSummary Summary()
    {
        var licence = _licences.LoadLocal() ?? throw new InvalidOperationException("This workstation is not activated.");
        using var db = _databases.BranchForSync();
        var branchId = licence.BranchId;
        var received = new List<ReceivedItem>
        {
            new("Membership plans", db.MembershipPlans.Count(p => !p.IsDeleted)),
            new("Fees", db.ChargeFees.Count(f => !f.IsDeleted)),
            new("Promos and discounts", db.Promos.Count(p => !p.IsDeleted)),
            new("Belt ranks", db.BeltRanks.Count(b => !b.IsDeleted)),
            new("Age categories", db.AgeCategories.Count(a => !a.IsDeleted)),
            new("Weight categories", db.WeightCategories.Count(w => !w.IsDeleted)),
            new("Inquiry reasons", db.InquiryReasonTypes.Count(r => !r.IsDeleted)),
            new("Email templates", db.EmailTemplateConfigs.Count(t => !t.IsDeleted)),
            new("Risk rules", db.RiskRuleConfigs.Count(r => !r.IsDeleted)),
            // This branch included, even before Main's next Sync lists it.
            new("Branches of the club", db.Branches.Count(b => !b.IsDeleted) + (db.Branches.Any(b => b.BranchId == branchId) ? 0 : 1)),
        };
        var records = db.Athletes.IgnoreQueryFilters().Count(a => a.BranchId == branchId) + db.Leads.IgnoreQueryFilters().Count(l => l.BranchId == branchId);
        return new OnboardingSummary(licence.CompanyName, licence.BranchName, received,
            [$"Payment methods: {string.Join(", ", PaymentMethods.All)}", $"Disciplines: {string.Join(", ", Specializations.All.Where(d => d != Specializations.Both))} (or both)"],
            records);
    }

    /// <summary>The account's typing errors (empty when it can be sent).</summary>
    public static List<string> Validate(BranchAdminModel m)
    {
        var errors = new List<string>();
        var name = (m.FullName ?? "").Trim();
        var email = (m.Email ?? "").Trim();
        if (name.Length == 0) errors.Add("Full name is required.");
        else if (name.Length > 150) errors.Add("Full name: at most 150 characters.");
        if (!ContactRules.IsValidEmail(email)) errors.Add("A valid email address is required (it is the sign-in name).");
        else if (email.Length > 200) errors.Add("Email: at most 200 characters.");
        if ((m.Password ?? "").Length < PeopleService.MinPasswordLength) errors.Add($"Password: at least {PeopleService.MinPasswordLength} characters.");
        else if (m.Password != m.ConfirmPassword) errors.Add("The two passwords don't match.");
        return errors;
    }

    /// <summary>
    /// Creates the branch's first Admin in the cloud, downloads it (with the branch's own row in the club's branch list),
    /// and notes it in this branch's audit log. Safe to press again: the same UserId never makes a second account.
    /// Returns the email to sign in with.
    /// </summary>
    public async Task<OperationResult<string>> CreateAdminAsync(BranchAdminModel m, CancellationToken ct = default)
    {
        var licence = _licences.LoadLocal();
        if (licence is null) return OperationResult<string>.Fail("This workstation is not activated.");
        if (licence.IsMainBranch) return OperationResult<string>.Fail("The Main branch manages its staff in People.");
        var errors = Validate(m);
        if (errors.Count > 0) return OperationResult<string>.Fail(errors);
        var email = m.Email!.Trim().ToLowerInvariant();
        using (var db = _databases.BranchForSync())
            if (db.Users.IgnoreQueryFilters().Any(u => u.Email == email && u.UserId != m.UserId))
                return OperationResult<string>.Fail($"Another staff account of the club already uses {email}. Use a different email.");
        if (_licences.SyncKey() is not { } key) return OperationResult<string>.Fail("This workstation's branch key is missing.");

        try
        {
            await _cloud.CreateBranchAdminAsync(key, new BranchAdminCreate
            {
                UserId = m.UserId, FullName = m.FullName!.Trim(), Email = email, PasswordHash = PasswordHasher.Hash(m.Password!)
            }, ct);
            await new BranchDownload(_databases, _cloud).PullAsync(key, isMain: false, consolidation: false, ct);
        }
        catch (CloudApiException ex)
        {
            return OperationResult<string>.Fail(ex.Message);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return OperationResult<string>.Fail("The set-up needs the internet to reach the cloud. Check the connection and press the button again.");
        }

        using (var db = _databases.Branch())
        {
            if (!db.Users.Any(u => u.UserId == m.UserId))
                return OperationResult<string>.Fail("The account was created but hasn't arrived on this PC yet. Press the button again.");
            if (!db.AuditLogs.Any(a => a.EntityId == m.UserId && a.ActionType == AuditActions.Create))
            {
                db.AuditLogs.Add(new AuditLog
                {
                    AuditId = Guid.NewGuid(), UserId = m.UserId, ActionType = AuditActions.Create, EntityAffected = nameof(NTA.DOMAIN.Entities.Club.User),
                    EntityId = m.UserId, Details = $"Branch set-up: {m.FullName!.Trim()} ({email}) created as this branch's Admin", Timestamp = AppClock.UtcNow
                });
                db.SaveChanges();
            }
        }
        return OperationResult<string>.Ok(email);
    }
}
