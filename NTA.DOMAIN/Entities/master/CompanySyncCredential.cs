namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// ERD: TENANT_SYNC_CREDENTIAL, issued PER BRANCH. The key activates a branch's workstation and
/// authenticates its sync and licence calls. The API derives company AND branch from it, so a
/// branch can never push rows as another branch. Only the SHA-256 hash is stored. Completely
/// separate from staff sign-in (the club's User table).
/// </summary>
public class CompanySyncCredential : MasterEntity
{
    public Guid CredentialId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string ApiKeyHash { get; set; } = string.Empty;
    /// <summary>Last 4 characters of the key, so the provider can tell keys apart. Not secret.</summary>
    public string KeyHint { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
    public BranchDirectory? Branch { get; set; }
}
