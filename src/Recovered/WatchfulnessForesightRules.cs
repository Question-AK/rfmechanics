using System;

namespace rfmechanics;

public static class WatchfulnessForesightRules
{
    public const double DefaultRainHours = 12.0;

    public const double MaxRainHours = 24.0;

    public const double DefaultStormDays = 2.0;

    public const double MinStormDays = 0.1;

    public const double MaxStormDays = 7.0;

    public const int MaxRainSamples = 25;

    public const double RainThreshold = 0.15;

    public const double RainShareFar = 0.25;

    public const double RainShareNear = 0.5;

    public const double ResampleHours = 1.0;

    public const double ResampleBlocks = 24.0;

    public const double SinkDepth = 0.9;

    public const int RainTintR = 140;

    public const int RainTintG = 162;

    public const int RainTintB = 192;

    public const double RainTintMix = 0.65;

    public const double FlickerShareMin = 0.15;

    public const double FlickerShareSpan = 0.45;

    public const double FlickerDepthMin = 0.25;

    public const double FlickerDepthSpan = 0.65;

    public const double FlickerAmplitudeMin = 0.5;

    public const double FlickerAmplitudeSpan = 0.7;

    public const double FlickerHzA = 9.0;

    public const double FlickerHzASpan = 5.0;

    public const double FlickerHzB = 17.0;

    public const double FlickerHzBSpan = 8.0;

    public const double JitterHz = 0.06;

    public const double JitterHzSpan = 0.06;

    private const int SinkSalt = 81;

    private const int FlickerSalt = 241;

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    private static double Clamp(double value, double min, double max)
    {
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

    public static double ClampRainHours(double hours)
    {
        if (!Finite(hours))
        {
            return 12.0;
        }
        return Clamp(hours, 1.0, 24.0);
    }

    public static double ClampStormDays(double days)
    {
        if (!Finite(days))
        {
            return 2.0;
        }
        return Clamp(days, 0.1, 7.0);
    }

    public static int SampleCount(double rainHours)
    {
        return (int)Math.Floor(ClampRainHours(rainHours)) + 1;
    }

    public static int NearestRainHour(double[] precipitation, int count, double threshold)
    {
        if (precipitation == null)
        {
            return -1;
        }
        int num = Math.Min(count, precipitation.Length);
        for (int i = 0; i < num; i++)
        {
            if (Finite(precipitation[i]) && precipitation[i] >= threshold)
            {
                return i;
            }
        }
        return -1;
    }

    public static bool ShouldResample(double nowHours, double lastHours, double movedSquared)
    {
        if (!Finite(nowHours) || !Finite(lastHours))
        {
            return true;
        }
        if (nowHours < lastHours || nowHours - lastHours >= 1.0)
        {
            return true;
        }
        if (Finite(movedSquared))
        {
            return movedSquared > 576.0;
        }
        return false;
    }

    public static double RainShare(double hoursAhead, double windowHours)
    {
        double num = ClampRainHours(windowHours);
        if (!Finite(hoursAhead) || hoursAhead > num)
        {
            return 0.0;
        }
        double num2 = 1.0 - Clamp(hoursAhead, 0.0, num) / num;
        return 0.25 + 0.25 * num2;
    }

    public static double StrengthFactor(int strength)
    {
        if (strength >= 2)
        {
            return 1.0;
        }
        if (strength != 1)
        {
            return 0.4;
        }
        return 0.7;
    }

    public static double StormAmount(bool active, double daysAhead, double windowDays, int strength)
    {
        double num = ClampStormDays(windowDays);
        double num2;
        if (active)
        {
            num2 = 1.0;
        }
        else
        {
            if (!Finite(daysAhead) || daysAhead < 0.0 || daysAhead > num)
            {
                return 0.0;
            }
            num2 = 1.0 - 0.75 * daysAhead / num;
        }
        return num2 * StrengthFactor(strength);
    }

    public static double FlickerShare(double amount)
    {
        return StormScale(amount, 0.15, 0.45);
    }

    public static double FlickerDepth(double amount)
    {
        return StormScale(amount, 0.25, 0.65);
    }

    public static double FlickerAmplitude(double amount)
    {
        return StormScale(amount, 0.5, 0.7);
    }

    public static double StormScale(double amount, double min, double span)
    {
        if (!(amount <= 0.0))
        {
            return min + span * Clamp(amount, 0.0, 1.0);
        }
        return 0.0;
    }

    public static double Unit(int serial, int salt)
    {
        int num = serial * -1640531535 + salt * 40503 + -1640531527;
        int num2 = (num ^ (num >>> 15)) * -2048144777;
        int num3 = (num2 ^ (num2 >>> 13)) * -1028477379;
        return (double)(uint)(num3 ^ (num3 >>> 16)) / 4294967296.0;
    }

    private static bool Picks(int serial, double overallShare, bool drawActive, bool isDrawWisp, int salt)
    {
        if (isDrawWisp || !Finite(overallShare) || overallShare <= 0.0)
        {
            return false;
        }
        double num = (drawActive ? (2.0 / 3.0) : 1.0);
        return Unit(serial, salt) < Math.Min(1.0, overallShare / num);
    }

    public static bool Sinks(int serial, double overallShare, bool drawActive, bool isDrawWisp)
    {
        return Picks(serial, overallShare, drawActive, isDrawWisp, 81);
    }

    public static bool Flickers(int serial, double overallShare, bool drawActive, bool isDrawWisp)
    {
        return Picks(serial, overallShare, drawActive, isDrawWisp, 241);
    }

    public static double SinkOffset(double age)
    {
        return SinkOffset(age, 0.9);
    }

    public static double SinkOffset(double age, double depth)
    {
        double num = (Finite(age) ? Clamp(age, 0.0, 1.0) : 0.0);
        return (0.0 - depth) * num * num;
    }

    public static void RainTint(int r, int g, int b, out int tr, out int tg, out int tb)
    {
        RainTint(r, g, b, 140, 162, 192, 0.65, out tr, out tg, out tb);
    }

    public static void RainTint(int r, int g, int b, int rainR, int rainG, int rainB, double mix, out int tr, out int tg, out int tb)
    {
        tr = Mix(r, rainR, mix);
        tg = Mix(g, rainG, mix);
        tb = Mix(b, rainB, mix);
    }

    private static int Mix(int from, int to, double mix)
    {
        return (int)Math.Round((double)from + (double)(to - from) * mix);
    }

    public static double FlickerAlpha(int serial, double seconds, double depth)
    {
        return FlickerAlpha(serial, seconds, depth, 9.0, 5.0, 17.0, 8.0);
    }

    public static double FlickerAlpha(int serial, double seconds, double depth, double hzA, double hzASpan, double hzB, double hzBSpan)
    {
        if (!Finite(seconds) || !Finite(depth) || depth <= 0.0)
        {
            return 1.0;
        }
        double a = Math.PI * 2.0 * (hzA + hzASpan * Unit(serial, 1)) * seconds + 6.2831853 * Unit(serial, 2);
        double a2 = Math.PI * 2.0 * (hzB + hzBSpan * Unit(serial, 3)) * seconds + 6.2831853 * Unit(serial, 4);
        double num = 0.5 + 0.25 * Math.Sin(a) + 0.25 * Math.Sin(a2);
        return 1.0 - Clamp(depth, 0.0, 1.0) * num;
    }

    public static void FlickerOffset(int serial, double seconds, double amplitude, out double dx, out double dy, out double dz)
    {
        FlickerOffset(serial, seconds, amplitude, 0.06, 0.06, out dx, out dy, out dz);
    }

    public static void FlickerOffset(int serial, double seconds, double amplitude, double hz, double hzSpan, out double dx, out double dy, out double dz)
    {
        if (!Finite(seconds) || !Finite(amplitude) || amplitude <= 0.0)
        {
            dx = 0.0;
            dy = 0.0;
            dz = 0.0;
        }
        else
        {
            dx = amplitude * Math.Sin(Math.PI * 2.0 * (hz + hzSpan * Unit(serial, 5)) * seconds + 6.2831853 * Unit(serial, 6));
            dy = 0.5 * amplitude * Math.Sin(Math.PI * 2.0 * (hz + hzSpan * Unit(serial, 7)) * seconds + 6.2831853 * Unit(serial, 8));
            dz = amplitude * Math.Sin(Math.PI * 2.0 * (hz + hzSpan * Unit(serial, 9)) * seconds + 6.2831853 * Unit(serial, 10));
        }
    }
}
