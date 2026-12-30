using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfLeafRustleModSystem : ModSystem
{
    private sealed class Track
    {
        public double X;

        public double Y;

        public double Z;

        public double SampledAt;

        public double RustledAt = double.NegativeInfinity;
    }

    private const string Channel = "rfmechanics:elf-rustle-v1";

    private const int TickMs = 100;

    private const double HearingRange = 16.0;

    private const float SoundRange = 16f;

    private const float SoundVolume = 0.5f;

    private const double MovingBlocksPerSecond = 0.3;

    private const double ChestHeight = 0.9;

    private const int SoundVariants = 5;

    private static readonly string[] SoundPaths = new string[5] { "sounds/walk/inside/leafy/bushrustle1", "sounds/walk/inside/leafy/bushrustle2", "sounds/walk/inside/leafy/bushrustle3", "sounds/walk/inside/leafy/bushrustle4", "sounds/walk/inside/leafy/bushrustle5" };

    private readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();

    private readonly List<IServerPlayer> hearers = new List<IServerPlayer>();

    private readonly BlockPos probe = new BlockPos(0);

    private ICoreServerAPI? sapi;

    private ICoreClientAPI? capi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long tickId;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-rustle-v1").RegisterMessageType<ElfRustleMessage>();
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
            api.Logger.Warning("[rfmechanics] Leaf rustle defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-rustle-v1");
        api.Event.PlayerDisconnect += Forget;
        api.Event.PlayerDeath += OnDeath;
        tickId = api.Event.RegisterGameTickListener(OnTick, 100);
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel("rfmechanics:elf-rustle-v1").SetMessageHandler<ElfRustleMessage>(OnRustle);
    }

    private void Forget(IServerPlayer player)
    {
        tracks.Remove(player.PlayerUID);
    }

    private void OnDeath(IServerPlayer player, DamageSource source)
    {
        tracks.Remove(player.PlayerUID);
    }

    private void OnTick(float dt)
    {
        if (sapi == null || server == null || !config.EnableElfLeafRustle)
        {
            return;
        }
        double num = (double)sapi.World.ElapsedMilliseconds / 1000.0;
        double intervalSeconds = Math.Clamp(double.IsFinite(config.ElfLeafRustleSeconds) ? config.ElfLeafRustleSeconds : 0.6, 0.1, 30.0);
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (!(allOnlinePlayers[i] is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: var entity } serverPlayer))
            {
                continue;
            }
            if (entity != null && entity.Alive)
            {
                PlayerRaceBehavior? behavior = entity.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Elf)
                {
                    EntityPos pos = entity.Pos;
                    if (!tracks.TryGetValue(serverPlayer.PlayerUID, out Track value))
                    {
                        tracks[serverPlayer.PlayerUID] = new Track
                        {
                            X = pos.X,
                            Y = pos.Y,
                            Z = pos.Z,
                            SampledAt = num
                        };
                        continue;
                    }
                    double num2 = num - value.SampledAt;
                    if (!(num2 <= 0.0))
                    {
                        double num3 = pos.X - value.X;
                        double num4 = pos.Y - value.Y;
                        double num5 = pos.Z - value.Z;
                        value.X = pos.X;
                        value.Y = pos.Y;
                        value.Z = pos.Z;
                        value.SampledAt = num;
                        if (ElfLeafRustleRules.IsMoving(num3 / num2, num4 / num2, num5 / num2, 0.3) && ElfLeafRustleRules.CooldownElapsed(value.RustledAt, num, intervalSeconds) && InBranchyLeaves(entity))
                        {
                            value.RustledAt = num;
                            Broadcast(serverPlayer, new ElfRustleMessage
                            {
                                EntityId = entity.EntityId,
                                X = pos.X,
                                Y = pos.Y + 0.9,
                                Z = pos.Z
                            });
                        }
                    }
                    continue;
                }
            }
            tracks.Remove(serverPlayer.PlayerUID);
        }
    }

    private bool InBranchyLeaves(Entity entity)
    {
        EntityPos pos = entity.Pos;
        IBlockAccessor blockAccessor = sapi.World.BlockAccessor;
        probe.Set((int)Math.Floor(pos.X), (int)Math.Floor(pos.Y), (int)Math.Floor(pos.Z));
        probe.dimension = pos.Dimension;
        if (TreeBlockClassifier.IsBranchFoliagePath(blockAccessor.GetBlock(probe).Code?.Path))
        {
            return true;
        }
        probe.Y++;
        return TreeBlockClassifier.IsBranchFoliagePath(blockAccessor.GetBlock(probe).Code?.Path);
    }

    private void Broadcast(IServerPlayer elf, ElfRustleMessage message)
    {
        hearers.Clear();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: var entity } serverPlayer)
            {
                EntityPos entityPos = entity?.Pos;
                if (entityPos != null && entityPos.Dimension == elf.Entity.Pos.Dimension && ElfLeafRustleRules.InHearingRange(entityPos.X - message.X, entityPos.Y - message.Y, entityPos.Z - message.Z, 16.0))
                {
                    hearers.Add(serverPlayer);
                }
            }
        }
        if (hearers.Count > 0)
        {
            server.SendPacket(message, hearers.ToArray());
        }
    }

    private void OnRustle(ElfRustleMessage message)
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config;
        if (capi != null && (rFMechanicsConfig == null || rFMechanicsConfig.EnableElfLeafRustle))
        {
            IClientWorldAccessor world = capi.World;
            int num = ElfLeafRustleRules.PickIndex(world.ElapsedMilliseconds + message.EntityId, 5);
            world.PlaySoundAt(new AssetLocation("survival", SoundPaths[num]), message.X, message.Y, message.Z, null, randomizePitch: true, 16f, 0.5f);
            SpawnLeaves(world, message.X, message.Y, message.Z);
        }
    }

    private static void SpawnLeaves(IClientWorldAccessor world, double x, double y, double z)
    {
        world.SpawnParticles(new SimpleParticleProperties
        {
            ParticleModel = EnumParticleModel.Quad,
            Color = ColorUtil.ToRgba(255, 92, 138, 56),
            MinQuantity = 3f,
            AddQuantity = 3f,
            MinPos = new Vec3d(x - 0.35, y - 0.4, z - 0.35),
            AddPos = new Vec3d(0.7, 0.8, 0.7),
            MinVelocity = new Vec3f(-0.15f, -0.08f, -0.15f),
            AddVelocity = new Vec3f(0.3f, 0.05f, 0.3f),
            MinSize = 0.12f,
            MaxSize = 0.22f,
            LifeLength = 0.8f,
            addLifeLength = 0.6f,
            GravityEffect = 0.1f,
            WithTerrainCollision = false,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f)
        });
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.PlayerDisconnect -= Forget;
            sapi.Event.PlayerDeath -= OnDeath;
            sapi.Event.UnregisterGameTickListener(tickId);
        }
        tracks.Clear();
        base.Dispose();
    }
}
