using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class GoblinSunSteamClient : ModSystem
{
    private sealed class SunState
    {
        public double SinceCheck = double.MaxValue;

        public bool InSun;
    }

    private const int TickMs = 100;

    private readonly Dictionary<long, SunState> states = new Dictionary<long, SunState>();

    private readonly List<long> gone = new List<long>();

    private readonly HashSet<long> seen = new HashSet<long>();

    private ICoreClientAPI? capi;

    private bool disabled;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.RegisterGameTickListener(Tick, 100);
        api.Event.LeaveWorld += states.Clear;
    }

    private void Tick(float dt)
    {
        if (capi == null || disabled || capi.IsGamePaused)
        {
            return;
        }
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (entityPlayer == null || config == null || !config.EnableGoblinSunSteam)
        {
            return;
        }
        try
        {
            double num = GoblinAuraMath.FiniteClamp(config.GoblinSunSizzleRange, 6.0, 1.0, 32.0);
            double num2 = GoblinAuraMath.FiniteClamp(config.GoblinSunProbeSeconds, 2.0, 0.5, 30.0);
            seen.Clear();
            IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
            for (int i = 0; i < allOnlinePlayers.Length; i++)
            {
                EntityPlayer entity = allOnlinePlayers[i].Entity;
                if (entity != null && entity.Alive && entity.Pos.Dimension == entityPlayer.Pos.Dimension && !((double)entity.Pos.XYZ.SquareDistanceTo(entityPlayer.Pos.XYZ) > num * num) && GoblinScoutingPatch.IsGoblin(entity, config))
                {
                    seen.Add(entity.EntityId);
                    if (!states.TryGetValue(entity.EntityId, out SunState value))
                    {
                        value = new SunState();
                        states[entity.EntityId] = value;
                    }
                    value.SinceCheck += dt;
                    if (value.SinceCheck >= num2)
                    {
                        value.SinceCheck = 0.0;
                        value.InSun = InDirectSun(entity, config);
                    }
                    bool flag = entity.WatchedAttributes.GetBool("rfmechanics:sizzling");
                    if (value.InSun | flag)
                    {
                        Puff(entity, config, flag);
                    }
                }
            }
            gone.Clear();
            foreach (long key in states.Keys)
            {
                if (!seen.Contains(key))
                {
                    gone.Add(key);
                }
            }
            foreach (long item in gone)
            {
                states.Remove(item);
            }
        }
        catch (Exception ex)
        {
            disabled = true;
            capi.Logger.Warning("[rfmechanics] Goblin sun steam disabled: {0}", ex);
        }
    }

    private bool InDirectSun(EntityPlayer goblin, RFMechanicsConfig cfg)
    {
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        int num = (int)Math.Floor(goblin.Pos.X);
        int num2 = (int)Math.Floor(goblin.Pos.Y + goblin.LocalEyePos.Y);
        int num3 = (int)Math.Floor(goblin.Pos.Z);
        int lightLevel = blockAccessor.GetLightLevel(new BlockPos(num, num2, num3, goblin.Pos.Dimension), EnumLightLevelType.TimeOfDaySunLight);
        int minSunLight = Math.Clamp(cfg.GoblinRegenSunLight, 0, 32);
        return GoblinSunRules.InDirectSun(lightLevel, minSunLight, num2 > blockAccessor.GetRainMapHeightAt(num, num3));
    }

    private void Puff(EntityPlayer goblin, RFMechanicsConfig cfg, bool sizzling)
    {
        int num = Math.Min(GoblinCoatRules.DripCount(sizzling ? cfg.GoblinSunSteamSizzlePerSecond : cfg.GoblinSunSteamFaintPerSecond, 0.1, capi.World.Rand.NextDouble()), 20);
        if (num != 0)
        {
            float num2 = (float)GoblinAuraMath.FiniteClamp(sizzling ? cfg.GoblinSunSteamSizzleSize : cfg.GoblinSunSteamSize, 0.2, 0.02, 1.0);
            int num3 = (int)GoblinAuraMath.FiniteClamp(sizzling ? cfg.GoblinSunSteamSizzleAlpha : cfg.GoblinSunSteamAlpha, 60.0, 0.0, 255.0);
            double num4 = goblin.LocalEyePos.Y * 0.85;
            capi.World.SpawnParticles(new SimpleParticleProperties
            {
                ParticleModel = EnumParticleModel.Quad,
                Color = ColorUtil.ToRgba(num3, 205, 205, 210),
                MinQuantity = num,
                AddQuantity = 0f,
                MinPos = new Vec3d(goblin.Pos.X - 0.2, goblin.Pos.Y + num4, goblin.Pos.Z - 0.2),
                AddPos = new Vec3d(0.4, 0.1, 0.4),
                MinVelocity = new Vec3f(-0.03f, 0.25f, -0.03f),
                AddVelocity = new Vec3f(0.06f, 0.15f, 0.06f),
                MinSize = num2 * 0.8f,
                MaxSize = num2 * 1.2f,
                LifeLength = 1.2f,
                addLifeLength = 0.8f,
                GravityEffect = 0f,
                WithTerrainCollision = false,
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -num3)
            });
        }
    }
}
