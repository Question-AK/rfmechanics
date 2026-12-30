using System;

namespace rfmechanics;

public static class ElfWispRules
{
    public const int AnchorCap = 8;

    public const int MaxCountLimit = 32;

    public const int LightCountLimit = 12;

    private const double WinterMid = 0.0945;

    private const double SpringMid = 0.34245;

    private const double SummerMid = 0.59725;

    private const double AutumnMid = 0.8493;

    public const double LightHoldFactor = 0.5;

    public const int NoOwner = int.MinValue;

    public static bool CanAddAnchor(int placed)
    {
        return placed < 8;
    }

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

    private static double Lerp(double from, double to, double t)
    {
        return from + (to - from) * t;
    }

    public static double SeasonMidpoint(ElfSeason season)
    {
        return season switch
        {
            ElfSeason.Spring => 0.34245, 
            ElfSeason.Autumn => 0.8493, 
            ElfSeason.Winter => 0.0945, 
            _ => 0.59725, 
        };
    }

    public static double ByYear(double seasonRel, double spring, double summer, double autumn, double winter)
    {
        double num = seasonRel - Math.Floor(seasonRel);
        if (num < 0.0945)
        {
            return Lerp(autumn, winter, (num + 1.0 - 0.8493) / 0.24519999999999997);
        }
        if (num < 0.34245)
        {
            return Lerp(winter, spring, (num - 0.0945) / 0.24794999999999998);
        }
        if (num < 0.59725)
        {
            return Lerp(spring, summer, (num - 0.34245) / 0.25479999999999997);
        }
        if (num < 0.8493)
        {
            return Lerp(summer, autumn, (num - 0.59725) / 0.2520500000000001);
        }
        return Lerp(autumn, winter, (num - 0.8493) / 0.24519999999999997);
    }

    private static int RoundedClamp(double value, int limit)
    {
        if (!Finite(value) || value <= 0.0)
        {
            return 0;
        }
        return (int)Math.Min(limit, Math.Round(value, MidpointRounding.AwayFromZero));
    }

    public static int MaxCount(double seasonRel, ElfWispSettings s)
    {
        return RoundedClamp(ByYear(seasonRel, s.SpringMax, s.SummerMax, s.AutumnMax, s.WinterMax), 32);
    }

    public static int LightCount(double seasonRel, int spring, int summer, int autumn, int winter)
    {
        return RoundedClamp(ByYear(seasonRel, spring, summer, autumn, winter), 12);
    }

    public static int TargetAmbientCount(double seasonRel, double patience01, double moonFullness01, bool isDay, ElfWispSettings s)
    {
        double num = ByYear(seasonRel, s.SpringCount, s.SummerCount, s.AutumnCount, s.WinterCount);
        double num2 = (double)s.BaseCount * num * Lerp(1.0, s.PatienceCountMax, Clamp01(patience01)) * Lerp(1.0, s.MoonCountMax, Clamp01(moonFullness01)) * (isDay ? s.DayCountFactor : 1.0);
        if (!Finite(num2) || num2 <= 0.0)
        {
            return 0;
        }
        return Math.Min(MaxCount(seasonRel, s), (int)Math.Round(num2, MidpointRounding.AwayFromZero));
    }

    public static bool RollLight(double seasonRel, double rand01, double randRadius01, ElfWispSettings s, out double radius)
    {
        radius = 0.0;
        double num = Clamp01(ByYear(seasonRel, s.SpringLightChance, s.SummerLightChance, s.AutumnLightChance, s.WinterLightChance));
        if (!Finite(rand01) || Clamp01(rand01) >= num)
        {
            return false;
        }
        double num2 = ByYear(seasonRel, s.SpringLightRadiusMin, s.SummerLightRadiusMin, s.AutumnLightRadiusMin, s.WinterLightRadiusMin);
        double num3 = ByYear(seasonRel, s.SpringLightRadiusMax, s.SummerLightRadiusMax, s.AutumnLightRadiusMax, s.WinterLightRadiusMax);
        num2 = (Finite(num2) ? Math.Max(0.0, num2) : 0.0);
        num3 = (Finite(num3) ? Math.Max(num2, num3) : num2);
        radius = Lerp(num2, num3, Clamp01(randRadius01));
        return radius > 0.0;
    }

    public static int NearestLights(double[] distanceSq, bool[] eligible, int count, int cap, int[] chosen)
    {
        int num = Math.Min(Math.Max(0, cap), chosen.Length);
        count = Math.Min(count, Math.Min(distanceSq.Length, eligible.Length));
        int num2 = 0;
        while (num2 < num)
        {
            int num3 = -1;
            for (int i = 0; i < count; i++)
            {
                if (eligible[i] && Finite(distanceSq[i]) && !Taken(chosen, num2, i) && (num3 < 0 || distanceSq[i] < distanceSq[num3]))
                {
                    num3 = i;
                }
            }
            if (num3 < 0)
            {
                break;
            }
            chosen[num2++] = num3;
        }
        return num2;
    }

    public static double LightFloor(double minRange, bool held)
    {
        if (!held)
        {
            return minRange;
        }
        return minRange * 0.5;
    }

    public static int SlotOf(int[] owner, int id)
    {
        for (int i = 0; i < owner.Length; i++)
        {
            if (owner[i] == id)
            {
                return i;
            }
        }
        return -1;
    }

    public static int AssignLightSlots(double[] distanceSq, bool[] eligible, int[] ids, int count, int cap, int[] owner, double[] level, double[] effective, bool[] claimed, int[] chosen, int[] slotOf)
    {
        count = Math.Min(count, Math.Min(Math.Min(distanceSq.Length, eligible.Length), Math.Min(ids.Length, effective.Length)));
        double num = 0.25;
        for (int i = 0; i < count; i++)
        {
            effective[i] = ((distanceSq[i] > 0.0 && SlotOf(owner, ids[i]) >= 0) ? (distanceSq[i] * num) : distanceSq[i]);
        }
        int num2 = NearestLights(effective, eligible, count, cap, chosen);
        for (int j = 0; j < claimed.Length; j++)
        {
            claimed[j] = false;
        }
        for (int k = 0; k < num2; k++)
        {
            int num3 = SlotOf(owner, ids[chosen[k]]);
            if (num3 >= 0 && claimed[num3])
            {
                num3 = -1;
            }
            slotOf[k] = num3;
            if (num3 >= 0)
            {
                claimed[num3] = true;
            }
        }
        for (int l = 0; l < num2; l++)
        {
            if (slotOf[l] < 0)
            {
                int num4 = (slotOf[l] = FreeSlot(owner, level, claimed));
                if (num4 >= 0)
                {
                    claimed[num4] = true;
                    owner[num4] = ids[chosen[l]];
                    level[num4] = 0.0;
                }
            }
        }
        return num2;
    }

    private static int FreeSlot(int[] owner, double[] level, bool[] claimed)
    {
        int num = -1;
        for (int i = 0; i < owner.Length; i++)
        {
            if (owner[i] == int.MinValue && !claimed[i])
            {
                return i;
            }
            if (!claimed[i] && (num < 0 || level[i] < level[num]))
            {
                num = i;
            }
        }
        return num;
    }

    private static bool Taken(int[] chosen, int picked, int index)
    {
        for (int i = 0; i < picked; i++)
        {
            if (chosen[i] == index)
            {
                return true;
            }
        }
        return false;
    }

    public static double LightIntensity(double alpha, double peakAlpha, double radius, double scale)
    {
        if (!Finite(peakAlpha) || peakAlpha <= 0.0 || !Finite(radius) || !Finite(scale))
        {
            return 0.0;
        }
        return Math.Max(0.0, radius) * Math.Max(0.0, scale) * Clamp01(alpha / peakAlpha);
    }
}
