using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class ElfGrowthSongBehavior : BlockBehavior
{
    private const float ClientHoldMarginSeconds = 0.5f;

    private readonly ElfGrowthTarget kind;

    private WorldInteraction[]? interactions;

    public ElfGrowthSongBehavior(Block block)
        : base(block)
    {
        kind = ElfGrowthSong.KindOf(block);
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        if (SongAction(world, byPlayer, blockSel) == ElfSongAction.None)
        {
            return false;
        }
        handling = EnumHandling.PreventDefault;
        if (world.Side == EnumAppSide.Server && byPlayer is IServerPlayer player)
        {
            ElfWoodHarvest.RaiseSongStarted(player, ElfSongAction.Nurture, blockSel);
        }
        else if (world.Side == EnumAppSide.Client)
        {
            world.Api.ModLoader.GetModSystem<ElfSongVoiceModSystem>()?.BeginOwnSong();
        }
        return true;
    }

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        if (SongAction(world, byPlayer, blockSel) == ElfSongAction.None)
        {
            return false;
        }
        handling = EnumHandling.PreventDefault;
        double num = ElfWoodHarvest.SongHoldSeconds(RFMechanicsModSystem.Config, world, byPlayer);
        if (world.Side == EnumAppSide.Client)
        {
            return (double)secondsUsed < num + 0.5;
        }
        return ElfWoodHarvest.HeldSeconds(world, byPlayer) < num;
    }

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        IServerPlayer serverPlayer = ((world.Side == EnumAppSide.Server) ? (byPlayer as IServerPlayer) : null);
        ElfSongSite elfSongSite = ((serverPlayer == null) ? null : ElfWoodHarvest.SiteOf(serverPlayer));
        if (serverPlayer != null)
        {
            ElfWoodHarvest.RaiseSongStopped(serverPlayer);
        }
        if (blockSel != null && SongAction(world, byPlayer, blockSel) != ElfSongAction.None)
        {
            handling = EnumHandling.PreventDefault;
            if (serverPlayer != null && elfSongSite != null && elfSongSite.Action == ElfSongAction.Nurture)
            {
                world.Api.ModLoader.GetModSystem<ElfGrowthSong>()?.Complete(serverPlayer, blockSel, elfSongSite);
            }
        }
    }

    public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        if (world.Side == EnumAppSide.Server && byPlayer is IServerPlayer player)
        {
            ElfWoodHarvest.RaiseSongStopped(player);
        }
        return true;
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer, ref EnumHandling handling)
    {
        if (SongAction(world, forPlayer, selection) == ElfSongAction.None)
        {
            return base.GetPlacedBlockInteractionHelp(world, selection, forPlayer, ref handling);
        }
        WorldInteraction[] array = interactions;
        if (array == null)
        {
            WorldInteraction[] array2 = new WorldInteraction[1]
            {
                new WorldInteraction
                {
                    ActionLangCode = "rfmechanics:blockhelp-elfgrowthsong",
                    MouseButton = EnumMouseButton.Right
                }
            };
            WorldInteraction[] array3 = array2;
            interactions = array2;
            array = array3;
        }
        return array;
    }

    private ElfSongAction SongAction(IWorldAccessor world, IPlayer? byPlayer, BlockSelection? blockSel)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableElfGrowthSong || byPlayer?.Entity == null || blockSel?.Position == null)
        {
            return ElfSongAction.None;
        }
        ElfGrowthTarget target = ((kind != ElfGrowthTarget.Crop || world.BlockAccessor.GetBlockEntity(blockSel.Position.DownCopy()) is BlockEntityFarmland) ? kind : ElfGrowthTarget.None);
        return ElfGrowthSongRules.Gate(RaceTraits.HasTrait(byPlayer, config.ElfTraitCode), config.ElfSongStanceOnly, world.Api.ModLoader.GetModSystem<ElfWatchfulnessModSystem>()?.InStance(byPlayer) ?? false, byPlayer.InventoryManager.ActiveHotbarSlot?.Empty ?? true, byPlayer.Entity.Controls.ShiftKey, target);
    }
}
