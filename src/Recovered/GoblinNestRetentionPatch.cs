using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(AiTaskSeekEntity), "ContinueExecute")]
public static class GoblinNestRetentionPatch
{
    private static bool Prepare()
    {
        if (AccessTools.DeclaredMethod(typeof(AiTaskSeekEntity), "ContinueExecute", new Type[1] { typeof(float) }) != null)
        {
            return true;
        }
        RFMechanicsModSystem.Api?.Logger?.Warning("[rfmechanics] AiTaskSeekEntity.ContinueExecute not found; Goblin nest chase drop is off.");
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(AiTaskSeekEntity __instance, ref bool __result)
    {
        if (!__result || !(__instance.TargetEntity is EntityPlayer entityPlayer))
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableGoblinNestDropsChase && GoblinNest.IsNesting(entityPlayer.EntityId) && GoblinScoutingPatch.IsGoblin(entityPlayer, config))
        {
            Entity entity = __instance.entity;
            bool revealed = GoblinReveal.IsHitRevealed(entity.EntityId, entityPlayer.PlayerUID, entity.World.ElapsedMilliseconds);
            if (GoblinNestRules.Blinds(config.EnableGoblinNest, GoblinNest.IsNesting(entityPlayer.EntityId), entity.Code?.Path, config.GoblinNestBlindCodes, revealed))
            {
                __result = false;
            }
        }
    }
}
