using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "ApplyRegenAndHunger")]
public static class GoblinFesterRegenPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorHealth __instance, out float __state)
    {
        __state = __instance.Health;
    }

    [HarmonyPostfix]
    [HarmonyPriority(200)]
    public static void Postfix(EntityBehaviorHealth __instance, float __state)
    {
        if (__instance.entity.World.Side != EnumAppSide.Server)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            float num = GoblinFester.HealFactor(__instance.entity, config);
            if (!(num >= 1f))
            {
                __instance.Health = GoblinFesterRules.ScaleHealedHealth(__state, __instance.Health, num);
            }
        }
    }
}
