using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BEBehaviorShapeFromAttributes), "FromTreeAttributes")]
public static class GoblinPlacedClutterLoadPatch
{
    private static bool Prepare()
    {
        if (AccessTools.DeclaredMethod(typeof(BEBehaviorShapeFromAttributes), "FromTreeAttributes", new Type[2]
        {
            typeof(ITreeAttribute),
            typeof(IWorldAccessor)
        }) != null)
        {
            return true;
        }
        RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] BEBehaviorShapeFromAttributes.FromTreeAttributes not found; Goblin-placed clutter marks are not loaded.");
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(BEBehaviorShapeFromAttributes __instance, ITreeAttribute tree)
    {
        GoblinPlacedClutter.Set(__instance, tree.GetBool("rfmechanics:goblinPlaced"));
    }
}
