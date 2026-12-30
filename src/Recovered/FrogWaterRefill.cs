using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace rfmechanics;

internal static class FrogWaterRefill
{
    internal static double RateFor(EntityPlayer player, RFMechanicsConfig cfg)
    {
        bool swimming = player.Swimming;
        bool flag = !swimming && player.FeetInLiquid;
        if (!swimming && !flag)
        {
            return 0.0;
        }
        EntityPos pos = player.Pos;
        int x = (int)(pos.X + (double)(player.CollisionBox.X2 - player.OriginCollisionBox.X2));
        int z = (int)(pos.Z + (double)(player.CollisionBox.Z2 - player.OriginCollisionBox.Z2));
        int y = (int)(pos.InternalY + (swimming ? player.SwimmingOffsetY : 0.0));
        Block blockRaw = player.World.BlockAccessor.GetBlockRaw(x, y, z, 2);
        bool freshWater = FrogWaterRules.IsFreshWater(blockRaw.LiquidCode, blockRaw.Variant["type"]);
        return FrogWaterRules.RefillRate(cfg.EnableFrogWaterRefill, swimming, flag, freshWater, cfg.FrogWaterRefillSwimRate, cfg.FrogWaterRefillWadeRate);
    }
}
