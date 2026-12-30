using System;

namespace rfmechanics;

public static class GoblinScavengerRules
{
    public const int AnchorKeep = 0;

    public const int AnchorRestart = 1;

    public const int AnchorShift = 2;

    public static bool Sprinting(bool sprintKey, bool moving)
    {
        return sprintKey & moving;
    }

    public static bool MayLean(double auraLevel, bool sprinting)
    {
        if (auraLevel > 0.0)
        {
            return !sprinting;
        }
        return false;
    }

    public static int AnchorAction(int cursor, int sliceCount, double distanceFromAnchor, double reanchorBlocks)
    {
        if (cursor >= sliceCount)
        {
            return 1;
        }
        if (distanceFromAnchor > reanchorBlocks)
        {
            return 2;
        }
        return 0;
    }

    public static double WorstFindSeconds(int sliceCount, double periodSeconds)
    {
        return (double)sliceCount * periodSeconds;
    }

    public static double LeanStrength(double distance, double range, double minStrength)
    {
        if (!(distance >= 0.0) || !(range > 0.0) || distance > range)
        {
            return 0.0;
        }
        double num;
        if (minStrength > 0.0)
        {
            num = ((minStrength < 1.0) ? minStrength : 1.0);
        }
        else
        {
            num = 0.0;
        }
        double num2 = 1.0 - distance / range;
        if (!(num2 > num))
        {
            return num;
        }
        return num2;
    }

    public static bool GatherActive(double distance, double gatherBlocks)
    {
        if (distance >= 0.0)
        {
            return distance <= gatherBlocks;
        }
        return false;
    }

    public static int ExtraCount(int fullCount, double fraction)
    {
        if (fullCount <= 0 || !(fraction > 0.0))
        {
            return 0;
        }
        double num = ((fraction < 1.0) ? fraction : 1.0);
        return (int)Math.Round((double)fullCount * num, MidpointRounding.AwayFromZero);
    }

    public static int Nearest(double[] distances, double range)
    {
        int num = -1;
        if (distances == null)
        {
            return num;
        }
        for (int i = 0; i < distances.Length; i++)
        {
            double num2 = distances[i];
            if (num2 >= 0.0 && num2 <= range && (num < 0 || num2 < distances[num]))
            {
                num = i;
            }
        }
        return num;
    }

    public static double[] Direction(double dx, double dy, double dz)
    {
        double num = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (!(num > 1E-06) || double.IsInfinity(num))
        {
            return new double[3];
        }
        return new double[3]
        {
            dx / num,
            dy / num,
            dz / num
        };
    }

    public static int SliceCount(int reach, int vertical, int budget)
    {
        Shape(reach, vertical, budget, out var dx, out var dy, out var dz, out var size);
        long num = (long)dz * (long)dy;
        if (size >= num)
        {
            return (int)Ceil(dx, size / num);
        }
        if (size >= dy)
        {
            return (int)(dx * Ceil(dz, size / dy));
        }
        return (int)((long)dx * (long)dz * Ceil(dy, size));
    }

    public static void SliceBounds(int index, int reach, int vertical, int budget, out int minX, out int minY, out int minZ, out int maxX, out int maxY, out int maxZ)
    {
        Shape(reach, vertical, budget, out var dx, out var dy, out var dz, out var size);
        int num = dx / 2;
        int num2 = dy / 2;
        long num3 = SliceCount(reach, vertical, budget);
        long num4 = (index % num3 + num3) % num3;
        long num5 = (long)dz * (long)dy;
        minY = -num2;
        maxY = num2;
        minZ = -num;
        maxZ = num;
        if (size >= num5)
        {
            long num6 = size / num5;
            minX = -num + (int)(num4 * num6);
            maxX = -num + (int)Math.Min(dx, num4 * num6 + num6) - 1;
        }
        else if (size >= dy)
        {
            long num7 = size / dy;
            long num8 = Ceil(dz, num7);
            minX = (maxX = -num + (int)(num4 / num8));
            minZ = -num + (int)(num4 % num8 * num7);
            maxZ = -num + (int)Math.Min(dz, num4 % num8 * num7 + num7) - 1;
        }
        else
        {
            long num9 = Ceil(dy, size);
            long num10 = num4 / num9;
            minX = (maxX = -num + (int)(num10 / dz));
            minZ = (maxZ = -num + (int)(num10 % dz));
            minY = -num2 + (int)(num4 % num9 * size);
            maxY = -num2 + (int)Math.Min(dy, num4 % num9 * size + size) - 1;
        }
    }

    private static void Shape(int reach, int vertical, int budget, out int dx, out int dy, out int dz, out int size)
    {
        int num = ((reach > 0) ? reach : 0);
        int num2 = ((vertical > 0) ? vertical : 0);
        dx = (dz = 2 * num + 1);
        dy = 2 * num2 + 1;
        size = ((budget <= 0) ? 1 : budget);
    }

    private static long Ceil(long total, long per)
    {
        return (total + per - 1) / per;
    }
}
