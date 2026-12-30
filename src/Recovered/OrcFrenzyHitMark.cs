using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "OnEntityReceiveDamage")]
public static class OrcFrenzyHitMark
{
    public const string BleedUntilKey = "rf-orc-bleed-until";

    [HarmonyPrefix]
    [HarmonyPriority(0)]
    [HarmonyAfter(new string[] { "downed.server" })]
    public static void Prefix(EntityBehaviorHealth __instance, out bool __state)
    {
        __state = __instance.entity.World.Side == EnumAppSide.Server && __instance.entity.Alive;
    }

    [HarmonyPostfix]
    [HarmonyPriority(0)]
    [HarmonyAfter(new string[] { "downed.server" })]
    public static void Postfix(EntityBehaviorHealth __instance, DamageSource damageSource, float damage, bool __state)
    {
        if (!__state || !float.IsFinite(damage) || damage <= 0f || damageSource == null || damageSource.Type == EnumDamageType.Heal)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableOrcBloodFrenzy)
        {
            Entity entity = __instance.entity;
            if (entity is EntityAgent && damageSource.GetCauseEntity() is EntityPlayer entityPlayer && entityPlayer != entity && RaceTraits.HasTrait(entityPlayer.World.PlayerByUid(entityPlayer.PlayerUID), config.OrcTraitCode))
            {
                long nowMs = OrcState.NowMs;
                entity.WatchedAttributes.SetLong("rf-orc-bleed-until", nowMs + OrcFrenzyRules.DurationMs(config.OrcOwnBleedSeconds, 13.0, 600.0));
                FrenzyBehavior.Trigger(entityPlayer, config, nowMs);
            }
        }
    }
}
