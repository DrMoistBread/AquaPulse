namespace  AquaPulse;

public record ScoreResult(int Score, string Label, string ColorVar, List<(string Factor, int Points)> Breakdown);

public static class ScoreCalculator
{
    public static ScoreResult Unknown => new(0, "Unavailable", "var(--text-muted)", new());
    private static bool Valid(double? value) => value.HasValue && double.IsFinite(value.Value) && value.Value >= 0;
    // ---- Individual factor subscores, 0 (bad) to 100 (great) ----

    private static int WindSubscore(double kn)
    {
        if (kn <= 8) return 100;
        if (kn <= 12) return 85;
        if (kn <= 18) return 60;
        if (kn <= 25) return 35;
        return 15;
    }

    private static int SwellSubscore(double m)
    {
        if (m <= 0.4) return 100;
        if (m <= 0.8) return 80;
        if (m <= 1.2) return 55;
        if (m <= 1.8) return 30;
        return 10;
    }

    private static int WindWaveSubscore(double m)
    {
        if (m <= 0.2) return 100;
        if (m <= 0.5) return 80;
        if (m <= 0.9) return 55;
        if (m <= 1.4) return 30;
        return 10;
    }

    private static int CurrentSubscore(double kn)
    {
        if (kn <= 0.3) return 100;
        if (kn <= 0.6) return 80;
        if (kn <= 1.0) return 55;
        if (kn <= 1.5) return 30;
        return 10;
    }

    private static int PrecipSubscore(double mm)
    {
        if (mm <= 0) return 100;
        if (mm <= 2) return 80;
        if (mm <= 8) return 50;
        if (mm <= 20) return 25;
        return 10;
    }

    /// <summary>Solunar-style bonus: closer to new/full moon scores higher.</summary>
    private static int MoonSubscore(double phase)
    {
        var distToNew = Math.Min(phase, 1 - phase);
        var distToFull = Math.Abs(phase - 0.5);
        var minDist = Math.Min(distToNew, distToFull); // 0 at new/full, 0.25 at quarters
        var score = 100 - (minDist / 0.25) * 60;
        return (int)Math.Round(Math.Clamp(score, 0, 100));
    }

    /// <summary>How close "now" is to peak tidal flow (mid-tide) vs. slack water.</summary>
    private static int TideMovementSubscore(DateTime now, List<TideEvent> allTidesSorted)
    {
        var before = allTidesSorted.LastOrDefault(t => t.Time <= now);
        var after = allTidesSorted.FirstOrDefault(t => t.Time > now);
        if (before is null || after is null) return 50;

        var totalMinutes = (after.Time - before.Time).TotalMinutes;
        if (totalMinutes <= 0) return 50;

        var fraction = (now - before.Time).TotalMinutes / totalMinutes; // 0..1 between two extremes
        var distFromMid = Math.Abs(fraction - 0.5); // 0 = mid-tide (fastest flow), 0.5 = slack
        var score = 100 - (distFromMid / 0.5) * 70;
        return (int)Math.Round(Math.Clamp(score, 0, 100));
    }

    // ---- Weighted combination, skipping unavailable factors and renormalizing ----

    private static ScoreResult Combine(List<(string Name, int? Subscore, double Weight)> factors)
    {
        var available = factors.Where(f => f.Subscore.HasValue).ToList();
        if (available.Count == 0) return new ScoreResult(50, "Unknown", "var(--seafoam)", new());

        var totalWeight = available.Sum(f => f.Weight);
        var weighted = available.Sum(f => f.Subscore!.Value * (f.Weight / totalWeight));
        var score = (int)Math.Round(weighted);

        var (label, color) = score switch
        {
            >= 80 => ("Excellent", "var(--score-excellent)"),
            >= 60 => ("Good", "var(--seafoam)"),
            >= 40 => ("Fair", "var(--uv-moderate)"),
            _ => ("Poor", "var(--coral)")
        };

        var breakdown = available.Select(f => (f.Name, f.Subscore!.Value)).ToList();
        return new ScoreResult(score, label, color, breakdown);
    }

    public static ScoreResult Spearfishing(double? windKn, double? swellM, double? windWaveM, double? precipMm, double? currentKn)
    {
        if (!Valid(windKn) || !Valid(swellM) || !Valid(windWaveM) || !Valid(precipMm))
            return Unknown;
        return Combine(new()
        {
            ("Wind", WindSubscore(windKn!.Value), 0.25),
            ("Swell", SwellSubscore(swellM!.Value), 0.20),
            ("Chop", WindWaveSubscore(windWaveM!.Value), 0.25),
            ("Current", Valid(currentKn) ? CurrentSubscore(currentKn!.Value) : null, 0.15),
            ("Rain/runoff", PrecipSubscore(precipMm!.Value), 0.15),
        });
    }

    public static ScoreResult Fishing(double? windKn, double? swellM, double? windWaveM, double moonPhase, double? precipMm, DateTime? now, List<TideEvent>? allTides)
    {
        int? tideScore = (now.HasValue && allTides is { Count: > 0 })
            ? TideMovementSubscore(now.Value, allTides.OrderBy(t => t.Time).ToList())
            : null;

        if (!Valid(windKn) || !Valid(swellM) || !Valid(windWaveM) || !Valid(precipMm))
            return Unknown;
        return Combine(new()
        {
            ("Wind", WindSubscore(windKn!.Value), 0.20),
            ("Swell", SwellSubscore(swellM!.Value), 0.15),
            ("Chop", WindWaveSubscore(windWaveM!.Value), 0.15),
            ("Moon", MoonSubscore(moonPhase), 0.20),
            ("Tide movement", tideScore, 0.15),
            ("Rain", PrecipSubscore(precipMm!.Value), 0.15),
        });
    }
}