using HarmonyLib;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHarvestable), "OnInteract")]
public static class OrcSharedCarcassLootGuardPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityBehaviorHarvestable __instance)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableOrcSharedCarcassLootGuard)
        {
            return !OrcSharedCarcass.IsHeld(__instance.entity);
        }
        return true;
    }
}
