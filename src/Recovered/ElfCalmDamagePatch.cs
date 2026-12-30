using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "OnEntityReceiveDamage")]
public static class ElfCalmDamagePatch
{
    [HarmonyPostfix]
    public static void Postfix(EntityBehaviorHealth __instance, DamageSource damageSource, float damage)
    {
        if (!(damage <= 0f) && __instance.entity.World.Side == EnumAppSide.Server)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableElfCalm && damageSource.GetCauseEntity() is EntityPlayer attacker)
            {
                ElfCalmModSystem.OnDamage(attacker, __instance.entity);
            }
        }
    }
}
