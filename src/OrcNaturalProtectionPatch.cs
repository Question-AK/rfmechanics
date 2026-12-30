using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;
using System.Runtime.CompilerServices;

namespace rfmechanics;

// Run after the health delegates (including vanilla armor/shields) but BEFORE health
// subtraction. No duplicate natural layer and no shared entity/type properties changed.
[HarmonyPatch(typeof(EntityBehaviorHealth), "OnEntityReceiveDamage")]
public static class OrcNaturalProtectionPatch
{
    private static readonly ConditionalWeakTable<EntityBehaviorHealth, OnDamagedDelegate> Delegates = new ConditionalWeakTable<EntityBehaviorHealth, OnDamagedDelegate>();

    [HarmonyPrefix]
    [HarmonyBefore(new string[] { "downed.server" })]
    public static void Prefix(EntityBehaviorHealth __instance)
    {
        if (__instance.entity is EntityPlayer entityPlayer && entityPlayer.World.Side == EnumAppSide.Server)
        {
            OnDamagedDelegate value = Delegates.GetValue(__instance, Create);
            __instance.onDamaged -= value;
            __instance.onDamaged += value;
        }
    }

    private static OnDamagedDelegate Create(EntityBehaviorHealth health)
    {
        return (float damage, DamageSource damageSource) =>
        {
            if (!(health.entity is EntityPlayer { Alive: not false } entityPlayer) || !float.IsFinite(damage) || damage <= 0f || damageSource == null)
            {
                return damage;
            }
            entityPlayer.Api.ModLoader.GetModSystem<OrcSkinModSystem>()?.Protect(entityPlayer, damageSource, ref damage);
            return damage;
        };
    }

}
