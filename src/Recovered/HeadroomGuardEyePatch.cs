using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch]
public static class HeadroomGuardEyePatch
{
    private static bool loggedFailure;

    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method(typeof(EntityPlayer), "updateEyeHeight");
    }

    private static bool Prepare()
    {
        return TargetMethod() != null;
    }

    [HarmonyPriority(0)]
    private static void Postfix(EntityPlayer __instance)
    {
        try
        {
            if (__instance.MountedOn != null)
            {
                return;
            }
            IPlayer player = __instance.Player;
            if ((player == null || player.WorldData?.CurrentGameMode != EnumGameMode.Spectator) && !(__instance.LocalEyePos == null) && HeadroomGuard.Applies(__instance))
            {
                RFMechanicsConfig config = RFMechanicsModSystem.Config;
                double num = HeadroomGuard.Clearance(__instance);
                if (num != double.MaxValue)
                {
                    __instance.LocalEyePos.Y = HeadroomGuardRules.ClampEye(__instance.LocalEyePos.Y, applies: true, num + (double)__instance.CollisionBox.Y1, config.HeadroomGuardEyeMargin);
                }
            }
        }
        catch (Exception ex)
        {
            if (!loggedFailure)
            {
                loggedFailure = true;
                __instance.Api?.Logger.Warning("[rfmechanics] Headroom eye guard failed, eye left unclamped: {0}", ex);
            }
        }
    }
}
