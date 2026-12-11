using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NTA.APPLICATION.Services;

/// <summary>
/// This PC's own photo files (per Windows user), under %LOCALAPPDATA%\NTA_CRMS\photos:
///   cache\     photos already on Cloudinary, kept so profiles and check-ins show them offline
///   pending\   photos taken while the cloud was unreachable: {athleteId}.jpg + {athleteId}.json, uploaded
///              by the next Sync (the roadmap's "offline: the upload waits and is retried")
///   pending\deletes.txt   replaced photos still to delete on Cloudinary
/// Nothing here is the record: the athlete row (PhotoUrl) is. Losing this folder loses only pending photos.
/// </summary>
public static class PhotoStore
{
    private static string? _root;

    /// <summary>The folder (tests point it at their own).</summary>
    public static string Root
    {
        get => _root ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTA_CRMS", "photos");
        set => _root = value;
    }

    private static string CacheFolder => Path.Combine(Root, "cache");
    private static string PendingFolder => Path.Combine(Root, "pending");
    private static string DeletesFile => Path.Combine(PendingFolder, "deletes.txt");

    /// <summary>Who took a photo that is waiting to upload, and when (for the audit line once it is uploaded).</summary>
    public sealed record PendingInfo(Guid TakenBy, string TakenByName, DateTime TakenAtUtc);

    // ---------------------------------------------------------------- cache

    public static byte[]? Cached(string url)
    {
        var path = CachePath(url);
        try { return File.Exists(path) ? File.ReadAllBytes(path) : null; }
        catch (IOException) { return null; }
    }

    public static void Cache(string url, byte[] image)
    {
        try
        {
            Directory.CreateDirectory(CacheFolder);
            File.WriteAllBytes(CachePath(url), image);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* a cache: best effort */ }
    }

    private static string CachePath(string url) =>
        Path.Combine(CacheFolder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(url)))[..32] + ".img");

    // ---------------------------------------------------------------- pending uploads

    public static bool IsPending(Guid athleteId) => File.Exists(PendingImage(athleteId));

    public static byte[]? Pending(Guid athleteId)
    {
        try { return IsPending(athleteId) ? File.ReadAllBytes(PendingImage(athleteId)) : null; }
        catch (IOException) { return null; }
    }

    public static void SavePending(Guid athleteId, byte[] image, PendingInfo info)
    {
        Directory.CreateDirectory(PendingFolder);
        File.WriteAllText(PendingInfoPath(athleteId), JsonSerializer.Serialize(info));
        File.WriteAllBytes(PendingImage(athleteId), image);
    }

    public static PendingInfo? PendingDetails(Guid athleteId)
    {
        try { return JsonSerializer.Deserialize<PendingInfo>(File.ReadAllText(PendingInfoPath(athleteId))); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    public static void ClearPending(Guid athleteId)
    {
        try
        {
            File.Delete(PendingImage(athleteId));
            File.Delete(PendingInfoPath(athleteId));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Athletes with a photo waiting to upload on this PC (any workstation; the caller keeps its own).</summary>
    public static List<Guid> PendingAthletes()
    {
        if (!Directory.Exists(PendingFolder)) return [];
        return Directory.EnumerateFiles(PendingFolder, "*.jpg")
            .Select(f => Guid.TryParseExact(Path.GetFileNameWithoutExtension(f), "N", out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty).ToList();
    }

    private static string PendingImage(Guid athleteId) => Path.Combine(PendingFolder, $"{athleteId:N}.jpg");
    private static string PendingInfoPath(Guid athleteId) => Path.Combine(PendingFolder, $"{athleteId:N}.json");

    // ---------------------------------------------------------------- deletes still to do

    public static void AddDelete(string publicId)
    {
        try
        {
            Directory.CreateDirectory(PendingFolder);
            File.AppendAllLines(DeletesFile, [publicId]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public static List<string> Deletes()
    {
        try { return File.Exists(DeletesFile) ? File.ReadAllLines(DeletesFile).Where(l => l.Length > 0).Distinct().ToList() : []; }
        catch (IOException) { return []; }
    }

    public static void SetDeletes(IEnumerable<string> remaining)
    {
        try
        {
            var left = remaining.ToList();
            if (left.Count == 0) File.Delete(DeletesFile);
            else File.WriteAllLines(DeletesFile, left);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
