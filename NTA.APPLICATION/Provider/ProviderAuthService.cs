using Microsoft.AspNetCore.Identity;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Services;

namespace NTA.APPLICATION.Provider;

/// <summary>
/// Super-admin sign-in for the Provider Console (ERD: SUPER_ADMIN_USER, kept as ASP.NET Identity
/// users in the LOCAL Master; never synced). Platform-level accounts — not tied to any club.
/// </summary>
public sealed class ProviderAuthService
{
    private static readonly PasswordHasher<IdentityUser<Guid>> Hasher = new();
    private readonly MasterDatabases _databases;

    public ProviderAuthService(MasterDatabases databases) => _databases = databases;

    public bool AnyAdmins()
    {
        using var db = _databases.Local();
        return db.Users.Any();
    }

    public OperationResult<ProviderSession> Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return OperationResult<ProviderSession>.Fail("Enter your email and password.");
        using var db = _databases.Local();
        var normalized = email.Trim().ToUpperInvariant();
        var user = db.Users.FirstOrDefault(u => u.NormalizedEmail == normalized);
        if (user?.PasswordHash is null ||
            Hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            return OperationResult<ProviderSession>.Fail("Incorrect email or password.");
        return OperationResult<ProviderSession>.Ok(new ProviderSession(user.Id, user.Email ?? email.Trim()));
    }

    /// <summary>Creates the first super admin. Refused once any admin exists.</summary>
    public OperationResult<ProviderSession> CreateFirstAdmin(string email, string password, string confirm)
    {
        var errors = new List<string>();
        email = email?.Trim() ?? "";
        if (email.Length == 0 || !ContactRules.IsValidEmail(email)) errors.Add("Enter a valid email address.");
        if (string.IsNullOrEmpty(password) || password.Length < 8) errors.Add("The password must be at least 8 characters.");
        if (password != confirm) errors.Add("The passwords don't match.");
        if (errors.Count > 0) return OperationResult<ProviderSession>.Fail(errors);

        using var db = _databases.Local();
        if (db.Users.Any()) return OperationResult<ProviderSession>.Fail("A provider account already exists. Sign in instead.");
        var user = new IdentityUser<Guid>
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };
        user.PasswordHash = Hasher.HashPassword(user, password);
        db.Users.Add(user);
        db.SaveChanges();
        return OperationResult<ProviderSession>.Ok(new ProviderSession(user.Id, email));
    }
}
