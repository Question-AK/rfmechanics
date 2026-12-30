using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class DwarfCalmStoneModSystem : ModSystem
{
    private sealed class Hold
    {
        public EntityPlayer Self;

        public BlockPos Pos;

        public double Seconds;
    }

    private const int TickMs = 100;

    private const string HoldAnimation = "breakhand";

    private readonly Dictionary<string, Hold> holds = new Dictionary<string, Hold>();

    private ICoreServerAPI? sapi;

    private ModSystemBlockReinforcement? reinforcement;

    private long tickId;

    private bool loggedChiselingOff;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.PlayerDisconnect += OnDisconnect;
        tickId = api.Event.RegisterGameTickListener(Tick, 100);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        if (!config.EnableDwarfCalmStone || ChiselingOff())
        {
            ReleaseAll();
            return;
        }
        double required = (double.IsFinite(config.DwarfCalmStoneSeconds) ? Math.Clamp(config.DwarfCalmStoneSeconds, 0.5, 30.0) : 2.0);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { Entity: { } entity } serverPlayer))
            {
                continue;
            }
            BlockPos blockPos = FindTarget(serverPlayer, entity, config);
            if (blockPos == null)
            {
                Release(serverPlayer.PlayerUID);
                continue;
            }
            if (!holds.TryGetValue(serverPlayer.PlayerUID, out Hold value) || !value.Pos.Equals(blockPos) || value.Self != entity)
            {
                Release(serverPlayer.PlayerUID);
                value = new Hold
                {
                    Self = entity,
                    Pos = blockPos.Copy()
                };
                holds[serverPlayer.PlayerUID] = value;
                entity.StartAnimation("breakhand");
            }
            value.Seconds += dt;
            if (DwarfCalmStoneRules.HoldComplete(value.Seconds, required))
            {
                Release(serverPlayer.PlayerUID);
                Calm(serverPlayer, entity, config, blockPos);
            }
        }
    }

    private BlockPos? FindTarget(IServerPlayer player, EntityPlayer self, RFMechanicsConfig cfg)
    {
        if (self.Alive && RaceFeedbackModSystem.HasBehaviorState(self))
        {
            PlayerRaceBehavior? behavior = self.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Dwarf)
            {
                if (!self.Controls.ShiftKey || !self.Controls.RightMouseDown)
                {
                    return null;
                }
                if (!IsHammer(player.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible))
                {
                    return null;
                }
                BlockPos blockPos = player.CurrentBlockSelection?.Position;
                if (blockPos == null)
                {
                    return null;
                }
                Block block = sapi.World.BlockAccessor.GetBlock(blockPos);
                if (block.GetBehavior<BlockBehaviorUnstableRock>() == null || !DwarfCalmStoneRules.Allowed(block.Code?.ToString(), cfg.DwarfCalmStoneAllowPrefixes))
                {
                    return null;
                }
                if (reinforcement == null)
                {
                    reinforcement = sapi.ModLoader.GetModSystem<ModSystemBlockReinforcement>();
                }
                ModSystemBlockReinforcement? modSystemBlockReinforcement = reinforcement;
                if (modSystemBlockReinforcement != null && modSystemBlockReinforcement.IsReinforced(blockPos))
                {
                    return null;
                }
                if (sapi.World.Claims.TestAccess(player, blockPos, EnumBlockAccessFlags.BuildOrBreak) != EnumWorldAccessResponse.Granted)
                {
                    return null;
                }
                return blockPos;
            }
        }
        return null;
    }

    private static bool IsHammer(CollectibleObject? held)
    {
        if (held != null)
        {
            if (held.Tool != EnumTool.Hammer && !(held is ItemHammer))
            {
                return held.Code?.Path.StartsWith("hammer", StringComparison.Ordinal) ?? false;
            }
            return true;
        }
        return false;
    }

    private void Calm(IServerPlayer player, EntityPlayer self, RFMechanicsConfig cfg, BlockPos pos)
    {
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        Block block = blockAccessor.GetBlock(pos);
        Block block2 = world.GetBlock(new AssetLocation("chiseledblock"));
        if (block2 == null || !world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak))
        {
            return;
        }
        blockAccessor.SetBlock(block2.BlockId, pos);
        if (!(blockAccessor.GetBlockEntity(pos) is BlockEntityChisel blockEntityChisel))
        {
            blockAccessor.SetBlock(block.BlockId, pos);
            sapi.Logger.Warning("[rfmechanics] Calm the stone: no chisel block entity at {0}; rock restored.", pos);
            return;
        }
        blockEntityChisel.WasPlaced(block, null);
        blockEntityChisel.MarkDirty(redrawOnClient: true);
        if (sapi.Server.Config.LogBlockBreakPlace)
        {
            sapi.Logger.Build("{0} calmed {1} to a chiseledblock at {2}", player.PlayerName, block.Code, pos);
        }
        ItemSlot activeHotbarSlot = player.InventoryManager.ActiveHotbarSlot;
        int num = Math.Clamp(cfg.DwarfCalmStoneHammerDamage, 0, 100);
        if (num > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative)
        {
            activeHotbarSlot.Itemstack?.Collectible.DamageItem(world, self, activeHotbarSlot, num);
        }
        if (!string.IsNullOrWhiteSpace(cfg.DwarfCalmStoneSound))
        {
            world.PlaySoundAt(new AssetLocation(cfg.DwarfCalmStoneSound), (double)pos.X + 0.5, (double)pos.InternalY + 0.5, (double)pos.Z + 0.5, null, randomizePitch: true, (float)(double.IsFinite(cfg.DwarfCalmStoneRange) ? Math.Clamp(cfg.DwarfCalmStoneRange, 1.0, 64.0) : 16.0));
        }
    }

    private bool ChiselingOff()
    {
        if (sapi.World.Config.GetString("microblockChiseling") != "off")
        {
            return false;
        }
        if (!loggedChiselingOff)
        {
            loggedChiselingOff = true;
            sapi.Logger.Warning("[rfmechanics] B11 Calm the stone: microblockChiseling is off in this world, calm the stone disabled");
        }
        return true;
    }

    private void Release(string uid)
    {
        if (holds.Remove(uid, out Hold value))
        {
            value.Self.StopAnimation("breakhand");
        }
    }

    private void ReleaseAll()
    {
        if (holds.Count == 0)
        {
            return;
        }
        foreach (Hold value in holds.Values)
        {
            value.Self.StopAnimation("breakhand");
        }
        holds.Clear();
    }

    private void OnDisconnect(IServerPlayer player)
    {
        holds.Remove(player.PlayerUID);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tickId);
            sapi.Event.PlayerDisconnect -= OnDisconnect;
        }
        holds.Clear();
        base.Dispose();
    }
}
