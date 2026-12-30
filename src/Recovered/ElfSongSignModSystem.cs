using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfSongSignModSystem : ModSystem
{
    private sealed class Glow
    {
        public BlockPos Pos;

        public long StartMs;
    }

    private sealed class ScarFace
    {
        public BlockPos Pos;

        public BlockFacing Face;
    }

    private const string Channel = "rfmechanics:elf-song-sign-v1";

    private const string ScarPath = "barkscar";

    private const int GlowSlotId = 41101;

    private const int TickMs = 100;

    private const double GlowSeconds = 2.0;

    private const int GlowPeakAlpha = 64;

    private const int SignFlecks = 16;

    private const int RefusalFlecks = 6;

    private const int ScanIntervalMs = 2500;

    private const int ShimmerIntervalMs = 500;

    private const int MaxShimmerFaces = 12;

    private const int MaxShimmerRadius = 16;

    private readonly List<Glow> glows = new List<Glow>();

    private readonly List<ScarFace> scars = new List<ScarFace>();

    private readonly Dictionary<int, bool> trunkById = new Dictionary<int, bool>();

    private readonly List<BlockPos> glowPositions = new List<BlockPos>();

    private readonly List<int> glowColors = new List<int>();

    private ICoreServerAPI? sapi;

    private ICoreClientAPI? capi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long tickId;

    private long nextScanMs;

    private long nextShimmerMs;

    private bool glowShown;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-song-sign-v1").RegisterMessageType<ElfSongSignMessage>();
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
            api.Logger.Warning("[rfmechanics] Elf song sign defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-song-sign-v1");
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel("rfmechanics:elf-song-sign-v1").SetMessageHandler<ElfSongSignMessage>(OnSign);
        tickId = api.Event.RegisterGameTickListener(OnTick, 100);
        api.Event.LeaveWorld += Clear;
    }

    internal void Announce(IServerPlayer singer, BlockPos pos, int face)
    {
        if (sapi == null || server == null || !config.EnableElfSongSign)
        {
            return;
        }
        List<IServerPlayer> list = new List<IServerPlayer> { singer };
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer serverPlayer && serverPlayer != singer && serverPlayer.ConnectionState == EnumClientState.Playing && serverPlayer.Entity != null && ElfSongVoiceRules.InRange(serverPlayer.Entity.Pos.X - (double)pos.X, serverPlayer.Entity.Pos.Y - (double)pos.Y, serverPlayer.Entity.Pos.Z - (double)pos.Z, config.ElfSongHearRange))
            {
                list.Add(serverPlayer);
            }
        }
        server.SendPacket(new ElfSongSignMessage
        {
            X = pos.X,
            Y = pos.Y,
            Z = pos.Z,
            Face = face
        }, list.ToArray());
    }

    private void OnSign(ElfSongSignMessage message)
    {
        if (capi != null)
        {
            RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
            if ((rFMechanicsConfig == null || rFMechanicsConfig.EnableElfSongSign) && ElfSongFlowRules.IsValidFace(message.Face))
            {
                BlockPos pos = new BlockPos(message.X, message.Y, message.Z);
                SpawnFlecks(pos, BlockFacing.ALLFACES[message.Face], 16, 200, 2f);
                glows.Add(new Glow
                {
                    Pos = pos,
                    StartMs = capi.World.ElapsedMilliseconds
                });
            }
        }
    }

    internal void Refuse(BlockPos pos, int face)
    {
        if (capi != null)
        {
            RFMechanicsConfig? rFMechanicsConfig = RFMechanicsModSystem.Config;
            if ((rFMechanicsConfig == null || rFMechanicsConfig.EnableElfSongSign) && ElfSongFlowRules.IsValidFace(face))
            {
                SpawnFlecks(pos, BlockFacing.ALLFACES[face], 6, 130, 1.2f, dim: true);
            }
        }
    }

    private void OnTick(float dt)
    {
        if (capi != null)
        {
            long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
            TickGlows(elapsedMilliseconds);
            TickShimmer(elapsedMilliseconds);
        }
    }

    private void TickGlows(long now)
    {
        if (glows.Count == 0 && !glowShown)
        {
            return;
        }
        glowPositions.Clear();
        glowColors.Clear();
        glows.RemoveAll((Glow glow) => (double)(now - glow.StartMs) >= 2000.0);
        foreach (Glow glow in glows)
        {
            if (IsFullCube(glow.Pos))
            {
                double num = (double)(now - glow.StartMs) / 2000.0;
                glowPositions.Add(glow.Pos);
                glowColors.Add(ColorUtil.ToRgba((int)(64.0 * (1.0 - num)), 214, 255, 226));
            }
        }
        IPlayer player = capi.World.Player;
        if (player != null)
        {
            capi.World.HighlightBlocks(player, 41101, glowPositions, glowColors);
        }
        glowShown = glowPositions.Count > 0;
    }

    private bool IsFullCube(BlockPos pos)
    {
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        Block block = blockAccessor.GetBlock(pos);
        Cuboidf[] collisionBoxes = block.GetCollisionBoxes(blockAccessor, pos);
        if (collisionBoxes == null || collisionBoxes.Length != 1)
        {
            return false;
        }
        Cuboidf cuboidf = collisionBoxes[0];
        return ElfSongFlowRules.IsFullCube(block.SideSolid.All, collisionBoxes.Length, cuboidf.X1, cuboidf.Y1, cuboidf.Z1, cuboidf.X2, cuboidf.Y2, cuboidf.Z2);
    }

    private void TickShimmer(long now)
    {
        RFMechanicsConfig rFMechanicsConfig = RFMechanicsModSystem.Config;
        IPlayer player = capi.World.Player;
        int num = ((rFMechanicsConfig != null) ? Math.Clamp(rFMechanicsConfig.ElfSongSignShimmerRadius, 0, 16) : 0);
        if (rFMechanicsConfig != null && rFMechanicsConfig.EnableElfSongSign && num > 0 && player?.Entity != null)
        {
            ElfWatchfulnessModSystem modSystem = capi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>();
            if (modSystem != null && modSystem.InStance(player))
            {
                if (now >= nextScanMs)
                {
                    nextScanMs = now + 2500;
                    ScanScars(player, num);
                }
                if (now < nextShimmerMs)
                {
                    return;
                }
                nextShimmerMs = now + 500;
                {
                    foreach (ScarFace scar in scars)
                    {
                        SpawnFlecks(scar.Pos, scar.Face, 2, 90, 1.6f);
                    }
                    return;
                }
            }
        }
        scars.Clear();
        nextScanMs = 0L;
    }

    private void ScanScars(IPlayer player, int radius)
    {
        scars.Clear();
        IBlockAccessor accessor = capi.World.BlockAccessor;
        BlockPos centre = player.Entity.Pos.AsBlockPos;
        accessor.WalkBlocks(centre.AddCopy(-radius, -radius, -radius), centre.AddCopy(radius, radius, radius), (Block block, int x, int y, int z) =>
        {
            if (scars.Count < 12 && block != null && block.Id != 0 && IsTrunk(block))
            {
                BlockPos blockPos = new BlockPos(x, y, z, centre.dimension);
                Dictionary<int, Block> subDecors = accessor.GetSubDecors(blockPos);
                if (subDecors != null)
                {
                    foreach (KeyValuePair<int, Block> item in subDecors)
                    {
                        if (scars.Count >= 12)
                        {
                            break;
                        }
                        if (!(item.Value?.Code?.Path != "barkscar"))
                        {
                            int face = new DecorBits(item.Key).Face;
                            if (ElfSongFlowRules.IsValidFace(face))
                            {
                                scars.Add(new ScarFace
                                {
                                    Pos = blockPos,
                                    Face = BlockFacing.ALLFACES[face]
                                });
                            }
                        }
                    }
                }
            }
        }, centerOrder: true);
    }

    private bool IsTrunk(Block block)
    {
        if (!trunkById.TryGetValue(block.Id, out var value))
        {
            value = TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path);
            trunkById[block.Id] = value;
        }
        return value;
    }

    private void SpawnFlecks(BlockPos pos, BlockFacing face, int count, int alpha, float lifeSeconds, bool dim = false)
    {
        Vec3f normalf = face.Normalf;
        Vec3d vec3d = new Vec3d((normalf.X != 0f) ? ((double)pos.X + 0.5 + (double)normalf.X * 0.52) : ((double)pos.X + 0.1), (normalf.Y != 0f) ? ((double)pos.Y + 0.5 + (double)normalf.Y * 0.52) : ((double)pos.Y + 0.1), (normalf.Z != 0f) ? ((double)pos.Z + 0.5 + (double)normalf.Z * 0.52) : ((double)pos.Z + 0.1));
        Vec3d maxPos = new Vec3d((normalf.X != 0f) ? vec3d.X : ((double)(pos.X + 1) - 0.1), (normalf.Y != 0f) ? vec3d.Y : ((double)(pos.Y + 1) - 0.1), (normalf.Z != 0f) ? vec3d.Z : ((double)(pos.Z + 1) - 0.1));
        int color = (dim ? ColorUtil.ToRgba(alpha, 150, 150, 150) : ColorUtil.ToRgba(alpha, 226, 255, 232));
        capi.World.SpawnParticles(new SimpleParticleProperties(count, count, color, vec3d, maxPos, new Vec3f(normalf.X * 0.03f, 0.05f, normalf.Z * 0.03f), new Vec3f(normalf.X * 0.08f, 0.12f, normalf.Z * 0.08f), lifeSeconds, 0f, 0.06f, 0.14f, EnumParticleModel.Quad)
        {
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -alpha),
            VertexFlags = ((!dim) ? 140 : 0),
            WithTerrainCollision = false
        });
    }

    private void Clear()
    {
        glows.Clear();
        scars.Clear();
        nextScanMs = 0L;
        glowShown = false;
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(tickId);
            capi.Event.LeaveWorld -= Clear;
        }
        base.Dispose();
    }
}
