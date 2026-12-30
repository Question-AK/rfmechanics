using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;
using System.Runtime.CompilerServices;

namespace rfmechanics;

// Runs after vanilla armor and shield delegates but before health subtraction, so Stonebrace composes once with their result.
[HarmonyPatch(typeof(EntityBehaviorHealth), "OnEntityReceiveDamage")]
public static class DwarfStonebracePatch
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
            if (!(health.entity is EntityPlayer { Alive: not false } entityPlayer) || damageSource == null)
            {
                return damage;
            }
            entityPlayer.Api.ModLoader.GetModSystem<DwarfStonebraceModSystem>()?.Protect(entityPlayer, damageSource, ref damage);
            return damage;
        };
    }

}
