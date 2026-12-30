using System;

namespace rfmechanics;

public static class GoblinFesterSlowRules
{
    public const double MinFactor = 0.1;

    public static double ClampFactor(double configured)
    {
        if (double.IsNaN(configured) || double.IsInfinity(configured))
        {
            return 1.0;
        }
        return Math.Min(1.0, Math.Max(0.1, configured));
    }

    public static double Factor(double now, double festerUntil, double longestSeconds, bool isPlayer, bool fleeActive, double configFactor)
    {
        if (isPlayer || !fleeActive || !GoblinFesterRules.IsActive(festerUntil, now, longestSeconds))
        {
            return 1.0;
        }
        return ClampFactor(configFactor);
    }
}
