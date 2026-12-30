using System;

namespace rfmechanics;

public static class ElfWispJobRules
{
    public const double MinFigureHeight = 2.0;

    public const double MaxFigureHeight = 3.0;

    public const double DriftSpeed = 1.5;

    public const double LanternSideMinDegrees = 30.0;

    public const double LanternSideMaxDegrees = 50.0;

    public const double EyeLineDegrees = 20.0;

    public const double EyeLineReach = 6.0;

    public const double SlideDegreesPerSecond = 60.0;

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

    public static int SeekerCap(int seekerMax, int budget)
    {
        return Math.Max(0, Math.Min(seekerMax, budget / 2));
    }

    public static ElfWispJob PickJob(bool seekerWaiting, int seekers, int seekerMax, int budget, double rand01, double wandererShare)
    {
        if (seekerWaiting && seekers < SeekerCap(seekerMax, budget))
        {
            return ElfWispJob.Seeker;
        }
        if (!(rand01 < Clamp(wandererShare, 0.0, 1.0)))
        {
            return ElfWispJob.Keeper;
        }
        return ElfWispJob.Wanderer;
    }

    public static bool EligibleCode(string entityCode, bool isPlayer, string[] tags, string[] ignoredBy)
    {
        if (ElfCalmRules.IsCreature(entityCode, isPlayer, tags))
        {
            return !ElfCalmRules.IsIgnoredBy(entityCode, ignoredBy);
        }
        return false;
    }

    public static bool Underground(double y, double rainHeight, double blocks)
    {
        if (Finite(y) && Finite(rainHeight))
        {
            return y < rainHeight - Math.Max(0.0, Finite(blocks) ? blocks : 0.0);
        }
        return false;
    }

    public static bool SeekerCandidate(bool alive, bool eligibleCode, double y, double rainHeight, double blocks)
    {
        if (alive & eligibleCode)
        {
            return !Underground(y, rainHeight, blocks);
        }
        return false;
    }

    public static bool SeekerKeeps(bool alive, double distance, double range, bool creatureUnderground, bool elfUnderground)
    {
        if (alive && Finite(distance) && distance <= range && !creatureUnderground)
        {
            return !elfUnderground;
        }
        return false;
    }

    public static void SeekerOffset(double yaw, double ringMin, double ringMax, double ring01, out double dx, out double dz)
    {
        double num = ringMin + (ringMax - ringMin) * Clamp(ring01, 0.0, 1.0);
        dx = Math.Sin(yaw) * num;
        dz = Math.Cos(yaw) * num;
    }

    public static double Between(double min, double max, double rand01)
    {
        return min + (max - min) * Clamp(rand01, 0.0, 1.0);
    }

    public static double LanternChance(double seasonRel, ElfWispSettings s)
    {
        return Clamp(ElfWispRules.ByYear(seasonRel, s.SpringLanternChance, s.SummerLanternChance, s.AutumnLanternChance, s.WinterLanternChance), 0.0, 1.0);
    }

    public static double LanternRadius(double seasonRel, ElfWispSettings s)
    {
        return Math.Max(0.0, ElfWispRules.ByYear(seasonRel, s.SpringLanternRadius, s.SummerLanternRadius, s.AutumnLanternRadius, s.WinterLanternRadius));
    }

    public static bool LanternRoll(double rand01, double chance)
    {
        return rand01 < chance;
    }

    public static void LanternOffset(double headingYaw, double sideFrac, double ahead, out double dx, out double dz)
    {
        double num = headingYaw + Clamp(sideFrac, -1.0, 1.0) * Math.PI * 0.5;
        dx = Math.Sin(num) * ahead;
        dz = Math.Cos(num) * ahead;
    }

    public static double HeadingYaw(double hx, double hz, double fallback)
    {
        if (!Finite(hx) || !Finite(hz) || !(hx * hx + hz * hz > 1E-08))
        {
            return fallback;
        }
        return Math.Atan2(hx, hz);
    }

    public static double LightLevelStep(double level, bool active, double dt, double fadeSeconds)
    {
        if (!Finite(dt) || dt <= 0.0)
        {
            return Clamp(level, 0.0, 1.0);
        }
        double num = dt / Math.Max(0.05, Finite(fadeSeconds) ? fadeSeconds : 1.0);
        return Clamp(active ? (level + num) : (level - num), 0.0, 1.0);
    }

    public static double CalmShowStep(double show, bool hidden, double dt, double fadeSeconds)
    {
        if (!Finite(dt) || dt <= 0.0)
        {
            return Clamp(show, 0.0, 1.0);
        }
        double num = dt / Math.Max(0.05, Finite(fadeSeconds) ? fadeSeconds : 1.0);
        return Clamp(hidden ? (show - num) : (show + num), 0.0, 1.0);
    }

    public static bool HidesWisps(bool calmEnabled, bool isElf, bool hasBreakEntry)
    {
        return calmEnabled & isElf & hasBreakEntry;
    }

    public static bool Hides(bool leaving, bool calmHides)
    {
        return leaving | calmHides;
    }

    public static bool LeaveDone(bool leaving, double show)
    {
        if (leaving)
        {
            return show <= 0.0;
        }
        return false;
    }

    public static double FigureHeight(double blocks)
    {
        if (!Finite(blocks))
        {
            return 2.5;
        }
        return Clamp(blocks, 2.0, 3.0);
    }

    public static bool LanternAllowed(double patienceRamp)
    {
        if (Finite(patienceRamp))
        {
            return patienceRamp >= 1.0;
        }
        return false;
    }

    public static double LanternSide(double rand01, bool left)
    {
        double num = 30.0 + 20.0 * Clamp(Finite(rand01) ? rand01 : 0.5, 0.0, 1.0);
        return (left ? (0.0 - num) : num) / 90.0;
    }

    public static double ClearOfEyeLine(double bearing, double viewYaw, double distance, double coneDegrees, double reach)
    {
        if (!Finite(bearing) || !Finite(viewYaw) || !(distance <= reach))
        {
            return bearing;
        }
        double num = coneDegrees * Math.PI / 180.0;
        double num2 = Math.IEEERemainder(bearing - viewYaw, Math.PI * 2.0);
        if (Math.Abs(num2) >= num)
        {
            return bearing;
        }
        return viewYaw + ((num2 < 0.0) ? (0.0 - num) : num);
    }

    public static double SlideStep(double current, double goal, double degreesPerSecond, double dt)
    {
        if (!Finite(goal))
        {
            return current;
        }
        if (!Finite(current))
        {
            return goal;
        }
        if (!Finite(dt) || dt <= 0.0)
        {
            return current;
        }
        double num = Math.IEEERemainder(goal - current, Math.PI * 2.0);
        double num2 = degreesPerSecond * Math.PI / 180.0 * dt;
        if (!(Math.Abs(num) <= num2))
        {
            return current + ((num < 0.0) ? (0.0 - num2) : num2);
        }
        return current + num;
    }
}
