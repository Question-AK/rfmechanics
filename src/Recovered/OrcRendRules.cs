using System;

namespace rfmechanics;

public static class OrcRendRules
{
    public static double BodyVolume(double width, double height)
    {
        return width * width * height;
    }

    public static int RequiredBand(double volume, double leanMax, double standardMax)
    {
        if (!(volume <= leanMax))
        {
            if (!(volume <= standardMax))
            {
                return 2;
            }
            return 1;
        }
        return 0;
    }

    public static double BloodScale(double volume, double standardMaxVolume, double min, double max)
    {
        return Math.Min(Math.Max((standardMaxVolume > 0.0) ? (volume / standardMaxVolume) : 0.0, min), max);
    }

    public static bool IsFresh(double hoursDead, double gameSecondsPerRealSecond, double freshMinutes)
    {
        double num = ((gameSecondsPerRealSecond > 0.0) ? gameSecondsPerRealSecond : 30.0);
        return hoursDead * 3600.0 / num <= freshMinutes * 60.0;
    }

    public static int KeptCount(int stackSize, double fraction)
    {
        double num = (double.IsNaN(fraction) ? 0.0 : Math.Min(Math.Max(fraction, 0.0), 1.0));
        return (int)Math.Floor((double)Math.Max(0, stackSize) * num);
    }

    public static float EatenSaturation(double proteinSatiety, double factor, double max)
    {
        return (float)Math.Min(Math.Max(0.0, proteinSatiety * Math.Max(0.0, factor)), Math.Max(0.0, max));
    }

    public static float BodySaturation(double volume, double perVolume, double max)
    {
        double num = volume * Math.Max(0.0, perVolume);
        if (double.IsNaN(num))
        {
            return 0f;
        }
        return (float)Math.Min(Math.Max(0.0, num), Math.Max(0.0, max));
    }

    public static bool ChordMatches(bool shift, bool ctrl, bool alt, bool mapShift, bool mapCtrl, bool mapAlt)
    {
        if (shift == mapShift && ctrl == mapCtrl)
        {
            return alt == mapAlt;
        }
        return false;
    }

    public static double HoldSeconds(long heldId, double heldSeconds, long aimedId, double dt)
    {
        double num = ((dt > 0.0) ? dt : 0.0);
        if (aimedId == heldId)
        {
            return heldSeconds + num;
        }
        return num;
    }

    public static bool HoldReached(double heldSeconds, double holdSeconds)
    {
        return heldSeconds >= holdSeconds;
    }

    public static bool HoldServed(long elapsedMs, double holdSeconds, long slackMs)
    {
        return (double)(elapsedMs + Math.Max(0L, slackMs)) >= holdSeconds * 1000.0;
    }
}
