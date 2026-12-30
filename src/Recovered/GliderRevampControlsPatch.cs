using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch]
public static class GliderRevampControlsPatch
{
    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method("GliderRevamp.Patches.PatchSystemPlayerControl:ModifyState");
    }

    private static bool Prepare()
    {
        return TargetMethod() != null;
    }

    private static void Prefix(object[] __args)
    {
        if (__args.Length > 2 && __args[2] is EntityControls controls)
        {
            FrogJumpModSystem.Client?.OnControls(controls);
        }
    }
}
