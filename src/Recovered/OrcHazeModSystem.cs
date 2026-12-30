using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public class OrcHazeModSystem : ModSystem
{
    private ICoreClientAPI? capi;

    private long tick;

    private bool disabled;

    private readonly HashSet<long> seen = new HashSet<long>();

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        tick = api.Event.RegisterGameTickListener(Tick, Math.Clamp(RFMechanicsModSystem.Config?.HazeTickIntervalMs ?? 150, 50, 1000));
        api.Event.LeaveWorld += Clear;
    }

    private void Clear()
    {
        seen.Clear();
    }

    private void Tick(float dt)
    {
        if (capi == null || disabled || capi.IsGamePaused)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        if (config == null || !config.EnableHaze || entityPlayer == null)
        {
            Clear();
            return;
        }
        try
        {
            float num = (float)OrcMetabolismFeedbackRules.Finite(config.HazeRenderRange, 24.0, 4.0, 64.0);
            seen.Clear();
            Consider(entityPlayer, entityPlayer, config);
            Entity[] entitiesAround = capi.World.GetEntitiesAround(entityPlayer.Pos.XYZ, num, num, (Entity e) => e is EntityPlayer && e.Alive);
            foreach (Entity entity in entitiesAround)
            {
                if (entity.EntityId != entityPlayer.EntityId && seen.Count < 32 && entity.Pos.Dimension == entityPlayer.Pos.Dimension)
                {
                    Consider(entity, entityPlayer, config);
                }
            }
        }
        catch (Exception ex)
        {
            disabled = true;
            Clear();
            capi.Logger.Warning("[rfmechanics] Orc haze disabled: {0}", ex);
        }
    }

    private void Consider(Entity e, Entity self, RFMechanicsConfig cfg)
    {
        if (!e.Alive)
        {
            return;
        }
        PlayerRaceBehavior? behavior = e.GetBehavior<PlayerRaceBehavior>();
        if (behavior == null || behavior.Race != PlayerRace.Orc)
        {
            return;
        }
        int num = e.WatchedAttributes.GetInt("rf-orc-state");
        bool flag = (num & 1) != 0;
        bool flag2 = (num & 2) != 0;
        bool flag3 = (num & 4) != 0;
        if (flag || flag2 || flag3)
        {
            seen.Add(e.EntityId);
            if (flag3)
            {
                Drip(e, cfg);
            }
            else if (flag)
            {
                Emit(e, cfg, cfg.HazeBurnColorRgb, cfg.HazeBurnDensity, cfg.HazeBurnGlow);
            }
            if (flag2)
            {
                Emit(e, cfg, cfg.HazeFrenzyColorRgb, cfg.HazeFrenzyDensity, cfg.HazeFrenzyGlow);
            }
        }
    }

    private static int Count(Random rand, double density)
    {
        double num = OrcMetabolismFeedbackRules.Finite(density, 1.0, 0.0, 20.0);
        return (int)num + ((rand.NextDouble() < num % 1.0) ? 1 : 0);
    }

    private void Emit(Entity e, RFMechanicsConfig cfg, int[]? rgbCfg, double density, int glow)
    {
        Random rand = capi.World.Rand;
        int num = Count(rand, density);
        int[] array = ((rgbCfg != null && rgbCfg.Length >= 3) ? rgbCfg : new int[3] { 150, 130, 110 });
        int color = ColorUtil.ToRgba(Math.Clamp(cfg.HazeOpacity, 10, 150), Math.Clamp(array[0], 0, 255), Math.Clamp(array[1], 0, 255), Math.Clamp(array[2], 0, 255));
        float num2 = (float)Math.Clamp(cfg.HazeParticleSize, 0.02, 0.3);
        float lifeLength = (float)Math.Clamp(cfg.HazeLifeSeconds, 0.3, 30.0);
        for (int i = 0; i < num; i++)
        {
            capi.World.SpawnParticles(new SimpleParticleProperties
            {
                ParticleModel = EnumParticleModel.Quad,
                Color = color,
                MinQuantity = 1f,
                AddQuantity = 0f,
                MinPos = ShellPoint(e, rand),
                AddPos = new Vec3d(0.06, 0.1, 0.06),
                MinVelocity = new Vec3f(-0.025f, 0.15f, -0.025f),
                AddVelocity = new Vec3f(0.05f, 0.1f, 0.05f),
                SelfPropelled = true,
                MinSize = num2 * 0.8f,
                MaxSize = num2,
                LifeLength = lifeLength,
                addLifeLength = 0f,
                GravityEffect = 0f,
                WindAffected = cfg.HazeWindAffected,
                WindAffectednes = 0.7f,
                WithTerrainCollision = true,
                VertexFlags = Math.Clamp(glow, 0, 255),
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f),
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 1.5f)
            });
        }
    }

    private void Drip(Entity e, RFMechanicsConfig cfg)
    {
        Random rand = capi.World.Rand;
        int num = Count(rand, cfg.HazeBloodDripDensity);
        int[] hazeBloodDripColorRgb = cfg.HazeBloodDripColorRgb;
        int[] array = ((hazeBloodDripColorRgb != null && hazeBloodDripColorRgb.Length >= 3) ? cfg.HazeBloodDripColorRgb : new int[3] { 140, 10, 10 });
        int color = ColorUtil.ToRgba(230, Math.Clamp(array[0], 0, 255), Math.Clamp(array[1], 0, 255), Math.Clamp(array[2], 0, 255));
        float lifeLength = (float)Math.Clamp(cfg.HazeBloodDripLifeSeconds, 0.2, 5.0);
        Cuboidf selectionBox = e.SelectionBox;
        for (int i = 0; i < num; i++)
        {
            Vec3d minPos = new Vec3d(e.Pos.X + (rand.NextDouble() - 0.5) * (double)selectionBox.XSize, e.Pos.Y + (double)selectionBox.Y1 + (0.35 + rand.NextDouble() * 0.45) * (double)selectionBox.YSize, e.Pos.Z + (rand.NextDouble() - 0.5) * (double)selectionBox.ZSize);
            capi.World.SpawnParticles(new SimpleParticleProperties
            {
                ParticleModel = EnumParticleModel.Cube,
                Color = color,
                MinQuantity = 1f,
                AddQuantity = 0f,
                MinPos = minPos,
                AddPos = new Vec3d(),
                MinVelocity = new Vec3f(-0.05f, -0.2f, -0.05f),
                AddVelocity = new Vec3f(0.1f, 0.1f, 0.1f),
                MinSize = 0.25f,
                MaxSize = 0.45f,
                LifeLength = lifeLength,
                addLifeLength = 0f,
                GravityEffect = 1f,
                WindAffected = false,
                WithTerrainCollision = true
            });
        }
    }

    private static Vec3d ShellPoint(Entity e, Random rand)
    {
        Cuboidf selectionBox = e.SelectionBox;
        double num = rand.NextDouble() * Math.PI * 2.0;
        double num2 = 1.02 + rand.NextDouble() * 0.1;
        return new Vec3d(e.Pos.X + Math.Cos(num) * ((double)selectionBox.XSize / 2.0) * num2, e.Pos.Y + (double)selectionBox.Y1 + rand.NextDouble() * (double)selectionBox.YSize, e.Pos.Z + Math.Sin(num) * ((double)selectionBox.ZSize / 2.0) * num2);
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(tick);
            capi.Event.LeaveWorld -= Clear;
        }
        Clear();
        base.Dispose();
    }
}
