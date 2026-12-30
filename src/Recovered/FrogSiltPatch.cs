using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

[HarmonyPatch(typeof(EntityAgent), "SpawnFloatingSediment")]
public static class FrogSiltPatch
{
    private static readonly MethodInfo Spawn = AccessTools.Method(typeof(IAsyncParticleManager), "Spawn");

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        bool replaced = false;
        foreach (CodeInstruction instruction in instructions)
        {
            if (!instruction.Calls(Spawn))
            {
                yield return instruction;
                continue;
            }
            CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Ldarg_0);
            codeInstruction.labels.AddRange(instruction.labels);
            yield return codeInstruction;
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FrogSiltPatch), "SpawnUnlessWadingFrog"));
            replaced = true;
        }
        if (!replaced)
        {
            RFMechanicsModSystem.Api?.Logger.Warning("[rfmechanics] FrogSiltPatch found no silt spawn in EntityAgent.SpawnFloatingSediment; wading Frogs keep the silt cloud.");
        }
    }

    public static int SpawnUnlessWadingFrog(IAsyncParticleManager manager, IParticlePropertiesProvider silt, EntityAgent agent)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config != null && config.EnableFrogWadingNoSilt && FrogWading.IsWadingFrog(agent))
        {
            return 0;
        }
        return manager.Spawn(silt);
    }
}
