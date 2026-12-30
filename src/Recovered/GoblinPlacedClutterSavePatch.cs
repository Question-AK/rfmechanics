using System;
using HarmonyLib;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(BEBehaviorShapeFromAttributes), "ToTreeAttributes")]
public static class GoblinPlacedClutterSavePatch
{
    private static bool Prepare()
    {
        if (AccessTools.DeclaredMethod(typeof(BEBehaviorShapeFromAttributes), "ToTreeAttributes", new Type[1] { typeof(ITreeAttribute) }) != null)
        {
            return true;
        }
        RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] BEBehaviorShapeFromAttributes.ToTreeAttributes not found; Goblin-placed clutter marks are not saved.");
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(BEBehaviorShapeFromAttributes __instance, ITreeAttribute tree)
    {
        if (GoblinPlacedClutter.IsMarked(__instance))
        {
            tree.SetBool("rfmechanics:goblinPlaced", value: true);
        }
    }
}
