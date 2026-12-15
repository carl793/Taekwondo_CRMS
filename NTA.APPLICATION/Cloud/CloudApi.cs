using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NTA.INFRASTRUCTURE.sync;

namespace NTA.APPLICATION.Cloud;

/// <summary>Encrypts a secret for this machine (the desktop app supplies Windows DPAPI).</summary>
public interface ISecretProtector
{
    string Protect(string secret);
    string Unprotect(string protectedSecret);
}

/// <summary>The cloud answered, but refused (bad key, rejected rows...). Message is staff-readable.</summary>
public sealed class CloudApiException(string message, HttpStatusCode status) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

/// <summary>
/// The desktop app's only door to the cloud: NTA.API, authenticated with this branch's key.
/// Never a direct SQL connection to a cloud database. Network failures surface as
/// HttpRequestException / TaskCanceledException ("unreachable"); refusals as CloudApiException.
/// </summary>
public sealed class CloudApi
{
    private readonly HttpClient? _http;

    public CloudApi(string? baseUrl, HttpClient? http = null)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)) return;
        _http = http ?? new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = TimeSpan.FromSeconds(30) };
        _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    }

    public bool IsConfigured => _http is not null;

    public async Task<LicenceResponse> GetLicenceAsync(string key, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Get, "api/licence", key);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<LicenceResponse>(ct)
               ?? throw new CloudApiException("The cloud sent an empty licence.", response.StatusCode);
    }

    public async Task<SyncPushResponse> PushAsync(string key, string entity, IEnumerable<Dictionary<string, object?>> rows, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/sync/push", key);
        request.Content = JsonContent.Create(new { Entity = entity, Rows = rows });
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<SyncPushResponse>(ct) ?? new SyncPushResponse();
    }

    /// <summary>Lab 3: one page of one table's rows from the club's cloud database (see SyncPullResponse).</summary>
    public async Task<SyncPullResponse> PullAsync(string key, string entity, DateTime sinceUtc, int skip, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Get, $"api/sync/pull?entity={Uri.EscapeDataString(entity)}&sinceTicks={sinceUtc.Ticks}&skip={skip}", key);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<SyncPullResponse>(ct) ?? new SyncPullResponse();
    }

    /// <summary>Lab 3: the club's branches and branch requests (Main's Branch Management).</summary>
    public async Task<BranchOverview> GetBranchesAsync(string key, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Get, "api/branches", key);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<BranchOverview>(ct) ?? new BranchOverview();
    }

    /// <summary>Lab 3: Main's Admin asks the provider for a new branch.</summary>
    public async Task<BranchRequestInfo> RequestBranchAsync(string key, BranchRequestCreate body, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/branches/requests", key);
        request.Content = JsonContent.Create(body);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<BranchRequestInfo>(ct) ?? new BranchRequestInfo();
    }

    /// <summary>Lab 3: withdraws a request the provider hasn't decided yet.</summary>
    public async Task CancelBranchRequestAsync(string key, Guid requestId, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, $"api/branches/requests/{requestId}/cancel", key);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
    }

    /// <summary>Lab 3, branch set-up: a new branch creates its own first Admin account (safe to repeat with the same UserId).</summary>
    public async Task<BranchAdminCreated> CreateBranchAdminAsync(string key, BranchAdminCreate body, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/onboarding/admin", key);
        request.Content = JsonContent.Create(body);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<BranchAdminCreated>(ct)
               ?? throw new CloudApiException("The cloud did not confirm the account.", response.StatusCode);
    }

    /// <summary>Sends one approved email (safe to repeat: the API sends each EmailId once).</summary>
    public async Task<EmailSendResponse> SendEmailAsync(string key, EmailSendRequest email, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/email/send", key);
        request.Content = JsonContent.Create(email);
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<EmailSendResponse>(ct) ?? new EmailSendResponse();
    }

    /// <summary>Stores an athlete photo through the API (which holds the Cloudinary secret).</summary>
    public async Task<PhotoUploadResponse> UploadPhotoAsync(string key, byte[] jpeg, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/photos", key);
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(jpeg);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "photo.jpg");
        request.Content = form;
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
        return await response.Content.ReadFromJsonAsync<PhotoUploadResponse>(ct)
               ?? throw new CloudApiException("The cloud did not say where the photo was stored.", response.StatusCode);
    }

    /// <summary>Deletes a replaced or removed photo (only photos in this club's own folder are accepted).</summary>
    public async Task DeletePhotoAsync(string key, string publicId, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/photos/delete", key);
        request.Content = JsonContent.Create(new PhotoDeleteRequest { PublicId = publicId });
        using var response = await Http.SendAsync(request, ct);
        await EnsureOk(response);
    }

    /// <summary>
    /// Downloads a stored photo to show it (straight from Cloudinary's delivery network: no branch key is sent).
    /// Only https addresses, or local files in the API's test mode; at most 5 MB.
    /// </summary>
    public async Task<byte[]?> DownloadPhotoAsync(string url, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return null;
        if (uri.IsFile) return File.Exists(uri.LocalPath) ? await File.ReadAllBytesAsync(uri.LocalPath, ct) : null;
        if (uri.Scheme != Uri.UriSchemeHttps) return null;
        using var response = await (_http ?? Downloads).GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > 5 * 1024 * 1024) return null;
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        return bytes.Length is > 0 and <= 5 * 1024 * 1024 ? bytes : null;
    }

    private static readonly HttpClient Downloads = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = TimeSpan.FromSeconds(20) };

    private HttpClient Http => _http ?? throw new InvalidOperationException("Cloud API address (Sync:ApiBaseUrl) is not configured.");

    private static HttpRequestMessage Request(HttpMethod method, string path, string key)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(SyncKeys.Header, key);
        return request;
    }

    private static async Task EnsureOk(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync();
        string? detail = null;
        try
        {
            if (body.Contains("\"error\"")) detail = JsonDocument.Parse(body).RootElement.GetProperty("error").GetString();
        }
        catch (JsonException) { }

        throw new CloudApiException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "The cloud did not accept this branch's key (unknown or revoked).",
            _ => detail ?? $"The cloud returned {(int)response.StatusCode} {response.ReasonPhrase}."
        }, response.StatusCode);
    }
}
