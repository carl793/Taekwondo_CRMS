using NTA.DOMAIN.Common;

namespace NTA.APPLICATION.Common;

/// <summary>
/// Time conventions: every stored DateTime is UTC; every DateOnly is the club's local
/// calendar date. Models handed to the UI carry LOCAL DateTimes; services convert.
/// "Now" always comes from the shared <see cref="Clock"/>.
/// </summary>
public static class AppClock
{
    public static DateTime UtcNow => Clock.UtcNow;
    public static DateOnly Today => Clock.Today;

    public static DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
    /// <summary>The local calendar day of a UTC instant.</summary>
    public static DateOnly ToLocalDate(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc));

    public static DateTime ToUtc(DateTime local) =>
        local.Kind == DateTimeKind.Utc ? local : DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime();

    /// <summary>UTC instant at local midnight starting the given date.</summary>
    public static DateTime StartOfDayUtc(DateOnly date) => ToUtc(date.ToDateTime(TimeOnly.MinValue));

    public static string FormatDate(DateOnly? date) => date?.ToString("MMM d, yyyy") ?? "—";
    public static string FormatDate(DateTime? utc) => utc is { } d ? ToLocal(d).ToString("MMM d, yyyy") : "—";
    public static string FormatDateTime(DateTime? utc) => utc is { } d ? ToLocal(d).ToString("MMM d, yyyy h:mm tt") : "—";
    public static string FormatMoney(decimal? amount) => amount is { } a ? "₱" + a.ToString("#,##0.00") : "—";
}
