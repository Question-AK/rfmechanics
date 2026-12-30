using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace rfmechanics;

[HarmonyPatch(typeof(PModulePlayerInLiquid), "HandleSwimming")]
public static class SwimUpPatch
{
    [ThreadStatic]
    private static BlockPos? tmpPos;

    [HarmonyPostfix]
    public static void Postfix(PModulePlayerInLiquid __instance, bool __runOriginal, float dt, Entity entity, EntityPos pos, EntityControls controls)
    {
        if (!__runOriginal || !(entity is EntityPlayer player))
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null)
        {
            return;
        }
        double? num = SwimLine.For(player, config);
        if (!num.HasValue)
        {
            return;
        }
        double valueOrDefault = num.GetValueOrDefault();
        if ((object)tmpPos == null)
        {
            tmpPos = new BlockPos(0);
        }
        tmpPos.SetDimension(pos.Dimension);
        tmpPos.Set((int)pos.X, (int)pos.Y, (int)pos.Z);
        IBlockAccessor blockAccessor = entity.World.BlockAccessor;
        float num2 = (float)(int)pos.Y + (float)blockAccessor.GetBlock(tmpPos, 2).LiquidLevel / 8f - (float)pos.Y;
        float num3 = num2;
        for (int i = 1; i <= 2; i++)
        {
            if (blockAccessor.GetBlockAbove(tmpPos, i, 2).IsLiquid())
            {
                num3 += 1.125f;
            }
        }
        float num4 = (float)valueOrDefault;
        float num5 = num2;
        int j = 1;
        for (int num6 = (int)num4 + 2; j <= num6; j++)
        {
            if (blockAccessor.GetBlockAbove(tmpPos, j, 2).IsLiquid())
            {
                num5 += 1.125f;
            }
        }
        double num7 = Rise(num3 - (float)entity.SwimmingOffsetY, dt, controls, __instance.Push);
        double num8 = Rise(num5 - num4, dt, controls, __instance.Push);
        if (!HalfGiantWater.Applies(player, config))
        {
            pos.Motion.Y += num8 - num7;
            return;
        }
        if (num8 > 0.0)
        {
            num8 *= config.HalfGiantSwimUpFactor;
        }
        double num9 = GlobalConstants.GravityPerSecond * 0.33f * dt;
        pos.Motion.Y += num8 - num7 - num9 * config.HalfGiantSwimSink;
        if (controls.Jump && !controls.TriesToMove && entity.ApplyGravity && !controls.IsClimbing && !controls.IsFlying)
        {
            pos.Motion.Y += ((double)GlobalConstants.GravityPerSecond + Math.Max(0.0, -0.014999999664723873 * pos.Motion.Y)) * 0.33000001311302185 * (double)dt;
        }
    }

    private static double Rise(float depthAboveLine, float dt, EntityControls controls, float push)
    {
        float num = Math.Min(1f, GameMath.Clamp(depthAboveLine, 0f, 1f) + 0.075f);
        if (controls.Jump)
        {
            if (!(num > 0.1f) && controls.TriesToMove)
            {
                return 0.0;
            }
            return 0.005f * num * dt * 60f;
        }
        return controls.FlyVector.Y * (double)(1f + push) * 0.029999999329447746 * (double)num;
    }
}
