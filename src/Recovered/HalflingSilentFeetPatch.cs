using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "PlayStepSound")]
public static class HalflingSilentFeetPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityPlayer __instance)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableHalflingSilentFeet)
        {
            return true;
        }
        SyncedTreeAttribute watchedAttributes = __instance.WatchedAttributes;
        if (watchedAttributes.GetString("rfmechanics:halflingstate") != "wellfed")
        {
            return true;
        }
        if (!watchedAttributes.GetBool("rfmechanics:halflingbarefoot"))
        {
            return true;
        }
        return false;
    }
}
