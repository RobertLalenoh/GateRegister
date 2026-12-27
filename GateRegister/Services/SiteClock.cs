namespace GateRegister.Services;

/// <summary>
/// All times are stored in UTC and shown in the site's time zone (default Asia/Jakarta).
/// </summary>
public class SiteClock
{
    private readonly TimeZoneInfo _tz;

    public SiteClock(IConfiguration config)
    {
        var id = config["Site:TimeZone"] ?? "Asia/Jakarta";
        // IANA id works on Windows (ICU) and Linux; fall back to the Windows id.
        _tz = TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz) ? tz
            : TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
    }

    // "=>" on a property = a computed, read-only property (evaluated every time it is read).
    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime Now => ToLocal(UtcNow);

    public DateOnly Today => DateOnly.FromDateTime(Now);

    // SpecifyKind tells .NET how to interpret a DateTime read from the database
    // (SQL Server does not store whether a time is UTC or local).
    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _tz);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), _tz);

    /// <summary>UTC start of a local calendar day.</summary>
    public DateTime StartOfDayUtc(DateOnly day) => ToUtc(day.ToDateTime(TimeOnly.MinValue));
}
