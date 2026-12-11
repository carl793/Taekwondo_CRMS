using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;
using QRCoder;
using ZXing;
using ZXing.Common;

namespace NTA.APPLICATION.Services;

/// <summary>
/// An athlete's check-in QR code. It carries "NTA:" and a random 26-character token (128 bits, letters and
/// digits only, so the code stays small and quick to scan), never the database id or a name. The token is
/// issued at registration; replacing it (a lost code) makes the old one stop working. A scanned code only
/// selects the athlete: the check-in rules, once-a-day and override requests are exactly those of a manual check-in.
/// </summary>
public static class AthleteQr
{
    public const string Prefix = "NTA:";
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int TokenLength = 26;

    /// <summary>
    /// A new random token (cryptographic randomness: codes can't be predicted from one another) whose code the app's own
    /// reader reads back. About 1 random code in 200 it can't (0.46% of 5,000, measured 2026-12-07: ZXing's detector
    /// misses a few data patterns, at most sizes), so such a token is never issued; another is drawn instead.
    /// </summary>
    public static string NewToken()
    {
        for (var attempt = 1; ; attempt++)
        {
            var token = Base32(RandomNumberGenerator.GetBytes(16));
            if (attempt >= 20 || IsReadable(token)) return token;   // 20 unreadable codes in a row would be a 1-in-10^46 event
        }
    }

    /// <summary>
    /// True when the code reads back with the settings of the app's camera reader (QrReading) at the sizes it is shown and
    /// kept at: around the profile card (168 px across at 100 % scaling; 150 and 188 too, so drawing it a pixel differently
    /// can't matter) and the saved image (8 pixels per module).
    /// </summary>
    public static bool IsReadable(string token)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(Payload(token), QRCodeGenerator.ECCLevel.M);
        var modules = data.ModuleMatrix;   // quiet zone included
        var count = modules.Count;
        foreach (var side in new[] { 168, 150, 188, count * 8 })
        {
            var gray = new byte[side * side];
            for (var y = 0; y < side; y++)
            {
                // Nearest pixel centre, as the card draws it (NearestNeighbor with PixelOffsetMode.Half).
                var row = modules[(int)((y + 0.5) * count / side)];
                for (var x = 0; x < side; x++) gray[y * side + x] = row[(int)((x + 0.5) * count / side)] ? (byte)0x1D : (byte)0xFF;
            }
            if (Reader.Value!.Decode(new RGBLuminanceSource(gray, side, side, RGBLuminanceSource.BitmapFormat.Gray8))?.Text != Payload(token))
                return false;
        }
        return true;
    }

    /// <summary>The same settings as the desktop app's QrReading.</summary>
    private static readonly ThreadLocal<BarcodeReaderGeneric> Reader = new(() => new BarcodeReaderGeneric
    {
        AutoRotate = false,
        Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true, TryInverted = true }
    });

    /// <summary>What the QR code says.</summary>
    public static string Payload(string token) => Prefix + token;

    /// <summary>
    /// The token in a scanned text, or null when it isn't an NTA athlete code. Tolerates spaces and lower case
    /// (some scanners and phones change them).
    /// </summary>
    public static string? TryReadToken(string? scanned)
    {
        if (string.IsNullOrWhiteSpace(scanned)) return null;
        var text = scanned.Trim().ToUpperInvariant();
        if (!text.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var token = text[Prefix.Length..].Trim();
        return token.Length == TokenLength && token.All(c => Alphabet.Contains(c)) ? token : null;
    }

    /// <summary>
    /// The QR code as a PNG: dark modules on white with the standard quiet zone, error correction M (still reads
    /// when a phone screen is scratched or glares a little).
    /// </summary>
    public static byte[] Png(string token, int pixelsPerModule = 8)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(Payload(token), QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule, [0x1A, 0x20, 0x18], [0xFF, 0xFF, 0xFF], drawQuietZones: true);
    }

    /// <summary>
    /// Gives a code to every athlete of THIS branch that has none: athletes registered before codes existed (the
    /// update's migration adds the column empty on purpose, see AthletePhotoAndQr). Runs when the workstation opens;
    /// only the owning branch writes its athletes, and the codes reach the cloud with the next Sync.
    /// </summary>
    public static int IssueMissing(CrmsDatabases databases)
    {
        if (databases.Identity is not { } identity) return 0;
        using var db = databases.Branch();
        var missing = db.Athletes.Where(a => a.BranchId == identity.BranchId && a.QrToken == null).ToList();
        foreach (var athlete in missing) athlete.QrToken = NewToken();
        if (missing.Count > 0) db.SaveChanges();
        return missing.Count;
    }

    /// <summary>
    /// Once per branch (2026-12-11, Angga's choice): codes issued before 2026-12-07 were not checked, and about 1 in 200 can't be
    /// read by the scanner. This branch's unreadable ones get a new, checked code, each with an audit line by "The app (automatic)"
    /// that names the athlete: the old code didn't scan anyway, and staff hand over the new one (profile, Save QR code image).
    /// A "QR codes checked" audit line marks the branch as done, so later starts skip it (new codes are always checked).
    /// Returns how many were replaced, or -1 when the branch was already checked.
    /// </summary>
    public static int ReplaceUnreadable(CrmsDatabases databases)
    {
        if (databases.Identity is not { } identity) return 0;
        using var db = databases.Branch();
        if (db.AuditLogs.Any(a => a.ActionType == AuditActions.QrCheck)) return -1;
        var athletes = db.Athletes.Where(a => a.BranchId == identity.BranchId && a.QrToken != null).ToList();
        var now = AppClock.UtcNow;
        var replaced = 0;
        foreach (var athlete in athletes.Where(a => !IsReadable(a.QrToken!)))
        {
            athlete.QrToken = NewToken();
            db.AuditLogs.Add(new AuditLog
            {
                UserId = Guid.Empty, ActionType = AuditActions.QrReplace, EntityAffected = nameof(Athlete), EntityId = athlete.AthleteId, Timestamp = now,
                Details = $"{athlete.FullName}: new check-in QR code. The old one could not be read by the scanner and no longer works; " +
                          "give the athlete the new one (profile, Save QR code image)."
            });
            replaced++;
        }
        db.AuditLogs.Add(new AuditLog
        {
            UserId = Guid.Empty, ActionType = AuditActions.QrCheck, EntityAffected = nameof(Athlete), EntityId = identity.BranchId, Timestamp = now,
            Details = $"{athletes.Count} check-in QR codes checked with the scanner's reader; {replaced} replaced."
        });
        db.SaveChanges();
        return replaced;
    }

    /// <summary>The athlete's token, issuing one first if this branch's athlete has none yet (caller saves).</summary>
    internal static string? Ensure(Athlete athlete, Guid ownBranchId)
    {
        if (athlete.QrToken is null && athlete.BranchId == ownBranchId) athlete.QrToken = NewToken();
        return athlete.QrToken;
    }

    private static string Base32(byte[] bytes)
    {
        var text = new StringBuilder(TokenLength);
        int buffer = 0, bits = 0;
        foreach (var b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                text.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) text.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return text.ToString();
    }
}
