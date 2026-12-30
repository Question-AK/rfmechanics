using System;

namespace rfmechanics;

public static class GoblinFesterRules
{
    public const int MaxFlyCount = 30;

    public const double MinFlyRange = 10.0;

    public static double MarkSeconds(bool dropStrikeOnPlayer, double festerSeconds, double dropStrikeSeconds)
    {
        return Math.Max(0.0, dropStrikeOnPlayer ? dropStrikeSeconds : festerSeconds);
    }

    public static bool IsActive(double until, double now, double longestSeconds)
    {
        if (until > now)
        {
            return until - now <= longestSeconds;
        }
        return false;
    }

    public static double NextUntil(double existingUntil, double now, double seconds, double longestSeconds)
    {
        double num = now + Math.Max(0.0, seconds);
        if (!IsActive(existingUntil, now, longestSeconds))
        {
            return num;
        }
        return Math.Max(existingUntil, num);
    }

    public static float HealFactor(double configured)
    {
        if (double.IsNaN(configured))
        {
            return 1f;
        }
        return (float)Math.Min(1.0, Math.Max(0.0, configured));
    }

    public static float ScaleHealedHealth(float before, float after, float factor)
    {
        float num = after - before;
        if (!(num > 0f))
        {
            return after;
        }
        return before + num * factor;
    }

    public static float ScaleHealAmount(float amount, float factor)
    {
        if (!(amount > 0f))
        {
            return amount;
        }
        return amount * factor;
    }

    public static double Clamp(double value, double fallback, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            value = fallback;
        }
        return Math.Min(max, Math.Max(min, value));
    }

    public static int FlyCount(int configured)
    {
        return Math.Min(30, Math.Max(1, configured));
    }

    public static double SwarmRadius(double baseRadius, double scale)
    {
        return baseRadius * Clamp(scale, 1.6, 1.0, 4.0);
    }

    public static double SwarmVertical(double bodyHeight)
    {
        return Math.Min(1.0, Math.Max(0.1, bodyHeight * 0.5));
    }

    public static double FlyRange(double configured)
    {
        return Clamp(configured, 16.0, 10.0, 32.0);
    }

    public static double FlySize(double configured)
    {
        return Clamp(configured, 0.12, 0.03, 0.25);
    }

    public static bool WithinRange(double squaredDistance, double range)
    {
        return squaredDistance <= range * range;
    }

    public static double BuzzRange(double configured)
    {
        return Clamp(configured, 6.0, 1.0, 16.0);
    }

    public static double BuzzVolume(double configured)
    {
        return Clamp(configured, 0.08, 0.0, 1.0);
    }

    public static double BuzzPitch(double configured)
    {
        return Clamp(configured, 1.8, 0.5, 3.0);
    }

    public static double BuzzReferenceDistance(double configured)
    {
        return Clamp(configured, 2.0, 0.5, 8.0);
    }
}
