using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "PlaySound", new Type[]
{
    typeof(IPlayer),
    typeof(SoundAttributes),
    typeof(float),
    typeof(double)
})]
public static class DwarfHeavyFeetSoundPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityPlayer __instance, IPlayer player, ref SoundAttributes sound, ref float volume)
    {
        if (!DwarfHeavyFeetPatch.InStepScope)
        {
            return true;
        }
        if (__instance.Api is ICoreClientAPI coreClientAPI && player?.PlayerUID != coreClientAPI.World.Player?.PlayerUID)
        {
            return false;
        }
        float pitchScale = DwarfHeavyFeetPatch.PitchScale;
        NatFloat natFloat = sound.Pitch.Clone();
        natFloat.avg *= pitchScale;
        natFloat.var *= pitchScale;
        natFloat.offset *= pitchScale;
        sound.Pitch = natFloat;
        volume *= DwarfHeavyFeetPatch.VolumeScale;
        return true;
    }
}
