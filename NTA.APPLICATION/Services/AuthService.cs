using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Security;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Staff sign-in against this branch's own copy of the club's User table — so it works offline,
/// at every branch. The session carries the branch and the licence, for the three locks.
/// </summary>
public sealed class AuthService
{
    private readonly CrmsDatabases _databases;

    public AuthService(CrmsDatabases databases) => _databases = databases;

    public OperationResult<UserSession> Login(string email, string password, BranchLicense licence)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return OperationResult<UserSession>.Fail("Enter your email and password.");
        // Lab 3: a new branch is set up first (its own Admin account); until then nobody signs in there.
        if (Licensing.BranchOnboardingService.IsRequired(_databases, licence))
            return OperationResult<UserSession>.Fail("This branch is new and not set up yet: create its Admin account first (Set up branch).");

        using var db = _databases.Branch();
        var normalized = email.Trim();
        var user = db.Users.Include(u => u.Branch).FirstOrDefault(u => u.Email == normalized);

        // Same message for unknown email and wrong password — don't reveal which accounts exist.
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
            return OperationResult<UserSession>.Fail("Incorrect email or password.");
        if (!user.IsActive)
            return OperationResult<UserSession>.Fail("This account has been deactivated. Contact your Admin.");
        if (UserRoles.Rank(user.Role) == 0)
            return OperationResult<UserSession>.Fail("This account has no role assigned.");
        if (user.BranchId is { } home && home != licence.BranchId)
            return OperationResult<UserSession>.Fail(
                $"This account belongs to the {user.Branch?.BranchName ?? "other"} branch and can't sign in at {licence.BranchName}.");

        // LastLoginAt is local-only: a direct update, so the row isn't marked as changed for sync
        // (and a non-main branch never "edits" a club-wide row).
        db.Users.Where(u => u.UserId == user.UserId)
            .ExecuteUpdate(s => s.SetProperty(u => u.LastLoginAt, AppClock.UtcNow));

        return OperationResult<UserSession>.Ok(new UserSession(
            user.UserId, user.FullName, user.Role,
            licence.BranchId, licence.BranchName, licence.IsMainBranch,
            licence.CompanyName, licence.ToSnapshot()));
    }

    public bool AnyUsers()
    {
        using var db = _databases.Branch();
        return db.Users.Any();
    }
}
