using HarmonyLib;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

[HarmonyPatch(typeof(PModuleOnGround), "Applicable")]
public static class FrogCrouchLeapCoyotePatch
{
    public static void Postfix(Entity entity, ref bool __result)
    {
        if (entity == FrogJumpModSystem.CrouchLeaper)
        {
            if (!entity.OnGround)
            {
                FrogJumpModSystem.CrouchLeaperAirborne = true;
                __result = false;
            }
            else if (FrogJumpModSystem.CrouchLeaperAirborne)
            {
                FrogJumpModSystem.CrouchLeaper = null;
            }
            else
            {
                __result = false;
            }
        }
    }
}
