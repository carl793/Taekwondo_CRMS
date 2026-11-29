namespace NTA.DOMAIN.Common;

/// <summary>
/// The one source of "now" for every layer (services, audit stamping, rules). Normally the
/// real UTC clock; <see cref="Freeze"/> pins it for one logical flow — used by the demo-data
/// seeder to record past transactions with their real past dates.
/// </summary>
public static class Clock
{
    private static readonly AsyncLocal<DateTime?> Frozen = new();

    public static DateTime UtcNow => Frozen.Value ?? DateTime.UtcNow;

    /// <summary>Local calendar date of <see cref="UtcNow"/>.</summary>
    public static DateOnly Today => DateOnly.FromDateTime(UtcNow.ToLocalTime());

    /// <summary>Pins <see cref="UtcNow"/> until the returned scope is disposed.</summary>
    public static IDisposable Freeze(DateTime utc)
    {
        var previous = Frozen.Value;
        Frozen.Value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return new Restore(previous);
    }

    private sealed class Restore(DateTime? previous) : IDisposable
    {
        public void Dispose() => Frozen.Value = previous;
    }
}
