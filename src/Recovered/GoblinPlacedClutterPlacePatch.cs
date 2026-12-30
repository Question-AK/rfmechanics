using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BlockShapeFromAttributes), "DoPlaceBlock", new Type[]
{
    typeof(IWorldAccessor),
    typeof(IPlayer),
    typeof(BlockSelection),
    typeof(ItemStack)
})]
public static class GoblinPlacedClutterPlacePatch
{
    private static bool Prepare()
    {
        if (AccessTools.DeclaredMethod(typeof(BlockShapeFromAttributes), "DoPlaceBlock", new Type[4]
        {
            typeof(IWorldAccessor),
            typeof(IPlayer),
            typeof(BlockSelection),
            typeof(ItemStack)
        }) != null)
        {
            return true;
        }
        RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] BlockShapeFromAttributes.DoPlaceBlock not found; Goblin-placed clutter is not marked.");
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(BlockShapeFromAttributes __instance, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, bool __result)
    {
        if (!__result || world.Side != EnumAppSide.Server || (!(__instance is BlockClutter) && !(__instance is BlockClutterBookshelf)) || 1 == 0)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableGoblinPlacedClutterNest)
        {
            return;
        }
        EntityPlayer entityPlayer = byPlayer?.Entity;
        if (entityPlayer != null && GoblinScoutingPatch.IsGoblin(entityPlayer, config))
        {
            BEBehaviorShapeFromAttributes bEBehavior = __instance.GetBEBehavior<BEBehaviorShapeFromAttributes>(blockSel.Position);
            if (bEBehavior != null)
            {
                GoblinPlacedClutter.Set(bEBehavior, value: true);
            }
        }
    }
}
