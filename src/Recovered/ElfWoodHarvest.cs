using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class ElfWoodHarvest : ModSystem
{
    private sealed class HarvestState
    {
        public BlockPos BasePos;

        public int WoodCount;

        public IMapChunk? MapChunk;

        public WoodHarvestChunkData Data = new WoodHarvestChunkData();

        public bool Pruned;

        public double NowHours;

        public bool RecoveryPaused;

        public WoodHarvestTreeRecord? Record;

        public int DecayedChunkCount;

        public ElfWoodHarvestVerdict Verdict;

        public SongTree? Tree;

        public SongLedger? Ledger;
    }

    internal sealed class SongTree
    {
        public BlockPos? Root;

        public ElfSongScaleRules.TreeRoot? Search;

        public int Logs;

        public int Reach = 1;

        public int LogsPerDay;
    }

    private sealed class SongLedger
    {
        public readonly List<(int X, int Z, IMapChunk Chunk, WoodHarvestChunkData Data)> Columns = new List<(int, int, IMapChunk, WoodHarvestChunkData)>();

        public readonly HashSet<int> Dirty = new HashSet<int>();

        public readonly List<WoodHarvestTreeRecord> FoldedScars = new List<WoodHarvestTreeRecord>();

        public int RootColumn = -1;

        public WoodHarvestTreeRecord? Record;

        public int RecordColumn = -1;

        public void Touch()
        {
            Dirty.Add((Record == null) ? RootColumn : RecordColumn);
        }

        public WoodHarvestTreeRecord Add(BlockPos root)
        {
            Record = new WoodHarvestTreeRecord
            {
                BaseX = root.X,
                BaseY = root.Y,
                BaseZ = root.Z,
                Dimension = root.dimension
            };
            RecordColumn = RootColumn;
            Columns[RootColumn].Data.Trees.Add(Record);
            Dirty.Add(RootColumn);
            return Record;
        }
    }

    private const string Domain = "rfmechanics";

    private const string ScarCode = "barkscar";

    private const int SweepIntervalMs = 300000;

    private const double TargetRange = 16.0;

    private static readonly ItemAxe treeFinder = new ItemAxe();

    private static readonly Dictionary<string, IServerPlayer> singing = new Dictionary<string, IServerPlayer>();

    private static readonly Dictionary<string, ElfSongSite> sites = new Dictionary<string, ElfSongSite>();

    internal static System.Func<IPlayer, double>? HoldMultiplier;

    internal static System.Func<IServerPlayer, ElfSongSite, double?>? MoveSongSeconds;

    private static readonly Dictionary<string, double> songSeconds = new Dictionary<string, double>();

    private const int SongWatchIntervalMs = 500;

    private const double SongStaleGraceSeconds = 2.0;

    private ICoreServerAPI? sapi;

    private Block? scarBlock;

    private long sweepTickId;

    private long songWatchTickId;

    private readonly HashSet<(int cx, int cz)> knownChunks = new HashSet<(int, int)>();

    private const int TreeSearchCap = 2500;

    internal static event Action<IServerPlayer>? SongStarted;

    internal static event Action<IServerPlayer>? SongStopped;

    public override void AssetsFinalize(ICoreAPI api)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableElfTreeSong)
        {
            return;
        }
        int num = 0;
        SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Block block in api.World.Blocks)
        {
            if (!(block?.Code == null) && block.Id != 0 && (TreeBlockClassifier.IsLivingTrunkPath(block.Code.Path) || TreeBlockClassifier.IsPlacedLogPath(block.Code.Path)))
            {
                if (!block.BlockBehaviors.Any((BlockBehavior b) => b is ElfWoodHarvestBehavior))
                {
                    ElfWoodHarvestBehavior value = new ElfWoodHarvestBehavior(block);
                    block.BlockBehaviors = block.BlockBehaviors.Append(value);
                    block.CollectibleBehaviors = block.CollectibleBehaviors.Append(value);
                }
                num++;
                sortedSet.Add(block.Code.Domain);
            }
        }
        api.Logger.Notification("[rfmechanics] ElfWoodHarvest: attached to {0} trunk blocks in domains {1}.", num, string.Join(", ", sortedSet));
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        scarBlock = api.World.GetBlock(new AssetLocation("rfmechanics", "barkscar"));
        if (scarBlock == null)
        {
            api.Logger.Warning("[rfmechanics] ElfWoodHarvest: block {0}:{1} not found; harvests will leave no scar.", "rfmechanics", "barkscar");
        }
        api.Event.ChunkColumnLoaded += OnChunkColumnLoaded;
        api.Event.PlayerDisconnect += RaiseSongStopped;
        sweepTickId = api.Event.RegisterGameTickListener((float _) =>
        {
            SweepKnownChunks();
        }, 300000);
        songWatchTickId = api.Event.RegisterGameTickListener((float _) =>
        {
            ReleaseEndedSongs();
        }, 500);
        RegisterCommand(api);
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.ChunkColumnLoaded -= OnChunkColumnLoaded;
            sapi.Event.PlayerDisconnect -= RaiseSongStopped;
            if (sweepTickId != 0L)
            {
                sapi.Event.UnregisterGameTickListener(sweepTickId);
            }
            if (songWatchTickId != 0L)
            {
                sapi.Event.UnregisterGameTickListener(songWatchTickId);
            }
            singing.Clear();
            sites.Clear();
            songSeconds.Clear();
        }
        base.Dispose();
    }

    internal static void RaiseSongStarted(IServerPlayer player, ElfSongAction action, BlockSelection blockSel)
    {
        RaiseSongStopped(player);
        ElfSongSite elfSongSite = new ElfSongSite(action, blockSel.Position.Copy(), blockSel.Face.Index);
        if (!RefuseFutile(player, elfSongSite))
        {
            singing[player.PlayerUID] = player;
            sites[player.PlayerUID] = elfSongSite;
            double? num = ((action != ElfSongAction.Move) ? ((double?)null) : MoveSongSeconds?.Invoke(player, elfSongSite));
            if (num.HasValue)
            {
                songSeconds[player.PlayerUID] = num.Value;
            }
            else
            {
                songSeconds.Remove(player.PlayerUID);
            }
            SongStarted?.Invoke(player);
        }
    }

    private static bool RefuseFutile(IServerPlayer player, ElfSongSite site)
    {
        RFMechanicsConfig? config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableElfFutileSongSign)
        {
            return false;
        }
        IModLoader modLoader = player.Entity.World.Api.ModLoader;
        if (site.Action switch
        {
            ElfSongAction.Take => modLoader.GetModSystem<ElfWoodHarvest>()?.StartCheck(player, site) ?? ElfFutileReason.None, 
            ElfSongAction.Move => modLoader.GetModSystem<ElfMoveSong>()?.StartCheck(player, site) ?? ElfFutileReason.None, 
            ElfSongAction.Nurture => modLoader.GetModSystem<ElfGrowthSong>()?.StartCheck(player, site) ?? ElfFutileReason.None, 
            _ => ElfFutileReason.None, 
        } == ElfFutileReason.None)
        {
            return false;
        }
        songSeconds[player.PlayerUID] = 0.0;
        modLoader.GetModSystem<ElfSongVoiceModSystem>()?.Falter(player, site);
        return true;
    }

    internal ElfFutileReason StartCheck(IServerPlayer player, ElfSongSite site)
    {
        if (sapi == null || RFMechanicsModSystem.Config == null || site.Action != ElfSongAction.Take)
        {
            return ElfFutileReason.None;
        }
        Block block = sapi.World.BlockAccessor.GetBlock(site.Log);
        if (!TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path))
        {
            return ElfFutileReason.None;
        }
        HarvestState harvestState = Assess(player, site.Log);
        if (harvestState.MapChunk == null)
        {
            return ElfFutileReason.None;
        }
        return ElfFutileSongRules.Decide(ElfSongAction.Take, markPhase: false, ElfFutileSongRules.FromHarvest(harvestState.Verdict, ResolveOutput(sapi.World, block) != null), ElfFutileReason.None, targetIsLiving: true, anyLegalMove: false, moveAllowed: false);
    }

    internal static void RaiseSongStopped(IServerPlayer player)
    {
        if (singing.Remove(player.PlayerUID))
        {
            SongStopped?.Invoke(player);
        }
        sites.Remove(player.PlayerUID);
    }

    internal static ElfSongSite? SiteOf(IServerPlayer player)
    {
        if (!sites.TryGetValue(player.PlayerUID, out ElfSongSite value))
        {
            return null;
        }
        return value;
    }

    private void ReleaseEndedSongs()
    {
        if (singing.Count == 0)
        {
            return;
        }
        foreach (IServerPlayer item in singing.Values.ToList())
        {
            if (SongEnded(item))
            {
                RaiseSongStopped(item);
            }
        }
    }

    private bool SongEnded(IServerPlayer player)
    {
        EntityPlayer entity = player.Entity;
        if (entity == null || !entity.Alive || player.ConnectionState == EnumClientState.Offline)
        {
            return true;
        }
        if (entity.Controls.HandUse != EnumHandInteract.BlockInteract)
        {
            return true;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        IWorldAccessor world = sapi.World;
        if (config != null)
        {
            return HeldSeconds(world, player) > SongHoldSeconds(config, world, player) + 2.0;
        }
        return false;
    }

    internal static double HeldSeconds(IWorldAccessor world, IPlayer player)
    {
        return (double)(world.ElapsedMilliseconds - player.Entity.Controls.UsingBeginMS) / 1000.0;
    }

    internal static double SongHoldSeconds(RFMechanicsConfig cfg, IWorldAccessor world, IPlayer player)
    {
        if (world.Side == EnumAppSide.Client)
        {
            ElfSongVoiceModSystem modSystem = world.Api.ModLoader.GetModSystem<ElfSongVoiceModSystem>();
            if (modSystem != null && modSystem.OwnSongRefused)
            {
                return -1.0;
            }
        }
        double seasonFactor = ElfSeasonRules.HoldFactor(ElfSeasons.Effective(cfg, world, player.Entity.Pos.AsBlockPos), cfg.ElfSongSpringFactor, cfg.ElfSongSummerFactor, cfg.ElfSongAutumnFactor, cfg.ElfSongWinterFactor);
        double num = ElfWoodHarvestRules.HoldSeconds(SongSeconds(cfg, world, player), seasonFactor);
        if (world.Side != EnumAppSide.Server || HoldMultiplier == null)
        {
            return num;
        }
        return num * HoldMultiplier(player);
    }

    private static double SongSeconds(RFMechanicsConfig cfg, IWorldAccessor world, IPlayer player)
    {
        if (world.Side != EnumAppSide.Server || !songSeconds.TryGetValue(player.PlayerUID, out var value))
        {
            return cfg.ElfSongSeconds;
        }
        return value;
    }

    internal void TryHarvest(IServerPlayer player, BlockSelection blockSel, Block block)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        if (HeldSeconds(world, player) < SongHoldSeconds(config, world, player))
        {
            return;
        }
        BlockPos blockPos = blockSel.Position.Copy();
        if (!TreeBlockClassifier.IsLivingTrunkPath(world.BlockAccessor.GetBlock(blockPos).Code?.Path))
        {
            return;
        }
        HarvestState harvestState = Assess(player, blockPos);
        if (harvestState.MapChunk == null)
        {
            return;
        }
        if (harvestState.Verdict != ElfWoodHarvestVerdict.Allowed)
        {
            if (harvestState.Pruned)
            {
                Store(harvestState, config);
            }
            player.SendIngameError("rfmechanics-woodharvest-" + VerdictKey(harvestState.Verdict), Lang.Get("rfmechanics:woodharvest-" + VerdictKey(harvestState.Verdict)));
            return;
        }
        ItemStack itemStack = ResolveOutput(world, block);
        if (itemStack == null)
        {
            world.Logger.Warning("[rfmechanics] ElfWoodHarvest: {0} has no drop and no log-placed-{{wood}}-ud fallback; refusing.", block.Code);
            if (harvestState.Pruned)
            {
                Store(harvestState, config);
            }
            return;
        }
        GiveOutput(world, player, block, blockPos, itemStack);
        harvestState.Ledger?.Touch();
        WoodHarvestTreeRecord woodHarvestTreeRecord = harvestState.Record;
        if (woodHarvestTreeRecord == null)
        {
            woodHarvestTreeRecord = new WoodHarvestTreeRecord
            {
                BaseX = harvestState.BasePos.X,
                BaseY = harvestState.BasePos.Y,
                BaseZ = harvestState.BasePos.Z,
                Dimension = harvestState.BasePos.dimension
            };
            harvestState.Data.Trees.Add(woodHarvestTreeRecord);
        }
        else
        {
            ClearScar(world.BlockAccessor, woodHarvestTreeRecord);
        }
        woodHarvestTreeRecord.LastHarvestHours = harvestState.NowHours;
        woodHarvestTreeRecord.ScarX = blockPos.X;
        woodHarvestTreeRecord.ScarY = blockPos.Y;
        woodHarvestTreeRecord.ScarZ = blockPos.Z;
        woodHarvestTreeRecord.ScarFace = blockSel.Face.Index;
        woodHarvestTreeRecord.HasScar = PaintScar(world.BlockAccessor, blockPos, blockSel.Face);
        if (harvestState.Tree != null)
        {
            Spend(woodHarvestTreeRecord, harvestState.NowHours, config);
        }
        else
        {
            harvestState.Data.Budget = new ChunkScarData
            {
                Count = harvestState.DecayedChunkCount + 1,
                LastWriteHours = harvestState.NowHours,
                FirstWriteHours = ((harvestState.Data.Budget.Count == 0) ? harvestState.NowHours : harvestState.Data.Budget.FirstWriteHours)
            };
        }
        Store(harvestState, config);
        sapi.ModLoader.GetModSystem<ElfSongSignModSystem>()?.Announce(player, blockPos, blockSel.Face.Index);
    }

    internal void CompleteMove(IServerPlayer player, BlockSelection blockSel)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        IWorldAccessor world = sapi.World;
        if (HeldSeconds(world, player) < SongHoldSeconds(config, world, player))
        {
            return;
        }
        string path = world.BlockAccessor.GetBlock(blockSel.Position).Code?.Path;
        if (TreeBlockClassifier.IsLivingTrunkPath(path) || TreeBlockClassifier.IsPlacedLogPath(path))
        {
            ElfMoveSong modSystem = sapi.ModLoader.GetModSystem<ElfMoveSong>();
            if (modSystem == null || modSystem.Complete(player, blockSel))
            {
                sapi.ModLoader.GetModSystem<ElfSongSignModSystem>()?.Announce(player, blockSel.Position, blockSel.Face.Index);
            }
        }
    }

    private HarvestState Assess(IPlayer player, BlockPos harvested)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        IWorldAccessor world = sapi.World;
        SongTree songTree = (config.EnableElfSongScaling ? ReadSongTree(config, world, harvested) : null);
        BlockPos basePos = ((songTree == null) ? FindBase(world.BlockAccessor, harvested) : (songTree.Root ?? harvested.Copy()));
        HarvestState state = new HarvestState
        {
            BasePos = basePos,
            NowHours = world.Calendar.TotalHours,
            Tree = songTree
        };
        state.WoodCount = songTree?.Logs ?? CountTreeWood(world, state.BasePos);
        state.MapChunk = world.BlockAccessor.GetMapChunkAtBlockPos(state.BasePos);
        if (state.MapChunk == null)
        {
            return state;
        }
        state.Ledger = ((songTree?.Search == null) ? null : OpenLedger(songTree.Search, songTree.Search, state.BasePos, state.NowHours, config, null));
        if (state.Ledger != null)
        {
            state.Data = state.Ledger.Columns[state.Ledger.RootColumn].Data;
            state.Pruned = state.Ledger.Dirty.Count > 0;
            state.Record = state.Ledger.Record;
        }
        else
        {
            state.Data = state.MapChunk.GetModdata<WoodHarvestChunkData>("rfmechanics:woodharvest") ?? new WoodHarvestChunkData();
            state.Pruned = PruneExpired(state.Data, state.NowHours, config);
            state.Record = state.Data.Trees.Find((WoodHarvestTreeRecord t) => t.IsTree(state.BasePos));
        }
        state.RecoveryPaused = IsRecoveryPaused(config, state.BasePos);
        state.DecayedChunkCount = (state.RecoveryPaused ? state.Data.Budget.Count : ChunkScarTracker.ComputeDecayed(state.Data.Budget, state.NowHours, config.ElfWoodHarvestChunkRecoverDays * 24.0));
        bool hasUseAccess = world.Claims.TestAccess(player, harvested, EnumBlockAccessFlags.Use) == EnumWorldAccessResponse.Granted;
        if (songTree != null)
        {
            state.Verdict = ElfWoodHarvestRules.EvaluateScaled(hasUseAccess, songTree.Root != null, state.WoodCount, config.ElfWoodHarvestMinTreeBlocks, IsSpent(state.Record, songTree, state.NowHours, config));
            return state;
        }
        state.Verdict = ElfWoodHarvestRules.Evaluate(hasUseAccess, state.WoodCount, state.Record?.LastHarvestHours, state.NowHours, state.DecayedChunkCount, state.RecoveryPaused, config.ElfWoodHarvestMinTreeBlocks, config.ElfWoodHarvestTreeDays, config.ElfWoodHarvestChunkBudget);
        return state;
    }

    private void Store(HarvestState state, RFMechanicsConfig cfg)
    {
        if (state.Ledger != null)
        {
            StoreLedger(state.Ledger, state.NowHours, cfg);
            return;
        }
        StoreOrRemove(state.MapChunk, state.Data, state.NowHours, cfg);
        knownChunks.Add((ChunkScarTracker.ToChunkCoord(state.BasePos.X), ChunkScarTracker.ToChunkCoord(state.BasePos.Z)));
    }

    internal SongTree? ReadSongTree(BlockPos log)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null || !config.EnableElfSongScaling)
        {
            return null;
        }
        return ReadSongTree(config, sapi.World, log);
    }

    private static SongTree ReadSongTree(RFMechanicsConfig cfg, IWorldAccessor world, BlockPos log)
    {
        ElfSongScaleRules.TreeRoot treeRoot = SearchRoot(world.BlockAccessor, log);
        if (treeRoot == null)
        {
            return new SongTree();
        }
        BlockPos blockPos = new BlockPos(treeRoot.X, treeRoot.Y, treeRoot.Z, log.dimension);
        SongTree songTree = ScaleTree(cfg, world, blockPos, CountTreeWood(world, blockPos));
        songTree.Search = treeRoot;
        return songTree;
    }

    private static SongTree ScaleTree(RFMechanicsConfig cfg, IWorldAccessor world, BlockPos root, int logs)
    {
        double season = ElfSeasonRules.HoldFactor(ElfSeasons.Effective(cfg, world, root), cfg.ElfSongScaleSpring, cfg.ElfSongScaleSummer, cfg.ElfSongScaleAutumn, cfg.ElfSongScaleWinter);
        return new SongTree
        {
            Root = root,
            Logs = logs,
            Reach = ElfSongScaleRules.Reach(logs, cfg.ElfSongScaleRefLogs, cfg.ElfSongScaleCapLogs, cfg.ElfSongReachBase, cfg.ElfSongReachMax, season),
            LogsPerDay = ElfSongScaleRules.LogsPerDay(logs, cfg.ElfSongScaleRefLogs, cfg.ElfSongScaleCapLogs, cfg.ElfSongLogsPerDayBase, cfg.ElfSongLogsPerDayMax, season)
        };
    }

    internal bool SongSpent(SongTree tree)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return false;
        }
        if (tree.Search == null || tree.Root == null)
        {
            return true;
        }
        double totalHours = sapi.World.Calendar.TotalHours;
        SongLedger songLedger = OpenLedger(tree.Search, tree.Search, tree.Root, totalHours, config, null);
        if (songLedger != null)
        {
            return IsSpent(songLedger.Record, tree, totalHours, config);
        }
        return false;
    }

    internal void SpendSong(SongTree before, BlockPos source, BlockPos destination)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi != null && config != null && before.Search != null && !(before.Root == null))
        {
            ElfSongScaleRules.TreeRoot treeRoot = SearchRoot(sapi.World.BlockAccessor, destination);
            BlockPos root = ((treeRoot == null) ? before.Root : new BlockPos(treeRoot.X, treeRoot.Y, treeRoot.Z, destination.dimension));
            double totalHours = sapi.World.Calendar.TotalHours;
            SongLedger songLedger = OpenLedger(before.Search, treeRoot ?? before.Search, root, totalHours, config, source);
            if (songLedger != null)
            {
                songLedger.Touch();
                Spend(songLedger.Record ?? songLedger.Add(root), totalHours, config);
                StoreLedger(songLedger, totalHours, config);
            }
        }
    }

    private SongLedger? OpenLedger(ElfSongScaleRules.TreeRoot owner, ElfSongScaleRules.TreeRoot settle, BlockPos root, double nowHours, RFMechanicsConfig cfg, BlockPos? moved)
    {
        IBlockAccessor blockAccessor = sapi.World.BlockAccessor;
        KeyValuePair<int, int> keyValuePair = new KeyValuePair<int, int>(ChunkScarTracker.ToChunkCoord(root.X), ChunkScarTracker.ToChunkCoord(root.Z));
        List<KeyValuePair<int, int>> list = owner.Columns(ChunkScarTracker.ToChunkCoord);
        if (!list.Contains(keyValuePair))
        {
            list.Add(keyValuePair);
        }
        SongLedger songLedger = new SongLedger();
        foreach (KeyValuePair<int, int> item3 in list)
        {
            IMapChunk mapChunk = blockAccessor.GetMapChunk(item3.Key, item3.Value);
            if (mapChunk != null)
            {
                if (item3.Equals(keyValuePair))
                {
                    songLedger.RootColumn = songLedger.Columns.Count;
                }
                songLedger.Columns.Add((item3.Key, item3.Value, mapChunk, mapChunk.GetModdata<WoodHarvestChunkData>("rfmechanics:woodharvest") ?? new WoodHarvestChunkData()));
            }
        }
        if (songLedger.RootColumn < 0)
        {
            return null;
        }
        List<(WoodHarvestTreeRecord, int)> list2 = new List<(WoodHarvestTreeRecord, int)>();
        for (int i = 0; i < songLedger.Columns.Count; i++)
        {
            foreach (WoodHarvestTreeRecord tree in songLedger.Columns[i].Data.Trees)
            {
                if (tree.Dimension == root.dimension && owner.Owns(tree.BaseX, tree.BaseY, tree.BaseZ, ElfMoveSong.IsTreeBodyPath(blockAccessor.GetBlock(tree.BasePos).Code?.Path)))
                {
                    list2.Add((tree, i));
                }
            }
        }
        if (list2.Count > 0)
        {
            int num = Math.Max(0, list2.FindIndex(((WoodHarvestTreeRecord Record, int Column) f) => settle.InBand(f.Record.BaseX, f.Record.BaseY, f.Record.BaseZ)));
            (WoodHarvestTreeRecord, int) tuple = list2[num];
            WoodHarvestTreeRecord item = tuple.Item1;
            int num2 = tuple.Item2;
            for (int num3 = 0; num3 < list2.Count; num3++)
            {
                if (num3 != num)
                {
                    WoodHarvestTreeRecord item2 = list2[num3].Item1;
                    ElfSongScaleRules.Fold(item.WindowStartHours, item.LogsUsed, item2.WindowStartHours, item2.LogsUsed, nowHours, cfg.ElfSongBudgetWindowHours, out var newStartHours, out var newUsed);
                    item.WindowStartHours = newStartHours;
                    item.LogsUsed = newUsed;
                    item.LastHarvestHours = Math.Max(item.LastHarvestHours, item2.LastHarvestHours);
                    songLedger.FoldedScars.Add(item2);
                    songLedger.Columns[list2[num3].Item2].Data.Trees.Remove(item2);
                    songLedger.Dirty.Add(list2[num3].Item2);
                    songLedger.Dirty.Add(num2);
                }
            }
            if (!settle.InBand(item.BaseX, item.BaseY, item.BaseZ))
            {
                songLedger.Columns[num2].Data.Trees.Remove(item);
                songLedger.Dirty.Add(num2);
                WoodHarvestTreeRecord woodHarvestTreeRecord = item;
                WoodHarvestTreeRecord woodHarvestTreeRecord2 = item;
                int x = root.X;
                int y = root.Y;
                int z = root.Z;
                item.BaseX = x;
                woodHarvestTreeRecord.BaseY = y;
                woodHarvestTreeRecord2.BaseZ = z;
                num2 = songLedger.RootColumn;
                songLedger.Columns[num2].Data.Trees.Add(item);
                songLedger.Dirty.Add(num2);
            }
            if (moved != null && item.HasScar && item.ScarPos.Equals(moved))
            {
                ClearScar(blockAccessor, item);
                songLedger.Dirty.Add(num2);
            }
            songLedger.Record = item;
            songLedger.RecordColumn = num2;
        }
        for (int num4 = 0; num4 < songLedger.Columns.Count; num4++)
        {
            if (PruneExpired(songLedger.Columns[num4].Data, nowHours, cfg))
            {
                songLedger.Dirty.Add(num4);
            }
        }
        if (songLedger.Record != null && !songLedger.Columns[songLedger.RecordColumn].Data.Trees.Contains(songLedger.Record))
        {
            songLedger.Record = null;
            songLedger.RecordColumn = -1;
        }
        return songLedger;
    }

    private void StoreLedger(SongLedger ledger, double nowHours, RFMechanicsConfig cfg)
    {
        foreach (WoodHarvestTreeRecord foldedScar in ledger.FoldedScars)
        {
            ClearScar(sapi.World.BlockAccessor, foldedScar);
        }
        foreach (int item3 in ledger.Dirty)
        {
            var (item, item2, mapChunk, data) = ledger.Columns[item3];
            if (StoreOrRemove(mapChunk, data, nowHours, cfg))
            {
                knownChunks.Add((item, item2));
            }
        }
    }

    private static bool IsSpent(WoodHarvestTreeRecord? record, SongTree tree, double nowHours, RFMechanicsConfig cfg)
    {
        if (record != null)
        {
            return ElfSongScaleRules.IsSpent(record.WindowStartHours, record.LogsUsed, nowHours, cfg.ElfSongBudgetWindowHours, tree.LogsPerDay);
        }
        return false;
    }

    private static void Spend(WoodHarvestTreeRecord record, double nowHours, RFMechanicsConfig cfg)
    {
        ElfSongScaleRules.Spend(record.WindowStartHours, record.LogsUsed, nowHours, cfg.ElfSongBudgetWindowHours, out var newStartHours, out var newUsed);
        record.WindowStartHours = newStartHours;
        record.LogsUsed = newUsed;
    }

    internal static BlockPos FindBase(IBlockAccessor blockAccessor, BlockPos from)
    {
        BlockPos blockPos = from.Copy();
        while (blockPos.Y > 0 && TreeBlockClassifier.IsLivingTrunkPath(blockAccessor.GetBlock(blockPos.DownCopy()).Code?.Path))
        {
            blockPos.Down();
        }
        return blockPos;
    }

    internal static BlockPos? FindRoot(IBlockAccessor blockAccessor, BlockPos from)
    {
        ElfSongScaleRules.TreeRoot treeRoot = SearchRoot(blockAccessor, from);
        if (treeRoot != null)
        {
            return new BlockPos(treeRoot.X, treeRoot.Y, treeRoot.Z, from.dimension);
        }
        return null;
    }

    private static ElfSongScaleRules.TreeRoot? SearchRoot(IBlockAccessor blockAccessor, BlockPos from)
    {
        BlockPos probe = new BlockPos(from.dimension);
        return ElfSongScaleRules.Search(from.X, from.Y, from.Z, (int x, int y, int z) => ElfMoveSong.IsTreeBodyPath(blockAccessor.GetBlock(probe.Set(x, y, z)).Code?.Path), (int x, int y, int z) => ElfMoveSong.IsGround(blockAccessor.GetBlock(probe.Set(x, y, z))), 2500);
    }

    internal static int CountTreeWood(IWorldAccessor world, BlockPos basePos)
    {
        int num = 0;
        foreach (BlockPos item in TreeBlocks(world, basePos))
        {
            if (world.BlockAccessor.GetBlock(item).BlockMaterial == EnumBlockMaterial.Wood)
            {
                num++;
            }
        }
        return num;
    }

    internal static IEnumerable<BlockPos> TreeBlocks(IWorldAccessor world, BlockPos basePos)
    {
        int resistance;
        int woodTier;
        return treeFinder.FindTree(world, basePos, out resistance, out woodTier);
    }

    private bool IsRecoveryPaused(RFMechanicsConfig cfg, BlockPos basePos)
    {
        if (cfg.ElfWoodHarvestWinterPause)
        {
            ClimateCondition climateAt = sapi.World.BlockAccessor.GetClimateAt(basePos);
            if (climateAt == null)
            {
                return false;
            }
            return climateAt.Temperature < 0f;
        }
        return false;
    }

    private static ItemStack? ResolveOutput(IWorldAccessor world, Block block)
    {
        BlockDropItemStack[] drops = block.Drops;
        ItemStack itemStack = ((drops == null || drops.Length == 0) ? null : block.Drops[0]?.ResolvedItemstack?.Clone());
        if (itemStack == null)
        {
            string text = block.Variant["wood"];
            if (text != null)
            {
                Block block2 = world.GetBlock(new AssetLocation(block.Code.Domain, "log-placed-" + text + "-ud"));
                if (block2 != null)
                {
                    itemStack = new ItemStack(block2);
                }
            }
        }
        if (itemStack != null)
        {
            itemStack.StackSize = 1;
        }
        return itemStack;
    }

    private static void GiveOutput(IWorldAccessor world, IServerPlayer player, Block block, BlockPos pos, ItemStack stack)
    {
        ItemStack itemStack = stack.Clone();
        if (!player.InventoryManager.TryGiveItemstack(stack))
        {
            world.SpawnItemEntity(stack, pos);
        }
        world.Logger.Audit("{0} Took {1}x{2} from {3} at {4} (Elf wood harvest).", player.PlayerName, itemStack.StackSize, itemStack.Collectible.Code, block.Code, pos);
        world.Api.Event.PushEvent("onitemcollected", new TreeAttribute
        {
            ["itemstack"] = new ItemstackAttribute(itemStack),
            ["byentityid"] = new LongAttribute(player.Entity.EntityId)
        });
    }

    private bool PaintScar(IBlockAccessor blockAccessor, BlockPos pos, BlockFacing face)
    {
        if (scarBlock == null)
        {
            return false;
        }
        Block block = DecorOnFace(blockAccessor, pos, face.Index, scarBlock.Id, out var _);
        if (block != null && block.Id != scarBlock.Id)
        {
            return false;
        }
        return blockAccessor.SetDecor(scarBlock, pos, face);
    }

    private void ClearScar(IBlockAccessor blockAccessor, WoodHarvestTreeRecord record)
    {
        if (record.HasScar && scarBlock != null)
        {
            BlockPos scarPos = record.ScarPos;
            if (DecorOnFace(blockAccessor, scarPos, record.ScarFace, scarBlock.Id, out var decorKey)?.Id == scarBlock.Id)
            {
                blockAccessor.BreakDecor(scarPos, BlockFacing.ALLFACES[record.ScarFace], decorKey);
            }
            record.HasScar = false;
        }
    }

    private static Block? DecorOnFace(IBlockAccessor blockAccessor, BlockPos pos, int faceIndex, int preferId, out int decorKey)
    {
        decorKey = 0;
        Block block = null;
        Dictionary<int, Block> subDecors = blockAccessor.GetSubDecors(pos);
        if (subDecors == null)
        {
            return null;
        }
        foreach (KeyValuePair<int, Block> item in subDecors)
        {
            if (new DecorBits(item.Key).Face == faceIndex && item.Value != null && item.Value.Id != 0)
            {
                if (item.Value.Id == preferId)
                {
                    decorKey = item.Key;
                    return item.Value;
                }
                if (block == null)
                {
                    block = item.Value;
                    decorKey = item.Key;
                }
            }
        }
        return block;
    }

    private bool PruneExpired(WoodHarvestChunkData data, double nowHours, RFMechanicsConfig cfg)
    {
        IBlockAccessor blockAccessor = sapi.World.BlockAccessor;
        bool result = false;
        for (int num = data.Trees.Count - 1; num >= 0; num--)
        {
            WoodHarvestTreeRecord woodHarvestTreeRecord = data.Trees[num];
            BlockPos pos = (woodHarvestTreeRecord.HasScar ? woodHarvestTreeRecord.ScarPos : woodHarvestTreeRecord.BasePos);
            if (blockAccessor.GetChunkAtBlockPos(pos) != null)
            {
                string path = blockAccessor.GetBlock(pos).Code?.Path;
                bool flag = (woodHarvestTreeRecord.HasScar ? (!TreeBlockClassifier.IsLivingTrunkPath(path)) : (!ElfMoveSong.IsTreeBodyPath(path)));
                bool recovering = !flag && ElfWoodHarvestRules.IsTreeRecovering(woodHarvestTreeRecord.LastHarvestHours, nowHours, cfg.ElfWoodHarvestTreeDays, IsRecoveryPaused(cfg, woodHarvestTreeRecord.BasePos));
                bool windowOpen = ElfSongScaleRules.UsedInWindow(woodHarvestTreeRecord.WindowStartHours, woodHarvestTreeRecord.LogsUsed, nowHours, cfg.ElfSongBudgetWindowHours) > 0;
                switch (ElfSongScaleRules.Prune(flag, recovering, windowOpen))
                {
                case ElfTreeRecordFate.ClearScar:
                    if (woodHarvestTreeRecord.HasScar)
                    {
                        ClearScar(blockAccessor, woodHarvestTreeRecord);
                        result = true;
                    }
                    break;
                default:
                    ClearScar(blockAccessor, woodHarvestTreeRecord);
                    data.Trees.RemoveAt(num);
                    result = true;
                    break;
                case ElfTreeRecordFate.Keep:
                    break;
                }
            }
        }
        return result;
    }

    private static bool StoreOrRemove(IMapChunk mapChunk, WoodHarvestChunkData data, double nowHours, RFMechanicsConfig cfg)
    {
        int num;
        if (data.Trees.Count <= 0)
        {
            num = ((ChunkScarTracker.ComputeDecayed(data.Budget, nowHours, cfg.ElfWoodHarvestChunkRecoverDays * 24.0) > 0) ? 1 : 0);
            if (num == 0)
            {
                mapChunk.RemoveModdata("rfmechanics:woodharvest");
                goto IL_004c;
            }
        }
        else
        {
            num = 1;
        }
        mapChunk.SetModdata("rfmechanics:woodharvest", data);
        goto IL_004c;
        IL_004c:
        mapChunk.MarkDirty();
        return (byte)num != 0;
    }

    private void OnChunkColumnLoaded(Vec2i chunkCoord, IWorldChunk[] chunks)
    {
        if (((chunks.Length == 0) ? null : chunks[0]?.MapChunk)?.GetModdata("rfmechanics:woodharvest") != null)
        {
            knownChunks.Add((chunkCoord.X, chunkCoord.Y));
            sapi.Event.EnqueueMainThreadTask(() =>
            {
                SweepChunk(chunkCoord.X, chunkCoord.Y);
            }, "rfmechanics:woodharvest-sweep");
        }
    }

    private void SweepKnownChunks()
    {
        if (sapi == null || knownChunks.Count == 0)
        {
            return;
        }
        foreach (var (cx, cz) in knownChunks.ToList())
        {
            SweepChunk(cx, cz);
        }
    }

    private void SweepChunk(int cx, int cz)
    {
        IMapChunk mapChunk = sapi?.World.BlockAccessor.GetMapChunk(cx, cz);
        WoodHarvestChunkData woodHarvestChunkData = mapChunk?.GetModdata<WoodHarvestChunkData>("rfmechanics:woodharvest");
        if (woodHarvestChunkData == null)
        {
            knownChunks.Remove((cx, cz));
        }
        else
        {
            Sweep(mapChunk, cx, cz, woodHarvestChunkData);
        }
    }

    private void Sweep(IMapChunk mapChunk, int cx, int cz, WoodHarvestChunkData data)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config != null)
        {
            double totalHours = sapi.World.Calendar.TotalHours;
            bool flag = PruneExpired(data, totalHours, config);
            bool flag2 = ChunkScarTracker.ComputeDecayed(data.Budget, totalHours, config.ElfWoodHarvestChunkRecoverDays * 24.0) == 0;
            if ((flag || ((data.Trees.Count == 0) & flag2)) && !StoreOrRemove(mapChunk, data, totalHours, config))
            {
                knownChunks.Remove((cx, cz));
            }
        }
    }

    private static string VerdictKey(ElfWoodHarvestVerdict verdict)
    {
        return verdict switch
        {
            ElfWoodHarvestVerdict.NoAccess => "noaccess", 
            ElfWoodHarvestVerdict.TooSmall => "toosmall", 
            ElfWoodHarvestVerdict.Recovering => "recovering", 
            ElfWoodHarvestVerdict.GroveExhausted => "exhausted", 
            _ => "allowed", 
        };
    }

    private BlockSelection? TargetedBlock(IPlayer player)
    {
        EntityPlayer entity = player.Entity;
        Vec3d vec3d = entity.Pos.XYZ.Add(entity.LocalEyePos);
        Vec3d toPos = vec3d.AddCopy(entity.Pos.GetViewVector().ToVec3d().Normalize()
            .Mul(16.0));
        BlockSelection blockSelection = null;
        EntitySelection entitySelection = null;
        sapi.World.RayTraceForSelection(vec3d, toPos, ref blockSelection, ref entitySelection);
        return blockSelection;
    }

    private void RegisterCommand(ICoreServerAPI api)
    {
        api.ChatCommands.Create("rfwood").WithDescription("Elf wood harvest diagnostics.").RequiresPrivilege(Privilege.controlserver)
            .BeginSubCommand("here")
            .WithDescription("Ray-trace the targeted trunk: base, wood count, tree cooldown, chunk budget and the verdict the next harvest would get.")
            .HandleWith((TextCommandCallingArgs args) =>
            {
                IPlayer player = args.Caller.Player;
                RFMechanicsConfig config = RFMechanicsModSystem.Config;
                if (player == null || config == null)
                {
                    return TextCommandResult.Error("Needs a player and a loaded config.");
                }
                BlockSelection blockSelection = TargetedBlock(player);
                if (blockSelection == null)
                {
                    return TextCommandResult.Error($"No block targeted within {16.0} blocks.");
                }
                Block block = api.World.BlockAccessor.GetBlock(blockSelection.Position);
                if (!TreeBlockClassifier.IsLivingTrunkPath(block.Code?.Path))
                {
                    return TextCommandResult.Error($"{block.Code} at {blockSelection.Position} is not a living trunk.");
                }
                HarvestState harvestState = Assess(player, blockSelection.Position);
                if (harvestState.MapChunk == null)
                {
                    return TextCommandResult.Error("Map chunk not resident.");
                }
                if (harvestState.Pruned)
                {
                    Store(harvestState, config);
                }
                double? num = harvestState.Record?.LastHarvestHours;
                string text = (num.HasValue ? $"{harvestState.NowHours - num.Value:F1}h ago, cooldown {ElfWoodHarvestRules.CooldownRemainingHours(num.Value, harvestState.NowHours, config.ElfWoodHarvestTreeDays):F1}h left" : "never");
                string text2 = ((harvestState.Tree == null) ? "song scaling off" : $"song scaling: reach={harvestState.Tree.Reach} logs/day={harvestState.Tree.LogsPerDay} used={((harvestState.Record != null) ? ElfSongScaleRules.UsedInWindow(harvestState.Record.WindowStartHours, harvestState.Record.LogsUsed, harvestState.NowHours, config.ElfSongBudgetWindowHours) : 0)}");
                InlineArray15<object> buffer = default;
                buffer[0] = block.Code;
                buffer[1] = blockSelection.Position;
                buffer[2] = config.EnableElfTreeSong;
                buffer[3] = harvestState.BasePos;
                buffer[4] = harvestState.WoodCount;
                buffer[5] = config.ElfWoodHarvestMinTreeBlocks;
                buffer[6] = text;
                buffer[7] = ChunkScarTracker.ToChunkCoord(harvestState.BasePos.X);
                buffer[8] = ChunkScarTracker.ToChunkCoord(harvestState.BasePos.Z);
                buffer[9] = harvestState.Data.Budget.Count;
                buffer[10] = harvestState.DecayedChunkCount;
                buffer[11] = config.ElfWoodHarvestChunkBudget;
                buffer[12] = harvestState.RecoveryPaused;
                buffer[13] = harvestState.Verdict;
                buffer[14] = text2;
                return TextCommandResult.Success(string.Format("{0} at {1} (enabled={2})\nbase={3} wood={4} (min {5})\nlast harvest: {6}\nmapChunk=({7},{8}) budget raw={9} decayed={10} limit={11} recoveryPaused={12}\n{14}\nnext harvest verdict: {13}", (ReadOnlySpan<object?>)buffer));
            })
            .EndSubCommand()
            .BeginSubCommand("reset")
            .WithDescription("Debug: clear the wood-harvest record (budget, tree cooldowns and their scars) of the caller's map chunk.")
            .HandleWith((TextCommandCallingArgs args) =>
            {
                BlockPos blockPos = args.Caller.Player?.Entity?.Pos?.AsBlockPos;
                if (blockPos == null)
                {
                    return TextCommandResult.Error("Needs a player position.");
                }
                IMapChunk mapChunkAtBlockPos = api.World.BlockAccessor.GetMapChunkAtBlockPos(blockPos);
                if (mapChunkAtBlockPos == null)
                {
                    return TextCommandResult.Error("Map chunk not resident.");
                }
                int num = ChunkScarTracker.ToChunkCoord(blockPos.X);
                int num2 = ChunkScarTracker.ToChunkCoord(blockPos.Z);
                WoodHarvestChunkData moddata = mapChunkAtBlockPos.GetModdata<WoodHarvestChunkData>("rfmechanics:woodharvest");
                if (moddata == null)
                {
                    return TextCommandResult.Success($"mapChunk=({num},{num2}) has no wood-harvest record.");
                }
                foreach (WoodHarvestTreeRecord tree in moddata.Trees)
                {
                    ClearScar(api.World.BlockAccessor, tree);
                }
                mapChunkAtBlockPos.RemoveModdata("rfmechanics:woodharvest");
                mapChunkAtBlockPos.MarkDirty();
                knownChunks.Remove((num, num2));
                InlineArray4<object> buffer = default;
                buffer[0] = num;
                buffer[1] = num2;
                buffer[2] = moddata.Trees.Count;
                buffer[3] = moddata.Budget.Count;
                return TextCommandResult.Success(string.Format("Cleared the wood-harvest record of mapChunk=({0},{1}): {2} tree(s), budget raw {3}.", (ReadOnlySpan<object?>)buffer));
            })
            .EndSubCommand();
    }
}
