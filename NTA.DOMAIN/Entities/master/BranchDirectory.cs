namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// Authoritative list of every club's branches (ERD: BRANCH_DIRECTORY). BranchId is issued here
/// and copied into the club's own Branch table. CompanyDatabase = where this branch's rows go in
/// the cloud. The first branch of a company is its Main branch, and that never changes.
/// </summary>
public class BranchDirectory : MasterEntity
{
    public Guid BranchId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CompanyDatabaseId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
    public CompanyDatabase? CompanyDatabase { get; set; }
}
