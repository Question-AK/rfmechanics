using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(AiTaskBaseTargetable), "CanSensePlayer")]
public static class FrogCalmFishPatch
{
    [HarmonyPostfix]
    public static void Postfix(AiTaskBaseTargetable __instance, EntityPlayer eplr, ref bool __result)
    {
        if (__result && __instance is AiTaskFleeEntity && __instance.entity.Properties.Habitat == EnumHabitat.Underwater)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableFrogWadingCalmsFish && FrogWading.IsWadingFrog(eplr))
            {
                __result = false;
            }
        }
    }
}
