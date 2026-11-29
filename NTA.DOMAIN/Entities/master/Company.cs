namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// A client club (ERD: TENANT). Its tier comes from its current CompanySubscription, and branching
/// from that tier's branch limit. Neither is stored here, so there is one source of truth.
/// IsActive = false means suspended by the provider (data kept, read-only).
/// </summary>
public class Company : MasterEntity
{
    public Guid CompanyId { get; set; }
    public string CompanyCode { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<CompanySubscription> Subscriptions { get; set; } = new List<CompanySubscription>();
    public ICollection<CompanyDatabase> Databases { get; set; } = new List<CompanyDatabase>();
    public ICollection<BranchDirectory> Branches { get; set; } = new List<BranchDirectory>();
    public ICollection<CompanySyncCredential> SyncCredentials { get; set; } = new List<CompanySyncCredential>();
}
