using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHealth), "ApplyRegenAndHunger")]
public static class OrcRegenPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorHealth __instance, out float __state)
    {
        __state = __instance.Health;
    }

    [HarmonyPostfix]
    [HarmonyPriority(300)]
    public static void Postfix(EntityBehaviorHealth __instance, float __state)
    {
        if (__instance.Health <= __state || __instance.MaxHealth <= 0f || !(__instance.entity is EntityPlayer entityPlayer) || entityPlayer.World.Side != EnumAppSide.Server)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableOrcLowHealthHeal && RaceTraits.HasTrait(entityPlayer.Player, config.OrcTraitCode))
        {
            bool blooded = (entityPlayer.WatchedAttributes.GetInt("rf-orc-state") & 4) != 0;
            float num = (float)OrcHealRules.HighHealthRegenMul(__state / __instance.MaxHealth, config.OrcHealStopFrac, blooded, config.OrcHighHealthRegenMul);
            if (!(num >= 1f))
            {
                __instance.Health = GoblinFesterRules.ScaleHealedHealth(__state, __instance.Health, num);
            }
        }
    }
}
