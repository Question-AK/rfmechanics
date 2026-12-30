using System;

namespace rfmechanics;

public static class ElfGrowthSongRules
{
    public const double SaplingDormantBelow = 5.0;

    public const double CropDryBelow = 0.1;

    public static ElfSongAction Gate(bool hasTrait, bool stanceOnly, bool inStance, bool handEmpty, bool sneak, ElfGrowthTarget target)
    {
        if ((!hasTrait || target == ElfGrowthTarget.None || !handEmpty) | sneak)
        {
            return ElfSongAction.None;
        }
        if (stanceOnly && !inStance)
        {
            return ElfSongAction.None;
        }
        return ElfSongAction.Nurture;
    }

    public static double CropGrowthChance(double temperature, double delayBelowTemperature, double lossPerDegree)
    {
        return Math.Max(0.0, 1.0 + (temperature - delayBelowTemperature) * lossPerDegree);
    }

    public static ElfGrowthVerdict CropVerdict(bool hasUseAccess, bool ripe, double moisture, double growthChance, double? lastSungHours, double nowHours, double cooldownDays)
    {
        if (!hasUseAccess)
        {
            return ElfGrowthVerdict.NoAccess;
        }
        if (ripe)
        {
            return ElfGrowthVerdict.Ripe;
        }
        if (moisture < 0.1)
        {
            return ElfGrowthVerdict.Dry;
        }
        if (growthChance <= 0.0)
        {
            return ElfGrowthVerdict.Cold;
        }
        if (IsOnCooldown(lastSungHours, nowHours, cooldownDays))
        {
            return ElfGrowthVerdict.Recovering;
        }
        return ElfGrowthVerdict.Allowed;
    }

    public static ElfGrowthVerdict SaplingVerdict(bool hasUseAccess, double temperature, double remainingHours, double? lastSungHours, double nowHours, double cooldownDays)
    {
        if (!hasUseAccess)
        {
            return ElfGrowthVerdict.NoAccess;
        }
        if (temperature < 5.0)
        {
            return ElfGrowthVerdict.Dormant;
        }
        if (remainingHours <= 0.0)
        {
            return ElfGrowthVerdict.NothingToGrow;
        }
        if (IsOnCooldown(lastSungHours, nowHours, cooldownDays))
        {
            return ElfGrowthVerdict.Recovering;
        }
        return ElfGrowthVerdict.Allowed;
    }

    public static ElfFutileReason FutileReason(ElfGrowthVerdict verdict)
    {
        return verdict switch
        {
            ElfGrowthVerdict.NoAccess => ElfFutileReason.NoAccess, 
            ElfGrowthVerdict.Ripe => ElfFutileReason.Ripe, 
            ElfGrowthVerdict.Dry => ElfFutileReason.Dry, 
            ElfGrowthVerdict.Cold => ElfFutileReason.Cold, 
            ElfGrowthVerdict.Dormant => ElfFutileReason.Dormant, 
            ElfGrowthVerdict.Recovering => ElfFutileReason.Recovering, 
            ElfGrowthVerdict.NothingToGrow => ElfFutileReason.NothingToGrow, 
            _ => ElfFutileReason.None, 
        };
    }

    public static double SaplingHoursAfterSong(double totalHoursTillGrowth, double hoursOff, double nowHours)
    {
        return Math.Max(nowHours, totalHoursTillGrowth - Math.Max(0.0, hoursOff));
    }

    public static bool IsOnCooldown(double? lastSungHours, double nowHours, double cooldownDays)
    {
        if (!lastSungHours.HasValue)
        {
            return false;
        }
        return CooldownRemainingHours(lastSungHours.Value, nowHours, cooldownDays) > 0.0;
    }

    public static double CooldownRemainingHours(double lastSungHours, double nowHours, double cooldownDays)
    {
        double num = Math.Max(0.0, cooldownDays) * 24.0;
        return Math.Min(num, Math.Max(0.0, lastSungHours + num - nowHours));
    }
}
