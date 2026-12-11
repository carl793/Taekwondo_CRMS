using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NTA.API;

/// <summary>Cloudinary refused or failed; the message is safe to show staff (never contains the secret).</summary>
public sealed class PhotoStoreException(string message) : Exception(message);

/// <summary>
/// The two Cloudinary calls the system needs, signed with the API secret (which never leaves this server):
///   upload  POST https://api.cloudinary.com/v1_1/{cloud}/image/upload
///   destroy POST https://api.cloudinary.com/v1_1/{cloud}/image/destroy
/// A signature is SHA-1 of the signed parameters, sorted by name and joined as a=1&amp;b=2, followed by the
/// secret (Cloudinary's "authentication signatures"). In the File test mode photos are written to a folder.
/// </summary>
public sealed class CloudinaryClient(HttpClient http, PhotoSettings settings)
{
    private const string Api = "https://api.cloudinary.com/v1_1/";

    /// <summary>Stores the photo under <paramref name="publicId"/> and says where it can be downloaded.</summary>
    public async Task<(string Url, string PublicId)> UploadAsync(byte[] image, string contentType, string publicId, CancellationToken ct)
    {
        if (settings.Mode == PhotoSettings.File)
        {
            var path = FilePath(publicId, contentType);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, image, ct);
            return (new Uri(path).AbsoluteUri, publicId);
        }

        var signed = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["public_id"] = publicId,
            ["timestamp"] = Timestamp()
        };
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in signed) form.Add(new StringContent(value), name);
        form.Add(new StringContent(settings.ApiKey), "api_key");
        form.Add(new StringContent(Sign(signed, settings.ApiSecret)), "signature");
        var file = new ByteArrayContent(image);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", "photo" + (contentType == "image/png" ? ".png" : ".jpg"));

        using var response = await Send(() => http.PostAsync($"{Api}{Uri.EscapeDataString(settings.CloudName)}/image/upload", form, ct));
        var json = await Read(response, ct);
        var url = json.TryGetProperty("secure_url", out var u) ? u.GetString() : null;
        var id = json.TryGetProperty("public_id", out var p) ? p.GetString() : null;
        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(id)) throw new PhotoStoreException("Cloudinary's answer had no photo address.");
        return (url, id);
    }

    /// <summary>Deletes a stored photo. A photo that is already gone counts as deleted.</summary>
    public async Task DeleteAsync(string publicId, CancellationToken ct)
    {
        if (settings.Mode == PhotoSettings.File)
        {
            foreach (var type in new[] { "image/jpeg", "image/png" })
                if (File.Exists(FilePath(publicId, type))) File.Delete(FilePath(publicId, type));
            return;
        }

        var signed = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["invalidate"] = "true",   // the CDN forgets its copies too
            ["public_id"] = publicId,
            ["timestamp"] = Timestamp()
        };
        var fields = new List<KeyValuePair<string, string>>(signed)
        {
            new("api_key", settings.ApiKey),
            new("signature", Sign(signed, settings.ApiSecret))
        };
        using var body = new FormUrlEncodedContent(fields);
        using var response = await Send(() => http.PostAsync($"{Api}{Uri.EscapeDataString(settings.CloudName)}/image/destroy", body, ct));
        var json = await Read(response, ct);
        var result = json.TryGetProperty("result", out var r) ? r.GetString() : null;
        if (result is not ("ok" or "not found")) throw new PhotoStoreException($"Cloudinary did not delete the photo ({result ?? "no answer"}).");
    }

    /// <summary>Cloudinary's request signature (public so the tests can check it against Cloudinary's documented example).</summary>
    public static string Sign(IEnumerable<KeyValuePair<string, string>> signedParameters, string secret)
    {
        var text = string.Join("&", signedParameters.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key}={p.Value}")) + secret;
        return Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(text)));
    }

    private string FilePath(string publicId, string contentType) =>
        Path.Combine(settings.FileFolder, publicId.Replace('/', Path.DirectorySeparatorChar) + (contentType == "image/png" ? ".png" : ".jpg"));

    private static string Timestamp() => DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<HttpResponseMessage> Send(Func<Task<HttpResponseMessage>> call)
    {
        try
        {
            return await call();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new PhotoStoreException("Cloudinary could not be reached from the server.");
        }
    }

    private static async Task<JsonElement> Read(HttpResponseMessage response, CancellationToken ct)
    {
        var text = await response.Content.ReadAsStringAsync(ct);
        JsonElement json;
        try { json = JsonDocument.Parse(text).RootElement.Clone(); }
        catch (JsonException) { throw new PhotoStoreException($"Cloudinary answered {(int)response.StatusCode} without details."); }
        if (response.IsSuccessStatusCode) return json;
        var message = json.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m) ? m.GetString() : null;
        throw new PhotoStoreException(response.StatusCode == System.Net.HttpStatusCode.Unauthorized
            ? "Cloudinary refused the server's API key or secret (check set-cloudinary-secrets.cmd)."
            : $"Cloudinary refused the photo: {message ?? ((int)response.StatusCode).ToString()}.");
    }
}
