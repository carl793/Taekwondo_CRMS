using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Services;

public enum PhotoOutcomeKind { Saved, Pending, Removed, Failed }

/// <summary>What happened to a photo, in words staff can read.</summary>
public sealed record PhotoOutcome(PhotoOutcomeKind Kind, string Message)
{
    public bool Succeeded => Kind != PhotoOutcomeKind.Failed;
}

/// <summary>
/// Athlete photos (optional). The picture is taken with the PC's camera or picked from a file, cropped to a
/// square by the screen, and stored on Cloudinary through NTA.API (the desktop never holds the Cloudinary
/// secret). The athlete row keeps only the address, so it syncs like any other edit.
/// Rules:
///   - consent is required: the athlete, or the guardian for a minor, agreed to the photo being kept on file;
///   - any staff member may give a photo to an athlete who has none (at registration, or later);
///   - replacing or removing one needs a Manager or Admin (the photo is what staff check at the desk);
///   - offline: the photo waits on this PC and uploads with the next Sync; until then this PC shows it;
///   - a replaced photo is deleted on Cloudinary too (retried at the next Sync if the cloud was unreachable).
/// </summary>
public sealed class PhotoService : ServiceBase
{
    public const int MaxBytes = 3 * 1024 * 1024;

    private readonly CloudApi _cloud;
    private readonly LicenceService _licences;

    public PhotoService(CrmsDatabases databases, UserSession session, CloudApi cloud, LicenceService licences) : base(databases, session)
    {
        _cloud = cloud;
        _licences = licences;
    }

    /// <summary>May this user put a photo on an athlete who has <paramref name="hasPhoto"/>?</summary>
    public bool CanSet(bool hasPhoto) => Session.CanWrite(Features.Registration) && (!hasPhoto || Session.HasAtLeast(UserRoles.Manager));

    public bool CanRemove => Session.CanWrite(Features.Registration) && Session.HasAtLeast(UserRoles.Manager);

    /// <summary>Stores the photo (a JPEG prepared by the screen) for the athlete.</summary>
    public async Task<PhotoOutcome> SaveAsync(Guid athleteId, byte[] jpeg, bool consent, CancellationToken ct = default)
    {
        if (DenyWrite(Features.Registration) is { } locked) return Fail(locked.ErrorText);
        if (!consent) return Fail("Tick the consent box: the athlete (or the guardian, for a minor) must agree to the photo being kept on file.");
        if (jpeg.Length is 0 or > MaxBytes || jpeg[0] != 0xFF || jpeg[1] != 0xD8) return Fail("The photo could not be read as a JPEG of up to 3 MB.");

        string name;
        bool hadPhoto;
        using (var db = Databases.Branch())
        {
            var athlete = db.Athletes.AsNoTracking().FirstOrDefault(a => a.AthleteId == athleteId);
            if (athlete is null) return Fail("Athlete not found.");
            hadPhoto = athlete.PhotoUrl is not null || PhotoStore.IsPending(athleteId);
            if (hadPhoto && !Session.HasAtLeast(UserRoles.Manager)) return Fail("Only a Manager or Admin can replace an athlete's photo.");
            name = athlete.FullName;
        }
        if (!_cloud.IsConfigured) return Fail("The cloud address (Sync:ApiBaseUrl) is not configured on this PC, so photos can't be stored.");
        if (_licences.SyncKey() is not { } key) return Fail("This workstation is not activated.");

        try
        {
            var stored = await _cloud.UploadPhotoAsync(key, jpeg, ct);
            PhotoStore.Cache(stored.Url, jpeg);
            if (Apply(athleteId, stored, null, out var oldId) is { } refused)
            {
                await DeleteOldAsync(key, stored.PublicId, ct);   // nothing points at it
                return Fail(refused);
            }
            PhotoStore.ClearPending(athleteId);
            await DeleteOldAsync(key, oldId, ct);
            return new(PhotoOutcomeKind.Saved, $"Photo saved for {name}.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Offline: keep it here; the next Sync uploads it. Only this PC shows it until then.
            PhotoStore.SavePending(athleteId, jpeg, new PhotoStore.PendingInfo(Session.UserId, Session.FullName, AppClock.UtcNow));
            return new(PhotoOutcomeKind.Pending, $"No connection to the cloud: {name}'s photo is kept on this PC and uploads with the next Sync.");
        }
        catch (CloudApiException ex)
        {
            return Fail("The photo was not saved: " + ex.Message);
        }
    }

    /// <summary>Removes the athlete's photo (Manager+), here and on Cloudinary.</summary>
    public async Task<PhotoOutcome> RemoveAsync(Guid athleteId, CancellationToken ct = default)
    {
        if (DenyWrite(Features.Registration) is { } locked) return Fail(locked.ErrorText);
        if (Deny(UserRoles.Manager, "remove an athlete's photo") is { } denied) return Fail(denied.ErrorText);
        string? oldId;
        string name;
        using (var db = Databases.Branch())
        {
            var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
            if (athlete is null) return Fail("Athlete not found.");
            var pending = PhotoStore.IsPending(athleteId);
            if (athlete.PhotoUrl is null && !pending) return Fail($"{athlete.FullName} has no photo.");
            name = athlete.FullName;
            oldId = athlete.PhotoPublicId;
            if (athlete.PhotoUrl is not null)
            {
                athlete.PhotoUrl = null;
                athlete.PhotoPublicId = null;
                athlete.PhotoConsent = false;
                Audit(db, AuditActions.PhotoRemove, nameof(Athlete), athleteId, $"{name}: photo removed");
                db.SaveChanges();
            }
            PhotoStore.ClearPending(athleteId);
        }
        if (oldId is not null && _licences.SyncKey() is { } key) await DeleteOldAsync(key, oldId, ct);
        else if (oldId is not null) PhotoStore.AddDelete(oldId);
        return new(PhotoOutcomeKind.Removed, $"{name}'s photo was removed.");
    }

    /// <summary>
    /// Before a Sync: uploads the photos taken here while offline (this branch's athletes only) and finishes
    /// deletes that couldn't reach the cloud. Returns a line for the sync report, or null when there was nothing.
    /// </summary>
    public async Task<string?> UploadPendingAsync(CancellationToken ct = default)
    {
        if (!_cloud.IsConfigured || _licences.SyncKey() is not { } key || Databases.Identity is not { } identity) return null;
        int uploaded = 0, failed = 0;
        string? problem = null;
        foreach (var athleteId in PhotoStore.PendingAthletes())
        {
            using (var db = Databases.Branch())
                if (!db.Athletes.AsNoTracking().Any(a => a.AthleteId == athleteId && a.BranchId == identity.BranchId)) continue;   // another workstation's
            var jpeg = PhotoStore.Pending(athleteId);
            if (jpeg is null) continue;
            var info = PhotoStore.PendingDetails(athleteId);
            try
            {
                var stored = await _cloud.UploadPhotoAsync(key, jpeg, ct);
                PhotoStore.Cache(stored.Url, jpeg);
                var taken = info is null ? "taken offline" : $"taken offline by {info.TakenByName} on {AppClock.FormatDateTime(info.TakenAtUtc)}";
                if (Apply(athleteId, stored, taken, out var oldId) is { } refused)
                {
                    await DeleteOldAsync(key, stored.PublicId, ct);
                    failed++;
                    problem = refused;
                    continue;
                }
                PhotoStore.ClearPending(athleteId);
                await DeleteOldAsync(key, oldId, ct);
                uploaded++;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return uploaded > 0 ? $"{uploaded} offline photo(s) uploaded; the rest wait for the next Sync" : null;
            }
            catch (CloudApiException ex)
            {
                failed++;
                problem = ex.Message;
            }
        }
        await RetryDeletesAsync(key, ct);
        if (uploaded == 0 && failed == 0) return null;
        return $"{uploaded} offline photo(s) uploaded" + (failed > 0 ? $", {failed} not ({problem})" : "");
    }

    /// <summary>The photo to show: one waiting to upload on this PC first, then the stored one (cached here after the first download).</summary>
    public async Task<byte[]?> LoadAsync(Guid athleteId, string? photoUrl, CancellationToken ct = default)
    {
        if (PhotoStore.Pending(athleteId) is { } pending) return pending;
        if (photoUrl is null) return null;
        if (PhotoStore.Cached(photoUrl) is { } cached) return cached;
        try
        {
            var image = await _cloud.DownloadPhotoAsync(photoUrl, ct);
            if (image is not null) PhotoStore.Cache(photoUrl, image);
            return image;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            return null;   // offline and never downloaded on this PC: the screen shows the initials
        }
    }

    /// <summary>
    /// Saves the stored photo on the athlete with its audit line (one unit of work). <paramref name="note"/>: how it
    /// was taken, when that needs saying (offline). Returns a refusal, or null.
    /// </summary>
    private string? Apply(Guid athleteId, PhotoUploadResponse stored, string? note, out string? oldId)
    {
        using var db = Databases.Branch();
        var athlete = db.Athletes.FirstOrDefault(a => a.AthleteId == athleteId);
        oldId = null;
        if (athlete is null) return "The athlete was deleted meanwhile.";
        oldId = athlete.PhotoPublicId;
        var first = athlete.PhotoUrl is null;
        athlete.PhotoUrl = stored.Url;
        athlete.PhotoPublicId = stored.PublicId;
        athlete.PhotoConsent = true;
        Audit(db, first ? AuditActions.PhotoAdd : AuditActions.PhotoChange, nameof(Athlete), athleteId,
            $"{athlete.FullName}: photo {(first ? "added" : "replaced")}, consent confirmed" + (string.IsNullOrEmpty(note) ? "" : $" ({note})"));
        db.SaveChanges();
        return null;
    }

    private async Task DeleteOldAsync(string key, string? publicId, CancellationToken ct)
    {
        if (publicId is null) return;
        if (!_cloud.IsConfigured)
        {
            PhotoStore.AddDelete(publicId);
            return;
        }
        try { await _cloud.DeletePhotoAsync(key, publicId, ct); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CloudApiException)
        {
            PhotoStore.AddDelete(publicId);   // tried again at the next Sync
        }
    }

    private async Task RetryDeletesAsync(string key, CancellationToken ct)
    {
        var left = new List<string>();
        foreach (var publicId in PhotoStore.Deletes())
        {
            try { await _cloud.DeletePhotoAsync(key, publicId, ct); }
            catch (CloudApiException ex) when (ex.Status == System.Net.HttpStatusCode.BadRequest) { /* not this club's: drop it */ }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or CloudApiException) { left.Add(publicId); }
        }
        PhotoStore.SetDeletes(left);
    }

    private static PhotoOutcome Fail(string message) => new(PhotoOutcomeKind.Failed, message);
}
