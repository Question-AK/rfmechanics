using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinScavengerSense : ModSystem
{
    private struct Hit
    {
        public int X;

        public int Y;

        public int Z;
    }

    private sealed class Track
    {
        public double X;

        public double Z;

        public double SinceSearch = double.MaxValue;

        public bool HasPos;

        public bool Sweeping;

        public int SweepX;

        public int SweepY;

        public int SweepZ;

        public int SweepDim;

        public int SweepReach;

        public int SweepVertical;

        public int SweepBudget;

        public int Cursor;

        public readonly List<Hit> Hits = new List<Hit>();

        public void ResetSweep()
        {
            Sweeping = false;
            Cursor = 0;
            Hits.Clear();
        }
    }

    private const int TickMs = 500;

    private const double TickSlackSeconds = 0.05;

    private const double MoveEpsilonBlocks = 0.05;

    private const int MaxCandidates = 256;

    private static readonly AssetLocation RotCode = new AssetLocation("game", "rot");

    private const string CarcassPrefix = "carcass-";

    private readonly Dictionary<long, Track> tracks = new Dictionary<long, Track>();

    private readonly List<long> gone = new List<long>();

    private readonly HashSet<long> present = new HashSet<long>();

    private readonly List<double> distances = new List<double>();

    private readonly List<Vec3d> offsets = new List<Vec3d>();

    private HashSet<int>? carcassIds;

    private ICoreServerAPI? sapi;

    private long tickId;

    private bool disabled;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        tickId = api.Event.RegisterGameTickListener(Tick, 500);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null || disabled)
        {
            return;
        }
        present.Clear();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity != null && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                present.Add(entity.EntityId);
                try
                {
                    Sense(entity, config, dt);
                }
                catch (Exception ex)
                {
                    disabled = true;
                    sapi.Logger.Warning("[rfmechanics] Goblin scavenger sense disabled: {0}", ex);
                    return;
                }
            }
        }
        gone.Clear();
        foreach (long key in tracks.Keys)
        {
            if (!present.Contains(key))
            {
                gone.Add(key);
            }
        }
        foreach (long item in gone)
        {
            tracks.Remove(item);
        }
    }

    private void Sense(EntityPlayer self, RFMechanicsConfig cfg, float dt)
    {
        if (!tracks.TryGetValue(self.EntityId, out Track value))
        {
            value = new Track();
            tracks[self.EntityId] = value;
        }
        bool num = cfg.EnableGoblinScavengerSense && self.Alive && GoblinScoutingPatch.IsGoblin(self, cfg);
        bool sprinting = TrackSprint(self, value);
        double auraLevel = (num ? GoblinRotAuraState.Read(self, cfg).Level : 0.0);
        if (!num || !GoblinScavengerRules.MayLean(auraLevel, sprinting))
        {
            Release(self, value);
            return;
        }
        double num2 = GoblinAuraMath.FiniteClamp(cfg.GoblinScavengerSearchSeconds, 2.0, 0.5, 30.0);
        value.SinceSearch += dt;
        if (value.SinceSearch + 0.05 < num2)
        {
            return;
        }
        value.SinceSearch = 0.0;
        double range = GoblinAuraMath.FiniteClamp(cfg.GoblinScavengerRange, 12.0, 1.0, 48.0);
        int vertical = Math.Clamp(cfg.GoblinScavengerVerticalRange, 1, 16);
        Collect(self, cfg, value, range, vertical);
        int num3 = GoblinScavengerRules.Nearest(distances.ToArray(), range);
        if (num3 < 0)
        {
            if (cfg.EnableGoblinScavengerStagger)
            {
                GoblinRotAuraState.PublishLean(self, 0.0, 0.0, 0.0);
            }
            else
            {
                Release(self, value);
            }
        }
        else
        {
            Vec3d vec3d = offsets[num3];
            GoblinRotAuraState.PublishLean(self, vec3d.X, vec3d.Y + self.LocalEyePos.Y * 0.5, vec3d.Z);
        }
    }

    private static void Release(EntityPlayer self, Track track)
    {
        track.SinceSearch = double.MaxValue;
        track.ResetSweep();
        GoblinRotAuraState.PublishLean(self, 0.0, 0.0, 0.0);
    }

    private static bool TrackSprint(EntityPlayer self, Track track)
    {
        if (!self.Alive)
        {
            track.HasPos = false;
            return false;
        }
        double num = self.Pos.X - track.X;
        double num2 = self.Pos.Z - track.Z;
        bool moving = track.HasPos && num * num + num2 * num2 > 0.0025000000000000005;
        track.X = self.Pos.X;
        track.Z = self.Pos.Z;
        track.HasPos = true;
        return GoblinScavengerRules.Sprinting(self.Controls.Sprint, moving);
    }

    private void Collect(EntityPlayer self, RFMechanicsConfig cfg, Track track, double range, int vertical)
    {
        distances.Clear();
        offsets.Clear();
        Vec3d origin = self.Pos.XYZ.Add(0.0, self.LocalEyePos.Y * 0.5, 0.0);
        int dim = self.Pos.Dimension;
        Entity[] entitiesAround = sapi.World.GetEntitiesAround(origin, (float)range, vertical, (Entity e) => e is EntityItem { Alive: not false, Itemstack: { Collectible: var collectible } } entityItem && collectible?.Code?.Equals(RotCode) == true && entityItem.Pos.Dimension == dim);
        foreach (Entity entity in entitiesAround)
        {
            if (distances.Count >= 256)
            {
                break;
            }
            Add(entity.Pos.XYZ.Add(0.0, 0.1, 0.0), origin);
        }
        HashSet<int> hashSet = CarcassIds();
        if (hashSet.Count == 0)
        {
            return;
        }
        int num2 = (int)Math.Ceiling(range);
        int num3 = (int)Math.Floor(origin.X);
        int num4 = (int)Math.Floor(origin.Y);
        int num5 = (int)Math.Floor(origin.Z);
        IBlockAccessor blockAccessor = sapi.World.BlockAccessor;
        if (!cfg.EnableGoblinScavengerStagger)
        {
            track.ResetSweep();
            WalkBox(blockAccessor, num3, num4, num5, dim, -num2, -vertical, -num2, num2, vertical, num2, hashSet, (int x, int y, int z) =>
            {
                if (distances.Count < 256)
                {
                    Add(new Vec3d((double)x + 0.5, (double)y + 0.3, (double)z + 0.5), origin);
                }
            });
            return;
        }
        int num6 = Math.Clamp(cfg.GoblinScavengerBlocksPerSearch, 1, 1000000);
        int num7 = Math.Max(1, num6 - 256);
        int sliceCount = GoblinScavengerRules.SliceCount(num2, vertical, num7);
        if (!track.Sweeping || track.SweepDim != dim || track.SweepReach != num2 || track.SweepVertical != vertical || track.SweepBudget != num7)
        {
            track.ResetSweep();
            track.Sweeping = true;
            track.SweepX = num3;
            track.SweepY = num4;
            track.SweepZ = num5;
            track.SweepDim = dim;
            track.SweepReach = num2;
            track.SweepVertical = vertical;
            track.SweepBudget = num7;
        }
        else
        {
            double num8 = num3 - track.SweepX;
            double num9 = num4 - track.SweepY;
            double num10 = num5 - track.SweepZ;
            double reanchorBlocks = GoblinAuraMath.FiniteClamp(cfg.GoblinScavengerReanchorBlocks, 4.0, 0.0, 48.0);
            int num11 = GoblinScavengerRules.AnchorAction(track.Cursor, sliceCount, Math.Sqrt(num8 * num8 + num9 * num9 + num10 * num10), reanchorBlocks);
            if (num11 != 0)
            {
                if (num11 == 1)
                {
                    track.Cursor = 0;
                }
                track.SweepX = num3;
                track.SweepY = num4;
                track.SweepZ = num5;
            }
        }
        double num12 = range * range;
        for (int num13 = track.Hits.Count - 1; num13 >= 0; num13--)
        {
            Hit hit = track.Hits[num13];
            double num14 = (double)hit.X + 0.5 - origin.X;
            double num15 = (double)hit.Y + 0.3 - origin.Y;
            double num16 = (double)hit.Z + 0.5 - origin.Z;
            if (num14 * num14 + num15 * num15 + num16 * num16 > num12 || !hashSet.Contains(blockAccessor.GetBlockId(new BlockPos(hit.X, hit.Y, hit.Z, dim))))
            {
                track.Hits.RemoveAt(num13);
            }
        }
        GoblinScavengerRules.SliceBounds(track.Cursor, num2, vertical, num7, out var minX, out var minY, out var minZ, out var maxX, out var maxY, out var maxZ);
        track.Cursor++;
        WalkBox(blockAccessor, track.SweepX, track.SweepY, track.SweepZ, dim, minX, minY, minZ, maxX, maxY, maxZ, hashSet, (int x, int y, int z) =>
        {
            if (track.Hits.Count < 256)
            {
                foreach (Hit hit2 in track.Hits)
                {
                    if (hit2.X == x && hit2.Y == y && hit2.Z == z)
                    {
                        return;
                    }
                }
                track.Hits.Add(new Hit
                {
                    X = x,
                    Y = y,
                    Z = z
                });
            }
        });
        foreach (Hit hit3 in track.Hits)
        {
            if (distances.Count >= 256)
            {
                break;
            }
            Add(new Vec3d((double)hit3.X + 0.5, (double)hit3.Y + 0.3, (double)hit3.Z + 0.5), origin);
        }
    }

    private static void WalkBox(IBlockAccessor accessor, int ox, int oy, int oz, int dim, int minX, int minY, int minZ, int maxX, int maxY, int maxZ, HashSet<int> carcassIds, Action<int, int, int> onHit)
    {
        BlockPos minPos = new BlockPos(ox + minX, oy + minY, oz + minZ, dim);
        BlockPos maxPos = new BlockPos(ox + maxX, oy + maxY, oz + maxZ, dim);
        accessor.WalkBlocks(minPos, maxPos, (Block block, int x, int y, int z) =>
        {
            if (carcassIds.Contains(block.Id))
            {
                onHit(x, y, z);
            }
        });
    }

    private void Add(Vec3d at, Vec3d origin)
    {
        Vec3d vec3d = at - origin;
        distances.Add(vec3d.Length());
        offsets.Add(vec3d);
    }

    private HashSet<int> CarcassIds()
    {
        if (carcassIds != null)
        {
            return carcassIds;
        }
        HashSet<int> hashSet = new HashSet<int>();
        foreach (Block block in sapi.World.Blocks)
        {
            if (block.Code != null && block.Id != 0 && block.Code.Domain == "game" && block.Code.Path.StartsWith("carcass-", StringComparison.Ordinal))
            {
                hashSet.Add(block.Id);
            }
        }
        carcassIds = hashSet;
        return hashSet;
    }

    public override void Dispose()
    {
        sapi?.Event.UnregisterGameTickListener(tickId);
        base.Dispose();
    }
}
