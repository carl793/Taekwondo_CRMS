namespace NTA.DOMAIN.Entities.Branch;

/// <summary>
/// LOCAL-ONLY (Lab 3): how far this database has downloaded each table from the club's cloud database.
/// The cursor is the cloud's own arrival time of the last row received (SyncedAt there, stamped by the
/// API's single clock), so no PC's clock matters. Never synced (not ISyncTracked).
/// </summary>
public class SyncCursor
{
    /// <summary>The table's entity name, e.g. "Athlete".</summary>
    public string Entity { get; set; } = string.Empty;
    public DateTime SinceUtc { get; set; }
    public DateTime UpdatedAt { get; set; }
}
