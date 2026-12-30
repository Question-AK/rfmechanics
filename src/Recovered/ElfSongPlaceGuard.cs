using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace rfmechanics;

public sealed class ElfSongPlaceGuard : ModSystem
{
    private const int TickMs = 20;

    private readonly ElfSongPlaceGuardState state = new ElfSongPlaceGuardState();

    private ICoreClientAPI? capi;

    private bool wasUsing;

    private bool singing;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Input.InWorldAction += OnInWorldAction;
        api.Event.RegisterGameTickListener((float _) =>
        {
            Sync();
        }, 20);
        api.Event.LeaveWorld += Reset;
    }

    private void OnInWorldAction(EnumEntityAction action, bool on, ref EnumHandling handled)
    {
        if (action == EnumEntityAction.InWorldRightMouseDown && on && capi != null)
        {
            Sync();
            double delaySeconds = RFMechanicsModSystem.Config?.ElfSongPlaceGuardSeconds ?? 0.5;
            if (state.Blocks(capi.World.ElapsedMilliseconds, delaySeconds))
            {
                handled = EnumHandling.PreventDefault;
            }
        }
    }

    private void Sync()
    {
        IClientPlayer clientPlayer = capi?.World.Player;
        EntityControls entityControls = clientPlayer?.Entity?.Controls;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (capi == null || clientPlayer == null || entityControls == null || config == null || !config.EnableElfSongPlaceGuard)
        {
            Reset();
            return;
        }
        bool right = capi.Input.InWorldMouseButton.Right;
        bool flag = entityControls.HandUse == EnumHandInteract.BlockInteract;
        if (flag && !wasUsing)
        {
            singing = IsSongBlock(clientPlayer, config);
        }
        else if (!flag)
        {
            if (singing & right)
            {
                state.Arm();
            }
            singing = false;
        }
        wasUsing = flag;
        state.Observe(right, capi.World.ElapsedMilliseconds, config.ElfSongPlaceGuardSeconds);
    }

    private bool IsSongBlock(IClientPlayer player, RFMechanicsConfig cfg)
    {
        BlockSelection currentBlockSelection = player.CurrentBlockSelection;
        if (currentBlockSelection == null || !RaceTraits.HasTrait(player, cfg.ElfTraitCode))
        {
            return false;
        }
        Block block = currentBlockSelection.Block ?? capi.World.BlockAccessor.GetBlock(currentBlockSelection.Position);
        if (block.GetBehavior<ElfWoodHarvestBehavior>() == null)
        {
            return block.GetBehavior<ElfGrowthSongBehavior>() != null;
        }
        return true;
    }

    private void Reset()
    {
        state.Disarm();
        wasUsing = false;
        singing = false;
    }
}
