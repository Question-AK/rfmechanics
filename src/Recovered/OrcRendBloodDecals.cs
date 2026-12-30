using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcRendBloodDecals
{
    public const string ModDataKey = "rfrendblood";

    private const string Domain = "rfmechanics";

    private const string CodePrefix = "bloodsplatter";

    private const int VariantCount = 3;

    private const float MicroBlockMinVolumeRel = 0.4f;

    private const double LowerHemisphereMaxY = 0.3;

    private ICoreServerAPI sapi;

    private readonly Block?[] paleVariants = new Block[3];

    private readonly Block?[] redVariants = new Block[3];

    private bool disabled;

    private long cleanupTickId;

    private readonly Random rand = new Random();

    private readonly HashSet<(int cx, int cy, int cz)> knownChunks = new HashSet<(int, int, int)>();

    public void Init(ICoreServerAPI api)
    {
        sapi = api;
        for (int i = 0; i < 3; i++)
        {
            paleVariants[i] = LookupVariant(api, $"{i + 1}");
            redVariants[i] = LookupVariant(api, $"red{i + 1}");
            if (paleVariants[i] == null || redVariants[i] == null)
            {
                disabled = true;
                return;
            }
        }
        api.Event.ChunkColumnLoaded += OnChunkColumnLoaded;
        double num = Math.Max(1.0, RFMechanicsModSystem.Config?.RendBloodDecalCleanupMinutes ?? 30.0);
        cleanupTickId = api.Event.RegisterGameTickListener((float _) =>
        {
            PeriodicCleanup();
        }, (int)(num * 60000.0));
        RegisterCommand(api);
    }

    private static Block? LookupVariant(ICoreServerAPI api, string state)
    {
        AssetLocation assetLocation = new AssetLocation("rfmechanics", "bloodsplatter-" + state);
        Block block = api.World.GetBlock(assetLocation);
        if (block == null)
        {
            api.Logger.Warning("[rfmechanics] OrcRendBloodDecals: block {0} not found; disabling the blood decal painter.", assetLocation);
        }
        return block;
    }

    public void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.ChunkColumnLoaded -= OnChunkColumnLoaded;
            if (cleanupTickId != 0L)
            {
                sapi.Event.UnregisterGameTickListener(cleanupTickId);
            }
        }
    }

    public void Paint(Vec3d center, double scale)
    {
        if (disabled)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (config == null || !config.EnableRendBloodDecals || scale < config.RendBloodDecalMinScale)
        {
            return;
        }
        int num = Math.Min((int)Math.Round((double)config.RendBloodDecalRaysBase * scale), config.RendBloodDecalRaysMax);
        if (num <= 0)
        {
            return;
        }
        double num2 = Math.Min(config.RendBloodDecalRangeBase + config.RendBloodDecalRangePerScale * scale, config.RendBloodDecalRangeMax);
        Stopwatch stopwatch = Stopwatch.StartNew();
        HashSet<(BlockPos, int)> hashSet = new HashSet<(BlockPos, int)>();
        Dictionary<(BlockPos, int), int> dictionary = new Dictionary<(BlockPos, int), int>();
        Dictionary<(BlockPos, int), bool> dictionary2 = new Dictionary<(BlockPos, int), bool>();
        int num3 = 0;
        int num4 = 0;
        foreach (Vec3d item in FibonacciLowerHemisphere(num))
        {
            num3++;
            Vec3d toPos = center.AddCopy(item.X * num2, item.Y * num2, item.Z * num2);
            BlockSelection blockSelection = null;
            EntitySelection entitySelection = null;
            sapi.World.RayTraceForSelection(center, toPos, ref blockSelection, ref entitySelection);
            if (blockSelection == null || !IsPaintable(blockSelection))
            {
                continue;
            }
            BlockPos blockPos = blockSelection.Position.Copy();
            int index = blockSelection.Face.Index;
            (BlockPos, int) key = (blockPos, index);
            if (!dictionary2.TryGetValue(key, out var value))
            {
                value = (dictionary2[key] = OrcRendBloodDecalRules.IsRed(config.RendBloodDecalRedShare, rand.NextDouble()));
            }
            int num5 = (value ? ((int)new DecorBits(blockSelection.Face)) : blockSelection.ToDecorIndex());
            if (!hashSet.Add((blockPos, num5)))
            {
                continue;
            }
            int ownDecorCountOnFace = GetOwnDecorCountOnFace(blockPos, index, dictionary, key);
            if (ownDecorCountOnFace < config.RendBloodDecalMaxPerFace)
            {
                Block block = (value ? redVariants : paleVariants)[rand.Next(3)];
                int rotation = (value ? GameMath.MurmurHash3Mod(blockPos.X, blockPos.Y * 6 + index, blockPos.Z, 4) : rand.Next(4));
                DecorBits decorBits = new DecorBits(num5);
                decorBits.Rotation = rotation;
                DecorBits decorBits2 = decorBits;
                if (sapi.World.BlockAccessor.SetDecor(block, blockPos, decorBits2))
                {
                    dictionary[key] = ownDecorCountOnFace + 1;
                    RecordPaint(blockPos);
                    num4++;
                }
            }
        }
        stopwatch.Stop();
        sapi.Logger.Debug("[rfmechanics] OrcRendBloodDecals.Paint: scale={0:F2} rays={1} tested={2} painted={3} elapsedMs={4:F2}", scale, num, num3, num4, stopwatch.Elapsed.TotalMilliseconds);
    }

    private bool IsPaintable(BlockSelection blockSel)
    {
        if (sapi.World.BlockAccessor.GetBlock(blockSel.Position).SideIsSolid(blockSel.Position, blockSel.Face.Index))
        {
            return true;
        }
        if (sapi.World.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityMicroBlock blockEntityMicroBlock)
        {
            return blockEntityMicroBlock.VolumeRel >= 0.4f;
        }
        return false;
    }

    private int GetOwnDecorCountOnFace(BlockPos pos, int faceIndex, Dictionary<(BlockPos, int), int> cache, (BlockPos, int) key)
    {
        if (cache.TryGetValue(key, out var value))
        {
            return value;
        }
        int num = 0;
        Dictionary<int, Block> subDecors = sapi.World.BlockAccessor.GetSubDecors(pos);
        if (subDecors != null)
        {
            foreach (KeyValuePair<int, Block> item in subDecors)
            {
                if (new DecorBits(item.Key).Face == faceIndex && IsOurs(item.Value))
                {
                    num++;
                }
            }
        }
        cache[key] = num;
        return num;
    }

    private void RecordPaint(BlockPos pos)
    {
        IWorldChunk chunkAtBlockPos = sapi.World.BlockAccessor.GetChunkAtBlockPos(pos);
        if (chunkAtBlockPos != null)
        {
            RendBloodChunkData rendBloodChunkData = GetCached(chunkAtBlockPos) ?? new RendBloodChunkData();
            rendBloodChunkData.PaintedDay[LocalIndex3D(pos)] = sapi.World.Calendar.TotalDays;
            chunkAtBlockPos.LiveModData["rfrendblood"] = rendBloodChunkData;
            chunkAtBlockPos.SetModdata("rfrendblood", rendBloodChunkData);
            chunkAtBlockPos.MarkModified();
            int item = ChunkScarTracker.ToChunkCoord(pos.X);
            int item2 = ChunkScarTracker.ToChunkCoord(pos.Z);
            knownChunks.Add((item, pos.InternalY / 32, item2));
        }
    }

    private void OnChunkColumnLoaded(Vec2i chunkCoord, IWorldChunk[] chunks)
    {
        for (int i = 0; i < chunks.Length; i++)
        {
            IWorldChunk worldChunk = chunks[i];
            if (worldChunk != null)
            {
                RendBloodChunkData cached = GetCached(worldChunk);
                if (cached != null && cached.PaintedDay.Count != 0)
                {
                    knownChunks.Add((chunkCoord.X, i, chunkCoord.Y));
                    SweepChunk(worldChunk, chunkCoord.X, i, chunkCoord.Y, cached);
                }
            }
        }
    }

    private void PeriodicCleanup()
    {
        if (disabled || knownChunks.Count == 0)
        {
            return;
        }
        foreach (var item4 in knownChunks.ToList())
        {
            int item = item4.cx;
            int item2 = item4.cy;
            int item3 = item4.cz;
            IWorldChunk chunk = sapi.World.BlockAccessor.GetChunk(item, item2, item3);
            if (chunk != null)
            {
                RendBloodChunkData cached = GetCached(chunk);
                if (cached == null)
                {
                    knownChunks.Remove((item, item2, item3));
                }
                else
                {
                    SweepChunk(chunk, item, item2, item3, cached);
                }
            }
        }
    }

    private void SweepChunk(IWorldChunk chunk, int chunkX, int chunkY, int chunkZ, RendBloodChunkData data)
    {
        if (data.PaintedDay.Count == 0)
        {
            knownChunks.Remove((chunkX, chunkY, chunkZ));
            return;
        }
        double totalDays = sapi.World.Calendar.TotalDays;
        double num = RFMechanicsModSystem.Config?.RendBloodDecalDays ?? 20.0;
        List<int> list = null;
        foreach (KeyValuePair<int, double> item in data.PaintedDay)
        {
            if (totalDays - item.Value >= num)
            {
                (list ?? (list = new List<int>())).Add(item.Key);
            }
        }
        if (list == null)
        {
            return;
        }
        bool flag = false;
        foreach (int item2 in list)
        {
            data.PaintedDay.Remove(item2);
            BlockPos pos = IndexToPos(item2, chunkX, chunkY, chunkZ);
            if (RemoveOwnDecorAt(sapi.World, pos))
            {
                flag = true;
            }
        }
        if (data.PaintedDay.Count == 0)
        {
            chunk.RemoveModdata("rfrendblood");
            chunk.LiveModData.Remove("rfrendblood");
            knownChunks.Remove((chunkX, chunkY, chunkZ));
        }
        else
        {
            chunk.SetModdata("rfrendblood", data);
        }
        if (flag)
        {
            chunk.MarkModified();
        }
    }

    private int ClearCube(BlockPos center, int radius)
    {
        int num = 0;
        for (int i = -radius; i <= radius; i++)
        {
            for (int j = -radius; j <= radius; j++)
            {
                for (int k = -radius; k <= radius; k++)
                {
                    BlockPos pos = new BlockPos(center.X + i, center.Y + j, center.Z + k, center.dimension);
                    if (RemoveOwnDecorAt(sapi.World, pos))
                    {
                        num++;
                        PruneTrackerIndexAt(sapi.World, pos);
                    }
                }
            }
        }
        return num;
    }

    private void RegisterCommand(ICoreServerAPI api)
    {
        CommandArgumentParsers parsers = api.ChatCommands.Parsers;
        api.ChatCommands.Create("rfrend").WithDescription("Orc Rend admin.").BeginSubCommand("decals")
            .WithDescription("Rend blood decal admin.")
            .BeginSubCommand("clear")
            .WithDescription("Remove our blood splatter decor in a cube around the caller and prune the TTL tracker.")
            .RequiresPrivilege(Privilege.controlserver)
            .WithArgs(parsers.OptionalIntRange("radius", 1, 32, 8))
            .HandleWith((TextCommandCallingArgs args) =>
            {
                BlockPos blockPos = args.Caller.Player?.Entity?.Pos?.AsBlockPos;
                if (blockPos == null)
                {
                    return TextCommandResult.Error("No position to clear around.");
                }
                int value = ClearCube(blockPos, (int)args[0]);
                return TextCommandResult.Success($"Removed {value} rfmechanics:{"bloodsplatter"} decal(s).");
            })
            .EndSubCommand()
            .EndSubCommand();
    }

    private static IEnumerable<Vec3d> FibonacciLowerHemisphere(int n)
    {
        double goldenAngle = Math.PI * (3.0 - Math.Sqrt(5.0));
        int denom = Math.Max(1, n - 1);
        for (int i = 0; i < n; i++)
        {
            double num = 1.0 - (double)i / (double)denom * 2.0;
            if (!(num > 0.3))
            {
                double num2 = Math.Sqrt(Math.Max(0.0, 1.0 - num * num));
                double num3 = goldenAngle * (double)i;
                yield return new Vec3d(Math.Cos(num3) * num2, num, Math.Sin(num3) * num2);
            }
        }
    }

    private static RendBloodChunkData? GetCached(IWorldChunk chunk)
    {
        if (chunk.LiveModData.TryGetValue("rfrendblood", out var value) && value is RendBloodChunkData result)
        {
            return result;
        }
        RendBloodChunkData moddata = chunk.GetModdata<RendBloodChunkData>("rfrendblood");
        if (moddata != null)
        {
            chunk.LiveModData["rfrendblood"] = moddata;
        }
        return moddata;
    }

    private static int LocalIndex3D(BlockPos pos)
    {
        int num = 32;
        int num2 = pos.X & (num - 1);
        int num3 = pos.Y & (num - 1);
        int num4 = pos.Z & (num - 1);
        return (num3 * num + num4) * num + num2;
    }

    private static BlockPos IndexToPos(int idx3d, int chunkX, int chunkY, int chunkZ)
    {
        int num = 32;
        int num2 = idx3d % num;
        int num3 = idx3d / num;
        int num4 = num3 % num;
        int num5 = num3 / num;
        int dim = chunkY / 1024;
        int num6 = chunkY % 1024;
        return new BlockPos(chunkX * num + num2, num6 * num + num5, chunkZ * num + num4, dim);
    }

    private static bool IsOurs(Block? block)
    {
        if (block?.Code?.Domain == "rfmechanics")
        {
            return block.Code.Path.StartsWith("bloodsplatter");
        }
        return false;
    }

    public static bool RemoveOwnDecorAt(IWorldAccessor world, BlockPos pos)
    {
        IBlockAccessor blockAccessor = world.BlockAccessor;
        Dictionary<int, Block> subDecors = blockAccessor.GetSubDecors(pos);
        if (subDecors == null || subDecors.Count == 0)
        {
            return false;
        }
        bool result = false;
        foreach (KeyValuePair<int, Block> item in subDecors.ToList())
        {
            if (IsOurs(item.Value))
            {
                BlockFacing side = BlockFacing.ALLFACES[new DecorBits(item.Key).Face];
                if (blockAccessor.BreakDecor(pos, side, item.Key))
                {
                    result = true;
                }
            }
        }
        return result;
    }

    public static void PruneTrackerIndexAt(IWorldAccessor world, BlockPos pos)
    {
        IWorldChunk chunkAtBlockPos = world.BlockAccessor.GetChunkAtBlockPos(pos);
        if (chunkAtBlockPos == null)
        {
            return;
        }
        RendBloodChunkData cached = GetCached(chunkAtBlockPos);
        if (cached != null && cached.PaintedDay.Remove(LocalIndex3D(pos)))
        {
            if (cached.PaintedDay.Count == 0)
            {
                chunkAtBlockPos.RemoveModdata("rfrendblood");
                chunkAtBlockPos.LiveModData.Remove("rfrendblood");
            }
            else
            {
                chunkAtBlockPos.SetModdata("rfrendblood", cached);
            }
            chunkAtBlockPos.MarkModified();
        }
    }
}
