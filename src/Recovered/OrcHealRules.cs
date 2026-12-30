using System;

namespace rfmechanics;

public static class OrcHealRules
{
    public const double CapTolerance = 1E-05;

    public static double CapFrac(bool blooded, double stopFrac)
    {
        if (!blooded)
        {
            return stopFrac;
        }
        return 1.0;
    }

    public static bool ShouldHeal(double frac, double saturation, bool blooded, double stopFrac)
    {
        if (!(saturation > 0.0))
        {
            return false;
        }
        return frac < CapFrac(blooded, stopFrac) - 1E-05;
    }

    public static double CurveRate(double frac, double maxPerSecond, double exponent)
    {
        if (!(maxPerSecond > 0.0))
        {
            return 0.0;
        }
        return maxPerSecond * Math.Pow(Math.Max(0.0, 1.0 - frac), exponent);
    }

    public static double RatePerSecond(double frac, double stopFrac, double maxPerSecond, double exponent, bool blooded, double bloodedPerSecond, bool pvpActive, double pvpMul, double festerFactor)
    {
        if (!(frac < CapFrac(blooded, stopFrac)))
        {
            return 0.0;
        }
        double num = ((frac < stopFrac) ? CurveRate(frac, maxPerSecond, exponent) : 0.0);
        if (blooded && bloodedPerSecond > num)
        {
            num = bloodedPerSecond;
        }
        if (pvpActive)
        {
            num *= Clamp01(pvpMul);
        }
        return num * Clamp01(festerFactor);
    }

    public static double HealAmount(double ratePerSecond, double deltaSeconds, double health, double maxHealth, double capFrac)
    {
        if (!(ratePerSecond > 0.0) || !(deltaSeconds > 0.0) || !(maxHealth > 0.0))
        {
            return 0.0;
        }
        double num = capFrac * maxHealth - health;
        if (!(num > 0.0))
        {
            return 0.0;
        }
        return Math.Min(ratePerSecond * deltaSeconds, num);
    }

    public static double SatietyCost(double hp, double satietyPerHp, double maxSaturation)
    {
        if (!(hp > 0.0) || !(satietyPerHp > 0.0) || !(maxSaturation > 0.0))
        {
            return 0.0;
        }
        return hp * (satietyPerHp * maxSaturation);
    }

    public static double RemainingSatiety(double saturation, double cost)
    {
        double num = saturation - cost;
        if (!(num > 1E-06))
        {
            return 0.0;
        }
        return num;
    }

    public static double AffordableHp(double hp, double saturation, double satietyPerHp, double maxSaturation)
    {
        if (!(hp > 0.0) || !(saturation > 0.0))
        {
            return 0.0;
        }
        double num = SatietyCost(1.0, satietyPerHp, maxSaturation);
        if (!(num > 0.0))
        {
            return hp;
        }
        return Math.Min(hp, saturation / num);
    }

    public static bool PvpWindowActive(long hitAtMs, long nowMs, double windowSeconds)
    {
        if (hitAtMs <= 0 || !(windowSeconds > 0.0))
        {
            return false;
        }
        long num = nowMs - hitAtMs;
        if (num >= 0)
        {
            return (double)num < windowSeconds * 1000.0;
        }
        return false;
    }

    public static double HighHealthRegenMul(double fracBefore, double stopFrac, bool blooded, double mul)
    {
        if (blooded || fracBefore < stopFrac)
        {
            return 1.0;
        }
        return Clamp01(mul);
    }

    public static double Clamp01(double value)
    {
        if (!(value > 0.0))
        {
            return 0.0;
        }
        if (!(value > 1.0))
        {
            return value;
        }
        return 1.0;
    }
}
