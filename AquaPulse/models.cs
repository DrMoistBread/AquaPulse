using System.Text.Json.Serialization;

namespace AquaPulse;

// ---- Open-Meteo: main forecast ----

public class WeatherResponse
{
    [JsonPropertyName("current")]
    public CurrentWeather Current { get; set; } = new();

    [JsonPropertyName("daily")]
    public DailyWeather Daily { get; set; } = new();
    [JsonPropertyName("hourly")]
    public HourlyWeather Hourly { get; set; } = new();
}



public class CurrentWeather
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

    [JsonPropertyName("temperature_2m")]
    public double? Temperature { get; set; }

    [JsonPropertyName("wind_speed_10m")]
    public double? WindSpeed { get; set; }

    [JsonPropertyName("wind_gusts_10m")]
    public double? WindGusts { get; set; }

    [JsonPropertyName("wind_direction_10m")]
    public double? WindDirection { get; set; }

    [JsonPropertyName("precipitation")]
    public double? Precipitation { get; set; }
    [JsonPropertyName("weather_code")]
    public int? WeatherCode { get; set; }
}

public class DailyWeather
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = new();

    [JsonPropertyName("temperature_2m_max")]
    public List<double?> TempMax { get; set; } = new();

    [JsonPropertyName("temperature_2m_min")]
    public List<double?> TempMin { get; set; } = new();

    [JsonPropertyName("precipitation_sum")]
    public List<double?> PrecipitationSum { get; set; } = new();

    [JsonPropertyName("wind_speed_10m_max")]
    public List<double?> WindSpeedMax { get; set; } = new();

    [JsonPropertyName("wind_gusts_10m_max")]
    public List<double?> WindGustsMax { get; set; } = new();

    [JsonPropertyName("wind_direction_10m_dominant")]
    public List<double?> WindDirectionDominant { get; set; } = new();

    [JsonPropertyName("sunrise")]
    public List<string> Sunrise { get; set; } = new();

    [JsonPropertyName("sunset")]
    public List<string> Sunset { get; set; } = new();
    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; set; } = new();

    [JsonPropertyName("precipitation_probability_max")]
    public List<double?> PrecipitationProbabilityMax { get; set; } = new();
    [JsonPropertyName("uv_index_max")]
    public List<double?> UvIndexMax { get; set; } = new();
}

public class HourlyWeather
{
    [JsonPropertyName("temperature_2m")]
    public List<double?> Temperature { get; set; } = new();

    [JsonPropertyName("wind_speed_10m")]
    public List<double?> WindSpeed { get; set; } = new();

    [JsonPropertyName("wind_gusts_10m")]
    public List<double?> WindGusts { get; set; } = new();

    [JsonPropertyName("wind_direction_10m")]
    public List<double?> WindDirection { get; set; } = new();

    [JsonPropertyName("precipitation")]
    public List<double?> Precipitation { get; set; } = new();

    [JsonPropertyName("precipitation_probability")]
    public List<double?> PrecipitationProbability { get; set; } = new();

    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; set; } = new();

    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = new();

    [JsonPropertyName("visibility")]
    public List<double?> Visibility { get; set; } = new(); // meters

    [JsonPropertyName("uv_index")]
    public List<double?> UvIndex { get; set; } = new();
}

public class MarineResponse
{
    [JsonPropertyName("current")]
    public MarineCurrent Current { get; set; } = new();

    [JsonPropertyName("hourly")]
    public MarineHourly Hourly { get; set; } = new();
    
    [JsonPropertyName("daily")]
    public MarineDaily Daily { get; set; } = new();
}

public class MarineCurrent
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

    [JsonPropertyName("sea_surface_temperature")]
    public double? SeaSurfaceTemperature { get; set; }

    [JsonPropertyName("swell_wave_height")]
    public double? SwellHeight { get; set; }

    [JsonPropertyName("swell_wave_direction")]
    public double? SwellDirection { get; set; }

    [JsonPropertyName("swell_wave_period")]
    public double? SwellPeriod { get; set; }

    [JsonPropertyName("wind_wave_height")]
    public double? WindWaveHeight { get; set; }

    [JsonPropertyName("wind_wave_direction")]
    public double? WindWaveDirection { get; set; }

    [JsonPropertyName("wind_wave_period")]
    public double? WindWavePeriod { get; set; }

    [JsonPropertyName("ocean_current_velocity")]
    public double? OceanCurrentVelocity { get; set; } // km/h

    [JsonPropertyName("ocean_current_direction")]
    public double? OceanCurrentDirection { get; set; }
}

public class MarineHourly
{
    [JsonPropertyName("swell_wave_height")]
    public List<double?> SwellHeight { get; set; } = new();

    [JsonPropertyName("swell_wave_direction")]
    public List<double?> SwellDirection { get; set; } = new();

    [JsonPropertyName("swell_wave_period")]
    public List<double?> SwellPeriod { get; set; } = new();

    [JsonPropertyName("wind_wave_height")]
    public List<double?> WindWaveHeight { get; set; } = new();

    [JsonPropertyName("wind_wave_direction")]
    public List<double?> WindWaveDirection { get; set; } = new();

    [JsonPropertyName("wind_wave_period")]
    public List<double?> WindWavePeriod { get; set; } = new();

    [JsonPropertyName("ocean_current_velocity")]
    public List<double?> OceanCurrentVelocity { get; set; } = new();

    [JsonPropertyName("ocean_current_direction")]
    public List<double?> OceanCurrentDirection { get; set; } = new();

    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = new();

    [JsonPropertyName("sea_surface_temperature")]
    public List<double?> SeaSurfaceTemperature { get; set; } = new();
}

// ---- Stormglass: tides ----

public class StormglassTideResponse
{
    [JsonPropertyName("data")]
    public List<StormglassTideEvent> Data { get; set; } = new();
}

public class StormglassTideEvent
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = ""; // "high" or "low"

    [JsonPropertyName("height")]
    public double? Height { get; set; }
}

// Used to render tides in the UI, and as the localStorage cache shape
public class TideEvent
{
    public DateTime Time { get; set; }
    public double Height { get; set; }
    public bool IsHigh { get; set; }
}

public class MarineDaily
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = new();

    [JsonPropertyName("swell_wave_height_max")]
    public List<double?> SwellHeightMax { get; set; } = new();

    [JsonPropertyName("swell_wave_direction_dominant")]
    public List<double?> SwellDirectionDominant { get; set; } = new();

    [JsonPropertyName("swell_wave_period_max")]
    public List<double?> SwellPeriodMax { get; set; } = new();

    [JsonPropertyName("wind_wave_height_max")]
    public List<double?> WindWaveHeightMax { get; set; } = new();

    [JsonPropertyName("wind_wave_direction_dominant")]
    public List<double?> WindWaveDirectionDominant { get; set; } = new();

    [JsonPropertyName("wind_wave_period_max")]
    public List<double?> WindWavePeriodMax { get; set; } = new();
}

public class Location
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}