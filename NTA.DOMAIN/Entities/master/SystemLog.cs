namespace NTA.DOMAIN.Entities.Master;

/// <summary>Platform events (sync runs, failures, provider actions). Feeds the Provider dashboard.</summary>
public class SystemLog : MasterEntity
{
    public Guid LogId { get; set; }
    /// <summary>Null = master-level event.</summary>
    public Guid? CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public string LogType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; }

    public Company? Company { get; set; }
}
