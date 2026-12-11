namespace NTA.API;

/// <summary>
/// Where athlete photos are kept, in the API's configuration only (User Secrets in development): a club
/// PC never sees the Cloudinary secret. Settings:
///   Cloudinary:Url                      cloudinary://API_KEY:API_SECRET@CLOUD_NAME (or the CLOUDINARY_URL variable)
///   Cloudinary:CloudName / ApiKey / ApiSecret   the same, as three values (these win over the Url)
///   Cloudinary:Folder                   top folder for this system's photos (default "nta-crms")
///   Photos:Mode                         Cloudinary (default) | File (tests: photos are written to Photos:FileFolder) | Disabled
///   Photos:DailyCapPerClub              at most this many uploads per club per day (default 300)
/// </summary>
public sealed class PhotoSettings
{
    public const string Cloudinary = "Cloudinary", File = "File", Disabled = "Disabled";

    public PhotoSettings(IConfiguration configuration)
    {
        var photos = configuration.GetSection("Photos");
        var c = configuration.GetSection("Cloudinary");
        Mode = photos["Mode"] switch
        {
            { } m when m.Equals(File, StringComparison.OrdinalIgnoreCase) => File,
            { } m when m.Equals(Disabled, StringComparison.OrdinalIgnoreCase) => Disabled,
            _ => Cloudinary
        };
        FileFolder = string.IsNullOrWhiteSpace(photos["FileFolder"]) ? Path.Combine(Path.GetTempPath(), "nta-crms-photos") : photos["FileFolder"]!;
        DailyCapPerClub = int.TryParse(photos["DailyCapPerClub"], out var cap) && cap > 0 ? cap : 300;

        // cloudinary://key:secret@cloud, as Cloudinary's dashboard shows it.
        string? urlCloud = null, urlKey = null, urlSecret = null;
        var url = c["Url"] ?? configuration["CLOUDINARY_URL"];
        if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == "cloudinary")
        {
            urlCloud = uri.Host;
            var parts = Uri.UnescapeDataString(uri.UserInfo).Split(':', 2);
            urlKey = parts[0];
            urlSecret = parts.Length > 1 ? parts[1] : null;
        }
        CloudName = Clean(c["CloudName"]) ?? Clean(urlCloud) ?? "";
        ApiKey = Clean(c["ApiKey"]) ?? Clean(urlKey) ?? "";
        ApiSecret = Clean(c["ApiSecret"]) ?? Clean(urlSecret) ?? "";
        Folder = (Clean(c["Folder"]) ?? "nta-crms").Trim('/');
    }

    public string Mode { get; }
    public string FileFolder { get; }
    public int DailyCapPerClub { get; }
    public string CloudName { get; }
    public string ApiKey { get; }
    public string ApiSecret { get; }
    public string Folder { get; }

    /// <summary>Why no photo can be stored with these settings, or null.</summary>
    public string? Problem => Mode switch
    {
        Disabled => "Photo storage is switched off on the server (Photos:Mode).",
        Cloudinary when CloudName.Length == 0 || ApiKey.Length == 0 || ApiSecret.Length == 0 =>
            "Photo storage is not set up on the server: Cloudinary's cloud name, API key and API secret are needed (set-cloudinary-secrets.cmd).",
        _ => null
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
