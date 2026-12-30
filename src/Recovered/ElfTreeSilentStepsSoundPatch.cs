using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "PlaySound", new Type[]
{
    typeof(IPlayer),
    typeof(SoundAttributes),
    typeof(float),
    typeof(double)
})]
public static class ElfTreeSilentStepsSoundPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityPlayer __instance, IPlayer player)
    {
        if (!ElfTreeSilentStepsPatch.StepIsElf)
        {
            return true;
        }
        bool isSelf = __instance.Api is ICoreClientAPI coreClientAPI && player?.PlayerUID == coreClientAPI.World.Player?.PlayerUID;
        return ElfTreeSilentStepsRules.ShouldPlay(isElf: true, isSelf, ElfTreeSilentStepsPatch.StepKind, RFMechanicsModSystem.Config?.EnableElfTreeSilentSteps ?? false);
    }
}
