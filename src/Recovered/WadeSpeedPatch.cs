using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "GetWalkSpeedMultiplier")]
public static class WadeSpeedPatch
{
    [HarmonyPostfix]
    public static void Postfix(EntityPlayer __instance, ref double __result)
    {
        if (!__instance.FeetInLiquid || __instance.Swimming)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return;
        }
        double num = __result;
        PlayerRace? playerRace = __instance.GetBehavior<PlayerRaceBehavior>()?.Race;
        if (!playerRace.HasValue)
        {
            goto IL_007f;
        }
        PlayerRace valueOrDefault = playerRace.GetValueOrDefault();
        double num2;
        if (valueOrDefault != PlayerRace.HalfGiant)
        {
            if (valueOrDefault != PlayerRace.Frog || !config.EnableFrogWading)
            {
                goto IL_007f;
            }
            num2 = config.FrogWadingSpeedFactor;
        }
        else
        {
            if (!config.EnableHalfGiantWater)
            {
                goto IL_007f;
            }
            num2 = config.HalfGiantWadingSpeedFactor;
        }
        goto IL_0089;
        IL_0089:
        __result = num * num2;
        return;
        IL_007f:
        num2 = 1.0;
        goto IL_0089;
    }
}
