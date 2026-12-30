using System;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class ElfGrowthSong : ModSystem
{
    internal const string Key = "rfmechanics:growthsong";

    private const string Behavior = "RfElfGrowthSong";

    private const float DefaultDelayBelowTemperature = 10f;

    private const float DefaultLossPerDegree = 0.1f;

    private ICoreServerAPI? sapi;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    internal static ElfGrowthTarget KindOf(Block? block)
    {
        if (block == null)
        {
            return ElfGrowthTarget.None;
        }
        if (block.CropProps != null)
        {
            return ElfGrowthTarget.Crop;
        }
        if (!(block is BlockSapling) && !(block.EntityClass == "Sapling"))
        {
            return ElfGrowthTarget.None;
        }
        return ElfGrowthTarget.Sapling;
    }

    public override void Start(ICoreAPI api)
    {
        api.RegisterBlockBehaviorClass("RfElfGrowthSong", typeof(ElfGrowthSongBehavior));
    }

    public override void AssetsFinalize(ICoreAPI api)
    {
        RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (rFMechanicsConfig == null || !rFMechanicsConfig.EnableElfGrowthSong)
        {
            return;
        }
        int num = 0;
        foreach (Block block in api.World.Blocks)
        {
            if (!(block?.Code == null) && block.Id != 0 && KindOf(block) != ElfGrowthTarget.None && !block.BlockBehaviors.Any((BlockBehavior b) => b is ElfGrowthSongBehavior || b is ElfWoodHarvestBehavior || b is BlockBehaviorHarvestable))
            {
                ElfGrowthSongBehavior value = new ElfGrowthSongBehavior(block);
                block.BlockBehaviors = block.BlockBehaviors.Append(value);
                block.CollectibleBehaviors = block.CollectibleBehaviors.Append(value);
                num++;
            }
        }
        api.Logger.Notification("[rfmechanics] ElfGrowthSong: attached to {0} crop and sapling blocks.", num);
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
            api.Logger.Warning("[rfmechanics] Elf growth song defaults: {0}", ex.Message);
        }
    }

    internal void Complete(IServerPlayer player, BlockSelection blockSel, ElfSongSite site)
    {
        if (sapi == null || !config.EnableElfGrowthSong || player.Entity == null)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        BlockPos pos = blockSel.Position;
        if (!site.Log.Equals(pos) || ElfWoodHarvest.HeldSeconds(world, player) < ElfWoodHarvest.SongHoldSeconds(config, world, player))
        {
            return;
        }
        ElfGrowthTarget elfGrowthTarget = KindOf(world.BlockAccessor.GetBlock(pos));
        if (ElfGrowthSongRules.Gate(RaceTraits.HasTrait(player, config.ElfTraitCode), config.ElfSongStanceOnly, sapi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>()?.InStance(player) ?? false, player.InventoryManager.ActiveHotbarSlot?.Empty ?? true, player.Entity.Controls.ShiftKey, elfGrowthTarget) != ElfSongAction.Nurture)
        {
            return;
        }
        IMapChunk mapChunkAtBlockPos = world.BlockAccessor.GetMapChunkAtBlockPos(pos);
        if (mapChunkAtBlockPos == null)
        {
            return;
        }
        double now = world.Calendar.TotalHours;
        GrowthSongChunkData growthSongChunkData = mapChunkAtBlockPos.GetModdata<GrowthSongChunkData>("rfmechanics:growthsong") ?? new GrowthSongChunkData();
        bool flag = growthSongChunkData.Spots.RemoveAll((GrowthSongRecord s) => !ElfGrowthSongRules.IsOnCooldown(s.LastSungHours, now, config.ElfGrowthSongCooldownDays)) > 0;
        GrowthSongRecord growthSongRecord = growthSongChunkData.Spots.Find((GrowthSongRecord s) => s.Is(pos));
        bool hasAccess = world.Claims.TestAccess(player, pos, EnumBlockAccessFlags.Use) == EnumWorldAccessResponse.Granted;
        if (!((elfGrowthTarget == ElfGrowthTarget.Crop) ? SingCrop(world, pos, hasAccess, growthSongRecord?.LastSungHours, now, apply: true, out var verdict) : SingSapling(world, pos, hasAccess, growthSongRecord?.LastSungHours, now, apply: true, out verdict)))
        {
            if (flag)
            {
                Store(mapChunkAtBlockPos, growthSongChunkData);
            }
            sapi.ModLoader.GetModSystem<ElfSongVoiceModSystem>()?.Falter(player);
            return;
        }
        if (growthSongRecord == null)
        {
            growthSongRecord = new GrowthSongRecord
            {
                X = pos.X,
                Y = pos.Y,
                Z = pos.Z,
                Dimension = pos.dimension
            };
            growthSongChunkData.Spots.Add(growthSongRecord);
        }
        growthSongRecord.LastSungHours = now;
        Store(mapChunkAtBlockPos, growthSongChunkData);
        sapi.ModLoader.GetModSystem<ElfSongSignModSystem>()?.Announce(player, pos, blockSel.Face.Index);
    }

    internal ElfFutileReason StartCheck(IServerPlayer player, ElfSongSite site)
    {
        if (sapi == null || !config.EnableElfGrowthSong || player.Entity == null || site.Action != ElfSongAction.Nurture)
        {
            return ElfFutileReason.None;
        }
        IWorldAccessor world = sapi.World;
        BlockPos pos = site.Log;
        ElfGrowthTarget elfGrowthTarget = KindOf(world.BlockAccessor.GetBlock(pos));
        IMapChunk mapChunkAtBlockPos = world.BlockAccessor.GetMapChunkAtBlockPos(pos);
        if (elfGrowthTarget == ElfGrowthTarget.None || mapChunkAtBlockPos == null)
        {
            return ElfFutileReason.None;
        }
        double totalHours = world.Calendar.TotalHours;
        GrowthSongRecord growthSongRecord = mapChunkAtBlockPos.GetModdata<GrowthSongChunkData>("rfmechanics:growthsong")?.Spots.Find((GrowthSongRecord s) => s.Is(pos));
        bool hasAccess = world.Claims.TestAccess(player, pos, EnumBlockAccessFlags.Use) == EnumWorldAccessResponse.Granted;
        ElfGrowthVerdict verdict;
        if (elfGrowthTarget == ElfGrowthTarget.Crop)
        {
            SingCrop(world, pos, hasAccess, growthSongRecord?.LastSungHours, totalHours, apply: false, out verdict);
        }
        else
        {
            SingSapling(world, pos, hasAccess, growthSongRecord?.LastSungHours, totalHours, apply: false, out verdict);
        }
        return ElfFutileSongRules.Decide(ElfSongAction.Nurture, markPhase: false, ElfFutileReason.None, ElfGrowthSongRules.FutileReason(verdict), targetIsLiving: true, anyLegalMove: false, moveAllowed: false);
    }

    private bool SingCrop(IWorldAccessor world, BlockPos pos, bool hasAccess, double? lastSung, double now, bool apply, out ElfGrowthVerdict verdict)
    {
        verdict = ElfGrowthVerdict.NothingToGrow;
        if (!(world.BlockAccessor.GetBlockEntity(pos.DownCopy()) is BlockEntityFarmland blockEntityFarmland) || blockEntityFarmland.GetCrop() == null)
        {
            return false;
        }
        ClimateCondition climateAt = world.BlockAccessor.GetClimateAt(blockEntityFarmland.Pos, EnumGetClimateMode.ForSuppliedDate_TemperatureOnly, world.Calendar.TotalDays);
        if (climateAt == null)
        {
            return false;
        }
        FarmingConfig farmingConfig = sapi.ModLoader.GetModSystem<ModSystemFarming>()?.Config;
        double growthChance = ElfGrowthSongRules.CropGrowthChance(climateAt.Temperature + (float)((blockEntityFarmland.Roomness > 0) ? 5 : 0), farmingConfig?.DelayGrowthBelowTemperature ?? 10f, farmingConfig?.LossPerDegree ?? 0.1f);
        verdict = ElfGrowthSongRules.CropVerdict(hasAccess, blockEntityFarmland.HasRipeCrop(), blockEntityFarmland.MoistureLevel, growthChance, lastSung, now, config.ElfGrowthSongCooldownDays);
        if (verdict != ElfGrowthVerdict.Allowed)
        {
            return false;
        }
        if (!apply)
        {
            return true;
        }
        int blockId = world.BlockAccessor.GetBlockId(pos);
        blockEntityFarmland.TryGrowCrop(now);
        return world.BlockAccessor.GetBlockId(pos) != blockId;
    }

    private bool SingSapling(IWorldAccessor world, BlockPos pos, bool hasAccess, double? lastSung, double now, bool apply, out ElfGrowthVerdict verdict)
    {
        verdict = ElfGrowthVerdict.NothingToGrow;
        if (!(world.BlockAccessor.GetBlockEntity(pos) is BlockEntitySapling blockEntitySapling))
        {
            return false;
        }
        TreeAttribute treeAttribute = new TreeAttribute();
        blockEntitySapling.ToTreeAttributes(treeAttribute);
        double num = treeAttribute.GetDouble("totalHoursTillGrowth");
        ClimateCondition climateAt = world.BlockAccessor.GetClimateAt(pos, EnumGetClimateMode.ForSuppliedDate_TemperatureOnly, world.Calendar.TotalDays);
        if (climateAt == null)
        {
            return false;
        }
        verdict = ElfGrowthSongRules.SaplingVerdict(hasAccess, climateAt.Temperature, num - now, lastSung, now, config.ElfGrowthSongCooldownDays);
        if (verdict != ElfGrowthVerdict.Allowed)
        {
            return false;
        }
        if (!apply)
        {
            return true;
        }
        treeAttribute.SetDouble("totalHoursTillGrowth", ElfGrowthSongRules.SaplingHoursAfterSong(num, config.ElfGrowthSongSaplingHours, now));
        blockEntitySapling.FromTreeAttributes(treeAttribute, world);
        blockEntitySapling.MarkDirty(redrawOnClient: true);
        return true;
    }

    private static void Store(IMapChunk mapChunk, GrowthSongChunkData data)
    {
        if (data.Spots.Count > 0)
        {
            mapChunk.SetModdata("rfmechanics:growthsong", data);
        }
        else
        {
            mapChunk.RemoveModdata("rfmechanics:growthsong");
        }
        mapChunk.MarkDirty();
    }
}
