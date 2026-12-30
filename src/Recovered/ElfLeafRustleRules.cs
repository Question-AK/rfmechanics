using System;

namespace rfmechanics;

public static class ElfLeafRustleRules
{
    public static bool IsMoving(double dxPerSecond, double dyPerSecond, double dzPerSecond, double threshold)
    {
        if (double.IsNaN(dxPerSecond) || double.IsNaN(dyPerSecond) || double.IsNaN(dzPerSecond))
        {
            return false;
        }
        if (dxPerSecond * dxPerSecond + dzPerSecond * dzPerSecond > threshold * threshold)
        {
            return true;
        }
        return Math.Abs(dyPerSecond) > threshold;
    }

    public static bool CooldownElapsed(double lastSeconds, double nowSeconds, double intervalSeconds)
    {
        double num = nowSeconds - lastSeconds;
        if (num < 0.0)
        {
            return true;
        }
        return num >= intervalSeconds;
    }

    public static bool InHearingRange(double dx, double dy, double dz, double range)
    {
        if (!(range >= 0.0))
        {
            return false;
        }
        return dx * dx + dy * dy + dz * dz <= range * range;
    }

    public static int PickIndex(long seed, int count)
    {
        if (count <= 0)
        {
            return 0;
        }
        long num = seed % count;
        if (num < 0)
        {
            num += count;
        }
        return (int)num;
    }
}
