using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GnomeTrickModSystem : ModSystem
{
    private const string Channel = "rfmechanics:gnometrick";

    private const int FillTickMs = 1000;

    private const float FullSoundVolume = 0.25f;

    private static readonly AssetLocation FullSound = new AssetLocation("game", "sounds/tutorialstepsuccess");

    private readonly Dictionary<string, double> fillSeconds = new Dictionary<string, double>();

    private ICoreClientAPI? capi;

    private ICoreServerAPI? sapi;

    private IClientNetworkChannel? clientChannel;

    private GnomeTrickRegistry registry;

    private RFMechanicsConfig serverConfig = new RFMechanicsConfig();

    private GnomeTrickGridDialog? grid;

    private float noiseAimRange;

    private long pollId;

    private long pressedMs;

    private bool gridOpened;

    internal static bool IsGnome(EntityPlayer player)
    {
        if (RaceFeedbackModSystem.HasBehaviorState(player))
        {
            PlayerRaceBehavior? behavior = player.GetBehavior<PlayerRaceBehavior>();
            if (behavior == null)
            {
                return false;
            }
            return behavior.Race == PlayerRace.Gnome;
        }
        return false;
    }

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        api.Network.RegisterChannel("rfmechanics:gnometrick").RegisterMessageType<GnomeTrickSelect>().RegisterMessageType<GnomeTrickPerform>()
            .RegisterMessageType<GnomeTrickRange>();
        registry = api.ModLoader.GetModSystem<GnomeTrickRegistry>();
        registry.Register(new GnomeNoiseTrick());
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        capi = api;
        clientChannel = api.Network.GetChannel("rfmechanics:gnometrick");
        clientChannel.SetMessageHandler((GnomeTrickRange range) =>
        {
            noiseAimRange = range.NoiseAimRange;
        });
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        sapi = api;
        try
        {
            serverConfig = api.LoadModConfig<RFMechanicsConfig>("rfmechanics.json") ?? new RFMechanicsConfig();
        }
        catch (Exception ex)
        {
            api.Logger.Warning("[rfmechanics] Gnome tricks using defaults: {0}", ex.Message);
        }
        api.Network.GetChannel("rfmechanics:gnometrick").SetMessageHandler<GnomeTrickSelect>(OnSelect).SetMessageHandler<GnomeTrickPerform>(OnPerform);
        api.Event.PlayerNowPlaying += (IServerPlayer player) =>
        {
            api.Network.GetChannel("rfmechanics:gnometrick").SendPacket(new GnomeTrickRange
            {
                NoiseAimRange = (float)serverConfig.GnomeNoiseAimRange
            }, player);
        };
        api.Event.RegisterGameTickListener(FillTick, 1000);
        api.Event.PlayerDisconnect += (IServerPlayer player) =>
        {
            fillSeconds.Remove(player.PlayerUID);
        };
    }

    private void FillTick(float dt)
    {
        if (sapi == null)
        {
            return;
        }
        double gnomeCharmFillSeconds = serverConfig.GnomeCharmFillSeconds;
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { Entity: { Alive: not false } entity } serverPlayer) || !IsGnome(entity))
            {
                continue;
            }
            ItemSlot itemSlot = GnomeCharm.FindCharmSlot(serverPlayer, serverConfig);
            if (itemSlot?.Itemstack == null || !Burrowed(entity, serverConfig.GnomeBurrowCeiling))
            {
                fillSeconds.Remove(serverPlayer.PlayerUID);
                continue;
            }
            fillSeconds.TryGetValue(serverPlayer.PlayerUID, out var value);
            value += (double)dt;
            if (value < gnomeCharmFillSeconds)
            {
                fillSeconds[serverPlayer.PlayerUID] = value;
                continue;
            }
            fillSeconds[serverPlayer.PlayerUID] = value - gnomeCharmFillSeconds;
            if (!GnomeCharm.TryRepair(itemSlot, out var full))
            {
                fillSeconds.Remove(serverPlayer.PlayerUID);
            }
            else if (full)
            {
                entity.World.PlaySoundFor(FullSound, serverPlayer, randomizePitch: false, 8f, 0.25f);
            }
        }
    }

    private static bool Burrowed(EntityPlayer entity, double ceiling)
    {
        if (!entity.ServerControls.FloorSitting)
        {
            return false;
        }
        IBlockAccessor blockAccessor = entity.World.BlockAccessor;
        double num = entity.Pos.Y + (double)entity.CollisionBox.Y2;
        int x = (int)Math.Floor(entity.Pos.X);
        int z = (int)Math.Floor(entity.Pos.Z);
        int num2 = (int)Math.Floor(num + ceiling);
        for (int i = (int)Math.Floor(num); i <= num2; i++)
        {
            BlockPos pos = new BlockPos(x, i, z, entity.Pos.Dimension);
            Cuboidf[] collisionBoxes = blockAccessor.GetBlock(pos).GetCollisionBoxes(blockAccessor, pos);
            if (collisionBoxes != null && collisionBoxes.Length > 0)
            {
                return true;
            }
        }
        return false;
    }

    internal bool OnRaceKeyDown()
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (capi != null && entityPlayer != null)
        {
            IClientNetworkChannel? clientNetworkChannel = clientChannel;
            if (clientNetworkChannel != null && clientNetworkChannel.Connected && IsGnome(entityPlayer))
            {
                if (pollId != 0L)
                {
                    return true;
                }
                GnomeTrickGridDialog? gnomeTrickGridDialog = grid;
                if (gnomeTrickGridDialog != null && gnomeTrickGridDialog.IsOpened())
                {
                    return true;
                }
                pressedMs = capi.World.ElapsedMilliseconds;
                gridOpened = false;
                pollId = capi.Event.RegisterGameTickListener(PollTick, 20);
                return true;
            }
        }
        return false;
    }

    private void PollTick(float dt)
    {
        if (capi == null)
        {
            return;
        }
        if (capi.Input.HotKeys.TryGetValue("rfraceability", out var value) && IsChordHeld(value.CurrentMapping))
        {
            long num = RFMechanicsModSystem.Config?.GnomeTrickGridHoldMs ?? 400;
            if (!gridOpened && capi.World.ElapsedMilliseconds - pressedMs >= num)
            {
                gridOpened = true;
                OpenGrid();
            }
        }
        else
        {
            capi.Event.UnregisterGameTickListener(pollId);
            pollId = 0L;
            if (!gridOpened)
            {
                SendPerform();
            }
        }
    }

    private bool IsChordHeld(KeyCombination mapping)
    {
        bool[] keyboardKeyStateRaw = capi.Input.KeyboardKeyStateRaw;
        bool flag = keyboardKeyStateRaw[1] || keyboardKeyStateRaw[2];
        bool flag2 = keyboardKeyStateRaw[3] || keyboardKeyStateRaw[4];
        bool flag3 = keyboardKeyStateRaw[5] || keyboardKeyStateRaw[6];
        if (keyboardKeyStateRaw[mapping.KeyCode] && flag == mapping.Shift && flag2 == mapping.Ctrl)
        {
            return flag3 == mapping.Alt;
        }
        return false;
    }

    private void OpenGrid()
    {
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (capi != null && entityPlayer != null)
        {
            grid?.Dispose();
            grid = new GnomeTrickGridDialog(capi, registry.Tricks, GnomeTrickState.GetSelected(entityPlayer), (string code) =>
            {
                clientChannel?.SendPacket(new GnomeTrickSelect
                {
                    Code = code
                });
            });
            grid.TryOpen();
        }
    }

    private void SendPerform()
    {
        IClientPlayer clientPlayer = capi?.World.Player;
        if (clientPlayer?.Entity == null)
        {
            return;
        }
        IClientNetworkChannel? clientNetworkChannel = clientChannel;
        if (clientNetworkChannel != null && clientNetworkChannel.Connected)
        {
            GnomeTrickPerform gnomeTrickPerform = new GnomeTrickPerform
            {
                Code = GnomeTrickState.GetSelected(clientPlayer.Entity)
            };
            BlockSelection blockSelection = ((noiseAimRange > 0f && registry.Find(gnomeTrickPerform.Code) is GnomeNoiseTrick) ? TraceNoiseAim(clientPlayer.Entity) : clientPlayer.CurrentBlockSelection);
            if (blockSelection != null)
            {
                gnomeTrickPerform.X = blockSelection.Position.X;
                gnomeTrickPerform.Y = blockSelection.Position.Y;
                gnomeTrickPerform.Z = blockSelection.Position.Z;
                gnomeTrickPerform.Face = blockSelection.Face.Index;
                gnomeTrickPerform.HitX = (float)blockSelection.HitPosition.X;
                gnomeTrickPerform.HitY = (float)blockSelection.HitPosition.Y;
                gnomeTrickPerform.HitZ = (float)blockSelection.HitPosition.Z;
            }
            clientChannel.SendPacket(gnomeTrickPerform);
        }
    }

    private BlockSelection? TraceNoiseAim(EntityPlayer self)
    {
        BlockSelection blockSelection = null;
        EntitySelection entitySelection = null;
        capi.World.RayTraceForSelection(self.Pos.XYZ.Add(self.LocalEyePos), self.Pos.Pitch, self.Pos.Yaw, noiseAimRange, ref blockSelection, ref entitySelection, null, (Entity e) => e.IsInteractable && e.EntityId != self.EntityId);
        return blockSelection;
    }

    private void OnSelect(IServerPlayer player, GnomeTrickSelect packet)
    {
        EntityPlayer entity = player.Entity;
        if (entity != null && IsGnome(entity) && registry.Find(packet.Code) != null)
        {
            GnomeTrickState.SetSelected(entity, packet.Code);
        }
    }

    private void OnPerform(IServerPlayer player, GnomeTrickPerform packet)
    {
        EntityPlayer entity = player.Entity;
        if (sapi == null || entity == null || !entity.Alive || !IsGnome(entity))
        {
            return;
        }
        if (!GnomeTrickState.CooldownReady(entity, serverConfig.GnomeTrickCooldownSeconds))
        {
            GnomeCharm.LogRefusal(player, packet.Code, "cooldown");
            return;
        }
        IGnomeTrick gnomeTrick = registry.Find(packet.Code);
        if (gnomeTrick != null)
        {
            BlockSelection blockSelection = ToSelection(packet);
            if (blockSelection == null || sapi.World.BlockAccessor.GetBlock(blockSelection.Position).Id == 0)
            {
                GnomeCharm.LogRefusal(player, gnomeTrick.Code, (blockSelection == null) ? "no aim" : "air");
                GnomeCharm.PlayDull(player);
            }
            else if (gnomeTrick.TryPerform(player, blockSelection, serverConfig))
            {
                GnomeTrickState.StampCooldown(entity);
            }
        }
    }

    private static BlockSelection? ToSelection(GnomeTrickPerform packet)
    {
        if (packet.Face < 0 || packet.Face >= BlockFacing.ALLFACES.Length)
        {
            return null;
        }
        return new BlockSelection
        {
            Position = new BlockPos(packet.X, packet.Y, packet.Z),
            Face = BlockFacing.ALLFACES[packet.Face],
            HitPosition = new Vec3d(packet.HitX, packet.HitY, packet.HitZ)
        };
    }

    public override void Dispose()
    {
        if (capi != null && pollId != 0L)
        {
            capi.Event.UnregisterGameTickListener(pollId);
        }
        grid?.Dispose();
        base.Dispose();
    }
}
