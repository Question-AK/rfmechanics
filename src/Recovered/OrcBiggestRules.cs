using System;

namespace rfmechanics;

public static class OrcBiggestRules
{
    public const int Bulky = 2;

    public const int Claimed = 1;

    public const int Kept = 2;

    public const int NotOrc = 3;

    public const int NotBulky = 4;

    public const int NotQualifying = 5;

    public const int HolderSet = 6;

    public const int Disabled = 7;

    public static bool QualifyingPrey(bool codeListed, double livingVolume, double minVolume)
    {
        if (!codeListed)
        {
            return livingVolume >= minVolume;
        }
        return true;
    }

    public static int ClaimOutcome(bool enabled, bool isOrc, int band, bool codeListed, double livingVolume, double minVolume, bool hasHolder, bool holderIsSelf)
    {
        if (!enabled)
        {
            return 7;
        }
        if (!QualifyingPrey(codeListed, livingVolume, minVolume))
        {
            return 5;
        }
        if (hasHolder)
        {
            if (!holderIsSelf)
            {
                return 6;
            }
            return 2;
        }
        if (!isOrc)
        {
            return 3;
        }
        if (band != 2)
        {
            return 4;
        }
        return 1;
    }

    public static string OutcomeLabel(int outcome)
    {
        return outcome switch
        {
            1 => "claimed", 
            2 => "kept (the holder's keep timer was refreshed)", 
            3 => "not an Orc", 
            4 => "not Bulky", 
            5 => "prey does not qualify (code not listed and volume below the floor)", 
            6 => "holder already set", 
            7 => "Da Biggest disabled", 
            _ => "unknown", 
        };
    }

    public static long KeepMs(double hours)
    {
        if (!(hours > 0.0))
        {
            return 0L;
        }
        return (long)(hours * 3600000.0);
    }

    public static long AbsenceMs(double days)
    {
        if (!(days > 0.0))
        {
            return 0L;
        }
        return (long)(days * 86400000.0);
    }

    public static long Accrue(long onlineMs, bool holderOnline, long elapsedMs)
    {
        if (!holderOnline || elapsedMs <= 0)
        {
            return onlineMs;
        }
        return onlineMs + elapsedMs;
    }

    public static bool KeepLapsed(long onlineMsSinceRend, double keepHours)
    {
        long num = KeepMs(keepHours);
        if (num > 0)
        {
            return onlineMsSinceRend >= num;
        }
        return false;
    }

    public static bool AbsenceLapsed(bool holderOnline, long lastLoginUtcMs, long nowUtcMs, double absenceDays)
    {
        long num = AbsenceMs(absenceDays);
        if (num > 0 && !holderOnline)
        {
            return nowUtcMs - lastLoginUtcMs >= num;
        }
        return false;
    }

    public static double TargetSize(int band, bool biggest, double lean, double standard, double bulky, double biggestSize)
    {
        switch (band)
        {
        case 2:
            if (!biggest)
            {
                return bulky;
            }
            return biggestSize;
        default:
            return lean;
        case 1:
            return standard;
        }
    }

    public static double ColliderHeight(double modelHeight, double size, double modelSizeFactor, double maxHeight)
    {
        return Math.Min(modelHeight * size * modelSizeFactor, maxHeight);
    }
}
