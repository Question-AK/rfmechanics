using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHunger), "OnEntityReceiveSaturation")]
internal static class FrogWaterHungerExemptPatch
{
    [HarmonyPrefix]
    [HarmonyPriority(800)]
    public static void Prefix(EntityBehaviorHunger __instance, ref float saturation, EnumFoodCategory foodCat)
    {
        PlayerRaceBehavior? behavior = __instance.entity.GetBehavior<PlayerRaceBehavior>();
        bool isFrog = behavior != null && behavior.Race == PlayerRace.Frog;
        bool enabled = RFMechanicsModSystem.Config?.EnableFrogFreshWaterNoHunger ?? false;
        if (FrogWaterRules.ExemptFromHunger(isFrog, enabled, FrogWaterDrinkPatch.IsSaltScope, saturation, foodCat == EnumFoodCategory.NoNutrition))
        {
            saturation = 0f;
        }
    }
}
