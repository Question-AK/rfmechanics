using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class GoblinSunModSystem : ModSystem
{
    private sealed class Track
    {
        public double LastDays = double.NaN;

        public double SunSeconds;

        public double SpitSeconds;
    }

    internal const string SizzleKey = "rfmechanics:sizzling";

    private const int TickMs = 500;

    private const double TickSlackSeconds = 0.05;

    private const int ColumnBlocks = 40;

    private readonly Dictionary<long, Track> tracks = new Dictionary<long, Track>();

    private readonly List<long> gone = new List<long>();

    private readonly HashSet<long> present = new HashSet<long>();

    private ICoreServerAPI? sapi;

    private long tickId;

    private double sinceProbe;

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
        if (sapi == null || config == null)
        {
            return;
        }
        double num = GoblinAuraMath.FiniteClamp(config.GoblinSunProbeSeconds, 2.0, 0.5, 30.0);
        sinceProbe += dt;
        if (sinceProbe + 0.05 < num)
        {
            return;
        }
        double elapsed = sinceProbe;
        sinceProbe = 0.0;
        present.Clear();
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        for (int i = 0; i < allOnlinePlayers.Length; i++)
        {
            EntityPlayer entity = allOnlinePlayers[i].Entity;
            if (entity != null && RaceFeedbackModSystem.HasBehaviorState(entity))
            {
                present.Add(entity.EntityId);
                Probe(entity, config, elapsed);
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

    private void Probe(EntityPlayer self, RFMechanicsConfig cfg, double elapsed)
    {
        if (!self.Alive || !GoblinScoutingPatch.IsGoblin(self, cfg))
        {
            tracks.Remove(self.EntityId);
            SetSizzle(self, on: false);
            return;
        }
        if (!tracks.TryGetValue(self.EntityId, out Track value))
        {
            value = new Track();
            tracks[self.EntityId] = value;
        }
        bool inSun = (cfg.EnableGoblinSunDecay || cfg.EnableGoblinSunSizzle) && InDirectSun(self, cfg);
        double totalDays = self.World.Calendar.TotalDays;
        if (cfg.EnableGoblinSunDecay && !double.IsNaN(value.LastDays))
        {
            double days = GoblinSunRules.ExtraAgeDays(totalDays - value.LastDays, inSun, GoblinAuraMath.FiniteClamp(cfg.GoblinSunDecayFactor, 4.0, 1.0, 20.0));
            GoblinRotAuraState.AddSunAge(self, days);
        }
        value.LastDays = totalDays;
        value.SunSeconds = GoblinSunRules.SunSeconds(value.SunSeconds, elapsed, inSun, alive: true);
        bool flag = cfg.EnableGoblinSunSizzle && GoblinSunRules.Sizzling(value.SunSeconds, GoblinAuraMath.FiniteClamp(cfg.GoblinSunSizzleAfterSeconds, 60.0, 0.0, 3600.0));
        SetSizzle(self, flag);
        if (cfg.EnableGoblinSunSpitLoss)
        {
            int num = GoblinSunRules.SpitLoss(value.SpitSeconds, elapsed, flag, GoblinAuraMath.FiniteClamp(cfg.GoblinSunSpitLossSeconds, 30.0, 1.0, 3600.0), out value.SpitSeconds);
            if (num > 0)
            {
                LoseSpit(self, num);
            }
        }
    }

    private static void LoseSpit(EntityPlayer self, int lost)
    {
        SyncedTreeAttribute watchedAttributes = self.WatchedAttributes;
        int num = watchedAttributes.GetInt("rfmechanics:spitCharges");
        int num2 = GoblinSunRules.ChargesAfterLoss(num, lost);
        if (num2 != num)
        {
            watchedAttributes.SetInt("rfmechanics:spitCharges", num2);
            watchedAttributes.MarkPathDirty("rfmechanics:spitCharges");
        }
    }

    private static void SetSizzle(EntityPlayer self, bool on)
    {
        SyncedTreeAttribute watchedAttributes = self.WatchedAttributes;
        if (watchedAttributes.GetBool("rfmechanics:sizzling") != on)
        {
            watchedAttributes.SetBool("rfmechanics:sizzling", on);
            watchedAttributes.MarkPathDirty("rfmechanics:sizzling");
        }
    }

    private bool InDirectSun(EntityPlayer self, RFMechanicsConfig cfg)
    {
        IBlockAccessor blockAccessor = self.World.BlockAccessor;
        int x = (int)Math.Floor(self.Pos.X);
        int num = (int)Math.Floor(self.Pos.Y + self.LocalEyePos.Y);
        int z = (int)Math.Floor(self.Pos.Z);
        int dimension = self.Pos.Dimension;
        BlockPos blockPos = new BlockPos(x, num, z, dimension);
        int lightLevel = blockAccessor.GetLightLevel(blockPos, EnumLightLevelType.TimeOfDaySunLight);
        int minSunLight = Math.Clamp(cfg.GoblinRegenSunLight, 0, 32);
        if (!GoblinSunRules.InDirectSun(lightLevel, minSunLight, columnOpen: true))
        {
            return false;
        }
        int num2 = Math.Min(num + 40, blockAccessor.MapSizeY - 1);
        blockPos.Y = num + 1;
        while (blockPos.Y <= num2)
        {
            if (blockAccessor.GetBlock(blockPos).LightAbsorption > 0)
            {
                return false;
            }
            blockPos.Y++;
        }
        return true;
    }

    public override void Dispose()
    {
        sapi?.Event.UnregisterGameTickListener(tickId);
        base.Dispose();
    }
}
