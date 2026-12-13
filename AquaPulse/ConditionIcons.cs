using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace AquaPulse;

public static class ConditionIcons
{
    public static MarkupString WindArrow(double? direction)
    {
        if (!direction.HasValue || !double.IsFinite(direction.Value)) return new("");
        var angle = ((direction.Value + 180) % 360).ToString(CultureInfo.InvariantCulture);
        return new($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"12\" height=\"12\" viewBox=\"0 0 24 24\" style=\"transform: rotate({angle}deg); vertical-align: middle;\"><path d=\"M12 2 L18 14 L12 10.5 L6 14 Z\" fill=\"currentColor\" /></svg>");
    }
}
