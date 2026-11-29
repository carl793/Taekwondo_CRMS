using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NTA.INFRASTRUCTURE.sync;

/// <summary>
/// One push = rows of ONE table from one branch. There is no branch or tenant field: the API
/// derives both from the branch's sync key, so a branch can only ever write as itself.
/// </summary>
public sealed class SyncPushRequest
{
    /// <summary>CLR entity name, e.g. "Athlete". Only sync-tracked entities of the branch schema are accepted.</summary>
    public string Entity { get; set; } = "";
    /// <summary>Scalar column values by property name (PK, BranchId, timestamps, IsDeleted included).</summary>
    public List<Dictionary<string, JsonElement>> Rows { get; set; } = new();
}

public sealed class SyncPushResponse
{
    public int Applied { get; set; }
    /// <summary>Rows ignored because the cloud already holds a newer version (UpdatedAt).</summary>
    public int SkippedOlder { get; set; }
}

/// <summary>
/// GET api/licence — who this key belongs to and what the tenant's tier unlocks right now.
/// The desktop app caches it (BranchLicense) so the same rules apply offline.
/// </summary>
public sealed class LicenceResponse
{
    public Guid CompanyId { get; set; }
    public string CompanyCode { get; set; } = "";
    public string CompanyName { get; set; } = "";
    /// <summary>
    /// The club's contact email (Provider Console): every email the club sends says "reply to" this
    /// mailbox, because the app itself only sends. Empty from an older API.
    /// </summary>
    public string ContactEmail { get; set; } = "";
    public bool IsSuspended { get; set; }

    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = "";
    public bool IsMainBranch { get; set; }

    public string Tier { get; set; } = "";
    public DateOnly? SubscriptionEndDate { get; set; }
    public int? MaxBranches { get; set; }
    public List<string> GrantedFeatures { get; set; } = new();
    public List<string> BasicFeatures { get; set; } = new();

    public DateTime ServerTimeUtc { get; set; }
}

/// <summary>
/// POST api/email/send — one approved email from a branch. There is no sender field: the API uses
/// its own mail account, the club's name as the display name, and the club's contact address for replies.
/// </summary>
public sealed class EmailSendRequest
{
    /// <summary>Sending is idempotent by this id.</summary>
    public Guid EmailId { get; set; }
    public string ToAddress { get; set; } = "";
    public string ToName { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>A person checked that an earlier, cut-off attempt did not arrive, and asks to send again.</summary>
    public bool ConfirmResend { get; set; }
}

public sealed class EmailSendResponse
{
    /// <summary>It had been sent by an earlier request with the same id: nothing was sent now.</summary>
    public bool AlreadySent { get; set; }
    public string? MessageId { get; set; }
    /// <summary>How it went out when not straight to the recipient, e.g. "redirected to the test inbox".</summary>
    public string? Note { get; set; }
    /// <summary>Where the recipient's reply goes: the club's contact email (null if it has none).</summary>
    public string? ReplyTo { get; set; }
}

/// <summary>
/// Sync API keys. A key is 32 random bytes; Master stores only its SHA-256 (a slow hash is
/// unnecessary for high-entropy random secrets, and a deterministic hash allows a unique index).
/// </summary>
public static class SyncKeys
{
    public const string Header = "X-Sync-Key";

    public static string Generate() =>
        "nta_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key.Trim())));

    public static string Hint(string key) => key.Trim()[^4..];
}
