using System;

namespace rfmechanics;

public static class ElfWispMotionRules
{
    public const double CameraGap = 0.75;

    public const double MaxFadeStep = 0.1;

    public const double CurveAngleGain = 1.65;

    public const double MaxPhaseRate = Math.PI * 10.0 / 33.0;

    public const double AnchorRange = 2.0;

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    private static double Clamp01(double value)
    {
        if (!Finite(value))
        {
            return 0.0;
        }
        return Math.Max(0.0, Math.Min(1.0, value));
    }

    private static double NonNegative(double value)
    {
        if (!Finite(value))
        {
            return 0.0;
        }
        return Math.Max(0.0, value);
    }

    public static void Curve(int serial, double phase, double amount, out double dx, out double dy, out double dz)
    {
        dx = (dy = (dz = 0.0));
        double num = NonNegative(amount);
        if (!(num <= 0.0) && Finite(phase))
        {
            double num2 = (double)serial * 2.399963;
            double num3 = num * (0.6 + 0.4 * Math.Sin(0.7 * phase + num2));
            double num4 = phase + num2 + 0.5 * Math.Sin(1.3 * phase + 2.0 * num2);
            dx = num3 * Math.Sin(num4);
            dz = num3 * Math.Cos(num4);
            dy = 0.25 * num * Math.Sin(0.9 * phase + 3.0 * num2);
        }
    }

    public static double PhaseStep(double curveSpeed, double slow, double dt)
    {
        if (!Finite(dt) || dt <= 0.0)
        {
            return 0.0;
        }
        return Math.Min(NonNegative(curveSpeed) * Clamp01(slow), Math.PI * 10.0 / 33.0) * dt;
    }

    public static void AnchorDrift(int serial, double seconds, double curveAmount, out double dx, out double dz)
    {
        dx = (dz = 0.0);
        if (Finite(seconds))
        {
            double num = Math.Max(0.0, 2.0 - NonNegative(curveAmount)) * 0.7071;
            double num2 = (double)serial * 2.399963;
            dx = num * Math.Sin(0.31 * seconds + num2);
            dz = num * Math.Sin(0.23 * seconds + 2.0 * num2);
        }
    }

    public static double StopDistance(ElfWispMotionSettings s)
    {
        return Math.Max(NonNegative(s.DriftStop), NonNegative(s.CurveAmount) + 0.75);
    }

    public static void Approach(double wx, double wz, double elfX, double elfZ, double camX, double camZ, double stillSeconds, bool sprinting, double dt, ElfWispMotionSettings s, out double dx, out double dz)
    {
        dx = (dz = 0.0);
        if (!Finite(dt) || dt <= 0.0)
        {
            return;
        }
        double num = wx - elfX;
        double num2 = wz - elfZ;
        double num3 = Math.Sqrt(num * num + num2 * num2);
        if (!Finite(num3) || num3 < 1E-06)
        {
            return;
        }
        if (sprinting)
        {
            double num4 = NonNegative(s.ScatterSpeed) * dt;
            dx = num / num3 * num4;
            dz = num2 / num3 * num4;
        }
        else
        {
            if (!Finite(stillSeconds) || stillSeconds < s.StillSeconds)
            {
                return;
            }
            double num5 = StopDistance(s);
            double num6 = Math.Min(NonNegative(s.DriftSpeed) * dt, num3 - num5);
            if (!(num6 <= 0.0))
            {
                double num7 = wx - num / num3 * num6;
                double num8 = wz - num2 / num3 * num6;
                double num9 = num7 - camX;
                double num10 = num8 - camZ;
                if (!(num9 * num9 + num10 * num10 < num5 * num5))
                {
                    dx = num7 - wx;
                    dz = num8 - wz;
                }
            }
        }
    }

    public static double FadeStep(double fade, double dt, double seconds)
    {
        double num = Clamp01(fade);
        if (!Finite(dt) || dt <= 0.0)
        {
            return num;
        }
        double num2 = ((Finite(seconds) && seconds > 0.0) ? Math.Min(dt / seconds, 0.1) : 0.1);
        return Math.Max(0.0, num - num2);
    }

    public static double DroopToward(double droop, double target, double dt, double seconds)
    {
        double num = Clamp01(droop);
        double num2 = Clamp01(target);
        if (!Finite(dt) || dt <= 0.0)
        {
            return num;
        }
        double num3 = ((Finite(seconds) && seconds > 0.0) ? (dt / seconds) : 1.0);
        if (!(num < num2))
        {
            return Math.Max(num2, num - num3);
        }
        return Math.Min(num2, num + num3);
    }

    public static bool ForetellDue(bool sampled, double secondsSince, double movedSquared, ElfWispMotionSettings s)
    {
        if (!sampled || !Finite(secondsSince) || secondsSince < 0.0)
        {
            return true;
        }
        if (secondsSince >= Math.Max(1.0, NonNegative(s.ForetellSeconds)))
        {
            return true;
        }
        double num = NonNegative(s.ForetellMoveBlocks);
        if (num > 0.0 && Finite(movedSquared))
        {
            return movedSquared > num * num;
        }
        return false;
    }

    public static bool TryForetellArrival(double[] precipitation, int count, double stepHours, double threshold, out double hours)
    {
        hours = 0.0;
        if (precipitation == null || !Finite(stepHours) || stepHours <= 0.0)
        {
            return false;
        }
        int num = Math.Min(count, precipitation.Length);
        for (int i = 0; i < num; i++)
        {
            double num2 = precipitation[i];
            if (Finite(num2) && !(num2 < threshold))
            {
                if (i == 0)
                {
                    return true;
                }
                double num3 = precipitation[i - 1];
                double num4 = num2 - num3;
                double num5 = ((Finite(num3) && num4 > 0.0) ? Clamp01((threshold - num3) / num4) : 1.0);
                hours = ((double)(i - 1) + num5) * stepHours;
                return true;
            }
        }
        return false;
    }

    public static double ForetellStrength(bool hasArrival, double arrivalHours, double nowHours, double leadHours, double maxStrength)
    {
        if (!hasArrival || !Finite(leadHours) || leadHours <= 0.0 || !Finite(arrivalHours) || !Finite(nowHours))
        {
            return 0.0;
        }
        double num = arrivalHours - nowHours;
        if (num >= leadHours)
        {
            return 0.0;
        }
        return Clamp01(maxStrength) * Clamp01(1.0 - Math.Max(0.0, num) / leadHours);
    }

    public static void RainDroop(double droop, double sinkDepth, ElfWispMotionSettings s, out double speedFactor, out double alphaFactor, out double sink)
    {
        double num = Clamp01(droop);
        speedFactor = 1.0 + (Clamp01(s.RainSlow) - 1.0) * num;
        alphaFactor = 1.0 + (Clamp01(s.RainDim) - 1.0) * num;
        sink = (0.0 - NonNegative(sinkDepth)) * num;
    }

    public static int Excess(int live, int target)
    {
        return Math.Max(0, live - Math.Max(0, target));
    }

    public static double Roam(ElfSeason season, ElfWispMotionSettings s)
    {
        return NonNegative(ElfSeasonRules.HoldFactor(season, s.SpringRoam, s.SummerRoam, s.AutumnRoam, s.WinterRoam));
    }
}
