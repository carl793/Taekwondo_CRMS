namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// Lab 3: a Premium club asks the provider for a new branch (decision D3: only the Provider Console creates
/// branches). Written by NTA.API into the CLOUD Master when the club's Main Admin sends the request, and
/// decided in the Provider Console, which reads and updates it in the cloud directly.
/// CLOUD-ONLY on purpose: it is not a MasterEntity (not sync-tracked), so "Sync Master to cloud" never
/// pushes the local copy of this table over the club's requests. The local Master has the (empty) table only
/// because both copies share one schema.
/// </summary>
public class BranchRequest
{
    public Guid RequestId { get; set; }
    public Guid CompanyId { get; set; }
    /// <summary>The Main branch that sent it.</summary>
    public Guid RequestedByBranchId { get; set; }
    /// <summary>The club user's name, as the club sent it.</summary>
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }

    public string BranchName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>Pending, Approved, Declined or Cancelled (BranchRequestStatuses).</summary>
    public string Status { get; set; } = "Pending";
    public DateTime? DecidedAt { get; set; }
    /// <summary>The provider admin who decided (email).</summary>
    public string? DecidedBy { get; set; }
    /// <summary>A decline reason, or a note with the approval.</summary>
    public string? DecisionNote { get; set; }
    /// <summary>The branch the approval created.</summary>
    public Guid? CreatedBranchId { get; set; }

    public Company? Company { get; set; }
}
