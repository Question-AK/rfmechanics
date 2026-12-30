using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfLogRotate : ModSystem
{
    private const string Channel = "rfmechanics:elf-log-rotate-v1";

    private const string RotationVariant = "rotation";

    private ICoreServerAPI? sapi;

    private ICoreClientAPI? capi;

    private IClientNetworkChannel? client;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-log-rotate-v1").RegisterMessageType<ElfLogRotateMessage>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        client = api.Network.GetChannel("rfmechanics:elf-log-rotate-v1");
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
            api.Logger.Warning("[rfmechanics] Elf log rotate defaults: {0}", ex.Message);
        }
        api.Network.GetChannel("rfmechanics:elf-log-rotate-v1").SetMessageHandler<ElfLogRotateMessage>(OnRotate);
    }

    internal void SendTap()
    {
        IClientPlayer clientPlayer = capi?.World.Player;
        BlockSelection blockSelection = clientPlayer?.CurrentBlockSelection;
        if (capi == null)
        {
            return;
        }
        IClientNetworkChannel? clientNetworkChannel = client;
        if (clientNetworkChannel != null && clientNetworkChannel.Connected && clientPlayer != null && clientPlayer.Entity?.Alive == true && blockSelection != null && !capi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>().Active)
        {
            ItemSlot activeHotbarSlot = clientPlayer.InventoryManager.ActiveHotbarSlot;
            if ((activeHotbarSlot == null || activeHotbarSlot.Empty) && ElfLogRotateRules.IsGrownLogPath(capi.World.BlockAccessor.GetBlock(blockSelection.Position).Code?.Path))
            {
                BlockPos position = blockSelection.Position;
                client.SendPacket(new ElfLogRotateMessage
                {
                    X = position.X,
                    Y = position.Y,
                    Z = position.Z,
                    Dimension = position.dimension
                });
            }
        }
    }

    private void OnRotate(IServerPlayer player, ElfLogRotateMessage message)
    {
        EntityPlayer entity = player.Entity;
        if (sapi == null || entity == null || !entity.Alive || message.Dimension != entity.Pos.Dimension)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos blockPos = new BlockPos(message.X, message.Y, message.Z, message.Dimension);
        if (!blockAccessor.IsValidPos(blockPos) || blockAccessor.GetChunkAtBlockPos(blockPos) == null)
        {
            return;
        }
        Block block = blockAccessor.GetBlock(blockPos);
        if (ElfLogRotateRules.Evaluate(RaceTraits.HasTrait(player, config.ElfTraitCode), config.EnableElfLogRotate, sapi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>()?.InStance(player) ?? false, player.InventoryManager.ActiveHotbarSlot?.Empty ?? true, ElfLogRotateRules.InReach(entity.Pos.X, entity.Pos.InternalY + entity.LocalEyePos.Y, entity.Pos.Z, blockPos.X, blockPos.InternalY, blockPos.Z, player.WorldData.PickingRange), ElfLogRotateRules.IsGrownLogPath(block.Code?.Path), world.Claims.TestAccess(player, blockPos, EnumBlockAccessFlags.BuildOrBreak) == EnumWorldAccessResponse.Granted) != ElfLogRotateVerdict.Allowed || block.Variant == null || !block.Variant.TryGetValue("rotation", out var value))
        {
            return;
        }
        string text = ElfLogRotateRules.NextRotation(value);
        if (text == null)
        {
            return;
        }
        Block block2 = world.GetBlock(block.CodeWithVariant("rotation", text));
        if (block2 != null && block2.Id != 0)
        {
            blockAccessor.ExchangeBlock(block2.Id, blockPos);
            blockAccessor.MarkBlockModified(blockPos);
            if (block2.Sounds != null)
            {
                world.PlaySoundAt(block2.Sounds.Place, blockPos, 0.0, null, 16f);
            }
        }
    }
}
