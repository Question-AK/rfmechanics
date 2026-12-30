using System;

namespace rfmechanics;

public static class WatchfulnessPatienceRules
{
    public const double DefaultSeconds = 120.0;

    public const double DefaultSittingSeconds = 30.0;

    public const double MinSittingSeconds = 5.0;

    public const double MinRadius = 10.0;

    public const double MaxRadius = 128.0;

    public const int MaxGlimpseCap = 12;

    public const double DefaultObservationSeconds = 3.0;

    public const double DefaultFullObservationSeconds = 1.0;

    public const double MinObservationSeconds = 0.5;

    public const double MaxObservationSeconds = 10.0;

    public const double MoonOrbitDays = 8.0;

    public const double MoveEpsilon = 0.05;

    public const double MaxFrameSeconds = 0.5;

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

    private static bool Finite(double value)
    {
        if (!double.IsNaN(value))
        {
            return !double.IsInfinity(value);
        }
        return false;
    }

    public static double Lerp(double from, double to, double t)
    {
        return from + (to - from) * t;
    }

    public static double Ramp(bool enabled, double seconds, double duration)
    {
        if (!enabled || !Finite(seconds) || seconds <= 0.0)
        {
            return 0.0;
        }
        if (!Finite(duration) || duration <= 0.0)
        {
            duration = 120.0;
        }
        return Clamp(seconds / duration, 0.0, 1.0);
    }

    public static double Radius(double baseRadius, double maxRadius, double ramp)
    {
        double num = (Finite(baseRadius) ? Clamp(baseRadius, 10.0, 128.0) : 40.0);
        double to = (Finite(maxRadius) ? Clamp(maxRadius, num, 128.0) : 128.0);
        return Lerp(num, to, Clamp(ramp, 0.0, 1.0));
    }

    public static double ObservationSeconds(double baseSeconds, double fullSeconds, double ramp)
    {
        double num = Clamp(Finite(baseSeconds) ? baseSeconds : 3.0, 0.5, 10.0);
        double to = Clamp(Finite(fullSeconds) ? fullSeconds : 1.0, 0.5, num);
        return Lerp(num, to, Clamp(ramp, 0.0, 1.0));
    }

    public static int GlimpseCap(int baseCap, int maxCap, double ramp)
    {
        int num = (int)Clamp(baseCap, 1.0, 12.0);
        int num2 = (int)Clamp(maxCap, num, 12.0);
        return (int)Math.Floor(Lerp(num, num2, Clamp(ramp, 0.0, 1.0)) + 1E-09);
    }

    public static double GlimpseLifeMultiplier(double maxMultiplier, double ramp)
    {
        double to = (Finite(maxMultiplier) ? Clamp(maxMultiplier, 1.0, 4.0) : 1.0);
        return Lerp(1.0, to, Clamp(ramp, 0.0, 1.0));
    }

    public static double MoonFullness(bool enabled, double phase)
    {
        if (!enabled || !Finite(phase))
        {
            return 0.0;
        }
        double num = phase % 8.0;
        if (num < 0.0)
        {
            num += 8.0;
        }
        return (1.0 - Math.Cos(Math.PI * 2.0 * num / 8.0)) / 2.0;
    }

    public static double MoonBrightness(double fullness, double fullBrightness)
    {
        double to = (Finite(fullBrightness) ? Clamp(fullBrightness, 1.0, 3.0) : 1.0);
        return Lerp(1.0, to, Clamp(fullness, 0.0, 1.0));
    }

    public static double MoonGlimpseLife(double fullness, double fullLife)
    {
        double to = (Finite(fullLife) ? Clamp(fullLife, 1.0, 3.0) : 1.0);
        return Lerp(1.0, to, Clamp(fullness, 0.0, 1.0));
    }

    public static double GlimpseLife(double baseLife, double patienceMultiplier, double moonMultiplier)
    {
        return (Finite(baseLife) ? Clamp(baseLife, 0.5, 5.0) : 2.5) * patienceMultiplier * moonMultiplier;
    }

    public static double ClampAlpha(double alpha)
    {
        if (!Finite(alpha))
        {
            return 0.0;
        }
        return Clamp(alpha, 0.0, 1.0);
    }

    public static bool Moved(double dx, double dy, double dz)
    {
        return dx * dx + dy * dy + dz * dz > 0.0025000000000000005;
    }

    public static bool Damaged(double previousHealth, double currentHealth)
    {
        if (!Finite(previousHealth) || !Finite(currentHealth))
        {
            return false;
        }
        return currentHealth < previousHealth - 0.0001;
    }

    public static bool ShouldReset(bool moved, bool jumpedOrAirborne, bool damaged, bool sprinting, bool walkingKeeps)
    {
        if (!damaged)
        {
            if (!walkingKeeps)
            {
                return moved | jumpedOrAirborne;
            }
            return sprinting;
        }
        return true;
    }

    public static double SittingSeconds(double configured, double duration)
    {
        double num = ((Finite(duration) && duration > 0.0) ? duration : 120.0);
        return Clamp(Finite(configured) ? configured : 30.0, Math.Min(5.0, num), num);
    }

    public static double Rate(bool sitting, double sittingSeconds, double duration)
    {
        if (!sitting)
        {
            return 1.0;
        }
        double num = ((Finite(duration) && duration > 0.0) ? duration : 120.0);
        return num / SittingSeconds(sittingSeconds, num);
    }
}
