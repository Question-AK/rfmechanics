using System;

namespace rfmechanics;

public static class ElfWispLookRules
{
    public const double MaxMoonScale = 1.4;

    public const double CanopyHoldSeconds = 0.5;

    public const double MinEaseSeconds = 0.5;

    public const double FocusHalfX = 0.48;

    public const double FocusHalfY = 0.55;

    public const double GraceHalfX = 0.62;

    public const double GraceHalfY = 0.68;

    public const double DefaultAimTolerance = 1.5;

    public const double MinAimTolerance = 0.5;

    public const double MaxAimTolerance = 3.0;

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

    public static double AimHalfX(bool grace, double tolerance)
    {
        return (grace ? 0.62 : 0.48) * AimScale(tolerance);
    }

    public static double AimHalfY(bool grace, double tolerance)
    {
        return (grace ? 0.68 : 0.55) * AimScale(tolerance);
    }

    private static double AimScale(double tolerance)
    {
        if (!Finite(tolerance))
        {
            return 1.5;
        }
        return Math.Max(0.5, Math.Min(3.0, tolerance));
    }

    public static bool StableCanopy(bool current, bool raw, ref double pendingFor, double dt)
    {
        if (raw == current)
        {
            pendingFor = 0.0;
            return current;
        }
        pendingFor += Math.Max(0.0, dt);
        if (pendingFor < 0.5)
        {
            return current;
        }
        pendingFor = 0.0;
        return raw;
    }

    public static bool LeafVeilOn(double key)
    {
        if (Finite(key))
        {
            return key >= 0.5;
        }
        return true;
    }

    public static double VeilTarget(bool veilOn, bool hidden)
    {
        return (!(veilOn & hidden)) ? 1 : 0;
    }

    public static double EaseLevel(double level, double target, double dt, double seconds)
    {
        if (!Finite(level))
        {
            level = 0.0;
        }
        if (!Finite(target))
        {
            target = 0.0;
        }
        double num = Math.Max(0.0, Finite(dt) ? dt : 0.0) / Math.Max(0.5, Finite(seconds) ? seconds : 0.5);
        if (target > level)
        {
            return Math.Min(target, level + num);
        }
        return Math.Max(target, level - num);
    }

    public static void Pick(ElfSeason season, bool seasonFeel, double moonFullness, double daylight, bool underLeaves, ElfWispLookSettings s, ElfWispLook into)
    {
        Pick(season, seasonFeel, moonFullness, daylight, underLeaves ? 1 : 0, s, into);
    }

    public static void Pick(ElfSeason season, bool seasonFeel, double moonFullness, double daylight, double canopy, ElfWispLookSettings s, ElfWispLook into)
    {
        if (!seasonFeel)
        {
            season = ElfSeason.Summer;
        }
        int[] array;
        int[] array2;
        double value;
        switch (season)
        {
        case ElfSeason.Spring:
            array = s.SpringCore;
            array2 = s.SpringHalo;
            value = s.SpringHaloAlpha;
            break;
        case ElfSeason.Summer:
            array = s.SummerCore;
            array2 = s.SummerHalo;
            value = s.SummerHaloAlpha;
            break;
        case ElfSeason.Autumn:
            array = s.AutumnCore;
            array2 = s.AutumnHalo;
            value = s.AutumnHaloAlpha;
            break;
        default:
            array = s.WinterCore;
            array2 = s.WinterHalo;
            value = s.WinterHaloAlpha;
            break;
        }
        double num = Clamp01(moonFullness);
        double amount = Clamp01(s.MoonWhiten) * num;
        into.CoreR = Whiten(array[0], amount);
        into.CoreG = Whiten(array[1], amount);
        into.CoreB = Whiten(array[2], amount);
        into.HaloR = array2[0];
        into.HaloG = array2[1];
        into.HaloB = array2[2];
        into.HaloAlpha = Clamp01(value);
        into.Scale = MoonScale(num, s.MoonScale);
        into.Fade = DayFade(daylight, canopy, s);
    }

    public static double MoonScale(double moonFullness, double fullMoonScale)
    {
        double num = (Finite(fullMoonScale) ? Math.Max(1.0, Math.Min(1.4, fullMoonScale)) : 1.0);
        return 1.0 + (num - 1.0) * Clamp01(moonFullness);
    }

    public static double DayFade(double daylight, bool underLeaves, ElfWispLookSettings s)
    {
        return DayFade(daylight, underLeaves ? 1 : 0, s);
    }

    public static double DayFade(double daylight, double canopy, ElfWispLookSettings s)
    {
        return DuskRamp(daylight, canopy, s, Clamp01(s.DayAlpha));
    }

    public static double LightDayFactor(double daylight, bool underLeaves, ElfWispLookSettings s)
    {
        return LightDayFactor(daylight, underLeaves ? 1 : 0, s);
    }

    public static double LightDayFactor(double daylight, double canopy, ElfWispLookSettings s)
    {
        return DuskRamp(daylight, canopy, s, 0.0);
    }

    public static bool IsDay(double daylight, bool underLeaves, ElfWispLookSettings s)
    {
        return LightDayFactor(daylight, underLeaves, s) < 0.5;
    }

    private static double DuskRamp(double daylight, double canopy, ElfWispLookSettings s, double dayValue)
    {
        if (!Finite(daylight) || daylight <= s.DuskLight)
        {
            return 1.0;
        }
        double num = ((!(daylight >= s.DayLight) && !(s.DayLight <= s.DuskLight)) ? (1.0 + (dayValue - 1.0) * ((daylight - s.DuskLight) / (s.DayLight - s.DuskLight))) : dayValue);
        double num2 = Clamp01(canopy);
        return num + (1.0 - num) * num2;
    }

    private static int Whiten(int channel, double amount)
    {
        int num = Math.Max(0, Math.Min(255, channel));
        return (int)Math.Round((double)num + (double)(255 - num) * amount);
    }
}
