using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockWateringCan), "OnHeldInteractStep")]
public static class OrcRendBloodWateringCanPatch
{
    private static bool loggedException;

    [HarmonyPostfix]
    public static void Postfix(bool __result, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel)
    {
        if (!__result || blockSel == null || byEntity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        try
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableRendBloodDecals)
            {
                ItemStack? itemstack = slot.Itemstack;
                if ((itemstack == null || itemstack.TempAttributes.GetInt("refilled") <= 0) && OrcRendBloodDecals.RemoveOwnDecorAt(byEntity.World, blockSel.Position))
                {
                    OrcRendBloodDecals.PruneTrackerIndexAt(byEntity.World, blockSel.Position);
                }
            }
        }
        catch (Exception ex)
        {
            if (!loggedException)
            {
                loggedException = true;
                RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] Exception in OrcRendBloodWateringCanPatch: {0}", ex);
            }
        }
    }
}
