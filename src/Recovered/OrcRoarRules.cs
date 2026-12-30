using System;

namespace rfmechanics;

public static class OrcRoarRules
{
    public const string FrenzyAtKey = "rf-orc-roar-frenzy-at";

    public const int NoPacket = 0;

    public const int Near = 1;

    public const int Far = 2;

    public static bool IsTap(bool exactChord, long heldMs, long tapMs)
    {
        if (exactChord && heldMs >= 0)
        {
            return heldMs < tapMs;
        }
        return false;
    }

    public static bool Ready(long lastAtMs, long nowMs, long cooldownMs)
    {
        if (lastAtMs <= 0 || cooldownMs <= 0)
        {
            return true;
        }
        long num = nowMs - lastAtMs;
        if (num < cooldownMs)
        {
            return num < -cooldownMs;
        }
        return true;
    }

    public static long CooldownMs(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0.0)
        {
            return 0L;
        }
        return (long)(seconds * 1000.0);
    }

    public static int Listener(bool isOrc, double distance, double nearRange, double farRange)
    {
        if (distance <= nearRange)
        {
            return 1;
        }
        if (isOrc && distance <= farRange)
        {
            return 2;
        }
        return 0;
    }

    public static double FarVolume(double distance, double nearRange, double farRange, double minVolume)
    {
        double num = (double.IsNaN(minVolume) ? 0.0 : Math.Max(0.0, Math.Min(1.0, minVolume)));
        if (!(farRange > nearRange) || distance <= nearRange)
        {
            return 1.0;
        }
        if (distance >= farRange)
        {
            return num;
        }
        double num2 = (distance - nearRange) / (farRange - nearRange);
        return 1.0 - num2 * (1.0 - num);
    }

    public static double[] FarPoint(double lx, double ly, double lz, double sx, double sy, double sz, double playDistance)
    {
        double num = sx - lx;
        double num2 = sy - ly;
        double num3 = sz - lz;
        double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
        if (playDistance > 0.0 && !(num4 <= playDistance))
        {
            double num5 = playDistance / num4;
            return new double[3]
            {
                lx + num * num5,
                ly + num2 * num5,
                lz + num3 * num5
            };
        }
        return new double[3] { sx, sy, sz };
    }

    public static double[] OnBearing(double x, double y, double z, double radians, double distance)
    {
        return new double[3]
        {
            x + Math.Sin(radians) * distance,
            y,
            z + Math.Cos(radians) * distance
        };
    }

    public static double FrenzyRange(int step, double range, double biggestRange)
    {
        if (step < 3)
        {
            return range;
        }
        return biggestRange;
    }
}
