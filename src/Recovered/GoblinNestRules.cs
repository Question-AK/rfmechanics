using System;

namespace rfmechanics;

public static class GoblinNestRules
{
    public const string RubblePrefix = "rocktyped-rubble-";

    public static bool IsPlacedClutter(string? codePath, bool isClutterClass, bool collected, bool goblinPlaced, bool goblinPlacedCounts)
    {
        if (!isClutterClass || (!collected && !(goblinPlacedCounts & goblinPlaced)))
        {
            return false;
        }
        if (codePath != null)
        {
            return !codePath.StartsWith("rocktyped-rubble-", StringComparison.Ordinal);
        }
        return true;
    }

    public static bool IsNest(bool enabled, double ownLevel, double sharedLevel, int placedCount, int threshold)
    {
        if (!enabled)
        {
            return false;
        }
        if (!(ownLevel > 0.0) && !(sharedLevel > 0.0))
        {
            return false;
        }
        return placedCount >= Math.Max(1, threshold);
    }

    public static bool Blinds(bool enabled, bool nesting, string? codePath, string[]? blindCodes, bool revealed)
    {
        if ((enabled & nesting) && !revealed)
        {
            return GoblinScoutingRules.MatchesFamily(codePath, blindCodes);
        }
        return false;
    }

    public static int ClampRadius(int radius)
    {
        if (radius >= 1)
        {
            if (radius <= 16)
            {
                return radius;
            }
            return 16;
        }
        return 1;
    }

    public static double FlySpeedFactor(bool nesting, double factor)
    {
        if (!nesting || double.IsNaN(factor) || double.IsInfinity(factor))
        {
            return 1.0;
        }
        if (!(factor < 0.05))
        {
            if (!(factor > 1.0))
            {
                return factor;
            }
            return 1.0;
        }
        return 0.05;
    }

    public static double FlyHeight(double factor)
    {
        if (double.IsNaN(factor) || double.IsInfinity(factor))
        {
            return 0.15;
        }
        if (!(factor < 0.0))
        {
            if (!(factor > 1.0))
            {
                return factor;
            }
            return 1.0;
        }
        return 0.0;
    }
}
