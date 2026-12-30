using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityBehaviorHunger), "OnGameTick")]
public static class HalfGiantSprintHungerPatch
{
    private static bool loggedException = false;

    private static readonly FieldInfo SprintCounterField = AccessTools.Field(typeof(EntityBehaviorHunger), "sprintCounter");

    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorHunger __instance, float deltaTime)
    {
        try
        {
            if (__instance.entity.World.Side != EnumAppSide.Server || !(__instance.entity is EntityPlayer entityPlayer))
            {
                return;
            }
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (config == null || !config.EnableHalfGiantSprintHunger)
            {
                return;
            }
            IPlayer player = __instance.entity.World.PlayerByUid(entityPlayer.PlayerUID);
            if (player == null)
            {
                return;
            }
            EnumGameMode currentGameMode = player.WorldData.CurrentGameMode;
            if (currentGameMode == EnumGameMode.Creative || currentGameMode == EnumGameMode.Spectator)
            {
                return;
            }
            PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.HalfGiant && entityPlayer.Controls.TriesToMove && entityPlayer.Controls.Sprint)
            {
                double halfGiantSprintHungerMultiplier = config.HalfGiantSprintHungerMultiplier;
                if (!(halfGiantSprintHungerMultiplier <= 1.0))
                {
                    float num = (float)(SprintCounterField.GetValue(__instance) ?? ((object)0f));
                    SprintCounterField.SetValue(__instance, num + deltaTime * (float)(halfGiantSprintHungerMultiplier - 1.0));
                }
            }
        }
        catch (Exception ex)
        {
            if (!loggedException)
            {
                loggedException = true;
                RFMechanicsModSystem.Api?.Logger?.Error("[rfmechanics] Exception in HalfGiantSprintHungerPatch: {0}", ex);
            }
        }
    }
}
