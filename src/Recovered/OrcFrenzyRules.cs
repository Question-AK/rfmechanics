namespace rfmechanics;

public static class OrcFrenzyRules
{
    public const long RefreshStepMs = 1000L;

    public const double MaxTickSeconds = 1.0;

    public static double Finite(double value, double fallback, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            value = fallback;
        }
        if (!(value < min))
        {
            if (!(value > max))
            {
                return value;
            }
            return max;
        }
        return min;
    }

    public static long DurationMs(double seconds, double fallback, double maxSeconds)
    {
        return (long)(Finite(seconds, fallback, 0.0, maxSeconds) * 1000.0);
    }

    public static bool Starts(bool dealtDamage, bool bloodNear)
    {
        return dealtDamage | bloodNear;
    }

    public static bool OwnBleedActive(long untilMs, long nowMs)
    {
        return untilMs > nowMs;
    }

    public static int BleedCount(bool own, bool bloodedOrc, bool bloodTrail, bool hunter)
    {
        if (!(own | bloodedOrc | bloodTrail | hunter))
        {
            return 0;
        }
        return 1;
    }

    public static bool Active(long untilMs, long nowMs)
    {
        return untilMs > nowMs;
    }

    public static long NextUntil(long currentUntilMs, long nowMs, bool triggered, long lingerMs)
    {
        long num = nowMs + lingerMs;
        if (currentUntilMs > num)
        {
            return num;
        }
        if (!triggered)
        {
            return currentUntilMs;
        }
        if (num - currentUntilMs < 1000)
        {
            return currentUntilMs;
        }
        return num;
    }

    public static double SprintBonus(bool active, bool sprintingOnGround, double maxBonus)
    {
        if (!(active & sprintingOnGround))
        {
            return 0.0;
        }
        return Finite(maxBonus, 0.25, 0.0, 1.0);
    }

    public static double SatietyCost(double perSecond, double dtSeconds, bool sprintingInFrenzy)
    {
        if (!sprintingInFrenzy || !(dtSeconds > 0.0))
        {
            return 0.0;
        }
        double num = ((dtSeconds > 1.0) ? 1.0 : dtSeconds);
        return Finite(perSecond, 3.0, 0.0, 100.0) * num;
    }

    public static double SaturationAfter(double saturation, double cost)
    {
        if (!(cost > 0.0))
        {
            return saturation;
        }
        double num = saturation - cost;
        if (!(num > 0.0))
        {
            return 0.0;
        }
        return num;
    }

    public static double ScanIntervalSeconds(bool bloodFrenzy, int intervalMs)
    {
        if (!bloodFrenzy)
        {
            return 1.0;
        }
        return (double)((intervalMs < 200) ? 200 : ((intervalMs > 5000) ? 5000 : intervalMs)) / 1000.0;
    }
}
