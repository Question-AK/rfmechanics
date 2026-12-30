using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "ApplyHealing")]
public static class GoblinFesterHealPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorHealth __instance, DamageSource damageSource, ref float damage)
    {
        if (damageSource.Source != EnumDamageSource.Revive)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null)
            {
                damage = GoblinFesterRules.ScaleHealAmount(damage, GoblinFester.HealFactor(__instance.entity, config));
            }
        }
    }
}
