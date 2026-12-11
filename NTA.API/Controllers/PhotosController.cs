using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Master;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.API.Controllers;

/// <summary>
/// Athlete photos, stored on Cloudinary with this server's secret (a club PC never holds it).
///   POST api/photos          multipart "file": a JPEG or PNG up to 3 MB → { url, publicId }
///   POST api/photos/delete   { publicId }: a replaced or removed photo
/// Each photo gets a random name in the club's own folder ({Folder}/{club code}/athletes/...), so its address
/// can't be guessed, and a club can only delete photos in its own folder. A suspended club can't upload.
/// The provider's log keeps the outcome and the random name only: no athlete, no picture.
/// </summary>
[ApiController]
[Route("api/photos")]
public sealed partial class PhotosController(MasterCrmDbContext master, BranchKeyAuthenticator auth, PhotoSettings settings,
    CloudinaryClient store, ILogger<PhotosController> log) : ControllerBase
{
    private const string LogType = "Photo";
    private const int MaxBytes = 3 * 1024 * 1024;

    [HttpPost]
    [RequestSizeLimit(MaxBytes + 64 * 1024)]
    public async Task<ActionResult<PhotoUploadResponse>> Upload(IFormFile? file, CancellationToken ct)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (!caller.Company.IsActive || !caller.Branch.IsActive)
            return StatusCode(403, new { error = "The provider has suspended this club's account, so photos can't be saved." });
        if (settings.Problem is { } problem) return StatusCode(503, new { error = problem });

        if (file is null || file.Length == 0) return BadRequest(new { error = "No photo was sent." });
        if (file.Length > MaxBytes) return BadRequest(new { error = "The photo is larger than 3 MB." });
        var image = new byte[file.Length];
        await using (var stream = file.OpenReadStream()) await stream.ReadExactlyAsync(image, ct);
        // Judged by its first bytes, not by the name or type the sender claims.
        if (Kind(image) is not { } contentType) return BadRequest(new { error = "Only JPEG or PNG photos can be saved." });

        var offset = TimeSpan.FromHours(8);   // the clubs' day (Philippines), as for emails
        var since = (DateTime.UtcNow + offset).Date - offset;
        var today = await master.SystemLogs.CountAsync(l => l.CompanyId == caller.Company.CompanyId && l.LogType == LogType && l.Status == "Uploaded" && l.Timestamp >= since, ct);
        if (today >= settings.DailyCapPerClub)
            return StatusCode(429, new { error = $"This club has reached its limit of {settings.DailyCapPerClub} photo uploads for today. Try again tomorrow." });

        var publicId = $"{FolderOf(caller.Company)}/{RandomName()}";
        try
        {
            var (url, id) = await store.UploadAsync(image, contentType, publicId, ct);
            await LogAsync(caller, "Uploaded", id);
            return new PhotoUploadResponse { Url = url, PublicId = id };
        }
        catch (PhotoStoreException ex)
        {
            log.LogWarning("Photo upload failed for {Company}: {Error}", caller.Company.CompanyCode, ex.Message);
            await LogAsync(caller, "Failed", publicId);
            return StatusCode(502, new { error = ex.Message });
        }
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] PhotoDeleteRequest request, CancellationToken ct)
    {
        if (await auth.AuthenticateAsync(Request) is not { } caller)
            return Unauthorized(new { error = "Branch key is missing, unknown or revoked." });
        if (settings.Problem is { } problem) return StatusCode(503, new { error = problem });
        // Only a photo in this club's own folder, named the way this server names them.
        var folder = FolderOf(caller.Company) + "/";
        var id = request.PublicId?.Trim() ?? "";
        if (!id.StartsWith(folder, StringComparison.Ordinal) || !SafeName().IsMatch(id[folder.Length..]))
            return BadRequest(new { error = "That photo does not belong to this club." });
        try
        {
            await store.DeleteAsync(id, ct);
            await LogAsync(caller, "Deleted", id);
            return Ok(new { deleted = true });
        }
        catch (PhotoStoreException ex)
        {
            log.LogWarning("Photo delete failed for {Company}: {Error}", caller.Company.CompanyCode, ex.Message);
            return StatusCode(502, new { error = ex.Message });
        }
    }

    /// <summary>The club's folder: {Folder}/{club code}/athletes (the code is the provider's, never a person's name).</summary>
    private string FolderOf(Company company) => $"{settings.Folder}/{Regex.Replace(company.CompanyCode, "[^A-Za-z0-9_-]", "_")}/athletes";

    /// <summary>16 random bytes as 26 letters and digits: an address nobody can guess.</summary>
    private static string RandomName() => Base32(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    private static string Base32(byte[] bytes)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var text = new System.Text.StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                text.Append(alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) text.Append(alphabet[(buffer << (5 - bits)) & 31]);
        return text.ToString();
    }

    [GeneratedRegex("^[a-z2-7]{20,40}$")]
    private static partial Regex SafeName();

    private static string? Kind(byte[] b) =>
        b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? "image/jpeg"
        : b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 ? "image/png"
        : null;

    private async Task LogAsync(BranchCaller caller, string status, string details)
    {
        master.SystemLogs.Add(new SystemLog
        {
            CompanyId = caller.Company.CompanyId,
            BranchId = caller.Branch.BranchId,
            LogType = LogType,
            Status = status,
            Details = details.Length > 1000 ? details[..1000] : details,
            Timestamp = DateTime.UtcNow
        });
        await master.SaveChangesAsync();
    }
}
