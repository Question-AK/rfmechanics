using System;
using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityPlayer), "PlayStepSound")]
public static class DwarfHeavyFeetPatch
{
    [ThreadStatic]
    private static bool stepScope;

    [ThreadStatic]
    private static float pitchScale;

    [ThreadStatic]
    private static float volumeScale;

    internal static bool InStepScope => stepScope;

    internal static float PitchScale => pitchScale;

    internal static float VolumeScale => volumeScale;

    [HarmonyPrefix]
    [HarmonyPriority(200)]
    public static void Prefix(EntityPlayer __instance, bool __runOriginal)
    {
        stepScope = false;
        pitchScale = 1f;
        volumeScale = 1f;
        if (__runOriginal)
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            PlayerRace? playerRace = __instance.GetBehavior<PlayerRaceBehavior>()?.Race;
            if (playerRace == PlayerRace.Dwarf && config != null && config.EnableDwarfHeavyFeet)
            {
                stepScope = true;
                pitchScale = (float)config.DwarfStepPitch;
            }
            else if (playerRace == PlayerRace.Orc)
            {
                stepScope = OrcStepPatch.TryScale(__instance, config, out pitchScale, out volumeScale);
            }
        }
    }

    [HarmonyFinalizer]
    public static void Finalizer()
    {
        stepScope = false;
    }
}
