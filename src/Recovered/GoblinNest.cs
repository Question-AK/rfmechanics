using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

internal static class GoblinNest
{
    private static readonly HashSet<long> nesting = new HashSet<long>();

    internal static bool IsNesting(long entityId)
    {
        return nesting.Contains(entityId);
    }

    internal static void Set(long entityId, bool value)
    {
        if (value)
        {
            nesting.Add(entityId);
        }
        else
        {
            nesting.Remove(entityId);
        }
    }

    internal static void ClearAll()
    {
        nesting.Clear();
    }

    internal static bool Evaluate(Entity entity, double ownLevel, RFMechanicsConfig cfg)
    {
        bool flag = false;
        if (cfg.EnableGoblinNest)
        {
            long staleAfterMs = (long)(3.0 * cfg.GoblinRotAuraTickInterval * 1000.0);
            float num = GoblinRotAuraRegistry.SharedLevelAt(entity.EntityId, entity.Pos.XYZ, entity.Pos.Dimension, (float)ownLevel, entity.World.ElapsedMilliseconds, staleAfterMs, cfg.EnableGoblinSharedSmell);
            int num2 = Math.Max(1, cfg.GoblinNestClutterCount);
            int placedCount = ((ownLevel > 0.0 || num > 0f) ? CountPlacedClutter(entity.World.BlockAccessor, entity.Pos.AsBlockPos, GoblinNestRules.ClampRadius(cfg.GoblinNestRadius), num2, cfg.EnableGoblinPlacedClutterNest) : 0);
            flag = GoblinNestRules.IsNest(enabled: true, ownLevel, num, placedCount, num2);
        }
        Set(entity.EntityId, flag);
        return flag;
    }

    internal static int CountPlacedClutter(IBlockAccessor accessor, BlockPos center, int radius, int stopAt, bool countGoblinPlaced)
    {
        int dimension = center.dimension;
        int num = center.X - radius;
        int num2 = center.X + radius;
        int num3 = Math.Max(0, center.Y - radius);
        int num4 = center.Y + radius;
        int num5 = center.Z - radius;
        int num6 = center.Z + radius;
        int num7 = 0;
        for (int i = num >> 5; i <= num2 >> 5; i++)
        {
            for (int j = num3 >> 5; j <= num4 >> 5; j++)
            {
                for (int k = num5 >> 5; k <= num6 >> 5; k++)
                {
                    IWorldChunk chunkAtBlockPos = accessor.GetChunkAtBlockPos(new BlockPos(i << 5, j << 5, k << 5, dimension));
                    if (chunkAtBlockPos?.BlockEntities == null)
                    {
                        continue;
                    }
                    foreach (KeyValuePair<BlockPos, BlockEntity> blockEntity in chunkAtBlockPos.BlockEntities)
                    {
                        BlockPos key = blockEntity.Key;
                        if (key.dimension != dimension || key.X < num || key.X > num2 || key.Y < num3 || key.Y > num4 || key.Z < num5 || key.Z > num6)
                        {
                            continue;
                        }
                        BEBehaviorShapeFromAttributes bEBehaviorShapeFromAttributes = blockEntity.Value?.GetBehavior<BEBehaviorShapeFromAttributes>();
                        if (bEBehaviorShapeFromAttributes != null)
                        {
                            Block block = blockEntity.Value.Block;
                            bool isClutterClass = block is BlockClutter || block is BlockClutterBookshelf;
                            if (GoblinNestRules.IsPlacedClutter(block?.Code?.Path, isClutterClass, bEBehaviorShapeFromAttributes.Collected, GoblinPlacedClutter.IsMarked(bEBehaviorShapeFromAttributes), countGoblinPlaced) && ++num7 >= stopAt)
                            {
                                return num7;
                            }
                        }
                    }
                }
            }
        }
        return num7;
    }
}
