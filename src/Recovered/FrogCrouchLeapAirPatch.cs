using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

[HarmonyPatch(typeof(PModulePlayerInAir), "ApplyFreeFall")]
public static class FrogCrouchLeapAirPatch
{
    public static bool Prefix(PModulePlayerInAir __instance, float dt, Entity entity, EntityPos pos, EntityControls controls)
    {
        if (controls.Jump || controls.IsClimbing || entity != FrogJumpModSystem.CrouchLeaper)
        {
            return true;
        }
        float num = __instance.AirMovingStrength * Math.Min(1f, ((EntityPlayer)entity).walkSpeed) * dt * 60f;
        Vec3d walkVector = controls.WalkVector;
        pos.Motion.Add(walkVector.X * (double)num, walkVector.Y * (double)num, walkVector.Z * (double)num);
        return false;
    }
}
