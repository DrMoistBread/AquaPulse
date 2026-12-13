using System.Globalization;

namespace AquaPulse;

// Overlay only today/tomorrow by timestamp. Later days retain their once-daily snapshot.
public static class ForecastMerge
{
    public static WeatherResponse Weather(WeatherResponse baseline, WeatherResponse recent, DateTime today)
    {
        var days = Timeline(baseline.Daily.Time, recent.Daily.Time, today);
        var hours = Timeline(baseline.Hourly.Time, recent.Hourly.Time, today);
        return new()
        {
            Current = recent.Current,
            Daily = new DailyWeather
            {
                Time = days.Select(r => r.Time).ToList(),
                TempMax = Values(days, baseline.Daily.TempMax, recent.Daily.TempMax, null),
                TempMin = Values(days, baseline.Daily.TempMin, recent.Daily.TempMin, null),
                PrecipitationSum = Values(days, baseline.Daily.PrecipitationSum, recent.Daily.PrecipitationSum, null),
                WindSpeedMax = Values(days, baseline.Daily.WindSpeedMax, recent.Daily.WindSpeedMax, null),
                WindGustsMax = Values(days, baseline.Daily.WindGustsMax, recent.Daily.WindGustsMax, null),
                WindDirectionDominant = Values(days, baseline.Daily.WindDirectionDominant, recent.Daily.WindDirectionDominant, null),
                Sunrise = Values(days, baseline.Daily.Sunrise, recent.Daily.Sunrise, ""),
                Sunset = Values(days, baseline.Daily.Sunset, recent.Daily.Sunset, ""),
                WeatherCode = Values(days, baseline.Daily.WeatherCode, recent.Daily.WeatherCode, null),
                PrecipitationProbabilityMax = Values(days, baseline.Daily.PrecipitationProbabilityMax, recent.Daily.PrecipitationProbabilityMax, null),
                UvIndexMax = Values(days, baseline.Daily.UvIndexMax, recent.Daily.UvIndexMax, null),
            },
            Hourly = new HourlyWeather
            {
                Time = hours.Select(r => r.Time).ToList(),
                Temperature = Values(hours, baseline.Hourly.Temperature, recent.Hourly.Temperature, null),
                WindSpeed = Values(hours, baseline.Hourly.WindSpeed, recent.Hourly.WindSpeed, null),
                WindGusts = Values(hours, baseline.Hourly.WindGusts, recent.Hourly.WindGusts, null),
                WindDirection = Values(hours, baseline.Hourly.WindDirection, recent.Hourly.WindDirection, null),
                Precipitation = Values(hours, baseline.Hourly.Precipitation, recent.Hourly.Precipitation, null),
                PrecipitationProbability = Values(hours, baseline.Hourly.PrecipitationProbability, recent.Hourly.PrecipitationProbability, null),
                WeatherCode = Values(hours, baseline.Hourly.WeatherCode, recent.Hourly.WeatherCode, null),
                Visibility = Values(hours, baseline.Hourly.Visibility, recent.Hourly.Visibility, null),
                UvIndex = Values(hours, baseline.Hourly.UvIndex, recent.Hourly.UvIndex, null),
            }
        };
    }

    public static MarineResponse Marine(MarineResponse baseline, MarineResponse recent, DateTime today)
    {
        var days = Timeline(baseline.Daily.Time, recent.Daily.Time, today);
        var hours = Timeline(baseline.Hourly.Time, recent.Hourly.Time, today);
        return new()
        {
            Current = recent.Current,
            Daily = new MarineDaily
            {
                Time = days.Select(r => r.Time).ToList(),
                SwellHeightMax = Values(days, baseline.Daily.SwellHeightMax, recent.Daily.SwellHeightMax, null),
                SwellDirectionDominant = Values(days, baseline.Daily.SwellDirectionDominant, recent.Daily.SwellDirectionDominant, null),
                SwellPeriodMax = Values(days, baseline.Daily.SwellPeriodMax, recent.Daily.SwellPeriodMax, null),
                WindWaveHeightMax = Values(days, baseline.Daily.WindWaveHeightMax, recent.Daily.WindWaveHeightMax, null),
                WindWaveDirectionDominant = Values(days, baseline.Daily.WindWaveDirectionDominant, recent.Daily.WindWaveDirectionDominant, null),
                WindWavePeriodMax = Values(days, baseline.Daily.WindWavePeriodMax, recent.Daily.WindWavePeriodMax, null),
            },
            Hourly = new MarineHourly
            {
                Time = hours.Select(r => r.Time).ToList(),
                SwellHeight = Values(hours, baseline.Hourly.SwellHeight, recent.Hourly.SwellHeight, null),
                SwellDirection = Values(hours, baseline.Hourly.SwellDirection, recent.Hourly.SwellDirection, null),
                SwellPeriod = Values(hours, baseline.Hourly.SwellPeriod, recent.Hourly.SwellPeriod, null),
                WindWaveHeight = Values(hours, baseline.Hourly.WindWaveHeight, recent.Hourly.WindWaveHeight, null),
                WindWaveDirection = Values(hours, baseline.Hourly.WindWaveDirection, recent.Hourly.WindWaveDirection, null),
                WindWavePeriod = Values(hours, baseline.Hourly.WindWavePeriod, recent.Hourly.WindWavePeriod, null),
                OceanCurrentVelocity = Values(hours, baseline.Hourly.OceanCurrentVelocity, recent.Hourly.OceanCurrentVelocity, null),
                OceanCurrentDirection = Values(hours, baseline.Hourly.OceanCurrentDirection, recent.Hourly.OceanCurrentDirection, null),
                SeaSurfaceTemperature = Values(hours, baseline.Hourly.SeaSurfaceTemperature, recent.Hourly.SeaSurfaceTemperature, null),
            }
        };
    }

    private record Row(string Time, int Baseline, int Recent);

    private static List<Row> Timeline(List<string> baseline, List<string> recent, DateTime today)
    {
        var old = Index(baseline, today, 7);
        var fresh = Index(recent, today, 2);
        return old.Keys.Union(fresh.Keys).OrderBy(t => t, StringComparer.Ordinal)
            .Select(t => new Row(t, old.GetValueOrDefault(t, -1), fresh.GetValueOrDefault(t, -1))).ToList();
    }

    private static Dictionary<string, int> Index(List<string> times, DateTime today, int days) =>
        times.Select((t, i) => (Time: t, Index: i))
            .Where(x => DateTime.TryParse(x.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && date.Date >= today && date.Date < today.AddDays(days))
            .GroupBy(x => x.Time).ToDictionary(g => g.Key, g => g.First().Index);

    private static List<T> Values<T>(List<Row> rows, List<T> baseline, List<T> recent, T missing) =>
        rows.Select(r => r.Recent >= 0 ? At(recent, r.Recent, missing) : At(baseline, r.Baseline, missing)).ToList();

    private static T At<T>(List<T> values, int i, T missing) => i >= 0 && i < values.Count ? values[i] : missing;
}
