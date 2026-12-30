using System.Reflection;
using HarmonyLib;

namespace rfmechanics;

[HarmonyPatch]
public static class ChargedJumpSprintGuardPatch
{
    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method("ChargedJumpMod.SuppressRunJump_Client:Postfix");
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
