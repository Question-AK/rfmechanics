using System;

namespace rfmechanics;

public static class WatchfulnessAmbientRules
{
    public const double MinIntervalSeconds = 0.5;

    public const double MaxIntervalSeconds = 120.0;

    public const int MaxCap = 8;

    public const double MinRangeFloor = 3.0;

    public const double MinRangeCeiling = 48.0;

    public const double MaxRangeCeiling = 64.0;

    public const double LifeMin = 4.0;

    public const double LifeSpan = 3.0;

    public const double FadeIn = 0.25;

    public const double FadeOut = 0.4;

    public const double ViewShare = 0.7;

    public const double ViewHalfAngle = 0.7;

    public const double SpeedMin = 0.15;

    public const double SpeedSpan = 0.25;

    public const double HeightMin = 1.2;

    public const double HeightSpan = 2.8;

    public const double PeakAlpha = 0.55;

    public const double SizeScale = 0.45;

    public const double BobAmplitude = 0.2;

    public const double BobFrequency = 0.9;

    public const double BobPhaseStep = 2.399963;

    public const double FirstSpawnSeconds = 1.0;

    public const double RetrySeconds = 0.5;

    public const double TreeStandOff = 1.5;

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

    private static double Unit(double value)
    {
        if (!Finite(value))
        {
            return 0.0;
        }
        return Clamp(value, 0.0, 1.0);
    }

    private static double Smooth(double t)
    {
        double num = Clamp(t, 0.0, 1.0);
        return num * num * (3.0 - 2.0 * num);
    }

    public static int Cap(int configured, double ramp)
    {
        if (configured <= 0)
        {
            return 0;
        }
        int num = (int)Clamp(configured, 1.0, 8.0);
        return WatchfulnessPatienceRules.GlimpseCap(num, Math.Min(num * 2, 8), ramp);
    }

    public static double Interval(double min, double max, double unit, double ramp)
    {
        double num = (Finite(min) ? Clamp(min, 0.5, 120.0) : 3.0);
        double num2 = (Finite(max) ? Clamp(max, num, 120.0) : Clamp(6.0, num, 120.0));
        return (num + (num2 - num) * Unit(unit)) / (1.0 + Unit(ramp));
    }

    public static double MinRange(double min)
    {
        if (!Finite(min))
        {
            return 6.0;
        }
        return Clamp(min, 3.0, 48.0);
    }

    public static double MaxRange(double min, double max)
    {
        double num = MinRange(min);
        if (!Finite(max))
        {
            return Clamp(24.0, num + 1.0, 64.0);
        }
        return Clamp(max, num + 1.0, 64.0);
    }

    public static double Distance(double min, double max, double unit)
    {
        double num = MinRange(min);
        double num2 = MaxRange(min, max);
        return num + (num2 - num) * Unit(unit);
    }

    public static bool ViewYaw(double forwardX, double forwardZ, out double yaw)
    {
        yaw = 0.0;
        if (!Finite(forwardX) || !Finite(forwardZ) || forwardX * forwardX + forwardZ * forwardZ < 0.01)
        {
            return false;
        }
        yaw = Math.Atan2(forwardX, forwardZ);
        return true;
    }

    public static double Yaw(bool haveView, double viewYaw, double pickUnit, double yawUnit)
    {
        if (!haveView || !Finite(viewYaw) || Unit(pickUnit) >= 0.7)
        {
            return Unit(yawUnit) * 2.0 * Math.PI;
        }
        return viewYaw + (Unit(yawUnit) * 2.0 - 1.0) * 0.7;
    }

    public static double Life(double unit, double patienceMultiplier, double moonMultiplier)
    {
        return Life(unit, patienceMultiplier, moonMultiplier, 4.0, 3.0);
    }

    public static double Life(double unit, double patienceMultiplier, double moonMultiplier, double lifeMin, double lifeSpan)
    {
        double num = (Finite(patienceMultiplier) ? Clamp(patienceMultiplier, 1.0, 4.0) : 1.0);
        double num2 = (Finite(moonMultiplier) ? Clamp(moonMultiplier, 1.0, 3.0) : 1.0);
        return (lifeMin + lifeSpan * Unit(unit)) * num * num2;
    }

    public static double Speed(double unit)
    {
        return Speed(unit, 0.15, 0.25);
    }

    public static double Speed(double unit, double min, double span)
    {
        return min + span * Unit(unit);
    }

    public static double Height(double unit)
    {
        return Height(unit, 1.2, 2.8);
    }

    public static double Height(double unit, double min, double span)
    {
        return min + span * Unit(unit);
    }

    public static double Envelope(double age)
    {
        return Envelope(age, 0.25, 0.4);
    }

    public static double Envelope(double age, double fadeIn, double fadeOut)
    {
        double num = (Finite(age) ? Clamp(age, 0.0, 1.0) : 1.0);
        return Smooth(num / fadeIn) * Smooth((1.0 - num) / fadeOut);
    }

    public static double Alpha(double age, double moonBrightness, double flicker)
    {
        return Alpha(age, moonBrightness, flicker, 0.55, 0.25, 0.4);
    }

    public static double Alpha(double age, double moonBrightness, double flicker, double peakAlpha, double fadeIn, double fadeOut)
    {
        return WatchfulnessPatienceRules.ClampAlpha(peakAlpha * Envelope(age, fadeIn, fadeOut) * moonBrightness * flicker);
    }

    public static double Bob(int serial, double seconds)
    {
        return Bob(serial, seconds, 0.2, 0.9, 2.399963);
    }

    public static double Bob(int serial, double seconds, double amplitude, double frequency, double phaseStep)
    {
        if (!Finite(seconds))
        {
            return 0.0;
        }
        return amplitude * Math.Sin(frequency * seconds + (double)serial * phaseStep);
    }

    public static bool DriftsAlong(int serial)
    {
        return serial / 3 % 2 == 1;
    }

    public static double TreeYaw(int serial, double bearing)
    {
        if (!DriftsAlong(serial))
        {
            return bearing;
        }
        return bearing + (double)((serial / 6 % 2 == 0) ? 1 : (-1)) * Math.PI / 2.0;
    }

    public static double TowardSeconds(double distance, double speed)
    {
        if (!Finite(distance) || !Finite(speed) || speed <= 0.0)
        {
            return 0.0;
        }
        return Math.Max(0.0, distance - 1.5) / speed;
    }
}
