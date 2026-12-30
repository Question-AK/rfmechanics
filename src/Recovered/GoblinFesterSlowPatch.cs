using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.Essentials;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch]
public static class GoblinFesterSlowPatch
{
    private static readonly MethodInfo? Target = AccessTools.DeclaredMethod(typeof(AiTaskFleeEntity), "ContinueExecute", new Type[1] { typeof(float) });

    private static AccessTools.FieldRef<PathTraverserBase, float>? traverserSpeed;

    private static readonly ConditionalWeakTable<AiTaskFleeEntity, object> slowed = new ConditionalWeakTable<AiTaskFleeEntity, object>();

    private static readonly object Present = new object();

    private static bool loggedMissing;

    private static bool Prepare()
    {
        if (Target != null && AccessTools.DeclaredField(typeof(AiTaskFleeEntity), "moveSpeed")?.FieldType == typeof(float) && AccessTools.Field(typeof(AiTaskFleeEntity), "pathTraverser")?.FieldType == typeof(WaypointsTraverser) && AccessTools.DeclaredField(typeof(PathTraverserBase), "movingSpeed")?.FieldType == typeof(float))
        {
            if (traverserSpeed == null)
            {
                traverserSpeed = AccessTools.FieldRefAccess<PathTraverserBase, float>("movingSpeed");
            }
            return true;
        }
        if (!loggedMissing)
        {
            loggedMissing = true;
            RFMechanicsModSystem.Api?.Logger.Warning("[rfmechanics] AiTaskFleeEntity.ContinueExecute, moveSpeed or PathTraverserBase.movingSpeed not found; Goblin Fester slow is off.");
        }
        return false;
    }

    private static MethodBase? TargetMethod()
    {
        return Target;
    }

    [HarmonyPostfix]
    [HarmonyPriority(200)]
    public static void Postfix(AiTaskFleeEntity __instance, bool __result, float ___moveSpeed, WaypointsTraverser ___pathTraverser)
    {
        if (!__result)
        {
            return;
        }
        Entity entity = __instance.entity;
        double num = entity.WatchedAttributes.GetDouble("rfmechanics:festerUntil");
        if (!(num <= 0.0) || slowed.TryGetValue(__instance, out object _))
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            double num2 = ((config == null || !config.EnableGoblinFester || !config.EnableGoblinFesterSlow) ? 1.0 : GoblinFesterSlowRules.Factor(GoblinFester.Now(entity.World), num, GoblinFester.Longest(config), entity is EntityPlayer, fleeActive: true, config.GoblinFesterSlowFactor));
            traverserSpeed(___pathTraverser) = (float)((double)___moveSpeed * num2);
            if (num2 < 1.0)
            {
                slowed.AddOrUpdate(__instance, Present);
            }
            else
            {
                slowed.Remove(__instance);
            }
        }
    }
}
