using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class HalfGiantRockPullHoldModSystem : ModSystem
{
    private static readonly AssetLocation QuernSound = new AssetLocation("game", "sounds/block/quern");

    private const string PlaceholderAnimationCode = "breakhand";

    private ICoreClientAPI? capi;

    private long clientTick;

    private BlockPos? heldBlockPos;

    private double heldSeconds;

    private bool sent;

    private bool pressLatched;

    private ILoadedSound? sound;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientTick = api.Event.RegisterGameTickListener(ClientTick, 50);
    }

    internal bool OnRaceAbilityPress()
    {
        if (capi == null || pressLatched)
        {
            return true;
        }
        pressLatched = true;
        if (TryGetTargetBlock(out BlockPos _))
        {
            return true;
        }
        capi.SendChatMessage("/rfhalfgiantcarry use");
        return true;
    }

    private void ClientTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        if (!capi.Input.HotKeys.TryGetValue("rfraceability", out var value) || !capi.Input.KeyboardKeyStateRaw[value.CurrentMapping.KeyCode])
        {
            pressLatched = false;
            Reset();
        }
        else
        {
            if (sent)
            {
                return;
            }
            if (!TryGetTargetBlock(out BlockPos target))
            {
                Reset();
                return;
            }
            if (heldBlockPos == null || !heldBlockPos.Equals(target))
            {
                StopFeedback();
                heldBlockPos = target;
                heldSeconds = 0.0;
            }
            if (sound == null)
            {
                StartFeedback();
            }
            heldSeconds += dt;
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            if (!(heldSeconds < config.HalfGiantRockPullSeconds))
            {
                sent = true;
                capi.SendChatMessage("/rfhalfgiantcarry pull");
            }
        }
    }

    private bool TryGetTargetBlock(out BlockPos? target)
    {
        target = null;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        IPlayer player = capi.World.Player;
        EntityPlayer entityPlayer = player?.Entity;
        if (config == null || !config.EnableHalfGiantRockPull || entityPlayer == null || !entityPlayer.Alive || player == null)
        {
            return false;
        }
        PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
        if (behavior == null || behavior.Race != PlayerRace.HalfGiant)
        {
            return false;
        }
        if (player.CurrentEntitySelection?.Entity != null)
        {
            return false;
        }
        BlockSelection currentBlockSelection = player.CurrentBlockSelection;
        if (currentBlockSelection == null)
        {
            return false;
        }
        ItemSlot activeHotbarSlot = player.InventoryManager.ActiveHotbarSlot;
        if (activeHotbarSlot == null || !activeHotbarSlot.Empty)
        {
            return false;
        }
        CollectibleObject collectibleObject = entityPlayer.LeftHandItemSlot?.Itemstack?.Collectible;
        if ((collectibleObject is ItemCarriedAnimal || collectibleObject is ItemCarriedRock) ? true : false)
        {
            return false;
        }
        BlockPos position = currentBlockSelection.Position;
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        Block block = blockAccessor.GetBlock(position);
        int openFaces = HalfGiantRockPull.CountOpenFaces(blockAccessor, position);
        bool attached = HalfGiantRockPull.IsAttached(blockAccessor, position);
        if (!HalfGiantRockRules.IsEligible(block.Code?.Domain ?? "", block.Code?.Path ?? "", openFaces, config.HalfGiantRockPullMinOpenFaces, attached))
        {
            return false;
        }
        target = position.Copy();
        return true;
    }

    private void StartFeedback()
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (entityPlayer != null)
        {
            entityPlayer.StartAnimation("breakhand");
            sound = capi.World.LoadSound(new SoundParams
            {
                Location = QuernSound,
                RelativePosition = true,
                ShouldLoop = true,
                DisposeOnFinish = false,
                SoundType = EnumSoundType.Sound,
                Position = new Vec3f(0f, 0f, 0f),
                Volume = 1f,
                Range = 16f
            });
            sound?.Start();
        }
    }

    private void StopFeedback()
    {
        capi?.World.Player?.Entity?.StopAnimation("breakhand");
        sound?.Stop();
        sound?.Dispose();
        sound = null;
    }

    private void Reset()
    {
        if (sound != null || heldBlockPos != null)
        {
            StopFeedback();
        }
        heldBlockPos = null;
        heldSeconds = 0.0;
        sent = false;
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(clientTick);
        }
        StopFeedback();
        base.Dispose();
    }
}
