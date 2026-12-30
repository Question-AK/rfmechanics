using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class OrcPvpHitMark
{
    public const string UidKey = "rf-orc-pvp-hit-uid";

    public const string AtKey = "rf-orc-pvp-hit-at";

    public static void Record(Entity victim, DamageSource source, float damage)
    {
        if (damage > 0f && source != null && source.Type != EnumDamageType.Heal && source.GetCauseEntity() is EntityPlayer entityPlayer && entityPlayer.EntityId != victim.EntityId)
        {
            victim.WatchedAttributes.SetString("rf-orc-pvp-hit-uid", entityPlayer.PlayerUID);
            victim.WatchedAttributes.SetLong("rf-orc-pvp-hit-at", OrcState.NowMs);
        }
    }

    public static bool InWindow(Entity orc, RFMechanicsConfig cfg)
    {
        return OrcHealRules.PvpWindowActive(orc.WatchedAttributes.GetLong("rf-orc-pvp-hit-at", 0L), OrcState.NowMs, cfg.OrcHealPvpWindowSeconds);
    }
}
