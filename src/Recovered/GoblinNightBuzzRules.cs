using System;
using System.Collections.Generic;

namespace rfmechanics;

public static class GoblinNightBuzzRules
{
    public static double Clamp(double value, double fallback, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            value = fallback;
        }
        return Math.Min(max, Math.Max(min, value));
    }

    public static bool Gate(bool enabled, bool dark, bool rotFed, bool heldLight)
    {
        if (enabled & dark & rotFed)
        {
            return !heldLight;
        }
        return false;
    }

    public static bool Dark(bool sunUp, int timeOfDayLight, int blockLight, int maxLight)
    {
        return (sunUp ? timeOfDayLight : blockLight) <= maxLight;
    }

    public static bool IsTarget(bool livingAgent, bool player, bool ownedBySelf, double sizeX, double sizeY, double maxVolume)
    {
        if (livingAgent && !player && !ownedBySelf)
        {
            return GoblinGnawRules.IsSmallEnough(sizeX, sizeY, maxVolume);
        }
        return false;
    }

    public static double Range(double configured)
    {
        return Clamp(configured, 24.0, 1.0, 32.0);
    }

    public static double ReferenceDistance(double configured)
    {
        double num = Clamp(configured, 6.0, 0.5, 16.0);
        if ((float)num != 3f)
        {
            return num;
        }
        return 3.01;
    }

    public static double Gain(double distance, double refDistance, double range)
    {
        double num = Math.Log(100.0) / Math.Log(range);
        return Math.Pow(Math.Max(distance, refDistance) / refDistance, 0.0 - num);
    }

    public static int MaxTargets(int configured)
    {
        return Math.Min(8, Math.Max(0, configured));
    }

    public static double SearchPeriod(double refreshSeconds, double scavengerSeconds)
    {
        return Math.Max(Clamp(refreshSeconds, 2.0, 0.5, 30.0), Clamp(scavengerSeconds, 2.0, 0.5, 30.0));
    }

    public static int[] Nearest(double[] distances, double range, int max)
    {
        List<int> list = new List<int>();
        bool[] array = new bool[distances.Length];
        while (list.Count < max)
        {
            int num = -1;
            for (int i = 0; i < distances.Length; i++)
            {
                if (!array[i] && !double.IsNaN(distances[i]) && !(distances[i] > range) && (num < 0 || distances[i] < distances[num]))
                {
                    num = i;
                }
            }
            if (num < 0)
            {
                break;
            }
            array[num] = true;
            list.Add(num);
        }
        return list.ToArray();
    }

    public static bool SameTargets(long[] previous, long[] next)
    {
        if (previous == null || next == null)
        {
            return previous == next;
        }
        if (previous.Length != next.Length)
        {
            return false;
        }
        long[] array = (long[])previous.Clone();
        long[] array2 = (long[])next.Clone();
        Array.Sort(array);
        Array.Sort(array2);
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] != array2[i])
            {
                return false;
            }
        }
        return true;
    }
}
