using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;

namespace NTA.APPLICATION.Common;

/// <summary>
/// The signed-in staff member, at this branch, under this licence. Services check all three
/// locks against this — tier (licence), branch type (Main or not) and role — never the UI alone.
/// </summary>
public sealed class UserSession
{
    public UserSession(
        Guid userId, string fullName, string role,
        Guid branchId, string branchName, bool isMainBranch,
        string companyName, LicenceSnapshot licence)
    {
        UserId = userId;
        FullName = fullName;
        Role = role;
        BranchId = branchId;
        BranchName = branchName;
        IsMainBranch = isMainBranch;
        CompanyName = companyName;
        Licence = licence;
    }

    public Guid UserId { get; }
    public string FullName { get; }
    public string Role { get; }
    public Guid BranchId { get; }
    public string BranchName { get; }
    public bool IsMainBranch { get; }
    public string CompanyName { get; }
    public LicenceSnapshot Licence { get; }

    public bool IsAdmin => Role == UserRoles.Admin;
    public bool HasAtLeast(string role) => UserRoles.HasAtLeast(Role, role);
    public string RoleLabel => Labels.Role(Role);

    /// <summary>Locks #1 (tier) and #2 (branch type) for a feature, as of today.</summary>
    public FeatureAccess Access(string featureCode) =>
        Entitlements.Access(Licence, featureCode, IsMainBranch, Clock.Today);

    public bool CanRead(string featureCode) => Access(featureCode) >= FeatureAccess.ReadOnly;
    public bool CanWrite(string featureCode) => Access(featureCode) == FeatureAccess.Full;

    public LicenceStatus LicenceStatus => Entitlements.Status(Licence, Clock.Today);
}
