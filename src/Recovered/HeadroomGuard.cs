using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

internal static class HeadroomGuard
{
    internal static bool Applies(EntityPlayer entity)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || entity.Properties?.CollisionBoxSize == null)
        {
            return false;
        }
        return HeadroomGuardRules.Applies(config.EnableHeadroomGuard, entity.Properties.CollisionBoxSize.Y, config.HeadroomGuardMinStandingHeight);
    }

    internal static double StandingHeight(EntityPlayer entity)
    {
        return entity.Properties.CollisionBoxSize.Y;
    }

    internal static double Clearance(EntityPlayer entity)
    {
        Cuboidf collisionBox = entity.CollisionBox;
        EntityPos pos = entity.Pos;
        double num = pos.X + (double)collisionBox.X1;
        double num2 = pos.X + (double)collisionBox.X2;
        double num3 = pos.Z + (double)collisionBox.Z1;
        double num4 = pos.Z + (double)collisionBox.Z2;
        double num5 = pos.Y + (double)collisionBox.Y1;
        double num6 = StandingHeight(entity);
        IBlockAccessor blockAccessor = entity.World.BlockAccessor;
        double num7 = double.MaxValue;
        int num8 = (int)Math.Floor(num);
        int num9 = (int)Math.Floor(num2);
        int num10 = (int)Math.Floor(num3);
        int num11 = (int)Math.Floor(num4);
        int num12 = (int)Math.Floor(num5 + 1.0 - 0.001);
        int num13 = (int)Math.Floor(num5 + num6);
        BlockPos blockPos = new BlockPos(0, 0, 0, pos.Dimension);
        for (int i = num8; i <= num9; i++)
        {
            for (int j = num10; j <= num11; j++)
            {
                for (int k = num12; k <= num13; k++)
                {
                    blockPos.Set(i, k, j);
                    Cuboidf[] collisionBoxes = blockAccessor.GetBlock(blockPos).GetCollisionBoxes(blockAccessor, blockPos);
                    if (collisionBoxes == null)
                    {
                        continue;
                    }
                    Cuboidf[] array = collisionBoxes;
                    foreach (Cuboidf cuboidf in array)
                    {
                        if (!((double)((float)i + cuboidf.X2) <= num + 0.0001) && !((double)((float)i + cuboidf.X1) >= num2 - 0.0001) && !((double)((float)j + cuboidf.Z2) <= num3 + 0.0001) && !((double)((float)j + cuboidf.Z1) >= num4 - 0.0001))
                        {
                            num7 = HeadroomGuardRules.LowerCeiling(num7, num5, (float)k + cuboidf.Y1);
                        }
                    }
                }
            }
        }
        return num7;
    }
}
