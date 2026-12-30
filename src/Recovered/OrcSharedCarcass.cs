using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class OrcSharedCarcass
{
    internal const string FedKey = "rf-orc-carcass-fed";

    internal const string FirstRendAtKey = "rf-orc-carcass-first-at";

    internal const string HoldUntilKey = "rf-orc-carcass-hold-until";

    internal static bool Enabled(RFMechanicsConfig? cfg)
    {
        if (cfg != null && cfg.EnableOrcSharedCarcass)
        {
            return cfg.EnableOrcRendBySize;
        }
        return false;
    }

    internal static long HoldUntil(Entity carcass)
    {
        return carcass.WatchedAttributes.GetLong("rf-orc-carcass-hold-until", 0L);
    }

    internal static bool IsHeld(Entity carcass)
    {
        return OrcCarcassRules.HoldActive(OrcState.NowMs, HoldUntil(carcass));
    }

    internal static bool IsStamped(Entity carcass)
    {
        return HoldUntil(carcass) > 0;
    }

    internal static bool HasFed(Entity carcass, string uid)
    {
        return OrcCarcassRules.HasFed(carcass.WatchedAttributes.GetString("rf-orc-carcass-fed"), uid);
    }

    internal static void Feed(Entity carcass, string uid, double holdSeconds)
    {
        carcass.WatchedAttributes.SetString("rf-orc-carcass-fed", OrcCarcassRules.AddFed(carcass.WatchedAttributes.GetString("rf-orc-carcass-fed"), uid));
        if (carcass.WatchedAttributes.GetLong("rf-orc-carcass-first-at", 0L) <= 0)
        {
            long nowMs = OrcState.NowMs;
            carcass.WatchedAttributes.SetLong("rf-orc-carcass-first-at", nowMs);
            carcass.WatchedAttributes.SetLong("rf-orc-carcass-hold-until", OrcCarcassRules.HoldUntil(nowMs, holdSeconds));
        }
    }

    internal static bool IsKillScent(Entity carcass, EntityPlayer self, RFMechanicsConfig cfg)
    {
        if (carcass.Alive || !Enabled(cfg))
        {
            return false;
        }
        double distance = Math.Sqrt(carcass.Pos.SquareDistanceTo(self.Pos));
        return OrcCarcassRules.KillScentValid(enabled: true, HasFed(carcass, self.PlayerUID), distance, cfg.OrcKillScentRange, OrcState.NowMs, HoldUntil(carcass));
    }
}
