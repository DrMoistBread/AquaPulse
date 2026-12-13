using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;

namespace AquaPulse;

public class WeatherService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IJSRuntime _js;
    private readonly TimeProvider _clock;
    private readonly Dictionary<string, SemaphoreSlim> _forecastLocks = new();
    private DateTimeOffset UtcNow => _clock.GetUtcNow();
    private DateTime Today => MadeiraTime.FromUtc(UtcNow).Date;
    private readonly SemaphoreSlim _tideLock = new(1, 1);
    private readonly Dictionary<string, object> _memoryCache = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(12);
    private const string TideCacheKey = "aquapulse:tides:v2";

    public WeatherService(HttpClient http, IConfiguration config, IJSRuntime js, TimeProvider? clock = null)
    {
        _http = http;
        _config = config;
        _js = js;
        _clock = clock ?? TimeProvider.System;
    }

    public Task<ApiResult<WeatherResponse>> GetWeatherAsync(double lat, double lon, CancellationToken ct = default)
    {
        var coordinates = Coordinates(lat, lon);
        var url = "https://api.open-meteo.com/v1/forecast?" + coordinates +
            "&current=temperature_2m,wind_speed_10m,wind_gusts_10m,wind_direction_10m,precipitation,weather_code" +
            "&hourly=temperature_2m,wind_speed_10m,wind_gusts_10m,wind_direction_10m,precipitation,precipitation_probability,weather_code,visibility,uv_index" +
            "&daily=temperature_2m_max,temperature_2m_min,precipitation_sum,precipitation_probability_max,wind_speed_10m_max,wind_gusts_10m_max,wind_direction_10m_dominant,sunrise,sunset,weather_code,uv_index_max" +
            "&wind_speed_unit=kn&timezone=Atlantic%2FMadeira";
        return ForecastAsync<WeatherResponse>(url, "aquapulse:weather:v3:" + coordinates, "Weather", ForecastValidation.Weather, ForecastMerge.Weather, ct);
    }

    public Task<ApiResult<MarineResponse>> GetMarineAsync(double lat, double lon, CancellationToken ct = default)
    {
        var coordinates = Coordinates(lat, lon);
        var url = "https://marine-api.open-meteo.com/v1/marine?" + coordinates +
            "&current=sea_surface_temperature,swell_wave_height,swell_wave_direction,swell_wave_period,wind_wave_height,wind_wave_direction,wind_wave_period,ocean_current_velocity,ocean_current_direction" +
            "&hourly=sea_surface_temperature,swell_wave_height,swell_wave_direction,swell_wave_period,wind_wave_height,wind_wave_direction,wind_wave_period,ocean_current_velocity,ocean_current_direction" +
            "&daily=swell_wave_height_max,swell_wave_direction_dominant,swell_wave_period_max,wind_wave_height_max,wind_wave_direction_dominant,wind_wave_period_max" +
            "&cell_selection=sea&timezone=Atlantic%2FMadeira";
        return ForecastAsync<MarineResponse>(url, "aquapulse:marine:v3:" + coordinates, "Ocean", ForecastValidation.Marine, ForecastMerge.Marine, ct);
    }

    private static string Coordinates(double lat, double lon)
    {
        if (!double.IsFinite(lat) || !double.IsFinite(lon) || Math.Abs(lat) > 90 || Math.Abs(lon) > 180)
            throw new ArgumentOutOfRangeException(nameof(lat), "Invalid coordinates.");
        return FormattableString.Invariant($"latitude={lat}&longitude={lon}");
    }

    private async Task<ApiResult<T>> ForecastAsync<T>(string url, string key, string name,
        Func<T, bool> validate, Func<T, T, DateTime, T> merge, CancellationToken ct) where T : class
    {
        if (!_forecastLocks.TryGetValue(key, out var gate)) _forecastLocks[key] = gate = new(1, 1);
        await gate.WaitAsync(ct);
        try
        {
            var baseline = await ReadCacheAsync<T>(key + ":week");
            var recent = await ReadCacheAsync<T>(key + ":near");
            ct.ThrowIfCancellationRequested();
            if (baseline is not null && (!validate(baseline.Data) || !Usable(baseline))) baseline = null;
            if (recent is not null && (!validate(recent.Data) || !Usable(recent))) recent = null;
            if (baseline is not null && (recent is null || recent.UpdatedAt < baseline.UpdatedAt)) recent = baseline;

            var weekFresh = baseline is not null && MadeiraTime.FromUtc(baseline.UpdatedAt).Date == Today;
            string? message = null;
            if (!weekFresh)
            {
                var full = await FetchWindowAsync(url, key + ":week", name, 7, validate, ct);
                if (full.Data is not null)
                {
                    baseline = recent = new(full.Data, full.UpdatedAt!.Value);
                    await WriteCacheAsync(key + ":near", recent);
                    weekFresh = true;
                }
                else
                {
                    message = full.Message;
                    // Don't follow an unsuccessful seven-day fetch with another request to the same source.
                    return Compose();
                }
            }

            if (recent is null || UtcNow - recent.UpdatedAt >= TimeSpan.FromHours(3))
            {
                var near = await FetchWindowAsync(url, key + ":near", name, 2, validate, ct);
                if (near.Data is not null) recent = new(near.Data, near.UpdatedAt!.Value);
                else message = near.Message;
            }
            return Compose();

            ApiResult<T> Compose()
            {
                ct.ThrowIfCancellationRequested();
                var usable = baseline ?? recent;
                if (usable is null) return new(null, Message: message);
                var latest = recent ?? usable;
                var nearStale = UtcNow - latest.UpdatedAt >= TimeSpan.FromHours(3);
                var data = merge(usable.Data, latest.Data, Today);
                if (!validate(data)) return new(null, Message: message ?? $"{name} has no remaining forecast days.");
                return new(data, latest.UpdatedAt, nearStale,
                    message is null ? null : message + " Showing saved data.",
                    baseline?.UpdatedAt, !weekFresh);
            }
        }
        finally { gate.Release(); }
    }

    private bool Usable<T>(CacheEntry<T> entry) where T : class =>
        entry.UpdatedAt <= UtcNow && UtcNow - entry.UpdatedAt <= TimeSpan.FromHours(36);

    private async Task<ApiResult<T>> FetchWindowAsync<T>(string url, string key, string name, int days,
        Func<T, bool> validate, CancellationToken ct) where T : class
    {
        var failure = await ReadCacheAsync<FetchFailure>(key + ":failure");
        ct.ThrowIfCancellationRequested();
        if (failure is not null && failure.Data.RetryAt > UtcNow)
            return new(null, Message: failure.Data.Message);
        var result = await FetchAsync<T>(url + "&forecast_days=" + days, name, null, 2, ct);
        if (result.Data is not null && validate(result.Data))
        {
            await WriteCacheAsync(key, new CacheEntry<T>(result.Data, result.UpdatedAt!.Value));
            return result;
        }
        var message = result.Message ?? $"{name} returned an incomplete forecast.";
        // A failed refresh must not consume quota on every page visit or button click.
        var cooldown = message.Contains("limit", StringComparison.OrdinalIgnoreCase)
            ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(15);
        var retryAt = result.RetryAt is { } requested && requested > UtcNow + cooldown ? requested : UtcNow + cooldown;
        await WriteCacheAsync(key + ":failure", new CacheEntry<FetchFailure>(new(message, retryAt), UtcNow));
        return new(null, Message: message);
    }

    // Retry only transient failures. Stormglass gets one attempt to protect the daily quota.
    private async Task<ApiResult<T>> FetchAsync<T>(string url, string name, string? apiKey,
        int attempts, CancellationToken ct) where T : class
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var delay = TimeSpan.FromMilliseconds(500 * (attempt + 1));
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(RequestTimeout);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                if (apiKey is not null) request.Headers.TryAddWithoutValidation("Authorization", apiKey);
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, timeout.Token);
                    return data is null
                        ? new(null, Message: $"{name} returned an empty response.")
                        : new(data, UtcNow);
                }

                var transient = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
                    || (int)response.StatusCode >= 500;
                var retryAfter = response.Headers.RetryAfter?.Delta
                    ?? (response.Headers.RetryAfter?.Date - UtcNow);
                if (retryAfter.HasValue) delay = retryAfter.Value > TimeSpan.Zero ? retryAfter.Value : TimeSpan.Zero;
                if (!transient || attempt == attempts - 1 || delay > TimeSpan.FromSeconds(5))
                    return new(null, Message: response.StatusCode switch
                    {
                        HttpStatusCode.TooManyRequests => $"{name} request limit reached. Try again later.",
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"{name} access was denied. Check API configuration.",
                        _ => $"{name} is unavailable (HTTP {(int)response.StatusCode})."
                    }, RetryAt: retryAfter.HasValue ? UtcNow + delay : null);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                if (attempt == attempts - 1) return new(null, Message: $"{name} request timed out. Try again.");
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                if (attempt == attempts - 1) return new(null, Message: $"Cannot reach {name.ToLowerInvariant()}. Check your connection and try again.");
            }
            catch (JsonException)
            {
                return new(null, Message: $"{name} returned unreadable data. Try again later.");
            }
            await Task.Delay(delay, ct);
        }
        throw new InvalidOperationException("No request attempts configured.");
    }

    public async Task<ApiResult<List<TideEvent>>> GetFunchalTidesAsync(CancellationToken ct = default)
    {
        await _tideLock.WaitAsync(ct);
        try
        {
            if (_config.GetValue<bool>("UseMockTides"))
                return ConvertTides(await FetchAsync<StormglassTideResponse>("mock/tides-sample.json", "Tides", null, 1, ct));

            var cached = await ReadCacheAsync<List<TideEvent>>(TideCacheKey);
            ct.ThrowIfCancellationRequested();
            if (cached is not null && !ValidTides(cached.Data)) cached = null;
            if (cached is not null && cached.UpdatedAt <= UtcNow
                && MadeiraTime.FromUtc(cached.UpdatedAt).Date == Today)
                return new(cached.Data, cached.UpdatedAt);

            var attempt = await ReadCacheAsync<TideAttempt>(TideCacheKey + ":attempt");
            ct.ThrowIfCancellationRequested();
            ApiResult<List<TideEvent>> result;
            if (attempt is not null && attempt.Data.Day == Today)
                result = new(null, Message: attempt.Data.Message ?? "Tides were already requested today. Next update tomorrow.");
            else
            {
                // Record the attempt before sending so refresh/cancellation cannot spend the daily budget twice.
                await WriteCacheAsync(TideCacheKey + ":attempt", new CacheEntry<TideAttempt>(new(Today, null), UtcNow));
                ct.ThrowIfCancellationRequested();
                // The browser never receives provider credentials or contacts Stormglass directly.
                result = ConvertTides(await FetchAsync<StormglassTideResponse>("api/tides", "Tides", null, 1, ct));
                if (result.Data is null)
                    await WriteCacheAsync(TideCacheKey + ":attempt", new CacheEntry<TideAttempt>(new(Today, result.Message), UtcNow));
            }
            if (result.Data is not null)
            {
                await WriteCacheAsync(TideCacheKey, new CacheEntry<List<TideEvent>>(result.Data, result.UpdatedAt!.Value));
                return result;
            }
            if (cached is not null && cached.UpdatedAt <= UtcNow
                && UtcNow - cached.UpdatedAt <= TimeSpan.FromDays(2)
                && cached.Data.Any(t => t.Time.Date == Today))
                return new(cached.Data, cached.UpdatedAt, true, result.Message + " Showing saved tides.");
            return result;
        }
        finally { _tideLock.Release(); }
    }

    private static ApiResult<List<TideEvent>> ConvertTides(ApiResult<StormglassTideResponse> response)
    {
        if (response.Data?.Data is not { Count: > 0 } events)
            return new(null, Message: response.Message ?? "Tide data unavailable.");
        var tides = new List<TideEvent>();
        foreach (var item in events)
        {
            if (item is null || item.Type is not ("high" or "low") || (!item.Height.HasValue || !double.IsFinite(item.Height.Value))
                || !DateTimeOffset.TryParse(item.Time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
                return new(null, Message: "Tides returned invalid data.");
            tides.Add(new() { Time = MadeiraTime.FromUtc(time), Height = item.Height!.Value, IsHigh = item.Type == "high" });
        }
        tides = tides.OrderBy(t => t.Time).ToList();
        return ValidTides(tides) ? new(tides, response.UpdatedAt) : new(null, Message: "Tides returned invalid data.");
    }

    private static bool ValidTides(List<TideEvent> tides) => tides is { Count: > 0 }
        && tides.All(t => t is not null && t.Time != default && double.IsFinite(t.Height))
        && tides.Select(t => t.Time).Distinct().Count() == tides.Count;

    private async Task<CacheEntry<T>?> ReadCacheAsync<T>(string key) where T : class
    {
        if (_memoryCache.TryGetValue(key, out var value) && value is CacheEntry<T> entry) return entry;
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", key);
            if (string.IsNullOrEmpty(json)) return null;
            var cached = JsonSerializer.Deserialize<CacheEntry<T>>(json, JsonOptions);
            if (cached?.Data is null || cached.UpdatedAt == default) return null;
            _memoryCache[key] = cached;
            return cached;
        }
        catch (Exception ex) when (ex is JSException or JsonException or InvalidOperationException)
        {
            return null; // Storage is optional: corrupt/blocked storage must not stop requests.
        }
    }

    private async Task WriteCacheAsync<T>(string key, CacheEntry<T> entry) where T : class
    {
        _memoryCache[key] = entry;
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(entry, JsonOptions));
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException) { }
    }

    public (double? Uv, double? VisibilityKm) GetCurrentHourlyReadings(WeatherResponse weather)
    {
        if (!DateTime.TryParse(weather.Current.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out var now)) return (null, null);
        var closest = weather.Hourly.Time.Select((t, i) => (t, i))
            .Where(x => DateTime.TryParse(x.t, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            .Select(x => (Index: x.i, Distance: Math.Abs((DateTime.Parse(x.t, CultureInfo.InvariantCulture) - now).TotalMinutes)))
            .Where(x => x.Distance <= 60).OrderBy(x => x.Distance).FirstOrDefault((-1, 0));
        return closest.Index < 0 ? (null, null) :
            (At(weather.Hourly.UvIndex, closest.Index), At(weather.Hourly.Visibility, closest.Index) / 1000);
    }

    public Dictionary<DateTime, double> ComputeDailyVisibility(WeatherResponse weather) =>
        DailyAverage(weather.Hourly.Time, weather.Hourly.Visibility, 1000);

    public Dictionary<DateTime, double> ComputeDailyWaterTemps(MarineResponse marine) =>
        DailyAverage(marine.Hourly.Time, marine.Hourly.SeaSurfaceTemperature, 1);

    private static double? At(List<double?> values, int i) => i < values.Count ? values[i] : null;

    private static Dictionary<DateTime, double> DailyAverage(List<string> times, List<double?> values, double divisor) =>
        times.Select((t, i) => (Time: t, Value: At(values, i)))
            .Where(x => x.Value.HasValue && double.IsFinite(x.Value.Value)
                && DateTime.TryParse(x.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            .GroupBy(x => DateTime.Parse(x.Time, CultureInfo.InvariantCulture).Date)
            .ToDictionary(g => g.Key, g => Math.Round(g.Average(x => x.Value!.Value) / divisor, 1));

    private record TideAttempt(DateTime Day, string? Message);

    private record FetchFailure(string Message, DateTimeOffset RetryAt);

    private record CacheEntry<T>(T Data, DateTimeOffset UpdatedAt) where T : class;
}
