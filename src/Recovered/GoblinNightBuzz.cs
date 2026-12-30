using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinNightBuzz : ModSystem
{
    private sealed class Track
    {
        public double SinceSearch = double.MaxValue;

        public long[] Sent = Array.Empty<long>();
    }

    public const string Channel = "rfmechanics:goblin-night-buzz-v1";

    private const int TickMs = 500;

    private const double TickSlackSeconds = 0.05;

    private readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();

    private readonly HashSet<string> present = new HashSet<string>();

    private readonly List<string> gone = new List<string>();

    private readonly List<Entity> candidates = new List<Entity>();

    private readonly List<double> distances = new List<double>();

    private ICoreServerAPI? sapi;

    private IServerNetworkChannel? channel;

    private bool disabled;

    public override void Start(ICoreAPI api)
    {
        api.Network.RegisterChannel("rfmechanics:goblin-night-buzz-v1").RegisterMessageType<GoblinNightBuzzTargets>();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        channel = api.Network.GetChannel("rfmechanics:goblin-night-buzz-v1");
        api.Event.RegisterGameTickListener(Tick, 500);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || channel == null || config == null || disabled)
        {
            return;
        }
        present.Clear();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            if (allOnlinePlayers[i] is IServerPlayer { ConnectionState: EnumClientState.Playing, Entity: { } entity } serverPlayer && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                present.Add(serverPlayer.PlayerUID);
                try
                {
                    Sense(serverPlayer, entity, config, dt);
                }
                catch (Exception ex)
                {
                    disabled = true;
                    sapi.Logger.Warning("[rfmechanics] Goblin night buzz disabled: {0}", ex);
                    return;
                }
            }
        }
        gone.Clear();
        foreach (string key in tracks.Keys)
        {
            if (!present.Contains(key))
            {
                gone.Add(key);
            }
        }
        foreach (string item in gone)
        {
            tracks.Remove(item);
        }
    }

    private void Sense(IServerPlayer player, EntityPlayer self, RFMechanicsConfig cfg, float dt)
    {
        if (!tracks.TryGetValue(player.PlayerUID, out Track value))
        {
            value = new Track();
            tracks[player.PlayerUID] = value;
        }
        if (!self.Alive || !GoblinScoutingPatch.IsGoblin(self, cfg) || !GoblinNightBuzzRules.Gate(cfg.EnableGoblinNightBuzz, IsNightDark(self, cfg), GoblinRotAuraState.Read(self, cfg).Level > 0.0, GoblinScoutingPatch.HasEmittingHeldLight(self)))
        {
            value.SinceSearch = double.MaxValue;
            Send(player, value, Array.Empty<long>());
            return;
        }
        value.SinceSearch += dt;
        if (!(value.SinceSearch + 0.05 < GoblinNightBuzzRules.SearchPeriod(cfg.GoblinNightBuzzRefreshSeconds, cfg.GoblinScavengerSearchSeconds)))
        {
            value.SinceSearch = 0.0;
            Send(player, value, Search(self, cfg));
        }
    }

    private long[] Search(EntityPlayer self, RFMechanicsConfig cfg)
    {
        float num = (float)GoblinNightBuzzRules.Range(cfg.GoblinNightBuzzRange);
        int max = GoblinNightBuzzRules.MaxTargets(cfg.GoblinNightBuzzMaxTargets);
        Vec3d xYZ = self.Pos.XYZ;
        candidates.Clear();
        distances.Clear();
        Entity[] entitiesAround = sapi.World.GetEntitiesAround(xYZ, num, num, (Entity e) => IsSmallLivingAnimal(e, self, cfg));
        foreach (Entity entity in entitiesAround)
        {
            candidates.Add(entity);
            distances.Add(Math.Sqrt(entity.Pos.SquareDistanceTo(xYZ)));
        }
        int[] array = GoblinNightBuzzRules.Nearest(distances.ToArray(), num, max);
        long[] array2 = new long[array.Length];
        for (int num3 = 0; num3 < array.Length; num3++)
        {
            array2[num3] = candidates[array[num3]].EntityId;
        }
        Array.Sort(array2);
        return array2;
    }

    internal static bool IsNightDark(EntityPlayer self, RFMechanicsConfig cfg)
    {
        IWorldAccessor world = self.World;
        BlockPos pos = new BlockPos((int)self.Pos.X, (int)(self.Pos.Y + self.LocalEyePos.Y), (int)self.Pos.Z, self.Pos.Dimension);
        return GoblinNightBuzzRules.Dark(world.Calendar.GetSunPosition(self.Pos.XYZ, world.Calendar.TotalDays).Y > 0f, world.BlockAccessor.GetLightLevel(pos, EnumLightLevelType.MaxTimeOfDayLight), world.BlockAccessor.GetLightLevel(pos, EnumLightLevelType.OnlyBlockLight), cfg.GoblinScoutingMaxAmbientLight);
    }

    private static bool IsSmallLivingAnimal(Entity e, EntityPlayer self, RFMechanicsConfig cfg)
    {
        if (e.Pos.Dimension != self.Pos.Dimension)
        {
            return false;
        }
        Vec2f collisionBoxSize = e.Properties.CollisionBoxSize;
        ITreeAttribute treeAttribute = e.WatchedAttributes.GetTreeAttribute("ownedby");
        return GoblinNightBuzzRules.IsTarget(e.Alive && e is EntityAgent, e is EntityPlayer, treeAttribute != null && treeAttribute.GetString("uid") == self.PlayerUID, collisionBoxSize.X, collisionBoxSize.Y, cfg.GoblinGnawMaxVolume);
    }

    private void Send(IServerPlayer player, Track track, long[] ids)
    {
        if (!GoblinNightBuzzRules.SameTargets(track.Sent, ids))
        {
            track.Sent = ids;
            channel.SendPacket(new GoblinNightBuzzTargets
            {
                EntityIds = ids
            }, player);
        }
    }
}
