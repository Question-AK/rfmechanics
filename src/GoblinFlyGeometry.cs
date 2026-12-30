using System;
using Vintagestory.API.MathTools;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class GoblinFlyGeometry
{
    internal static Vec3d Camera(Vec3d origin, float[] view) => origin.AddCopy(
        -(view[0]*view[12] + view[1]*view[13] + view[2]*view[14]),
        -(view[4]*view[12] + view[5]*view[13] + view[6]*view[14]),
        -(view[8]*view[12] + view[9]*view[13] + view[10]*view[14]));

    internal static Vec3d ViewPoint(Vec3d camera, float[] view, double right, double up, double forward)
    {
        return camera.AddCopy((double)view[0] * right + (double)view[1] * up - (double)view[2] * forward, (double)view[4] * right + (double)view[5] * up - (double)view[6] * forward, (double)view[8] * right + (double)view[9] * up - (double)view[10] * forward);
    }

    internal static Vec3d ThirdPersonHand(Entity holder)
    {
        double yaw = GoblinCoatRules.PlayerYaw((holder as EntityAgent)?.BodyYaw ?? holder.Pos.Yaw);
        return new Vec3d(GoblinCoatRules.HandX(holder.Pos.X, yaw), GoblinCoatRules.HandY(holder.Pos.Y, holder.Properties.EyeHeight), GoblinCoatRules.HandZ(holder.Pos.Z, yaw));
    }

    // Relative endpoints cover both a moving insect and the camera walking through its trail.
    internal static bool CrossesCamera(Vec3d from, Vec3d to, double clearance)
    {
        Vec3d delta = to - from;
        double lenSq = delta.LengthSq();
        double t = lenSq < 1e-12 ? 0 : Math.Clamp(-from.Dot(delta) / lenSq, 0, 1);
        return (from + delta * t).LengthSq() <= clearance * clearance;
    }

    internal static float SmoothFade(double value)
    {
        double t = Math.Clamp(value, 0, 1);
        return (float)(t * t * (3 - 2 * t));
    }

    internal static float Opacity(GoblinAuraShape shape, RFMechanicsConfig cfg)
    {
        double min = GoblinAuraMath.FiniteClamp(cfg.GoblinRotFliesOpacityMin, 0.2, 0, 1);
        double max = GoblinAuraMath.FiniteClamp(cfg.GoblinRotFliesOpacityMax, 0.65, min, 1);
        return (float)(min + (max - min) * shape.Level) * shape.Fade;
    }

    internal static int AuraCount(GoblinAuraShape shape, RFMechanicsConfig cfg)
    {
        if (!shape.Active || !cfg.EnableGoblinRotFlies || !cfg.EnableGoblinHaze)
        {
            return 0;
        }
        return GoblinHazeRules.Count(shape.Radius, shape.Fade, cfg.GoblinHazePerSquareBlock, cfg.GoblinHazeMaxCount);
    }

    internal static int FindBase(GoblinAuraShape shape, RFMechanicsConfig cfg)
    {
        if (!shape.Active || !cfg.EnableGoblinRotFlies)
        {
            return 0;
        }
        int num = Math.Clamp(cfg.GoblinRotFliesCountMin, 1, 128);
        int num2 = Math.Clamp(cfg.GoblinRotFliesCountMax, num, 256);
        return Math.Max(1, (int)Math.Round(((double)num + (double)(num2 - num) * shape.Level) * (double)shape.Fade));
    }
}
