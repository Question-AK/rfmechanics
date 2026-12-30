using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockLiquidContainerBase), "tryEatStop")]
internal static class FrogWaterDrinkPatch
{
    internal sealed class State
    {
        internal EntityBehavior? Thirst;

        internal float Before;

        internal bool FreshWater;
    }

    [ThreadStatic]
    private static bool saltScope;

    internal static bool IsSaltScope => saltScope;

    [HarmonyPrefix]
    public static void Prefix(BlockLiquidContainerBase __instance, ItemSlot slot, EntityAgent byEntity, out State __state)
    {
        __state = new State();
        ItemStack itemStack = ((slot?.Itemstack != null) ? __instance.GetContent(slot.Itemstack) : null);
        saltScope = FrogWaterRules.IsSaltContent(itemStack?.Collectible?.Code?.Path);
        if (saltScope)
        {
            return;
        }
        IWorldAccessor world = byEntity.World;
        if (world == null || world.Side != EnumAppSide.Server || !(byEntity is EntityPlayer entityPlayer))
        {
            return;
        }
        PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
        if (behavior != null && behavior.Race == PlayerRace.Frog && HodThirst.TryBind(byEntity.Api))
        {
            EntityBehavior behavior2 = HodThirst.GetBehavior(entityPlayer);
            if (behavior2 != null)
            {
                __state.Thirst = behavior2;
                __state.Before = HodThirst.CurrentThirst(entityPlayer);
                __state.FreshWater = FrogWaterRules.IsFreshWaterContent(itemStack?.Collectible?.Code?.Path);
            }
        }
    }

    [HarmonyFinalizer]
    public static Exception? Finalizer(State __state, Exception? __exception)
    {
        saltScope = false;
        if (__exception == null && __state?.Thirst != null && __state.FreshWater)
        {
            float num = HodThirst.CurrentThirst(__state.Thirst.entity) - __state.Before;
            float num2 = FrogWaterRules.ScaleDrinkGain(num, RFMechanicsModSystem.Config?.FrogDrinkHydrationMul ?? 1.0);
            float num3 = num - num2;
            if (num3 > 0f)
            {
                HodThirst.ModifyThirst(__state.Thirst, 0f - num3);
            }
        }
        return __exception;
    }
}
