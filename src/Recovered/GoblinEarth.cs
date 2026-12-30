using System;
using Vintagestory.API.Common;

namespace rfmechanics;

internal static class GoblinEarth
{
    internal static bool IsGoblinEarth(IWorldAccessor world, Block block)
    {
        if (block == null || block.Code?.Path == null)
        {
            return false;
        }
        if (block.RequiredMiningTier != 0)
        {
            return false;
        }
        if (block.Code.Path.StartsWith("spitpacked", StringComparison.Ordinal))
        {
            return true;
        }
        return ResolveConversionTarget(world, block) != null;
    }

    internal static Block ResolveConversionTarget(IWorldAccessor world, Block neighbor)
    {
        string path = neighbor.Code.Path;
        if (neighbor.BlockMaterial == EnumBlockMaterial.Soil)
        {
            if (path.StartsWith("soil-"))
            {
                string[] array = path.Split('-');
                if (array.Length < 2)
                {
                    return null;
                }
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedsoil-" + array[1]));
            }
            if (path.StartsWith("bonysoil"))
            {
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedbonysoil"));
            }
            if (path.StartsWith("cob-"))
            {
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedcob"));
            }
            if (path.StartsWith("forestfloor-"))
            {
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedforestfloor"));
            }
            if (path.StartsWith("muddygravel"))
            {
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedmuddygravel"));
            }
            if (path.StartsWith("sludgygravel"))
            {
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedsludgygravel"));
            }
            return null;
        }
        if (neighbor.BlockMaterial == EnumBlockMaterial.Sand)
        {
            if (path.StartsWith("sand-"))
            {
                string text = path.Substring("sand-".Length);
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedsand-" + text));
            }
            if (path.StartsWith("sandwavy-"))
            {
                string text2 = path.Substring("sandwavy-".Length);
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedsandwavy-" + text2));
            }
            return null;
        }
        if (neighbor.BlockMaterial == EnumBlockMaterial.Gravel)
        {
            if (path.StartsWith("gravel-"))
            {
                string text3 = path.Substring("gravel-".Length);
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackedgravel-" + text3));
            }
            if (path.StartsWith("dirtygravel-"))
            {
                string text4 = path.Substring("dirtygravel-".Length);
                return world.GetBlock(new AssetLocation("rfmechanics", "spitpackeddirtygravel-" + text4));
            }
            return null;
        }
        return null;
    }
}
