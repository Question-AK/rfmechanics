namespace rfmechanics;

public static class WatchfulnessSignRules
{
    public const double DefaultMaxAlpha = 0.35;

    public const double DefaultFadeSeconds = 1.0;

    public const double DefaultExhaleVolume = 0.3;

    public const double MinFadeSeconds = 0.1;

    public const double MaxFadeSeconds = 10.0;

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

    public static double MaxAlpha(double configured)
    {
        if (!Finite(configured))
        {
            return 0.35;
        }
        return Clamp(configured, 0.0, 1.0);
    }

    public static double FadeSeconds(double configured)
    {
        if (!Finite(configured))
        {
            return 1.0;
        }
        return Clamp(configured, 0.1, 10.0);
    }

    public static double ExhaleVolume(double configured)
    {
        if (!Finite(configured))
        {
            return 0.3;
        }
        return Clamp(configured, 0.0, 1.0);
    }

    public static double Alpha(double level, double maxAlpha)
    {
        double num = (Finite(level) ? Clamp(level, 0.0, 1.0) : 0.0);
        return MaxAlpha(maxAlpha) * num * num;
    }
}
