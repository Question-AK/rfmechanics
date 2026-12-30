using System.Reflection;
using HarmonyLib;

namespace rfmechanics;

[HarmonyPatch]
public static class ChargedJumpStartGuardPatch
{
    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method("ChargedJumpMod.ChargedJump:OnKeyDown");
    }

    private static bool Prepare()
    {
        return TargetMethod() != null;
    }

    private static bool Prefix()
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return false;
        }
        return !config.EnableFrogChargedJumps;
    }
}
