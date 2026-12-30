using System;

namespace rfmechanics;

public static class OrcRendChewRules
{
    public const double DefaultPitch = 0.8;

    public const double DefaultRange = 16.0;

    public const double DefaultFadeSeconds = 0.3;

    public const double DefaultHoldSeconds = 1.5;

    public const double StopGraceSeconds = 1.0;

    public static double Pitch(double value)
    {
        if (!IsUsable(value) || !(value > 0.0))
        {
            return 0.8;
        }
        return Math.Min(value, 4.0);
    }

    public static double Volume(double value)
    {
        if (!IsUsable(value) || !(value > 0.0))
        {
            return 0.0;
        }
        return Math.Min(value, 4.0);
    }

    public static double Range(double value)
    {
        if (!IsUsable(value) || !(value > 0.0))
        {
            return 16.0;
        }
        return Math.Min(value, 64.0);
    }

    public static double FadeSeconds(double value)
    {
        if (!IsUsable(value) || !(value >= 0.0))
        {
            return 0.3;
        }
        return Math.Min(value, 2.0);
    }

    public static double MaxSeconds(double holdSeconds)
    {
        return ((IsUsable(holdSeconds) && holdSeconds > 0.0) ? holdSeconds : 1.5) + 1.0;
    }

    public static bool TimedOut(double elapsedSeconds, double holdSeconds)
    {
        return elapsedSeconds >= MaxSeconds(holdSeconds);
    }

    public static bool InRange(double dx, double dy, double dz, double range)
    {
        double num = Range(range);
        return dx * dx + dy * dy + dz * dz <= num * num;
    }

    private static bool IsUsable(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }
}
