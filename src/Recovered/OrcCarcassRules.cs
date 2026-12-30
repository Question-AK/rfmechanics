using System;

namespace rfmechanics;

public static class OrcCarcassRules
{
    public const char FedSeparator = ';';

    public static bool HasFed(string fed, string uid)
    {
        if (string.IsNullOrEmpty(fed) || string.IsNullOrEmpty(uid))
        {
            return false;
        }
        return Array.IndexOf(fed.Split(';'), uid) >= 0;
    }

    public static string AddFed(string fed, string uid)
    {
        if (string.IsNullOrEmpty(uid) || HasFed(fed, uid))
        {
            return fed ?? "";
        }
        if (!string.IsNullOrEmpty(fed))
        {
            return fed + ";" + uid;
        }
        return uid;
    }

    public static bool SharedPath(bool alreadyHeld, int otherOrcsNear)
    {
        if (!alreadyHeld)
        {
            return otherOrcsNear > 0;
        }
        return true;
    }

    public static long HoldUntil(long firstRendMs, double holdSeconds)
    {
        return firstRendMs + (long)(Math.Max(0.0, holdSeconds) * 1000.0);
    }

    public static bool HoldActive(long nowMs, long holdUntilMs)
    {
        if (holdUntilMs > 0)
        {
            return nowMs < holdUntilMs;
        }
        return false;
    }

    public static bool HoldExpired(long nowMs, long holdUntilMs)
    {
        if (holdUntilMs > 0)
        {
            return nowMs >= holdUntilMs;
        }
        return false;
    }

    public static bool IsLarger(int bandA, double volumeA, long idA, int bandB, double volumeB, long idB)
    {
        if (bandA != bandB)
        {
            return bandA > bandB;
        }
        if (volumeA != volumeB)
        {
            return volumeA > volumeB;
        }
        return idA < idB;
    }

    public static int LargestIndex(int[] bands, double[] volumes, long[] ids)
    {
        int num = -1;
        for (int i = 0; i < ids.Length; i++)
        {
            if (num < 0 || IsLarger(bands[i], volumes[i], ids[i], bands[num], volumes[num], ids[num]))
            {
                num = i;
            }
        }
        return num;
    }

    public static double ShareFraction(bool isLargest, double otherShare)
    {
        if (isLargest)
        {
            return 1.0;
        }
        if (double.IsNaN(otherShare))
        {
            return 0.0;
        }
        return Math.Min(Math.Max(otherShare, 0.0), 1.0);
    }

    public static float SharedSaturation(float full, bool isLargest, double otherShare)
    {
        return (float)((double)Math.Max(0f, full) * ShareFraction(isLargest, otherShare));
    }

    public static bool ScentInRange(double distance, double range)
    {
        if (distance >= 0.0)
        {
            return distance <= range;
        }
        return false;
    }

    public static bool KillScentValid(bool enabled, bool isFeeder, double distance, double range, long nowMs, long holdUntilMs)
    {
        if (enabled && !isFeeder && HoldActive(nowMs, holdUntilMs))
        {
            return ScentInRange(distance, range);
        }
        return false;
    }

    public static long SoonHoldUntil(long nowMs, double soonSeconds)
    {
        return nowMs + (long)(Math.Max(0.0, soonSeconds) * 1000.0);
    }
}
