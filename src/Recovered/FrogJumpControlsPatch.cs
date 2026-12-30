using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace rfmechanics;

[HarmonyPatch]
public static class FrogJumpControlsPatch
{
    private static MethodBase? TargetMethod()
    {
        return AccessTools.Method(typeof(SystemPlayerControl), "SendServerPackets");
    }

    private static bool Prepare()
    {
        return TargetMethod() != null;
    }

    private static void Prefix(object[] __args)
    {
        if (__args.Length > 1 && __args[1] is EntityControls controls)
        {
            FrogJumpModSystem.Client?.OnControls(controls);
        }
    }
}
