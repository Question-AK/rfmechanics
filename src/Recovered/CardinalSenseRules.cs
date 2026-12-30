using System;

namespace rfmechanics;

public static class CardinalSenseRules
{
    private const double TwoPi = Math.PI * 2.0;

    public const double WispDriftSpeed = 1.2;

    public static double TargetYaw(double px, double pz, double tx, double tz)
    {
        return Wrap(Math.Atan2(tx - px, tz - pz));
    }

    public static bool IsDriftWisp(int wispIndex)
    {
        return wispIndex % 3 == 0;
    }

    public static bool InsideHideRadius(double px, double pz, double tx, double tz, double hideRadius)
    {
        double num = Math.Max(0.0, hideRadius);
        double num2 = tx - px;
        double num3 = tz - pz;
        return num2 * num2 + num3 * num3 <= num * num;
    }

    public static void Drift(double yaw, double speed, double seconds, out double dx, out double dz)
    {
        double num = speed * seconds;
        if (!IsFinite(yaw) || !IsFinite(num))
        {
            dx = 0.0;
            dz = 0.0;
        }
        else
        {
            dx = Math.Sin(yaw) * num;
            dz = Math.Cos(yaw) * num;
        }
    }

    private static double Wrap(double angle)
    {
        double num = angle % (Math.PI * 2.0);
        if (!(num < 0.0))
        {
            return num;
        }
        return num + Math.PI * 2.0;
    }

    private static bool IsFinite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }
}
