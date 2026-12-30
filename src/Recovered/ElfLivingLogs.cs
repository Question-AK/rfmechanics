using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfLivingLogs : ModSystem
{
    private const string TypeVariant = "type";

    private const string WoodVariant = "wood";

    private ICoreServerAPI? sapi;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        try
        {
            config = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Elf living logs defaults: {0}", ex.Message);
        }
        api.Event.DidPlaceBlock += OnDidPlaceBlock;
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.DidPlaceBlock -= OnDidPlaceBlock;
        }
        base.Dispose();
    }

    private void OnDidPlaceBlock(IServerPlayer byPlayer, int oldBlockId, BlockSelection blockSel, ItemStack withItemStack)
    {
        if (sapi == null || byPlayer == null || blockSel?.Position == null)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos position = blockSel.Position;
        Block block = blockAccessor.GetBlock(position);
        if (!ElfLivingLogsRules.IsPlacedLogPath(block.Code?.Path))
        {
            return;
        }
        Block block2 = world.GetBlock(block.CodeWithVariant("type", "grown"));
        if (ElfLivingLogsRules.Gate(config.EnableElfLivingLogs, RaceTraits.HasTrait(byPlayer, config.ElfTraitCode), block.Code?.Path, block2 != null && block2.Id != 0) != ElfLivingLogVerdict.Living)
        {
            return;
        }
        string placedWood = block.Variant?["wood"];
        List<BlockPos> list = new List<BlockPos>();
        BlockFacing[] aLLFACES = BlockFacing.ALLFACES;
        foreach (BlockFacing facing in aLLFACES)
        {
            BlockPos blockPos = position.AddCopy(facing);
            Block block3 = blockAccessor.GetBlock(blockPos);
            if (!TreeBlockClassifier.IsLivingTrunkPath(block3.Code?.Path) || !ElfLivingLogsRules.SameWood(placedWood, block3.Variant?["wood"]))
            {
                continue;
            }
            BlockPos basePos = ElfWoodHarvest.FindRoot(blockAccessor, blockPos);
            if (!(basePos == null) && !list.Exists((BlockPos b) => b.Equals(basePos)))
            {
                list.Add(basePos);
                TreeExtent treeExtent = ReadTree(world, basePos, blockPos);
                if (treeExtent != null && ElfLivingLogsRules.Join(treeExtent, position.X, position.Y, position.Z) == ElfLivingLogVerdict.Living)
                {
                    blockAccessor.ExchangeBlock(block2.Id, position);
                    blockAccessor.MarkBlockModified(position);
                    break;
                }
            }
        }
    }

    private static TreeExtent? ReadTree(IWorldAccessor world, BlockPos basePos, BlockPos joined)
    {
        IBlockAccessor blockAccessor = world.BlockAccessor;
        TreeExtent treeExtent = new TreeExtent();
        bool flag = false;
        foreach (BlockPos item in ElfWoodHarvest.TreeBlocks(world, basePos))
        {
            string path = blockAccessor.GetBlock(item).Code?.Path;
            if (ElfLivingLogsRules.IsGrownLeafPath(path))
            {
                if (ElfLivingLogsRules.InCanopyReach(basePos.X, basePos.Z, item.X, item.Z))
                {
                    treeExtent.AddLeaf(item.X, item.Y, item.Z);
                }
            }
            else if (TreeBlockClassifier.IsLivingTrunkPath(path))
            {
                treeExtent.AddLog(item.Y);
            }
            if (item.X == joined.X && item.Y == joined.Y && item.Z == joined.Z)
            {
                flag = true;
            }
        }
        if (!flag)
        {
            return null;
        }
        return treeExtent;
    }
}
