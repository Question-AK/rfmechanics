using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

[HarmonyPatch(typeof(Entity), "ReceiveDamage")]
public static class GoblinMushroomPoisonPatch
{
    [HarmonyPrefix]
    public static bool Prefix(Entity __instance, DamageSource damageSource, ref bool __result)
    {
        if (damageSource == null || !GoblinMushroomEatPatch.DropsPoison(__instance, damageSource))
        {
            return true;
        }
        __result = false;
        return false;
    }
}
