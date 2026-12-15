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

    /// <summary>Lab 3: the club's branches as Master knows them. Main writes them into its Branch table.</summary>
    public List<BranchInfo> Branches { get; set; } = new();
}

/// <summary>One of the club's branches (Master's BranchDirectory).</summary>
public sealed class BranchInfo
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = "";
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; }
    public bool IsActive { get; set; }
    /// <summary>When the cloud last received this branch's data (null: never).</summary>
    public DateTime? LastSyncUtc { get; set; }
}

/// <summary>
/// GET api/sync/pull (Lab 3): one page of one table's rows from the club's cloud database, changed after
/// the cursor (the cloud's arrival time SyncedAt, then the key). A non-Main branch gets the club-wide rows;
/// Main (Premium, consolidation) gets the other branches' day-to-day rows as read-only copies.
/// </summary>
public sealed class SyncPullResponse
{
    public List<Dictionary<string, JsonElement>> Rows { get; set; } = new();
    /// <summary>Each row's cursor: its SyncedAt in the cloud (same order as Rows).</summary>
    public List<DateTime> Cursors { get; set; } = new();
    public bool HasMore { get; set; }
    /// <summary>The API's clock; the client stores a cursor a little before it, so rows still being written aren't missed.</summary>
    public DateTime ServerTimeUtc { get; set; }
}

/// <summary>GET api/branches (Lab 3): the club's branches and its branch requests.</summary>
public sealed class BranchOverview
{
    public List<BranchInfo> Branches { get; set; } = new();
    public List<BranchRequestInfo> Requests { get; set; } = new();
    public int? MaxBranches { get; set; }
    /// <summary>Why a new request can't be sent now (plan, limit), or null.</summary>
    public string? CannotRequest { get; set; }
}

public sealed class BranchRequestInfo
{
    public Guid RequestId { get; set; }
    public string BranchName { get; set; } = "";
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string Reason { get; set; } = "";
    public string RequestedBy { get; set; } = "";
    public DateTime RequestedAt { get; set; }
    public string Status { get; set; } = "";
    public DateTime? DecidedAt { get; set; }
    public string? DecisionNote { get; set; }
    public Guid? CreatedBranchId { get; set; }
}

/// <summary>POST api/branches/requests (Lab 3): Main's Admin asks the provider for a new branch.</summary>
public sealed class BranchRequestCreate
{
    public string BranchName { get; set; } = "";
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string Reason { get; set; } = "";
    public string RequestedBy { get; set; } = "";
}

/// <summary>
/// POST api/onboarding/admin (Lab 3, branch set-up): a NEW branch creates its own first Admin account. The branch comes
/// from the key, never from the body; the role is always Admin and the home branch always the caller's. The password
/// travels only as its hash (made on the branch PC), the same form a backup sends.
/// </summary>
public sealed class BranchAdminCreate
{
    /// <summary>Chosen by the branch PC once per set-up, so a retry after a lost answer never makes a second account.</summary>
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public sealed class BranchAdminCreated
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = "";
    /// <summary>The account already existed from an earlier attempt with the same UserId: nothing new was made.</summary>
    public bool AlreadyCreated { get; set; }
}

public static class BranchRequestStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Declined = "Declined";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [Pending, Approved, Declined, Cancelled];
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
    /// <summary>Images that travel with the email, e.g. the welcome email's check-in QR code (PNG or JPEG only).</summary>
    public List<EmailAttachment> Attachments { get; set; } = new();
}

/// <summary>
/// One image sent with an email. Inline images are shown inside the message (an HTML copy of the
/// reviewed text, with the image under it); the plain-text copy stays exactly what staff approved.
/// </summary>
public sealed class EmailAttachment
{
    public string FileName { get; set; } = "";
    /// <summary>image/png or image/jpeg.</summary>
    public string ContentType { get; set; } = "";
    /// <summary>The file itself (base64 in JSON).</summary>
    public byte[] Data { get; set; } = [];
    /// <summary>Shown inside the message under this heading (null = an ordinary attachment).</summary>
    public string? InlineCaption { get; set; }
}

/// <summary>An athlete photo stored by the API (Cloudinary, or a file in the test mode).</summary>
public sealed class PhotoUploadResponse
{
    /// <summary>Where the photo can be downloaded (https; file:/// in the API's File test mode).</summary>
    public string Url { get; set; } = "";
    /// <summary>The storage id, needed to delete it when replaced or removed.</summary>
    public string PublicId { get; set; } = "";
}

public sealed class PhotoDeleteRequest
{
    public string PublicId { get; set; } = "";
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
