using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityAgent), "OnInteract")]
public static class OrcFistAttackPatch
{
    [ThreadStatic]
    private static Entity? target;

    [ThreadStatic]
    private static EntityPlayer? attacker;

    [ThreadStatic]
    private static int band;

    internal static int Band => band;

    [HarmonyPrefix]
    public static void Prefix(EntityAgent __instance, EntityAgent byEntity, ItemSlot slot, EnumInteractMode mode)
    {
        target = null;
        attacker = null;
        if (mode == EnumInteractMode.Attack && __instance.World.Side == EnumAppSide.Server && slot?.Itemstack == null && byEntity is EntityPlayer entityPlayer)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableOrcFists && OrcFists.IsOrc(entityPlayer, config))
            {
                band = OrcFists.Band(entityPlayer, config);
                target = __instance;
                attacker = entityPlayer;
            }
        }
    }

    [HarmonyFinalizer]
    public static void Finalizer()
    {
        target = null;
        attacker = null;
    }

    internal static bool IsOrcFist(Entity victim, DamageSource source)
    {
        if (attacker != null && victim == target && source.SourceEntity == attacker && source.CauseEntity == null)
        {
            return source.Type == EnumDamageType.BluntAttack;
        }
        return false;
    }
}
