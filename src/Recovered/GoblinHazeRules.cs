using System;

namespace rfmechanics;

public static class GoblinHazeRules
{
    public const int FliesPerCharge = 2;

    public static double AuraRadius(double level, double configuredMin, double configuredMax)
    {
        double num = Clamp(IsFinite(configuredMin) ? configuredMin : 1.0, 1.0, 15.0);
        double num2 = Clamp(IsFinite(configuredMax) ? configuredMax : num, num, 15.0);
        double num3 = (IsFinite(level) ? Clamp(level, 0.0, 1.0) : 0.0);
        return num + (num2 - num) * num3;
    }

    public static int Count(double radius, double fade, double perSquareBlock, int maxCount)
    {
        if (!(radius > 0.0) || !(fade > 0.0) || double.IsInfinity(radius))
        {
            return 0;
        }
        double num = Clamp(IsFinite(perSquareBlock) ? perSquareBlock : 1.2, 0.05, 10.0);
        int num2 = ((maxCount < 1) ? 1 : ((maxCount > 1024) ? 1024 : maxCount));
        int num3 = (int)Math.Round(Math.PI * radius * radius * num * Clamp(fade, 0.0, 1.0), MidpointRounding.AwayFromZero);
        if (num3 >= 1)
        {
            if (num3 <= num2)
            {
                return num3;
            }
            return num2;
        }
        return 1;
    }

    public static double SpawnRadial(double radius, double unit)
    {
        double d = (IsFinite(unit) ? Clamp(unit, 0.0, 1.0) : 0.5);
        return ((radius > 0.0) ? radius : 0.0) * Math.Sqrt(d);
    }

    public static int ChargeFlies(int charges)
    {
        if (charges <= 0)
        {
            return 0;
        }
        return charges * 2;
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
}
