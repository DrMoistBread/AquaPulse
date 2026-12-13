namespace AquaPulse;

public record ApiResult<T>(T? Data, DateTimeOffset? UpdatedAt = null, bool IsStale = false, string? Message = null,
    DateTimeOffset? ForecastUpdatedAt = null, bool ForecastIsStale = false, DateTimeOffset? RetryAt = null)
    where T : class;

public static class MadeiraTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Atlantic/Madeira");
    public static DateTime Now => FromUtc(DateTimeOffset.UtcNow);
    public static DateTime FromUtc(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, Zone).DateTime;
}
