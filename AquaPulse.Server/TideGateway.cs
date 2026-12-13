using System.Globalization;
using System.Text.Json;

namespace AquaPulse.Server;

public record TideReply(string? Json, int Status = 200, string? Message = null);

// Credential boundary for RF-SEG-01; not the complete shared-cache/budget implementation of RF-API-03.
public sealed class TideGateway(HttpClient http, IConfiguration config, IWebHostEnvironment environment, TimeProvider clock, ILogger<TideGateway> logger)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private static readonly TimeZoneInfo Madeira = TimeZoneInfo.FindSystemTimeZoneById("Atlantic/Madeira");

    public async Task<TideReply> GetAsync()
    {
        await gate.WaitAsync();
        try
        {
            var key = config["Stormglass:ApiKey"];
            if (string.IsNullOrWhiteSpace(key) || key == "YOUR_API_KEY_HERE")
                return new(null, 503, "Tide service is not configured.");
            var now = clock.GetUtcNow();
            var day = TimeZoneInfo.ConvertTime(now, Madeira).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var directory = Path.Combine(environment.ContentRootPath, "App_Data", "tides");
            var cache = Path.Combine(directory, day + ".json");
            try
            {
                Directory.CreateDirectory(directory);
                if (File.Exists(cache))
                {
                    var saved = await File.ReadAllTextAsync(cache);
                    if (TrySanitize(saved, out var validated)) return new(validated);
                }
                // Atomic create prevents a second attempt after failures, restarts or competing processes.
                await using var reservation = new FileStream(Path.Combine(directory, day + ".attempt"),
                    FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await reservation.FlushAsync();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new(null, 503, "Tide update unavailable or already attempted today.");
            }
            try
            {
                var start = now.UtcDateTime.Date.AddDays(-1);
                var end = start.AddDays(9);
                using var request = new HttpRequestMessage(HttpMethod.Get,
                    FormattableString.Invariant($"https://api.stormglass.io/v2/tide/extremes/point?lat=32.6464679&lng=-16.8955447&start={start:yyyy-MM-dd}&end={end:yyyy-MM-dd}"));
                request.Headers.Add("Authorization", key);
                // No logging of headers, upstream error bodies or exception messages.
                using var response = await http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Stormglass returned HTTP {StatusCode}.", (int)response.StatusCode);
                    return new(null, 503, "Tide provider is unavailable.");
                }
                var body = await response.Content.ReadAsStringAsync();
                if (!TrySanitize(body, out var clean)) return new(null, 503, "Tide provider returned invalid data.");
                var temporary = cache + ".tmp";
                await File.WriteAllTextAsync(temporary, clean);
                File.Move(temporary, cache, overwrite: true);
                return new(clean);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException
                or UnauthorizedAccessException or ArgumentException or FormatException)
            {
                return new(null, 503, "Tide service is unavailable.");
            }
        }
        finally { gate.Release(); }
    }

    private static bool TrySanitize(string json, out string clean)
    {
        clean = "";
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array
                || data.GetArrayLength() == 0) return false;
            var rows = new List<object>();
            var seen = new HashSet<DateTimeOffset>();
            foreach (var item in data.EnumerateArray())
            {
                if (!item.TryGetProperty("time", out var t) || t.ValueKind != JsonValueKind.String
                    || !DateTimeOffset.TryParse(t.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
                    || !seen.Add(time) || !item.TryGetProperty("height", out var h) || !h.TryGetDouble(out var height)
                    || !double.IsFinite(height) || !item.TryGetProperty("type", out var type)
                    || type.ValueKind != JsonValueKind.String || type.GetString() is not ("high" or "low")) return false;
                rows.Add(new { time = time.ToString("O"), height, type = type.GetString() });
            }
            // Return only expected fields; upstream metadata is never relayed to the browser.
            clean = JsonSerializer.Serialize(new { data = rows });
            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { return false; }
    }
}
