using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

internal readonly record struct OreSongChunkKey(int X, int Y, int Z);

/// <summary>
/// On-demand, bounded, memory-only summaries of loaded server chunks. All world reads are on
/// the server tick thread. A quantum reads at most 256 blocks; the owner supplies ONE shared
/// stopwatch budget for all listeners. No worldgen, disk reads, worker threads or chunk pinning.
/// </summary>
internal sealed class DwarfOreSongIndex
{
    private const int Size = GlobalConstants.ChunkSize;
    private const int ChunkVolume = Size * Size * Size;
    private const int MaxCells = 256;
    private readonly ICoreServerAPI api;
    private readonly Dictionary<int, OreSongMaterial> lookup;
    private readonly ConcurrentDictionary<OreSongChunkKey, Entry> cache = new();
    private readonly Queue<(OreSongChunkKey Key, Entry Value)> insertionOrder = new();
    private readonly List<int> palette = new();
    private readonly int capacity;
    internal long BlocksRead, PaletteSkips, CacheHits;
    internal int CacheCount => cache.Count;

    internal DwarfOreSongIndex(ICoreServerAPI api, int capacity, bool moddedEquivalents)
    {
        this.api = api;
        this.capacity = Math.Clamp(capacity, 64, 1024);
        lookup = OreSongRules.BuildLookup(api.World, moddedEquivalents);
        api.Logger.Notification("[rfmechanics] Ore-Song server lookup: {0} ore/gem blocks.", lookup.Count);
    }

    // ChunkDirty may originate outside the main thread. Only invalidate here; never read blocks.
    internal void Invalidate(Vec3i position, IWorldChunk chunk, EnumChunkDirtyReason reason)
    {
        var key = new OreSongChunkKey(position.X, position.Y, position.Z);
        if (cache.TryRemove(key, out var entry)) entry.Invalid = true;
    }

    internal void Clear()
    {
        cache.Clear();
        insertionOrder.Clear();
    }

    internal Query CreateQuery(BlockPos center, int radius, Dictionary<string, double>? weights, double bandPenalty)
    {
        return new Query(center, radius, api.World.BlockAccessor.MapSizeY, weights, bandPenalty);
    }

    // Returns true when this quantum prepared/unpacked a new chunk. The owner also caps that
    // count, since an individual engine decompression cannot be preempted by our stopwatch.
    internal bool Step(Query query, long now)
    {
        if (query.Done) return false;
        var key = query.Keys[query.Cursor];
        var chunk = api.WorldManager.GetChunk(key.X, key.Y, key.Z);
        if (chunk == null)
        {
            query.Incomplete = true;
            query.Cursor++;
            return false;
        }

        bool prepared = false;
        if (!cache.TryGetValue(key, out var entry) || entry.Invalid || now - entry.CreatedMs > 30000
            || !entry.Source.TryGetTarget(out var original) || !ReferenceEquals(original, chunk))
        {
            entry = new Entry(chunk, now);
            while (insertionOrder.Count >= capacity)
            {
                var old = insertionOrder.Dequeue();
                if (cache.TryGetValue(old.Key, out var current) && ReferenceEquals(current, old.Value))
                    cache.TryRemove(old.Key, out _);
            }
            cache[key] = entry;
            insertionOrder.Enqueue((key, entry));
            prepared = true;
            chunk.Unpack_ReadOnly(); // Return value means "was packed", not success.
            if (chunk.Disposed)
            {
                entry.Invalid = true;
                query.Incomplete = true;
                query.Cursor++;
                return prepared;
            }
            palette.Clear();
            chunk.Data.TakeBulkReadLock();
            try { chunk.Data.FuzzyListBlockIds(palette); }
            finally { chunk.Data.ReleaseBulkReadLock(); }
            bool hasOre = false;
            foreach (int id in palette) if (lookup.ContainsKey(id)) { hasOre = true; break; }
            if (!hasOre)
            {
                entry.Complete = true;
                PaletteSkips++;
            }
        }
        else if (entry.Complete) CacheHits++;

        if (!entry.Complete)
        {
            chunk.Unpack_ReadOnly();
            if (chunk.Disposed)
            {
                entry.Invalid = true;
                query.Incomplete = true;
                query.Cursor++;
                return prepared;
            }
            IChunkBlocks data = chunk.Data;
            int end = Math.Min(entry.NextBlock + 256, ChunkVolume);
            // Never keep a lock between work quanta/ticks. The palette can change between them;
            // dirty invalidation discards the unfinished summary in that case.
            data.TakeBulkReadLock();
            try
            {
                for (; entry.NextBlock < end; entry.NextBlock++)
                {
                    int index = entry.NextBlock;
                    int blockId = data.GetBlockIdUnsafe(index);
                    BlocksRead++;
                    if (!lookup.TryGetValue(blockId, out var material)) continue;
                    int x = index % Size, z = index / Size % Size, y = index / (Size * Size);
                    // Eight-block cells prevent a long vein being reduced to one misleading
                    // midpoint, without storing each ore block. Material identity is never an asset ID.
                    int cell = ((y / 8) * 4 + z / 8) * 4 + x / 8;
                    var cellKey = (material.Id, cell);
                    if (!entry.Cells.TryGetValue(cellKey, out var ore))
                    {
                        if (entry.Cells.Count >= MaxCells) { entry.Truncated = true; continue; }
                        ore = new Cell { Material = material };
                        entry.Cells[cellKey] = ore;
                    }
                    ore.Count++;
                    ore.X += key.X * Size + x + 0.5;
                    ore.Y += (key.Y * Size) % BlockPos.DimensionBoundary + y + 0.5;
                    ore.Z += key.Z * Size + z + 0.5;
                    ore.Grade += material.Grade;
                }
            }
            finally { data.ReleaseBulkReadLock(); }
            entry.Complete = entry.NextBlock == ChunkVolume;
        }

        if (entry.Complete && !entry.Invalid)
        {
            foreach (Cell cell in entry.Cells.Values) query.Accept(cell);
            query.Incomplete |= entry.Truncated;
            query.Cursor++;
        }
        return prepared;
    }

    private sealed class Entry
    {
        internal readonly WeakReference<IWorldChunk> Source;
        internal readonly long CreatedMs;
        internal readonly Dictionary<(int Material, int Cell), Cell> Cells = new();
        internal int NextBlock;
        internal bool Complete, Truncated;
        internal volatile bool Invalid;
        internal Entry(IWorldChunk chunk, long now) { Source = new(chunk); CreatedMs = now; }
    }

    internal sealed class Cell
    {
        internal OreSongMaterial Material;
        internal int Count;
        internal double X, Y, Z, Grade;
    }

    internal sealed class Query
    {
        internal readonly List<OreSongChunkKey> Keys = new();
        internal int Cursor;
        internal bool Incomplete;
        internal bool Done => Cursor >= Keys.Count;

        internal Query(BlockPos center, int radius, int mapHeight, Dictionary<string, double>? weights, double bandPenalty)
        {
            this.center = center.Copy();
            this.radius = radius;
            weightKeys = weights?.Keys.ToArray() ?? Array.Empty<string>();
            weightValues = weights?.Values.ToArray() ?? Array.Empty<double>();
            this.bandPenalty = (double.IsFinite(bandPenalty) ? Math.Clamp(bandPenalty, 0.0, 4.0) : 0.25);
            int num = Math.Max(0, center.Y - radius);
            int num2 = Math.Min(mapHeight - 1, center.Y + radius);
            int num3 = center.dimension * 1024;
            for (int i = num >> 5; i <= num2 >> 5; i++)
            {
                for (int j = center.Z - radius >> 5; j <= center.Z + radius >> 5; j++)
                {
                    for (int k = center.X - radius >> 5; k <= center.X + radius >> 5; k++)
                    {
                        double num4 = (double)center.X + 0.5 - Math.Clamp((double)center.X + 0.5, k * 32, (k + 1) * 32);
                        double num5 = (double)center.Y + 0.5 - Math.Clamp((double)center.Y + 0.5, i * 32, (i + 1) * 32);
                        double num6 = (double)center.Z + 0.5 - Math.Clamp((double)center.Z + 0.5, j * 32, (j + 1) * 32);
                        if (num4 * num4 + num5 * num5 + num6 * num6 <= (double)(radius * radius))
                        {
                            Keys.Add(new OreSongChunkKey(k, i + num3, j));
                        }
                    }
                }
            }
            Keys.Sort((OreSongChunkKey a, OreSongChunkKey b) => ChunkDistance(a).CompareTo(ChunkDistance(b)));
        }
        private readonly BlockPos center;
        private readonly int radius;
        private readonly Dictionary<(int Material, int Bearing, int Elevation, int Band), Impression> impressions = new();

        private readonly string[] weightKeys;

        private readonly double[] weightValues;

        private readonly double bandPenalty;

        private double ChunkDistance(OreSongChunkKey key)
        {
            double dx = key.X * Size + 16 - center.X;
            double dy = key.Y * Size + 16 - center.InternalY;
            double dz = key.Z * Size + 16 - center.Z;
            return dx * dx + dy * dy + dz * dz;
        }

        internal void Accept(Cell cell)
        {
            double weight = OreSongScoreRules.WeightFor(cell.Material.Name, weightKeys, weightValues);
            if (!OreSongScoreRules.Sings(weight))
            {
                return;
            }
            double num = cell.X / (double)cell.Count - (double)center.X - 0.5;
            double num2 = cell.Y / (double)cell.Count - (double)center.Y - 0.5;
            double num3 = cell.Z / (double)cell.Count - (double)center.Z - 0.5;
            double num4 = Math.Sqrt(num * num + num2 * num2 + num3 * num3);
            if (num4 > (double)radius)
            {
                return;
            }
            int num5 = ((!(num4 < 12.0)) ? ((num4 < 32.0) ? 1 : ((num4 < 64.0) ? 2 : 3)) : 0);
            int num6 = ((int)Math.Round(Math.Atan2(num3, num) * 6.0 / Math.PI) + 12) % 12;
            double num7 = Math.Sqrt(num * num + num3 * num3);
            int num8 = ((!(Math.Abs(num2) < Math.Max(8.0, num7 * 0.35))) ? Math.Sign(num2) : 0);
            (int, int, int, int) key = (cell.Material.Id, num6, num8, num5);
            if (!impressions.TryGetValue(key, out Impression value))
            {
                if (impressions.Count >= 512)
                {
                    Incomplete = true;
                    return;
                }
                value = new Impression
                {
                    Material = cell.Material,
                    Bearing = num6,
                    Elevation = num8,
                    Band = num5,
                    Weight = weight,
                    BandPenalty = bandPenalty
                };
                impressions[key] = value;
            }
            value.Count += cell.Count;
            value.Grade += cell.Grade;
        }

        internal OreSongVoice[] Voices()
        {
            // One dominant bearing per actual mineral. Do not average opposite veins into an
            // imaginary source, and do not let several quartz clusters steal every voice.
            var selected = impressions.Values.GroupBy(i => i.Material.Name)
                .Select(g => g.OrderByDescending(i => i.Score).ThenBy(i => i.Bearing).First())
                .OrderByDescending(i => i.Score).ThenBy(i => i.Material.Name, StringComparer.Ordinal)
                .ToArray();
            Incomplete |= selected.Length > OreSongRules.MaxReplyVoices;
            return selected.Take(OreSongRules.MaxReplyVoices)
                .Select(i => new OreSongVoice
                {
                    Material = i.Material.Name, Asset = i.Material.Asset, Bearing = i.Bearing,
                    Elevation = i.Elevation, DistanceBand = i.Band,
                    Fullness = Math.Clamp((float)Math.Log2(1 + i.Count) / 5, 0.2f, 1f),
                    Grade = (float)(i.Grade / i.Count)
                }).ToArray();
        }

        private sealed class Impression
        {
            internal OreSongMaterial Material;
            internal int Bearing, Elevation, Band, Count;
            internal double Grade;

            internal double Weight;

            internal double BandPenalty;
            internal double Score => OreSongScoreRules.Score(Count, Band, Weight, BandPenalty);
        }
    }
}
