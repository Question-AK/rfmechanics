using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class ElfMoveSong : ModSystem
{
    private sealed class Mark
    {
        public BlockPos Pos;

        public int BlockId;

        public long ExpiresMs;

        public int Reach = 1;
    }

    private sealed class PendingSong
    {
        public BlockPos Sung;

        public int Face;

        public BlockPos? Destination;
    }

    internal const string Channel = "rfmechanics:elf-move-song-v1";

    private const int WatchIntervalMs = 250;

    private const double DefaultMarkSeconds = 60.0;

    private readonly Dictionary<string, Mark> marks = new Dictionary<string, Mark>();

    private readonly Dictionary<string, PendingSong> pending = new Dictionary<string, PendingSong>();

    private ICoreServerAPI? sapi;

    private IServerNetworkChannel? server;

    private RFMechanicsConfig config = new RFMechanicsConfig();

    private long watchTickId;

    private ElfWoodHarvest? Harvest => sapi?.ModLoader.GetModSystem<ElfWoodHarvest>();

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:elf-move-song-v1").RegisterMessageType<ElfMoveSongMessage>();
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
            api.Logger.Warning("[rfmechanics] Elf move song defaults: {0}", ex.Message);
        }
        server = api.Network.GetChannel("rfmechanics:elf-move-song-v1");
        ElfWoodHarvest.SongStarted += OnSongStarted;
        ElfWoodHarvest.SongStopped += OnSongStopped;
        ElfWoodHarvest.MoveSongSeconds = SongSecondsFor;
        api.Event.PlayerDisconnect += Forget;
        api.Event.PlayerDeath += OnDeath;
        watchTickId = api.Event.RegisterGameTickListener((float _) =>
        {
            WatchMarks();
        }, 250);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            ElfWoodHarvest.SongStarted -= OnSongStarted;
            ElfWoodHarvest.SongStopped -= OnSongStopped;
            ElfWoodHarvest.MoveSongSeconds = null;
            sapi.Event.PlayerDisconnect -= Forget;
            sapi.Event.PlayerDeath -= OnDeath;
            if (watchTickId != 0L)
            {
                sapi.Event.UnregisterGameTickListener(watchTickId);
            }
        }
        marks.Clear();
        pending.Clear();
        base.Dispose();
    }

    private void OnSongStarted(IServerPlayer player)
    {
        pending.Remove(player.PlayerUID);
        ElfSongSite elfSongSite = ElfWoodHarvest.SiteOf(player);
        if (config.EnableElfMoveSong && elfSongSite != null && elfSongSite.Action == ElfSongAction.Move && ElfSongFlowRules.IsValidFace(elfSongSite.Face))
        {
            BlockPos blockPos = elfSongSite.Log.AddCopy(BlockFacing.ALLFACES[elfSongSite.Face]);
            PendingSong pendingSong = new PendingSong
            {
                Sung = elfSongSite.Log.Copy(),
                Face = elfSongSite.Face
            };
            marks.TryGetValue(player.PlayerUID, out Mark value);
            bool flag = value != null && InReach(value, blockPos);
            if (flag)
            {
                pendingSong.Destination = blockPos;
            }
            Send(player, value, flag ? blockPos : null);
            pending[player.PlayerUID] = pendingSong;
        }
    }

    private double? SongSecondsFor(IServerPlayer player, ElfSongSite site)
    {
        if (!config.EnableElfMoveSong || site.Action != ElfSongAction.Move || !ElfSongFlowRules.IsValidFace(site.Face))
        {
            return null;
        }
        BlockPos target = site.Log.AddCopy(BlockFacing.ALLFACES[site.Face]);
        Mark value;
        return ElfMoveSongRules.SongSeconds(marks.TryGetValue(player.PlayerUID, out value) && InReach(value, target), config.ElfMoveSongMarkSongSeconds, config.ElfMoveSongMoveSongSeconds);
    }

    private void OnSongStopped(IServerPlayer player)
    {
        if (pending.TryGetValue(player.PlayerUID, out PendingSong value) && value.Destination != null)
        {
            Send(player, marks.TryGetValue(player.PlayerUID, out Mark value2) ? value2 : null, null);
        }
    }

    internal bool Complete(IServerPlayer player, BlockSelection blockSel)
    {
        if (sapi == null || !config.EnableElfMoveSong)
        {
            return true;
        }
        if (!pending.Remove(player.PlayerUID, out PendingSong value) || !value.Sung.Equals(blockSel.Position) || value.Face != blockSel.Face.Index)
        {
            Falter(player);
            return false;
        }
        if (value.Destination == null)
        {
            SetMark(player, blockSel.Position);
            return true;
        }
        ElfMoveReason elfMoveReason = ((!marks.TryGetValue(player.PlayerUID, out Mark value2)) ? ElfMoveReason.Silent : TryMove(player, value2, value.Destination));
        if (elfMoveReason == ElfMoveReason.None)
        {
            ClearMark(player);
            sapi.ModLoader.GetModSystem<ElfSongSignModSystem>()?.Announce(player, value.Destination, value.Face);
            return false;
        }
        Send(player, value2, null, elfMoveReason, value.Sung);
        Falter(player);
        return false;
    }

    private ElfMoveReason CanMove(IServerPlayer player, Mark mark, BlockPos destination)
    {
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos pos = mark.Pos;
        if (config.ElfSongStanceOnly)
        {
            ElfWatchfulnessModSystem modSystem = sapi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>();
            if (modSystem == null || !modSystem.InStance(player))
            {
                return ElfMoveReason.Silent;
            }
        }
        if (!InReach(mark, destination))
        {
            return ElfMoveReason.OutOfReach;
        }
        if (blockAccessor.GetChunkAtBlockPos(pos) == null)
        {
            return ElfMoveReason.Silent;
        }
        Block block = blockAccessor.GetBlock(pos);
        bool flag = TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path);
        if (block.Id != mark.BlockId || (!flag && !TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path)))
        {
            return ElfMoveReason.NotLiving;
        }
        if (world.Claims.TestAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak) != EnumWorldAccessResponse.Granted)
        {
            return ElfMoveReason.Claimed;
        }
        ElfMoveReason elfMoveReason = SpotOpen(player, block, destination);
        if (elfMoveReason != ElfMoveReason.None)
        {
            return elfMoveReason;
        }
        if (flag)
        {
            return ElfMoveReason.None;
        }
        ElfWoodHarvest.SongTree songTree = Harvest?.ReadSongTree(pos);
        if (songTree != null && Harvest.SongSpent(songTree))
        {
            return ElfMoveReason.SongSpent;
        }
        return ElfMoveReason.None;
    }

    private ElfMoveReason SpotOpen(IServerPlayer player, Block log, BlockPos destination)
    {
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        if (blockAccessor.GetChunkAtBlockPos(destination) == null)
        {
            return ElfMoveReason.Silent;
        }
        if (world.Claims.TestAccess(player, destination, EnumBlockAccessFlags.BuildOrBreak) != EnumWorldAccessResponse.Granted)
        {
            return ElfMoveReason.Claimed;
        }
        ElfMoveSpot elfMoveSpot = SpotAt(blockAccessor, destination, log);
        ElfMoveReason elfMoveReason = ElfMoveSongRules.SpotReason(elfMoveSpot);
        if (elfMoveReason != ElfMoveReason.None)
        {
            return elfMoveReason;
        }
        if (elfMoveSpot == ElfMoveSpot.Leaves)
        {
            if (!ClearOfEntities(world, log, destination))
            {
                return ElfMoveReason.CannotPlace;
            }
            return ElfMoveReason.None;
        }
        string failureCode = string.Empty;
        if (!log.CanPlaceBlock(world, player, new BlockSelection
        {
            Position = destination,
            Face = BlockFacing.ALLFACES[0]
        }, ref failureCode))
        {
            return ElfMoveReason.CannotPlace;
        }
        return ElfMoveReason.None;
    }

    internal ElfFutileReason StartCheck(IServerPlayer player, ElfSongSite site)
    {
        if (sapi == null || !config.EnableElfMoveSong || site.Action != ElfSongAction.Move || !ElfSongFlowRules.IsValidFace(site.Face))
        {
            return ElfFutileReason.None;
        }
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos blockPos = site.Log.AddCopy(BlockFacing.ALLFACES[site.Face]);
        Block block = blockAccessor.GetBlock(site.Log);
        bool flag = TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path) || TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path);
        bool flag2 = !marks.TryGetValue(player.PlayerUID, out Mark value) || !InReach(value, blockPos);
        ElfMoveReason elfMoveReason;
        if (flag2)
        {
            if (flag)
            {
                elfMoveReason = ((world.Claims.TestAccess(player, site.Log, EnumBlockAccessFlags.BuildOrBreak) == EnumWorldAccessResponse.Granted) ? HasLegalMove(site.Log, block) : ElfMoveReason.Claimed);
            }
            else
            {
                elfMoveReason = ElfMoveReason.NotLiving;
            }
        }
        else
        {
            elfMoveReason = CanMove(player, value, blockPos);
        }
        Send(player, marks.TryGetValue(player.PlayerUID, out Mark value2) ? value2 : null, null, elfMoveReason, site.Log);
        bool flag3 = elfMoveReason == ElfMoveReason.None;
        return ElfFutileSongRules.Decide(ElfSongAction.Move, flag2, ElfFutileReason.None, ElfFutileReason.None, flag, flag3, flag3);
    }

    private ElfMoveReason HasLegalMove(BlockPos source, Block log)
    {
        if (TreeBlockClassifier.IsPlacedLogPath(log.Code?.Path))
        {
            return ElfMoveReason.None;
        }
        ElfWoodHarvest.SongTree songTree = Harvest?.ReadSongTree(source);
        if (songTree == null || !Harvest.SongSpent(songTree))
        {
            return ElfMoveReason.None;
        }
        return ElfMoveReason.SongSpent;
    }

    private ElfMoveReason TryMove(IServerPlayer player, Mark mark, BlockPos destination)
    {
        ElfMoveReason elfMoveReason = CanMove(player, mark, destination);
        if (elfMoveReason != ElfMoveReason.None)
        {
            return elfMoveReason;
        }
        IWorldAccessor world = sapi.World;
        IBlockAccessor blockAccessor = world.BlockAccessor;
        BlockPos pos = mark.Pos;
        Block block = blockAccessor.GetBlock(pos);
        ElfWoodHarvest.SongTree songTree = (TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path) ? null : Harvest?.ReadSongTree(pos));
        blockAccessor.SetBlock(block.BlockId, destination);
        if (blockAccessor.GetBlock(destination, 4).BlockId != block.BlockId)
        {
            return ElfMoveReason.CannotPlace;
        }
        blockAccessor.SetBlock(0, pos);
        blockAccessor.TriggerNeighbourBlockUpdate(pos);
        blockAccessor.TriggerNeighbourBlockUpdate(destination);
        world.Logger.Audit("[rfmechanics] Elf move song: {0} moved {1} from {2} to {3}.", player.PlayerName, block.Code, pos, destination);
        if (songTree != null)
        {
            Harvest.SpendSong(songTree, pos, destination);
        }
        return ElfMoveReason.None;
    }

    private static ElfMoveSpot SpotAt(IBlockAccessor blocks, BlockPos destination, Block log)
    {
        if (blocks.GetBlock(destination, 2).Id != 0)
        {
            return ElfMoveSpot.Fluid;
        }
        Block block = blocks.GetBlock(destination, 4);
        if (block.Id == 0)
        {
            return ElfMoveSpot.Air;
        }
        if (block.BlockMaterial == EnumBlockMaterial.Leaves)
        {
            return ElfMoveSpot.Leaves;
        }
        if (block.BlockMaterial != EnumBlockMaterial.Plant || block.IsLiquid() || !block.IsReplacableBy(log))
        {
            return ElfMoveSpot.Solid;
        }
        return ElfMoveSpot.Plant;
    }

    private static bool ClearOfEntities(IWorldAccessor world, Block log, BlockPos destination)
    {
        Cuboidf[] collisionBoxes = log.GetCollisionBoxes(world.BlockAccessor, destination);
        if (collisionBoxes != null && collisionBoxes.Length != 0)
        {
            return world.GetIntersectingEntities(destination, collisionBoxes, (Entity e) => e.IsInteractable).Length == 0;
        }
        return true;
    }

    internal static bool IsTreeBodyPath(string? path)
    {
        if (!TreeBlockClassifier.IsLivingTrunkPath(path) && (path == null || !path.StartsWith("log-resin", StringComparison.Ordinal)))
        {
            return path?.StartsWith("wildbeehive-inlog-", StringComparison.Ordinal) ?? false;
        }
        return true;
    }

    internal static bool IsGround(Block block)
    {
        if (block.SideSolid[BlockFacing.UP.Index] && block.BlockMaterial != EnumBlockMaterial.Wood)
        {
            return block.BlockMaterial != EnumBlockMaterial.Leaves;
        }
        return false;
    }

    private void SetMark(IServerPlayer player, BlockPos pos)
    {
        double num = ((double.IsFinite(config.ElfMoveSongMarkSeconds) && config.ElfMoveSongMarkSeconds > 0.0) ? config.ElfMoveSongMarkSeconds : 60.0);
        Block block = sapi.World.BlockAccessor.GetBlock(pos);
        Mark mark = new Mark
        {
            Pos = pos.Copy(),
            BlockId = block.Id,
            ExpiresMs = sapi.World.ElapsedMilliseconds + (long)(num * 1000.0),
            Reach = (TreeBlockClassifier.IsPlacedLogPath(block.Code?.Path) ? PlacedReach(pos) : (Harvest?.ReadSongTree(pos)?.Reach ?? 1))
        };
        marks[player.PlayerUID] = mark;
        Send(player, mark, null);
    }

    private int PlacedReach(BlockPos pos)
    {
        return ElfMoveSongRules.PlacedReach(ElfSeasons.Effective(config, sapi.World, pos), config.ElfMoveSongPlacedReachSpring, config.ElfMoveSongPlacedReachSummer, config.ElfMoveSongPlacedReachAutumn, config.ElfMoveSongPlacedReachWinter);
    }

    private void ClearMark(IServerPlayer player)
    {
        if (marks.Remove(player.PlayerUID))
        {
            Send(player, null, null);
        }
    }

    private void Forget(IServerPlayer player)
    {
        marks.Remove(player.PlayerUID);
        pending.Remove(player.PlayerUID);
    }

    private void OnDeath(IServerPlayer player, DamageSource source)
    {
        ClearMark(player);
    }

    private void WatchMarks()
    {
        if (marks.Count == 0 || sapi == null)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        ElfWatchfulnessModSystem modSystem = sapi.ModLoader.GetModSystem<ElfWatchfulnessModSystem>();
        foreach (KeyValuePair<string, Mark> item in marks.ToList())
        {
            if (sapi.World.PlayerByUid(item.Key) is IServerPlayer { ConnectionState: not EnumClientState.Offline } serverPlayer)
            {
                if (elapsedMilliseconds < item.Value.ExpiresMs)
                {
                    EntityPlayer entity = serverPlayer.Entity;
                    if (entity != null && entity.Alive && (!config.ElfSongStanceOnly || (modSystem != null && modSystem.InStance(serverPlayer))) && sapi.World.BlockAccessor.GetBlock(item.Value.Pos).Id == item.Value.BlockId)
                    {
                        continue;
                    }
                }
                ClearMark(serverPlayer);
            }
            else
            {
                marks.Remove(item.Key);
            }
        }
    }

    private static bool InReach(Mark mark, BlockPos target)
    {
        if (mark.Pos.dimension == target.dimension)
        {
            return ElfMoveSongRules.InReach(mark.Pos.X, mark.Pos.Y, mark.Pos.Z, target.X, target.Y, target.Z, mark.Reach);
        }
        return false;
    }

    private void Falter(IServerPlayer player)
    {
        sapi?.ModLoader.GetModSystem<ElfSongVoiceModSystem>()?.Falter(player);
    }

    private void Send(IServerPlayer player, Mark? mark, BlockPos? ghost, ElfMoveReason reason = ElfMoveReason.None, BlockPos? hint = null)
    {
        if (server != null && player.ConnectionState == EnumClientState.Playing)
        {
            bool flag = hint != null && ElfMoveSongRules.LangKey(reason) != null;
            ElfMoveSongMessage elfMoveSongMessage = new ElfMoveSongMessage
            {
                HasMark = (mark != null),
                HasGhost = (ghost != null),
                Reason = (int)(flag ? reason : ElfMoveReason.None)
            };
            if (flag)
            {
                elfMoveSongMessage.HintX = hint.X;
                elfMoveSongMessage.HintY = hint.Y;
                elfMoveSongMessage.HintZ = hint.Z;
            }
            if (mark != null)
            {
                elfMoveSongMessage.MarkX = mark.Pos.X;
                elfMoveSongMessage.MarkY = mark.Pos.Y;
                elfMoveSongMessage.MarkZ = mark.Pos.Z;
                elfMoveSongMessage.Dimension = mark.Pos.dimension;
            }
            if (ghost != null)
            {
                elfMoveSongMessage.GhostX = ghost.X;
                elfMoveSongMessage.GhostY = ghost.Y;
                elfMoveSongMessage.GhostZ = ghost.Z;
            }
            server.SendPacket(elfMoveSongMessage, player);
        }
    }
}
