using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfWoodHarvestBehavior : BlockBehavior
{
    private const float ClientHoldMarginSeconds = 0.5f;

    private WorldInteraction[]? interactions;

    private WorldInteraction[]? placedInteractions;

    public ElfWoodHarvestBehavior(Block block)
        : base(block)
    {
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        ElfSongAction elfSongAction = SongAction(world, byPlayer);
        if (elfSongAction == ElfSongAction.None)
        {
            return false;
        }
        handling = EnumHandling.PreventDefault;
        if (world.Side == EnumAppSide.Server && byPlayer is IServerPlayer player)
        {
            ElfWoodHarvest.RaiseSongStarted(player, elfSongAction, blockSel);
        }
        else if (world.Side == EnumAppSide.Client)
        {
            world.Api.ModLoader.GetModSystem<ElfSongVoiceModSystem>()?.BeginOwnSong();
        }
        return true;
    }

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        ElfSongAction elfSongAction = SongAction(world, byPlayer);
        if (blockSel == null || elfSongAction == ElfSongAction.None)
        {
            return false;
        }
        handling = EnumHandling.PreventDefault;
        double num = ElfWoodHarvest.SongHoldSeconds(RFMechanicsModSystem.Config, world, byPlayer);
        if (world.Side == EnumAppSide.Client)
        {
            if (elfSongAction == ElfSongAction.Move)
            {
                num = world.Api.ModLoader.GetModSystem<ElfSongVoiceModSystem>()?.OwnSongSeconds ?? num;
            }
            return (double)secondsUsed < num + 0.5;
        }
        return ElfWoodHarvest.HeldSeconds(world, byPlayer) < num;
    }

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        IServerPlayer serverPlayer = ((world.Side == EnumAppSide.Server) ? (byPlayer as IServerPlayer) : null);
        ElfSongAction elfSongAction = ((serverPlayer != null) ? (ElfWoodHarvest.SiteOf(serverPlayer)?.Action ?? ElfSongAction.None) : ElfSongAction.None);
        if (serverPlayer != null)
        {
            ElfWoodHarvest.RaiseSongStopped(serverPlayer);
        }
        if (blockSel == null || SongAction(world, byPlayer) == ElfSongAction.None)
        {
            return;
        }
        handling = EnumHandling.PreventDefault;
        if (serverPlayer != null)
        {
            ElfWoodHarvest modSystem = world.Api.ModLoader.GetModSystem<ElfWoodHarvest>();
            switch (elfSongAction)
            {
            case ElfSongAction.Take:
                modSystem?.TryHarvest(serverPlayer, blockSel, block);
                break;
            case ElfSongAction.Move:
                modSystem?.CompleteMove(serverPlayer, blockSel);
                break;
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
        if (SongAction(world, forPlayer) == ElfSongAction.None)
        {
            return base.GetPlacedBlockInteractionHelp(world, selection, forPlayer, ref handling);
        }
        if (TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path))
        {
            WorldInteraction[] array = placedInteractions;
            if (array == null)
            {
                WorldInteraction[] array2 = new WorldInteraction[1]
                {
                    new WorldInteraction
                    {
                        ActionLangCode = "rfmechanics:blockhelp-elfwoodmove",
                        MouseButton = EnumMouseButton.Right
                    }
                };
                WorldInteraction[] array3 = array2;
                placedInteractions = array2;
                array = array3;
            }
            return array;
        }
        WorldInteraction[] array4 = interactions;
        if (array4 == null)
        {
            WorldInteraction[] array5 = new WorldInteraction[2]
            {
                new WorldInteraction
                {
                    ActionLangCode = "rfmechanics:blockhelp-elfwoodharvest",
                    MouseButton = EnumMouseButton.Right,
                    HotKeyCode = "shift"
                },
                new WorldInteraction
                {
                    ActionLangCode = "rfmechanics:blockhelp-elfwoodmove",
                    MouseButton = EnumMouseButton.Right
                }
            };
            WorldInteraction[] array3 = array5;
            interactions = array5;
            array4 = array3;
        }
        return array4;
    }

    public override string GetPlacedBlockInfo(IWorldAccessor world, BlockPos pos, IPlayer forPlayer)
    {
        string text = ((world.Side != EnumAppSide.Client) ? null : world.Api.ModLoader.GetModSystem<ElfMoveSongRenderer>()?.HintLine(pos));
        if (text != null)
        {
            return "\n" + text;
        }
        return base.GetPlacedBlockInfo(world, pos, forPlayer);
    }

    private ElfSongAction SongAction(IWorldAccessor world, IPlayer? byPlayer)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableElfTreeSong || byPlayer?.Entity == null)
        {
            return ElfSongAction.None;
        }
        return ElfWoodHarvestRules.Gate(RaceTraits.HasTrait(byPlayer, config.ElfTraitCode), config.ElfSongStanceOnly, world.Api.ModLoader.GetModSystem<ElfWatchfulnessModSystem>()?.InStance(byPlayer) ?? false, byPlayer.InventoryManager.ActiveHotbarSlot?.Empty ?? true, TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path), config.EnableElfMoveSong && TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path), byPlayer.Entity.Controls.ShiftKey);
    }
}
