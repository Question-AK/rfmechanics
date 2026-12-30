using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch]
public static class ElfCalmFleePatch
{
    private static readonly MethodInfo? Target = AccessTools.DeclaredMethod(typeof(AiTaskFleeEntity), "ContinueExecute", new Type[1] { typeof(float) });

    private static bool loggedMissing;

    private static bool Prepare()
    {
        if (Target != null && AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "seekingRange")?.FieldType == typeof(float))
        {
            return true;
        }
        if (!loggedMissing)
        {
            loggedMissing = true;
            RFMechanicsModSystem.Api?.Logger.Warning("[rfmechanics] AiTaskFleeEntity.ContinueExecute or seekingRange not found; Elf calm flee stop is off.");
        }
        return false;
    }

    private static MethodBase? TargetMethod()
    {
        return Target;
    }

    [HarmonyPostfix]
    public static void Postfix(AiTaskFleeEntity __instance, float ___seekingRange, ref bool __result)
    {
        if (__result && __instance.TargetEntity is EntityPlayer target && ElfCalmModSystem.ShouldStopFlee(__instance.entity, target, ___seekingRange))
        {
            __result = false;
        }
    }
}
