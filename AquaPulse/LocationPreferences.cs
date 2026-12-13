using System.Globalization;
using System.Text.Json;
using Microsoft.JSInterop;

namespace AquaPulse;

public record LocationSettingsResult(List<Location> Locations, string? Message = null);

public class LocationPreferences(IJSRuntime js)
{
    private const string StorageKey = "aquapulse:locations:v1";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, Location> _overrides = new();
    private bool _loaded;
    private string? _storageMessage;
    private sealed class SavedLocation
    {
        public string? Name { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }

    // Stable IDs keep saved spots associated with their city even after renaming.
    public static List<Location> CreateDefaults() => new()
    {
        new() { Id = "funchal", Name = "Funchal", Latitude = 32.6669, Longitude = -16.9241 },
        new() { Id = "camara-de-lobos", Name = "Câmara de Lobos", Latitude = 32.6489, Longitude = -17.0009 },
        new() { Id = "ribeira-brava", Name = "Ribeira Brava", Latitude = 32.6796, Longitude = -17.0655 },
        new() { Id = "ponta-do-sol", Name = "Ponta do Sol", Latitude = 32.6784, Longitude = -17.1013 },
        new() { Id = "calheta", Name = "Calheta", Latitude = 32.7178, Longitude = -17.1739 },
        new() { Id = "porto-moniz", Name = "Porto Moniz", Latitude = 32.8656, Longitude = -17.1706 },
        new() { Id = "sao-vicente", Name = "São Vicente", Latitude = 32.7975, Longitude = -17.0486 },
        new() { Id = "santana", Name = "Santana", Latitude = 32.8033, Longitude = -16.8894 },
        new() { Id = "machico", Name = "Machico", Latitude = 32.7181, Longitude = -16.7686 },
        new() { Id = "santa-cruz", Name = "Santa Cruz", Latitude = 32.6883, Longitude = -16.7906 },
    };

    public static bool TryCreate(string id, string? name, string? latitude, string? longitude,
        out Location location, out string? error)
    {
        location = new();
        var trimmedName = name?.Trim() ?? "";
        if (!CreateDefaults().Any(l => l.Id == id)) error = "Unknown city.";
        else if (trimmedName.Length is < 1 or > 80) error = "Enter a location name between 1 and 80 characters.";
        else if (!Coordinate(latitude, 90, out var lat)) error = "Latitude must be between -90 and 90. Use a decimal point, e.g. 32.6669.";
        else if (!Coordinate(longitude, 180, out var lon)) error = "Longitude must be between -180 and 180. Use a decimal point, e.g. -16.9241.";
        else
        {
            location = new() { Id = id, Name = trimmedName, Latitude = lat, Longitude = lon };
            error = null;
            return true;
        }
        return false;
    }

    private static bool Coordinate(string? text, double max, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value) && Math.Abs(value) <= max;

    public async Task<LocationSettingsResult> LoadAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try { await LoadCoreAsync(ct); return Snapshot(); }
        finally { _gate.Release(); }
    }

    public async Task<LocationSettingsResult> SaveAsync(Location location, CancellationToken ct = default)
    {
        if (!TryCreate(location.Id, location.Name, location.Latitude.ToString("R", CultureInfo.InvariantCulture),
            location.Longitude.ToString("R", CultureInfo.InvariantCulture), out var clean, out var error))
            throw new ArgumentException(error, nameof(location));
        await _gate.WaitAsync(ct);
        try
        {
            await LoadCoreAsync(ct);
            _overrides[clean.Id] = clean;
            await PersistAsync(ct);
            return Snapshot();
        }
        finally { _gate.Release(); }
    }

    public async Task<LocationSettingsResult> ResetAsync(string id, CancellationToken ct = default)
    {
        if (!CreateDefaults().Any(l => l.Id == id)) throw new ArgumentException("Unknown city.", nameof(id));
        await _gate.WaitAsync(ct);
        try
        {
            await LoadCoreAsync(ct);
            _overrides.Remove(id);
            await PersistAsync(ct);
            return Snapshot();
        }
        finally { _gate.Release(); }
    }

    private async Task LoadCoreAsync(CancellationToken ct)
    {
        if (_loaded) return;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", ct, StorageKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var saved = JsonSerializer.Deserialize<Dictionary<string, SavedLocation?>>(json, JsonOptions);
                foreach (var (id, value) in saved ?? new())
                {
                    if (value?.Latitude is double latitude && value.Longitude is double longitude
                        && TryCreate(id, value.Name, latitude.ToString("R", CultureInfo.InvariantCulture),
                        longitude.ToString("R", CultureInfo.InvariantCulture), out var clean, out _))
                        _overrides[id] = clean;
                    else _storageMessage = "Some saved locations were invalid; their city defaults are being used.";
                }
            }
        }
        catch (Exception ex) when (ex is JSException or JsonException or InvalidOperationException)
        {
            _storageMessage = "Saved locations could not be read. Using city defaults.";
        }
        ct.ThrowIfCancellationRequested();
        _loaded = true;
    }

    private async Task PersistAsync(CancellationToken ct)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", ct, StorageKey, JsonSerializer.Serialize(_overrides, JsonOptions));
            _storageMessage = null;
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            _storageMessage = "Location changed for this session. Browser storage is unavailable, so it may not be kept after closing the app.";
        }
    }

    private LocationSettingsResult Snapshot() => new(CreateDefaults().Select(defaultLocation =>
        _overrides.TryGetValue(defaultLocation.Id, out var saved)
            ? new Location { Id = saved.Id, Name = saved.Name, Latitude = saved.Latitude, Longitude = saved.Longitude }
            : defaultLocation).ToList(), _storageMessage);
}
