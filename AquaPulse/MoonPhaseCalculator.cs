namespace WeatherApp.Services;

public static class MoonPhaseCalculator
{
    private static readonly DateTime KnownNewMoon = new(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
    private const double SynodicMonth = 29.53058867; // days

    /// <summary>Returns 0.0–1.0: 0/1 = new moon, 0.25 = first quarter, 0.5 = full, 0.75 = last quarter.</summary>
    public static double GetPhase(DateTime date)
    {
        var daysSinceNew = (date.ToUniversalTime() - KnownNewMoon).TotalDays;
        var phase = daysSinceNew / SynodicMonth;
        phase -= Math.Floor(phase); // normalize into 0.0–1.0
        return phase;
    }

    public static string GetIcon(double phase)
    {
        if (phase < 0.03 || phase > 0.97) return "🌑";
        if (phase < 0.22) return "🌒";
        if (phase < 0.28) return "🌓";
        if (phase < 0.47) return "🌔";
        if (phase < 0.53) return "🌕";
        if (phase < 0.72) return "🌖";
        if (phase < 0.78) return "🌗";
        return "🌘";
    }

    public static string GetName(double phase)
    {
        if (phase < 0.03 || phase > 0.97) return "New Moon";
        if (phase < 0.22) return "Waxing Crescent";
        if (phase < 0.28) return "First Quarter";
        if (phase < 0.47) return "Waxing Gibbous";
        if (phase < 0.53) return "Full Moon";
        if (phase < 0.72) return "Waning Gibbous";
        if (phase < 0.78) return "Last Quarter";
        return "Waning Crescent";
    }
}