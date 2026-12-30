using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch]
[HarmonyPriority(400)]
public static class OrcBloodedFearPatch
{
    private static readonly MethodInfo? Target = AccessTools.DeclaredMethod(typeof(AiTaskFleeEntity), "ShouldExecute", Type.EmptyTypes);

    private static readonly AccessTools.FieldRef<AiTaskBaseTargetable, Entity?>? AttackedByField = ((AccessTools.DeclaredField(typeof(AiTaskBaseTargetable), "attackedByEntity") != null) ? AccessTools.FieldRefAccess<AiTaskBaseTargetable, Entity>("attackedByEntity") : null);

    private static bool loggedMissing;

    private static bool Prepare()
    {
        if (Target != null && AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "seekingRange")?.FieldType == typeof(float) && AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "nowFleeingDistance")?.FieldType == typeof(float) && AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "instafleenow")?.FieldType == typeof(bool) && AccessTools.DeclaredMethod(typeof(AiTaskBaseTargetable), "IsTargetEntity", new Type[1] { typeof(string) }) != null)
        {
            return true;
        }
        if (!loggedMissing)
        {
            loggedMissing = true;
            RFMechanicsModSystem.Api?.Logger.Warning("[rfmechanics] AiTaskFleeEntity.ShouldExecute fields not found; Orc Blooded fear and OrcFlee.Scare are off.");
        }
        return false;
    }

    private static MethodBase? TargetMethod()
    {
        return Target;
    }

    internal static Entity? AttackedBy(AiTaskBaseTargetable task)
    {
        if (AttackedByField != null)
        {
            return AttackedByField(task);
        }
        return null;
    }

    [HarmonyPrefix]
    public static void Prefix(AiTaskFleeEntity __instance, ref float ___seekingRange, bool ___instafleenow, out float __state)
    {
        __state = -1f;
        if (!___instafleenow && !OrcFlee.Rearm(__instance))
        {
            float num = OrcBloodedFearModSystem.WidenedRange(__instance, ___seekingRange);
            if (num > ___seekingRange)
            {
                __state = ___seekingRange;
                OrcBloodedFearModSystem.BeginWiden(__instance, ___seekingRange);
                ___seekingRange = num;
            }
        }
    }

    [HarmonyPostfix]
    public static void Postfix(AiTaskFleeEntity __instance, bool __result, float __state, ref float ___nowFleeingDistance)
    {
        if (((__state >= 0f) & __result) && OrcBloodedFearModSystem.IsBloodedOrc(__instance.TargetEntity))
        {
            ___nowFleeingDistance *= (float)OrcBloodedFearModSystem.FleeDistanceMul;
        }
    }

    [HarmonyFinalizer]
    public static void Finalizer(float __state, ref float ___seekingRange)
    {
        if (!(__state < 0f))
        {
            ___seekingRange = __state;
            OrcBloodedFearModSystem.EndWiden();
        }
    }
}
