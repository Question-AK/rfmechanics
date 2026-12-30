using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class OrcState
{
    public const string Key = "rf-orc-state";

    public const int Burn = 1;

    public const int Frenzy = 2;

    public const int Blooded = 4;

    public const string BloodedUntilKey = "rf-orc-blooded-until";

    public static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static void SetBit(Entity entity, int bit, bool value)
    {
        int num = entity.WatchedAttributes.GetInt("rf-orc-state");
        int num2 = (value ? (num | bit) : (num & ~bit));
        if (num2 != num)
        {
            entity.WatchedAttributes.SetInt("rf-orc-state", num2);
        }
    }

    public static void StartBlooded(Entity entity, double minutes)
    {
        entity.WatchedAttributes.SetLong("rf-orc-blooded-until", NowMs + DurationMs(minutes));
        SetBit(entity, 4, value: true);
    }

    public static void ExpireBlooded(Entity entity, double ceilingMinutes)
    {
        bool flag = (entity.WatchedAttributes.GetInt("rf-orc-state") & 4) != 0;
        long num = entity.WatchedAttributes.GetLong("rf-orc-blooded-until", 0L);
        if (flag || num != 0L)
        {
            long num2 = num - NowMs;
            if (num2 <= 0)
            {
                SetBit(entity, 4, value: false);
                entity.WatchedAttributes.RemoveAttribute("rf-orc-blooded-until");
            }
            else if (num2 > DurationMs(ceilingMinutes))
            {
                entity.WatchedAttributes.SetLong("rf-orc-blooded-until", NowMs + DurationMs(ceilingMinutes));
            }
        }
    }

    public static double BloodedSecondsLeft(Entity entity)
    {
        return (double)Math.Max(0L, entity.WatchedAttributes.GetLong("rf-orc-blooded-until", 0L) - NowMs) / 1000.0;
    }

    public static bool IsBloodedOrc(Entity entity)
    {
        if (entity is EntityPlayer)
        {
            PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Orc)
            {
                return entity.WatchedAttributes.GetLong("rf-orc-blooded-until", 0L) > NowMs;
            }
        }
        return false;
    }

    private static long DurationMs(double minutes)
    {
        return (long)(Math.Clamp(minutes, 0.0, 1440.0) * 60000.0);
    }
}
