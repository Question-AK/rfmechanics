using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

public static class GoblinFester
{
    internal const string UntilKey = "rfmechanics:festerUntil";

    internal static double Now(IWorldAccessor world)
    {
        return (double)world.ElapsedMilliseconds / 1000.0;
    }

    internal static double Longest(RFMechanicsConfig cfg)
    {
        return Math.Max(cfg.GoblinFesterSeconds, cfg.GoblinFesterDropStrikeSeconds);
    }

    internal static bool IsMarked(Entity entity)
    {
        return entity.WatchedAttributes.GetDouble("rfmechanics:festerUntil") > 0.0;
    }

    internal static void Mark(Entity target, double seconds, RFMechanicsConfig cfg)
    {
        if (!(seconds <= 0.0))
        {
            double now = Now(target.World);
            double existingUntil = target.WatchedAttributes.GetDouble("rfmechanics:festerUntil");
            target.WatchedAttributes.SetDouble("rfmechanics:festerUntil", GoblinFesterRules.NextUntil(existingUntil, now, seconds, Longest(cfg)));
        }
    }

    internal static float HealFactor(Entity entity, RFMechanicsConfig cfg)
    {
        double num = entity.WatchedAttributes.GetDouble("rfmechanics:festerUntil");
        if (num <= 0.0)
        {
            return 1f;
        }
        if (!cfg.EnableGoblinFester || !GoblinFesterRules.IsActive(num, Now(entity.World), Longest(cfg)))
        {
            entity.WatchedAttributes.RemoveAttribute("rfmechanics:festerUntil");
            return 1f;
        }
        return GoblinFesterRules.HealFactor(cfg.GoblinFesterHealFactor);
    }

    internal static double FliesRadius(Entity target)
    {
        double val = ((target.CollisionBox == null) ? 1f : Math.Max(target.CollisionBox.XSize, target.CollisionBox.ZSize));
        return Math.Min(2.0, Math.Max(0.5, val));
    }
}
