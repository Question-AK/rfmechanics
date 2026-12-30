using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

[HarmonyPatch(typeof(CollectibleObject), "tryEatStop")]
public static class GoblinMushroomEatPatch
{
    [ThreadStatic]
    private static EntityAgent? eater;

    [ThreadStatic]
    private static bool wasIdle;

    [ThreadStatic]
    private static bool poisonDropped;

    [HarmonyPrefix]
    public static void Prefix(CollectibleObject __instance, float secondsUsed, ItemSlot slot, EntityAgent byEntity)
    {
        eater = null;
        poisonDropped = false;
        try
        {
            if (byEntity?.World == null || byEntity.World.Side != EnumAppSide.Server || secondsUsed < 0.95f)
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableGoblinMushrooms)
            {
                ItemStack itemStack = slot?.Itemstack;
                AssetLocation assetLocation = itemStack?.Collectible?.Code;
                if (!(assetLocation == null) && itemStack.Collectible == __instance && GoblinMushroomRules.IsVanillaMushroom(assetLocation.Domain, assetLocation.Path) && byEntity is EntityPlayer entityPlayer && GoblinMushroom.IsGoblin(entityPlayer, config))
                {
                    eater = entityPlayer;
                    wasIdle = GoblinMushroomRules.CanStartBurst(GoblinMushroom.GetPhase(entityPlayer));
                }
            }
        }
        catch (Exception)
        {
            eater = null;
        }
    }

    [HarmonyFinalizer]
    public static Exception? Finalizer(Exception? __exception)
    {
        EntityAgent entityAgent = eater;
        bool num = poisonDropped && wasIdle;
        eater = null;
        poisonDropped = false;
        wasIdle = false;
        if (num && entityAgent is EntityPlayer player)
        {
            try
            {
                RFMechanicsConfig config = RFMechanicsModSystem.Config;
                if (config != null)
                {
                    GoblinMushroom.Enter(player, 1, config);
                }
            }
            catch (Exception)
            {
            }
        }
        return __exception;
    }

    internal static bool DropsPoison(Entity entity, DamageSource damageSource)
    {
        if (eater == null || entity != eater)
        {
            return false;
        }
        if (damageSource.Source != EnumDamageSource.Internal || damageSource.Type != EnumDamageType.Poison)
        {
            return false;
        }
        poisonDropped = true;
        return true;
    }
}
