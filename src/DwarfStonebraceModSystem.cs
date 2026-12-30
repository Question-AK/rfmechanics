using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

[ProtoContract]
public sealed class StonebraceStanceRequest
{
    [ProtoMember(1)] public bool Active;
}

[ProtoContract]
public sealed class StonebraceStanceStatus
{
    [ProtoMember(1)] public bool Active;

    [ProtoMember(2)]
    public bool Refused;

    [ProtoMember(3)]
    public int Band;
}

public sealed class DwarfStonebraceModSystem : ModSystem
{
    private const string Channel = "rfmechanics:dwarf-stonebrace-v1";
    private const string MovementStat = "rf-dwarf-stonebrace";

    internal const string CutAttribute = "rfmechanics:stonebrace";

    private const double CutStep = 0.05;
    private static readonly (int X, int Y, int Z)[] Directions =
    {
        (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)
    };

    private sealed class State
    {
        internal EntityPlayer Self = null!;
        internal bool Active;
        internal double Reduction;
        internal double TargetReduction;
        internal double LastUpdate;
        internal double NextEnvironmentSample;

        internal float SyncedCut = -1f;
    }

    private readonly Dictionary<string, State> states = new();
    private ICoreServerAPI? sapi;
    private ICoreClientAPI? capi;
    private IServerNetworkChannel? serverChannel;
    private IClientNetworkChannel? clientChannel;
    private RFMechanicsConfig config = new();
    private long serverTick;
    private long lastSentMs;
    private bool clientActive;

    internal bool ClientStanceActive => clientActive;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel(Channel)
            .RegisterMessageType<StonebraceStanceRequest>()
            .RegisterMessageType<StonebraceStanceStatus>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        clientChannel = api.Network.GetChannel(Channel).SetMessageHandler<StonebraceStanceStatus>(OnStatus);
        api.Event.LeaveWorld += ClearClient;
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
            api.Logger.Warning("[rfmechanics] Stonebrace using defaults: {0}", ex.Message);
        }
        ValidateFormula();
        serverChannel = api.Network.GetChannel("rfmechanics:dwarf-stonebrace-v1").SetMessageHandler<StonebraceStanceRequest>(OnRequest);
        api.Event.PlayerDisconnect += Remove;
        api.Event.PlayerJoin += Remove;
        api.Event.PlayerDeath += Death;
        serverTick = api.Event.RegisterGameTickListener(Tick, 100);
    }

    internal bool TryToggle(ICoreClientAPI api)
    {
        EntityPlayer? self = api.World.Player?.Entity;
        if (self?.Alive != true || clientChannel?.Connected != true) return false;
        long now = api.World.ElapsedMilliseconds;
        if (now - lastSentMs < 200) return true;
        lastSentMs = now;
        clientChannel.SendPacket(new StonebraceStanceRequest { Active = !clientActive });
        return true;
    }

    private void OnStatus(StonebraceStanceStatus status)
    {
        clientActive = status.Active;
        capi?.ModLoader.GetModSystem<RaceFeedbackModSystem>().Stonebrace(status.Active, status.Refused, status.Band);
    }

    private void ClearClient()
    {
        clientActive = false;
        lastSentMs = 0;
    }

    private void OnRequest(IServerPlayer player, StonebraceStanceRequest request)
    {
        if (config.EnableDwarfStonebrace && RaceTraits.HasTrait(player, config.DwarfTraitCode))
        {
            EntityPlayer entity = player.Entity;
            if (entity != null && entity.Alive)
            {
                if (!states.TryGetValue(player.PlayerUID, out State value) || value.Self != entity)
                {
                    Remove(player);
                    value = new State
                    {
                        Self = entity,
                        LastUpdate = Now()
                    };
                    states[player.PlayerUID] = value;
                }
                bool active = value.Active;
                double num = (request.Active ? SampleReduction(entity) : 0.0);
                if (request.Active && !active && num <= 0.0)
                {
                    Send(player, active: false, refused: true);
                    return;
                }
                value.Active = request.Active;
                if (value.Active)
                {
                    value.TargetReduction = num;
                    value.Reduction = value.TargetReduction;
                    value.NextEnvironmentSample = Now() + EnvironmentIntervalSeconds();
                    ApplyMovement(value, active: true);
                }
                else
                {
                    value.TargetReduction = 0.0;
                    ApplyMovement(value, active: false);
                }
                value.LastUpdate = Now();
                if (value.Active != active)
                {
                    PlayStanceCue(entity, value.Active);
                }
                Send(player, value.Active, refused: false, (value.Active && !active) ? DwarfStonebraceRules.ActivationBand(num) : 0);
                return;
            }
        }
        Remove(player);
        Send(player, active: false);
    }

    private void PlayStanceCue(EntityPlayer self, bool entering)
    {
        if (sapi == null || !config.DwarfStonebraceFeedbackEnabled)
        {
            return;
        }
        sapi.World.PlaySoundAt(new AssetLocation("game", entering ? "sounds/effect/stonecrush" : "sounds/block/loosestone1"), self, null, randomizePitch: false, 12f, 0.65f);
        if (entering)
        {
            BlockPos blockPos = new BlockPos((int)Math.Floor(self.Pos.X), (int)Math.Floor(self.Pos.Y) - 1, (int)Math.Floor(self.Pos.Z), self.Pos.Dimension);
            if (sapi.World.BlockAccessor.GetBlock(blockPos).BlockId != 0)
            {
                sapi.World.SpawnCubeParticles(blockPos, self.Pos.XYZ, 0.5f, 12);
            }
        }
    }

    private static void SyncCut(State state)
    {
        float num = (float)(Math.Round(state.Reduction / 0.05) * 0.05);
        if (num != state.SyncedCut)
        {
            state.SyncedCut = num;
            state.Self.WatchedAttributes.SetFloat("rfmechanics:stonebrace", num);
        }
    }

    private void Tick(float _)
    {
        if (sapi == null)
        {
            return;
        }
        double num = Now();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer serverPlayer) || !states.TryGetValue(serverPlayer.PlayerUID, out State value))
            {
                continue;
            }
            EntityPlayer entity = serverPlayer.Entity;
            if (value.Self != entity || !RaceFeedbackModSystem.HasBehaviorState(entity) || !entity.Alive || !config.EnableDwarfStonebrace || !RaceTraits.HasTrait(serverPlayer, config.DwarfTraitCode))
            {
                Remove(serverPlayer);
                Send(serverPlayer, active: false);
                continue;
            }
            if (value.Active && num >= value.NextEnvironmentSample)
            {
                value.TargetReduction = SampleReduction(entity);
                value.NextEnvironmentSample = num + EnvironmentIntervalSeconds();
            }
            value.Reduction = DwarfStonebraceRules.FadeToward(value.Reduction, value.TargetReduction, MaximumReduction(), num - value.LastUpdate, config.DwarfStonebraceReleaseFadeSeconds);
            value.LastUpdate = num;
            if (config.DwarfStonebraceFeedbackEnabled)
            {
                SyncCut(value);
            }
            if (!value.Active && value.Reduction <= 0.0)
            {
                Remove(serverPlayer);
            }
        }
    }

    internal void Protect(EntityPlayer self, DamageSource source, ref float damage)
    {
        if (sapi != null && config.EnableDwarfStonebrace && IsPhysicalAttack(source) && self.Player is IServerPlayer serverPlayer && states.TryGetValue(serverPlayer.PlayerUID, out State value) && value.Self == self && RaceTraits.HasTrait(serverPlayer, config.DwarfTraitCode))
        {
            damage = DwarfStonebraceRules.ApplyDamage(damage, value.Reduction);
        }
    }

    private double SampleReduction(EntityPlayer self)
    {
        if (sapi == null)
        {
            return 0.0;
        }
        IBlockAccessor blockAccessor = sapi.World.BlockAccessor;
        int num = (int)Math.Floor(self.Pos.X);
        int num2 = (int)Math.Floor(self.Pos.Y);
        int num3 = (int)Math.Floor(self.Pos.Z);
        BlockPos pos = new BlockPos(num, num2, num3, self.Pos.Dimension);
        if (!IsLoadedInBounds(blockAccessor, pos) || blockAccessor.GetLightLevel(pos, EnumLightLevelType.TimeOfDaySunLight) >= config.DwarfStonebraceSunlightThreshold)
        {
            return 0.0;
        }
        int num4 = Math.Clamp(config.DwarfStonebraceEnclosureScanDistance, 3, 8);
        int[] array = new int[Directions.Length];
        double[] array2 = new double[Directions.Length];
        for (int i = 0; i < Directions.Length; i++)
        {
            (int, int, int) tuple = Directions[i];
            for (int j = 1; j <= num4; j++)
            {
                BlockPos blockPos = new BlockPos(num + tuple.Item1 * j, num2 + tuple.Item2 * j, num3 + tuple.Item3 * j, self.Pos.Dimension);
                if (!IsLoadedInBounds(blockAccessor, blockPos))
                {
                    return 0.0;
                }
                Block blockRaw = blockAccessor.GetBlockRaw(blockPos.X, blockPos.InternalY, blockPos.Z);
                if (blockRaw != null)
                {
                    double num5 = DwarfStonebraceRules.StoneWeight(blockRaw.Code?.Path ?? string.Empty, blockRaw.BlockMaterial == EnumBlockMaterial.Ore, blockRaw.BlockMaterial == EnumBlockMaterial.Stone, config.DwarfStonebraceStoneCodePrefixes, config.DwarfStonebracePlacedStoneWeight);
                    if (!(num5 <= 0.0))
                    {
                        array[i] = j;
                        array2[i] = num5;
                        break;
                    }
                }
            }
        }
        int terrainMapheightAt = blockAccessor.GetTerrainMapheightAt(pos);
        double depth = ((terrainMapheightAt > 0) ? DwarfStonebraceRules.SurfaceDepthFraction(num2, terrainMapheightAt, config.DwarfStonebraceFullDepthBlocks) : 0.0);
        double enclosure = DwarfStonebraceRules.EnclosureFraction(array, array2, 2, num4, 4);
        return DwarfStonebraceRules.Reduction(depth, enclosure, config.DwarfStonebraceBase, config.DwarfStonebraceEnclosureWeight, config.DwarfStonebraceDepthWeight, MaximumReduction());
    }

    private static bool IsLoadedInBounds(IBlockAccessor accessor, BlockPos pos) =>
        pos.X >= 0 && pos.X < accessor.MapSizeX && pos.Y >= 0 && pos.Y < accessor.MapSizeY && pos.Z >= 0 && pos.Z < accessor.MapSizeZ
        && accessor.GetChunkAtBlockPos(pos) != null;

    private bool IsPhysicalAttack(DamageSource source) => DwarfStonebraceRules.IsPhysicalAttack(
        source.Type is EnumDamageType.BluntAttack or EnumDamageType.PiercingAttack or EnumDamageType.SlashingAttack,
        (source.Source is EnumDamageSource.Entity or EnumDamageSource.Player) && source.GetCauseEntity() != null);

    private void ValidateFormula()
    {
        RFMechanicsConfig rFMechanicsConfig = new RFMechanicsConfig();
        config.DwarfStonebraceBase = Finite(config.DwarfStonebraceBase, rFMechanicsConfig.DwarfStonebraceBase, 0.0, 0.6);
        config.DwarfStonebraceEnclosureWeight = Finite(config.DwarfStonebraceEnclosureWeight, rFMechanicsConfig.DwarfStonebraceEnclosureWeight, 0.0, 0.6);
        config.DwarfStonebraceDepthWeight = Finite(config.DwarfStonebraceDepthWeight, rFMechanicsConfig.DwarfStonebraceDepthWeight, 0.0, 0.6);
        config.DwarfStonebracePlacedStoneWeight = Finite(config.DwarfStonebracePlacedStoneWeight, rFMechanicsConfig.DwarfStonebracePlacedStoneWeight, 0.0, 1.0);
        if (config.DwarfStonebraceFullDepthBlocks < 1)
        {
            config.DwarfStonebraceFullDepthBlocks = rFMechanicsConfig.DwarfStonebraceFullDepthBlocks;
        }
    }

    private static double Finite(double value, double fallback, double min, double max)
    {
        return Math.Clamp(double.IsFinite(value) ? value : fallback, min, max);
    }

    private double MaximumReduction() => Math.Clamp(config.DwarfStonebraceMaximumDamageReduction, 0, 0.60);
    private double EnvironmentIntervalSeconds() => Math.Clamp(config.DwarfStonebraceEnvironmentIntervalMilliseconds, 100, 10000) / 1000.0;
    private double Now() => sapi!.World.ElapsedMilliseconds / 1000.0;

    private void ApplyMovement(State state, bool active)
    {
        if (!active) { state.Self.Stats.Remove("walkspeed", MovementStat); return; }
        state.Self.Stats.Set("walkspeed", MovementStat, (float)Math.Clamp(config.DwarfStonebraceMovementFactor, 0, 1) - 1f);
    }

    private void Send(IServerPlayer player, bool active, bool refused = false, int band = 0)
    {
        serverChannel?.SendPacket(new StonebraceStanceStatus
        {
            Active = active,
            Refused = refused,
            Band = band
        }, player);
    }

    private void Death(IServerPlayer player, DamageSource _)
    {
        Remove(player);
        Send(player, false);
    }

    private void Remove(IServerPlayer player)
    {
        ClearEntity(player.Entity);
        if (states.Remove(player.PlayerUID, out State value))
        {
            ClearEntity(value.Self);
        }
    }

    private static void ClearEntity(EntityPlayer? entity)
    {
        if (entity != null)
        {
            entity.Stats.Remove("walkspeed", "rf-dwarf-stonebrace");
            if (entity.WatchedAttributes.HasAttribute("rfmechanics:stonebrace"))
            {
                entity.WatchedAttributes.RemoveAttribute("rfmechanics:stonebrace");
            }
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(serverTick);
            sapi.Event.PlayerDisconnect -= Remove;
            sapi.Event.PlayerJoin -= Remove;
            sapi.Event.PlayerDeath -= Death;
            foreach (State value in states.Values)
            {
                ClearEntity(value.Self);
            }
        }
        if (capi != null)
        {
            capi.Event.LeaveWorld -= ClearClient;
        }
        states.Clear();
        ClearClient();
        base.Dispose();
    }
}
