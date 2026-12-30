using System;

namespace rfmechanics;

public static class GoblinMushroomRules
{
    public const int PhaseNone = 0;

    public const int PhaseBurst = 1;

    public const int PhaseHangover = 2;

    public const double DefaultBurstSeconds = 20.0;

    public const double DefaultHangoverSeconds = 60.0;

    public static bool IsVanillaMushroom(string domain, string path)
    {
        if (domain == "game" && path != null)
        {
            return path.StartsWith("mushroom-", StringComparison.Ordinal);
        }
        return false;
    }

    public static bool CanStartBurst(int phase)
    {
        return phase == 0;
    }

    public static int NextPhase(int phase)
    {
        if (phase != 1)
        {
            return 0;
        }
        return 2;
    }

    public static double PhaseSeconds(int phase, double burstSeconds, double hangoverSeconds)
    {
        return phase switch
        {
            1 => Positive(burstSeconds, 20.0), 
            2 => Positive(hangoverSeconds, 60.0), 
            _ => 0.0, 
        };
    }

    public static double SwayMultiplier(int phase, double configured)
    {
        if (phase != 1 || !(Positive(configured, 1.0) > 1.0))
        {
            return 1.0;
        }
        return configured;
    }

    public static double ShakeTarget(int phase, double configured)
    {
        if (phase != 1)
        {
            return 0.0;
        }
        return Math.Max(0.0, Finite(configured));
    }

    public static double DullAlphaTarget(int phase, double configured)
    {
        if (phase != 2)
        {
            return 0.0;
        }
        return Math.Min(1.0, Math.Max(0.0, Finite(configured)));
    }

    public static double ShakeEstimateAfter(double estimate, double target, double dt, out double toAdd)
    {
        double num = Math.Max(0.0, Finite(estimate) - Math.Max(0.0, Finite(dt)));
        toAdd = Math.Max(0.0, Finite(target) - num);
        return num + toAdd;
    }

    private static double Positive(double value, double fallback)
    {
        if (!(Finite(value) > 0.0))
        {
            return fallback;
        }
        return value;
    }

    private static double Finite(double value)
    {
        if (!double.IsNaN(value) && !double.IsInfinity(value))
        {
            return value;
        }
        return 0.0;
    }
}
