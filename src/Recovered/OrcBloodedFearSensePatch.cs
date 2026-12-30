using HarmonyLib;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(AiTaskBaseTargetable), "CanSense")]
public static class OrcBloodedFearSensePatch
{
    [HarmonyPrefix]
    [HarmonyPriority(800)]
    public static void Prefix(AiTaskBaseTargetable __instance, Entity e, ref double range)
    {
        if (OrcBloodedFearModSystem.VanillaRangeFor(__instance, e, out var range2))
        {
            range = range2;
        }
    }

    [HarmonyPostfix]
    [HarmonyPriority(800)]
    public static void Postfix(AiTaskBaseTargetable __instance, Entity e, ref bool __result)
    {
        if (__result && !OrcBloodedFearModSystem.SenseResult(__instance, e))
        {
            __result = false;
        }
    }
}
