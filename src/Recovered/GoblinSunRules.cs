namespace rfmechanics;

public static class GoblinSunRules
{
    public const double MaxGapDays = 0.05;

    public static bool InDirectSun(int sunLight, int minSunLight, bool columnOpen)
    {
        if (columnOpen)
        {
            return sunLight >= minSunLight;
        }
        return false;
    }

    public static double ExtraAgeDays(double gapDays, bool inSun, double factor)
    {
        if (!inSun || !(gapDays > 0.0) || gapDays > 0.05 || !(factor > 1.0))
        {
            return 0.0;
        }
        return gapDays * (factor - 1.0);
    }

    public static double SunSeconds(double current, double dt, bool inSun, bool alive)
    {
        if (!inSun || !alive)
        {
            return 0.0;
        }
        double num = ((current > 0.0) ? current : 0.0);
        if (!(dt > 0.0))
        {
            return num;
        }
        return num + dt;
    }

    public static bool Sizzling(double sunSeconds, double afterSeconds)
    {
        if (sunSeconds > 0.0 && afterSeconds >= 0.0)
        {
            return sunSeconds >= afterSeconds;
        }
        return false;
    }

    public static int SpitLoss(double carried, double dt, bool sizzling, double period, out double next)
    {
        next = 0.0;
        if (!sizzling || !(period > 0.0))
        {
            return 0;
        }
        double num = ((carried > 0.0) ? carried : 0.0);
        if (dt > 0.0)
        {
            num += dt;
        }
        int num2 = (int)(num / period);
        next = num - (double)num2 * period;
        return num2;
    }

    public static double NextSpitDelay(double min, double max, double unit)
    {
        return Between(min, max, unit, 4.0, 9.0, 0.25, 600.0);
    }

    public static double SpitPitch(double min, double max, double unit)
    {
        return Between(min, max, unit, 0.8, 1.2, 0.25, 2.0);
    }

    private static double Between(double min, double max, double unit, double defaultMin, double defaultMax, double floor, double ceiling)
    {
        double num = Clamp(IsFinite(min) ? min : defaultMin, floor, ceiling);
        double num2 = Clamp(IsFinite(max) ? max : defaultMax, floor, ceiling);
        if (num > num2)
        {
            double num3 = num;
            num = num2;
            num2 = num3;
        }
        double num4 = (IsFinite(unit) ? Clamp(unit, 0.0, 1.0) : 0.5);
        return num + (num2 - num) * num4;
    }

    private static bool IsFinite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    private static double Clamp(double value, double low, double high)
    {
        if (!(value < low))
        {
            if (!(value > high))
            {
                return value;
            }
            return high;
        }
        return low;
    }

    public static int ChargesAfterLoss(int charges, int lost)
    {
        if (charges <= lost)
        {
            return 0;
        }
        return charges - ((lost > 0) ? lost : 0);
    }

    public static int StepCount(int shown, int target, double sinceStepSeconds, double stepSeconds)
    {
        if (target >= shown)
        {
            return target;
        }
        if (!(sinceStepSeconds >= stepSeconds))
        {
            return shown;
        }
        return shown - 1;
    }
}
