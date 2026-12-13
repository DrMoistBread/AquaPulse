namespace AquaPulse;

public enum WeatherIconType { Clear, PartlyCloudy, Cloudy, Fog, Drizzle, Rain, Thunderstorm, Snow }

public static class WeatherCodeHelper
{
    public static string GetLabel(int? code) => code switch
    {
        0 => "Clear sky",
        1 => "Mostly clear",
        2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Fog",
        51 or 53 or 55 or 56 or 57 => "Drizzle",
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => "Rain",
        71 or 73 or 75 or 77 or 85 or 86 => "Snow",
        95 or 96 or 99 => "Thunderstorm",
        _ => "Unknown"
    };

    public static WeatherIconType GetIconType(int? code) => code switch
    {
        0 => WeatherIconType.Clear,
        1 or 2 => WeatherIconType.PartlyCloudy,
        3 => WeatherIconType.Cloudy,
        45 or 48 => WeatherIconType.Fog,
        51 or 53 or 55 or 56 or 57 => WeatherIconType.Drizzle,
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => WeatherIconType.Rain,
        71 or 73 or 75 or 77 or 85 or 86 => WeatherIconType.Snow,
        95 or 96 or 99 => WeatherIconType.Thunderstorm,
        _ => WeatherIconType.Cloudy
    };
}