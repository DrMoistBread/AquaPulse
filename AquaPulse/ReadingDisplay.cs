using System.Globalization;

namespace AquaPulse;

public static class ReadingDisplay
{
    public static string Number(double? value, string format = "0.0") =>
        value.HasValue && double.IsFinite(value.Value) ? value.Value.ToString(format, CultureInfo.InvariantCulture) : "—";

    public static string Compass(double? degrees)
    {
        if (!degrees.HasValue || !double.IsFinite(degrees.Value)) return "—";
        string[] directions = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        var normalized = (degrees.Value % 360 + 360) % 360;
        return directions[(int)Math.Round(normalized / 45) % 8];
    }
}
