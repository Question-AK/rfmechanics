using System;

namespace rfmechanics;

public static class GoblinCoatDripRules
{
    public const double MinEdgeBlocks = 1.0 / 32.0;

    public const double MaxEdgeBlocks = 0.0625;

    public const double DefaultEdgeBlocks = 0.045;

    public const int MinAlpha = 220;

    public const double PoolLifeFactor = 5.0;

    public const double MinLifeSeconds = 0.2;

    public const double MaxLifeSeconds = 5.0;

    public const double MinRate = 0.05;

    public const double MaxRate = 10.0;

    public const double DefaultRate = 1.5;

    public const double DefaultBladeBlocks = 0.7;

    public const double SizeEndFraction = 0.7;

    public const double FpTipFrom = 0.7;

    public static double Finite(double value, double fallback)
    {
        if (!double.IsNaN(value) && !double.IsInfinity(value))
        {
            return value;
        }
        return fallback;
    }

    public static double EdgeBlocks(double configured)
    {
        return Math.Max(1.0 / 32.0, Math.Min(0.0625, Finite(configured, 0.045)));
    }

    public static float ParticleSize(double configured)
    {
        return (float)(EdgeBlocks(configured) * 16.0);
    }

    public static float SizeEvolveFactor(double particleSize)
    {
        return (float)(-0.30000000000000004 * particleSize);
    }

    public static int Alpha(int alpha)
    {
        return Math.Max(220, Math.Min(255, alpha));
    }

    public static double LifeSeconds(double configured)
    {
        return Math.Max(0.2, Math.Min(5.0, Finite(configured, 0.65)));
    }

    public static float PoolLifeLength(double configured)
    {
        return (float)(LifeSeconds(configured) / 5.0);
    }

    public static double Rate(double configured)
    {
        return Math.Max(0.05, Math.Min(10.0, Finite(configured, 1.5)));
    }

    public static double NextInterval(double configuredRate, double roll)
    {
        double num = Math.Max(0.0, Math.Min(0.999999, Finite(roll, 0.5)));
        return (0.0 - Math.Log(1.0 - num)) / Rate(configuredRate);
    }

    public static double Chance(double configured)
    {
        return Math.Max(0.0, Math.Min(1.0, Finite(configured, 0.0)));
    }

    public static double BurstGap(double configured)
    {
        return Math.Max(0.02, Math.Min(1.0, Finite(configured, 0.12)));
    }

    public static int DropsInGroup(double configuredChance, double rollChance, double rollSize)
    {
        if (!(rollChance < Chance(configuredChance)))
        {
            return 1;
        }
        if (!(rollSize < 0.5))
        {
            return 3;
        }
        return 2;
    }

    public static double BladeStart(double configured)
    {
        return Math.Max(0.0, Math.Min(0.95, Finite(configured, 0.25)));
    }

    public static double BladeT(double configuredStart, double roll)
    {
        double num = BladeStart(configuredStart);
        return num + (1.0 - num) * Math.Max(0.0, Math.Min(1.0, Finite(roll, 0.5)));
    }

    public static double FirstPersonStart(double configuredStart, bool tipOnly)
    {
        double num = BladeStart(configuredStart);
        if (!tipOnly)
        {
            return num;
        }
        return Math.Max(num, 0.7);
    }

    public static double BladeBlocks(double configured)
    {
        return Math.Max(0.1, Math.Min(3.0, Finite(configured, 0.7)));
    }

    public static double Lerp(double from, double to, double t)
    {
        return from + (to - from) * t;
    }

    public static int LongAxis(double dx, double dy, double dz)
    {
        if (dx >= dy && dx >= dz)
        {
            return 0;
        }
        if (!(dy >= dz))
        {
            return 2;
        }
        return 1;
    }

    public static bool GuardAtMin(double min, double max)
    {
        return Math.Abs(min) <= Math.Abs(max);
    }

    public static double FirstPersonScale(double fovDegrees, double handFovDegrees)
    {
        double num = Finite(fovDegrees, 70.0);
        double num2 = Finite(handFovDegrees, 75.0);
        if (num <= 1.0 || num >= 170.0 || num2 <= 1.0 || num2 >= 170.0)
        {
            return 1.0;
        }
        return Math.Tan(num * Math.PI / 360.0) / Math.Tan(num2 * Math.PI / 360.0);
    }
}
