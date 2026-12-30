using System;

namespace rfmechanics;

internal readonly record struct GoblinAuraShape(double Radius, int VerticalHalfExtent,
    float Intensity, float Fade, double Level, double DaysRemaining)
{
    public bool Active => Radius > 0 && Fade > 0;
}

/// <summary>Calendar-day recovery, independent of DietSetup and of inventory contents.</summary>
internal static class GoblinAuraMath
{
    internal static GoblinAuraShape Evaluate(bool hasMeal, double fedLevel, double elapsedDays, RFMechanicsConfig cfg)
    {
        if (!hasMeal || !double.IsFinite(fedLevel) || !double.IsFinite(elapsedDays))
        {
            return default;
        }
        double num = Math.Max(0.0, elapsedDays);
        double num2 = FiniteClamp(cfg.GoblinRotAuraNarrowAfterDays, 2.0, 0.1, 30.0);
        double num3 = FiniteClamp(cfg.GoblinRotAuraClearAfterDays, 3.0, num2 + 0.1, 60.0);
        if (num >= num3)
        {
            return default;
        }
        double level = Math.Max(0.0, Math.Clamp(fedLevel, 0.0, 1.0) - num / num2);
        double num4 = GoblinHazeRules.AuraRadius(level, cfg.GoblinRotAuraRadiusMin, cfg.GoblinRotAuraRadiusMax);
        float num5 = (float)Math.Clamp((num3 - num) / (num3 - num2), 0.0, 1.0);
        double num6 = Math.Min(1.0, 16.0 / (num4 * num4)) * FiniteClamp(cfg.GoblinRotAuraIntensityAtMinRadius, 1.0, 0.0, 10.0) * (double)num5;
        int verticalHalfExtent = Math.Clamp((int)Math.Ceiling(num4), 1, Math.Clamp(cfg.GoblinRotAuraVerticalHalfExtent, 1, 8));
        return new GoblinAuraShape(num4, verticalHalfExtent, (float)num6, num5, level, num3 - num);
    }

    internal static double AfterBite(GoblinAuraShape current, RFMechanicsConfig cfg) =>
        Math.Clamp(current.Level + FiniteClamp(cfg.GoblinRotAuraPerRot, 0.15, 0.01, 1), 0, 1);

    internal static double FiniteClamp(double value, double fallback, double min, double max) =>
        Math.Clamp(double.IsFinite(value) ? value : fallback, min, max);
}
