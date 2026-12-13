using System.Globalization;

namespace AquaPulse;

public record HourlyReading(DateTime Time,
    double? Temperature, double? WindSpeed, double? WindGusts, double? WindDirection,
    double? Precipitation, double? RainChance, int? WeatherCode, double? Uv, double? AirVisibilityKm,
    double? WaterTemperature, double? SwellHeight, double? SwellPeriod, double? SwellDirection,
    double? WindWaveHeight, double? WindWavePeriod, double? WindWaveDirection,
    double? CurrentKnots, double? CurrentDirection);

public static class HourlyForecastData
{
    public static List<HourlyReading> ForDay(DateTime day, WeatherResponse? weather, MarineResponse? marine)
    {
        var w = weather?.Hourly;
        var m = marine?.Hourly;
        var weatherTimes = Index(w?.Time);
        var marineTimes = Index(m?.Time);
        return Enumerable.Range(0, 24).Select(hour =>
        {
            var time = day.Date.AddHours(hour);
            var wi = weatherTimes.GetValueOrDefault(time, -1);
            var mi = marineTimes.GetValueOrDefault(time, -1);
            return new HourlyReading(time,
                At(w?.Temperature, wi), At(w?.WindSpeed, wi), At(w?.WindGusts, wi), At(w?.WindDirection, wi),
                At(w?.Precipitation, wi), At(w?.PrecipitationProbability, wi), At(w?.WeatherCode, wi),
                At(w?.UvIndex, wi), At(w?.Visibility, wi) / 1000,
                At(m?.SeaSurfaceTemperature, mi), At(m?.SwellHeight, mi), At(m?.SwellPeriod, mi), At(m?.SwellDirection, mi),
                At(m?.WindWaveHeight, mi), At(m?.WindWavePeriod, mi), At(m?.WindWaveDirection, mi),
                At(m?.OceanCurrentVelocity, mi) / 1.852, At(m?.OceanCurrentDirection, mi));
        }).ToList();
    }

    private static Dictionary<DateTime, int> Index(List<string>? times) => (times ?? new())
        .Select((t, i) => (Text: t, Index: i))
        .Where(x => DateTime.TryParse(x.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        .GroupBy(x => DateTime.Parse(x.Text, CultureInfo.InvariantCulture))
        .ToDictionary(g => g.Key, g => g.First().Index);

    private static T? At<T>(List<T?>? values, int i) where T : struct =>
        values is not null && i >= 0 && i < values.Count ? values[i] : null;
}
