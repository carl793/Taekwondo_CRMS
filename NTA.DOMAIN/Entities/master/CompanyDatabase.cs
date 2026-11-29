namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// A tenant's CLOUD database: one per tenant, holding every branch's rows (told apart by
/// BranchId). Only the NAME of the connection string is stored (CredentialKey). The password
/// lives in NTA.API's configuration, never in Master or on a club PC.
/// </summary>
public class CompanyDatabase : MasterEntity
{
    public Guid CompanyDatabaseId { get; set; }
    public Guid CompanyId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string CredentialKey { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
}
