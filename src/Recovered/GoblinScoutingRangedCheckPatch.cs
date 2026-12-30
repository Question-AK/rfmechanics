using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(AiTaskBaseTargetableR), "CheckDetectionRange")]
public static class GoblinScoutingRangedCheckPatch
{
    [ThreadStatic]
    internal static double CurrentRange;

    [ThreadStatic]
    internal static bool PendingApplies;

    [ThreadStatic]
    internal static bool PendingInsideStance;

    [ThreadStatic]
    internal static string? PendingGoblinUid;

    [ThreadStatic]
    internal static long PendingCreatureEntityId;

    [HarmonyPrefix]
    public static void Prefix(double range)
    {
        CurrentRange = range;
    }

    [HarmonyPostfix]
    public static void Postfix(Entity target, bool __result)
    {
        if (__result && PendingApplies && PendingInsideStance && target.World.Side == EnumAppSide.Server)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config != null && PendingGoblinUid != null)
            {
                long elapsedMilliseconds = target.World.ElapsedMilliseconds;
                long revealUntilMs = elapsedMilliseconds + (long)(config.GoblinSightRevealSeconds * 1000.0);
                GoblinReveal.RecordSight(PendingCreatureEntityId, PendingGoblinUid, revealUntilMs, elapsedMilliseconds);
            }
        }
    }

    [HarmonyFinalizer]
    public static void Finalizer()
    {
        CurrentRange = 0.0;
        PendingApplies = false;
        PendingInsideStance = false;
        PendingGoblinUid = null;
        PendingCreatureEntityId = 0L;
    }
}
