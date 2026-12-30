using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "PlayStepSound")]
public static class ElfTreeSilentStepsPatch
{
    [ThreadStatic]
    private static bool stepIsElf;

    [ThreadStatic]
    private static ElfStepBlockKind stepKind;

    internal static bool StepIsElf => stepIsElf;

    internal static ElfStepBlockKind StepKind => stepKind;

    [HarmonyPrefix]
    public static void Prefix(EntityPlayer __instance)
    {
        PlayerRaceBehavior? behavior = __instance.GetBehavior<PlayerRaceBehavior>();
        stepIsElf = behavior != null && behavior.Race == PlayerRace.Elf;
        int num;
        if (stepIsElf)
        {
            RFMechanicsConfig? config = RFMechanicsModSystem.Config;
            if (config != null && config.EnableElfTreeSilentSteps)
            {
                num = (int)ElfTreeSilentStepsRules.KindOf(StandingOnPath(__instance));
                goto IL_0042;
            }
        }
        num = 0;
        goto IL_0042;
        IL_0042:
        stepKind = (ElfStepBlockKind)num;
    }

    [HarmonyFinalizer]
    public static void Finalizer()
    {
        stepIsElf = false;
        stepKind = ElfStepBlockKind.Other;
    }

    private static string StandingOnPath(EntityPlayer player)
    {
        EntityPos pos = player.Pos;
        BlockPos blockPos = new BlockPos((int)pos.X, (int)pos.Y, (int)pos.Z, pos.Dimension);
        BlockSelection blockSel = new BlockSelection
        {
            Position = blockPos,
            Face = BlockFacing.UP
        };
        IBlockAccessor blockAccessor = player.World.BlockAccessor;
        Block nearestBlockSoundSource = player.GetNearestBlockSoundSource(blockPos, -0.03, 4, usecollisionboxes: true);
        if (nearestBlockSoundSource?.GetSounds(blockAccessor, blockSel)?.Walk == null)
        {
            nearestBlockSoundSource = player.GetNearestBlockSoundSource(blockPos, -0.7, 4, usecollisionboxes: true);
        }
        return nearestBlockSoundSource?.Code?.Path ?? string.Empty;
    }
}
