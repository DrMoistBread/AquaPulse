namespace AquaPulse;

public static class UvIndexHelper
{
    public static string GetLabel(double? uv) => uv switch
    {
        null => "Unavailable",
        < 3 => "Low",
        < 6 => "Moderate",
        < 8 => "High",
        < 11 => "Very High",
        _ => "Extreme"
    };

    public static string GetColorVar(double? uv) => uv switch
    {
        null => "var(--text-muted)",
        < 3 => "var(--uv-low)",
        < 6 => "var(--uv-moderate)",
        < 8 => "var(--uv-high)",
        < 11 => "var(--uv-veryhigh)",
        _ => "var(--uv-extreme)"
    };
}

public static class VisibilityHelper
{
    public static string GetLabel(double km) => km switch
    {
        > 10 => "Excellent",
        > 4 => "Good",
        > 1 => "Moderate",
        _ => "Poor"
    };
}