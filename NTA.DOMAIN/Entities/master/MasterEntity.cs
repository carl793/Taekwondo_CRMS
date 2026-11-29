using NTA.DOMAIN.Common;

namespace NTA.DOMAIN.Entities.Master;

/// <summary>
/// Master rows are edited in the LOCAL Master database (Provider Console) and pushed to the
/// cloud Master that NTA.API reads: the same "work locally, sync to cloud" pattern as the clubs.
/// </summary>
public abstract class MasterEntity : ISyncable
{
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? SyncedAt { get; set; }
}
