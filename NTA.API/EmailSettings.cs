namespace NTA.API;

/// <summary>
/// Mail settings, in the API's configuration only (User Secrets in development): a club PC never
/// sees them. Section "Email":
///   Mode                 Disabled (default) | File | Smtp
///   FileFolder           File mode: where the .eml files are written
///   RedirectAllTo        every email goes to this one test inbox instead of the recipient
///   AllowRealRecipients  must be true before Smtp mode may write to the real recipients (default false)
///   DailyCapPerClub      at most this many emails per club per day (default 100)
///   UtcOffsetHours       the clubs' time zone for that day (default 8, the Philippines)
///   Smtp:Host / Port / User / Password / FromName
/// Fails closed: in Smtp mode with no redirect and AllowRealRecipients not true, nothing is sent.
/// </summary>
public sealed class EmailSettings
{
    public const string Disabled = "Disabled", File = "File", Smtp = "Smtp";

    public EmailSettings(IConfiguration configuration)
    {
        var s = configuration.GetSection("Email");
        Mode = s["Mode"] switch { { } m when m.Equals(File, StringComparison.OrdinalIgnoreCase) => File, { } m when m.Equals(Smtp, StringComparison.OrdinalIgnoreCase) => Smtp, _ => Disabled };
        FileFolder = string.IsNullOrWhiteSpace(s["FileFolder"]) ? Path.Combine(Path.GetTempPath(), "nta-crms-mail") : s["FileFolder"]!;
        RedirectAllTo = string.IsNullOrWhiteSpace(s["RedirectAllTo"]) ? null : s["RedirectAllTo"]!.Trim();
        AllowRealRecipients = string.Equals(s["AllowRealRecipients"], "true", StringComparison.OrdinalIgnoreCase);
        DailyCapPerClub = int.TryParse(s["DailyCapPerClub"], out var cap) && cap > 0 ? cap : 100;
        UtcOffsetHours = double.TryParse(s["UtcOffsetHours"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var hours) && hours is >= -12 and <= 14 ? hours : 8;
        Host = s["Smtp:Host"] ?? "smtp.gmail.com";
        Port = int.TryParse(s["Smtp:Port"], out var port) ? port : 587;
        User = s["Smtp:User"] ?? "";
        Password = (s["Smtp:Password"] ?? "").Replace(" ", "");   // Google shows App Passwords in groups of four
    }

    public string Mode { get; }
    public string FileFolder { get; }
    public string? RedirectAllTo { get; }
    public bool AllowRealRecipients { get; }
    public int DailyCapPerClub { get; }
    public double UtcOffsetHours { get; }
    public string Host { get; }
    public int Port { get; }
    public string User { get; }
    public string Password { get; }

    /// <summary>Why nothing may be sent with these settings, or null.</summary>
    public string? Problem => Mode switch
    {
        Disabled => "Email sending is not set up on the server (Email:Mode).",
        Smtp when User.Length == 0 || Password.Length == 0 => "The server's mail account is not configured (Email:Smtp:User and Email:Smtp:Password).",
        Smtp when RedirectAllTo is null && !AllowRealRecipients =>
            "For safety nothing is sent: set Email:RedirectAllTo to a test inbox, or Email:AllowRealRecipients to true, on the server.",
        _ => null
    };
}
