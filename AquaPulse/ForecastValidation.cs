using System.Globalization;

namespace AquaPulse;

// Preserve day indexes and represent absent readings as null, never as calm/zero conditions.
public static class ForecastValidation
{
    public static bool Weather(WeatherResponse data)
    {
        data.Current ??= new();
        data.Daily ??= new();
        data.Hourly ??= new();
        var d = data.Daily;
        if (!Dates(d.Time)) return false;
        d.TempMax = Pad(d.TempMax, d.Time.Count);
        d.TempMin = Pad(d.TempMin, d.Time.Count);
        d.PrecipitationSum = Pad(d.PrecipitationSum, d.Time.Count);
        d.WindSpeedMax = Pad(d.WindSpeedMax, d.Time.Count);
        d.WindGustsMax = Pad(d.WindGustsMax, d.Time.Count);
        d.WindDirectionDominant = Pad(d.WindDirectionDominant, d.Time.Count);
        d.PrecipitationProbabilityMax = Pad(d.PrecipitationProbabilityMax, d.Time.Count);
        d.UvIndexMax = Pad(d.UvIndexMax, d.Time.Count);
        d.WeatherCode = Pad(d.WeatherCode, d.Time.Count);
        d.Sunrise = Text(d.Sunrise, d.Time.Count);
        d.Sunset = Text(d.Sunset, d.Time.Count);
        data.Hourly.Time ??= new();
        data.Hourly.Visibility = Pad(data.Hourly.Visibility, data.Hourly.Time.Count);
        data.Hourly.UvIndex = Pad(data.Hourly.UvIndex, data.Hourly.Time.Count);
        data.Hourly.Temperature = Pad(data.Hourly.Temperature, data.Hourly.Time.Count);
        data.Hourly.WindSpeed = Pad(data.Hourly.WindSpeed, data.Hourly.Time.Count);
        data.Hourly.WindGusts = Pad(data.Hourly.WindGusts, data.Hourly.Time.Count);
        data.Hourly.WindDirection = Pad(data.Hourly.WindDirection, data.Hourly.Time.Count);
        data.Hourly.Precipitation = Pad(data.Hourly.Precipitation, data.Hourly.Time.Count);
        data.Hourly.PrecipitationProbability = Pad(data.Hourly.PrecipitationProbability, data.Hourly.Time.Count);
        data.Hourly.WeatherCode = Pad(data.Hourly.WeatherCode, data.Hourly.Time.Count);
        return true;
    }

    public static bool Marine(MarineResponse data)
    {
        data.Current ??= new();
        data.Daily ??= new();
        data.Hourly ??= new();
        var d = data.Daily;
        if (!Dates(d.Time)) return false;
        d.SwellHeightMax = Pad(d.SwellHeightMax, d.Time.Count);
        d.SwellDirectionDominant = Pad(d.SwellDirectionDominant, d.Time.Count);
        d.SwellPeriodMax = Pad(d.SwellPeriodMax, d.Time.Count);
        d.WindWaveHeightMax = Pad(d.WindWaveHeightMax, d.Time.Count);
        d.WindWaveDirectionDominant = Pad(d.WindWaveDirectionDominant, d.Time.Count);
        d.WindWavePeriodMax = Pad(d.WindWavePeriodMax, d.Time.Count);
        data.Hourly.Time ??= new();
        data.Hourly.SeaSurfaceTemperature = Pad(data.Hourly.SeaSurfaceTemperature, data.Hourly.Time.Count);
        data.Hourly.SwellHeight = Pad(data.Hourly.SwellHeight, data.Hourly.Time.Count);
        data.Hourly.SwellDirection = Pad(data.Hourly.SwellDirection, data.Hourly.Time.Count);
        data.Hourly.SwellPeriod = Pad(data.Hourly.SwellPeriod, data.Hourly.Time.Count);
        data.Hourly.WindWaveHeight = Pad(data.Hourly.WindWaveHeight, data.Hourly.Time.Count);
        data.Hourly.WindWaveDirection = Pad(data.Hourly.WindWaveDirection, data.Hourly.Time.Count);
        data.Hourly.WindWavePeriod = Pad(data.Hourly.WindWavePeriod, data.Hourly.Time.Count);
        data.Hourly.OceanCurrentVelocity = Pad(data.Hourly.OceanCurrentVelocity, data.Hourly.Time.Count);
        data.Hourly.OceanCurrentDirection = Pad(data.Hourly.OceanCurrentDirection, data.Hourly.Time.Count);
        return true;
    }

    private static bool Dates(List<string>? dates) => dates is { Count: > 0 and <= 16 }
        && dates.All(t => DateTime.TryParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _))
        && dates.Distinct().Count() == dates.Count
        && dates.SequenceEqual(dates.OrderBy(t => t, StringComparer.Ordinal));

    private static List<T?> Pad<T>(List<T?>? values, int count) where T : struct =>
        Enumerable.Range(0, count).Select(i => values is not null && i < values.Count ? values[i] : null).ToList();

    private static List<string> Text(List<string>? values, int count) =>
        Enumerable.Range(0, count).Select(i => values is not null && i < values.Count ? values[i] ?? "" : "").ToList();
}
