using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch]
public static class HeadroomGuardStandPatch
{
    private static bool loggedFailure;

    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method(typeof(EntityPlayer), "canStandUp");
    }

    private static bool Prepare()
    {
        if (TargetMethod() is MethodInfo methodInfo)
        {
            return methodInfo.ReturnType == typeof(bool);
        }
        return false;
    }

    [HarmonyPriority(0)]
    private static void Postfix(EntityPlayer __instance, ref bool __result)
    {
        if (!__result)
        {
            return;
        }
        try
        {
            if (HeadroomGuard.Applies(__instance))
            {
                __result = HeadroomGuardRules.CanStandUp(__result, applies: true, HeadroomGuard.StandingHeight(__instance), HeadroomGuard.Clearance(__instance));
            }
        }
        catch (Exception ex)
        {
            if (!loggedFailure)
            {
                loggedFailure = true;
                __instance.Api?.Logger.Warning("[rfmechanics] Headroom stand guard failed, vanilla result kept: {0}", ex);
            }
        }
    }
}
