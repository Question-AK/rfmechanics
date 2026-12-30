using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(AiTaskBaseTargetable), "CanSense")]
public static class ElfCalmSensePatch
{
    [HarmonyPrefix]
    public static void Prefix(AiTaskBaseTargetable __instance, Entity e, double range, out bool __state)
    {
        __state = e is EntityPlayer player && ElfCalmModSystem.AdjustSense(__instance.entity, player, range);
    }

    [HarmonyFinalizer]
    public static void Finalizer(Entity e, bool __state)
    {
        if (__state)
        {
            ElfCalmModSystem.ClearSense((EntityPlayer)e);
        }
    }
}
