using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

/// <summary>Short-lived voxel flies born in world space; never translated with the player.</summary>
internal sealed class GoblinFlyRenderer : IRenderer
{
    public double RenderOrder => 0.39;
    public int RenderRange => 48;

    internal GoblinFlyRenderer(ICoreClientAPI api, GoblinFlySprites sprites)
    {
        capi = api;
        this.sprites = sprites;
        hazeCubes = new GoblinHazeRenderer(api);
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "rfgoblinflies");
    }
    private readonly ICoreClientAPI capi;

    private readonly GoblinFlySprites sprites;

    private readonly GoblinHazeRenderer hazeCubes;
    private readonly Random random = new();
    private readonly Dictionary<long, Cloud> clouds = new();
    private Vec3d? previousCamera;
    private bool failed;

    private sealed class Fly
    {
        public int Slot;

        public bool Extra;
        public double Phase, Age, Lifetime, SizeScale;
        public Vec3d Spawn = new(), Velocity = new();
        public Vec3d? PreviousPosition;
        public float Alpha;
    }

    private sealed class Cloud
    {
        public Vec3d Body = new();
        public readonly List<Fly> Flies = new();

        public int Shown = -1;

        public int ExtraShown;

        public double SinceStep;

        public double ExtraSinceStep;

        public Vec3d Lean = new Vec3d();

        public Vec3d? Target;

        public Vec3d? LastOffset;

        public Vec3d? GatherPoint;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (failed)
        {
            return;
        }
        try
        {
            RFMechanicsConfig config = RFMechanicsModSystem.Config;
            EntityPlayer entityPlayer = capi.World.Player?.Entity;
            if (config == null || entityPlayer == null || capi.IsGamePaused || !float.IsFinite(deltaTime) || deltaTime <= 0f)
            {
                return;
            }
            float[] cameraMatrixOriginf = capi.Render.CameraMatrixOriginf;
            Vec3d cameraPos = entityPlayer.CameraPos;
            Vec3d camera = GoblinFlyGeometry.Camera(cameraPos, cameraMatrixOriginf);
            if ((double)deltaTime > 0.25 || (previousCamera != null && camera.SquareDistanceTo(previousCamera) > 64f))
            {
                clouds.Clear();
                previousCamera = camera;
            }
            double num = Math.Min(deltaTime, 0.1);
            Vec3d vec3d = previousCamera ?? camera;
            previousCamera = camera;
            List<Entity> auraFlySources = GoblinRotFliesShared.GetAuraFlySources(capi, config);
            auraFlySources.Sort((Entity a, Entity b) => a.Pos.XYZ.SquareDistanceTo(camera).CompareTo(b.Pos.XYZ.SquareDistanceTo(camera)));
            HashSet<long> hashSet = new HashSet<long>();
            List<GoblinSpriteFly> list = new List<GoblinSpriteFly>();
            List<GoblinHazeCube> list2 = new List<GoblinHazeCube>();
            int num2 = Math.Clamp(config.GoblinRotFliesRenderCap, 16, 512);
            foreach (Entity item in auraFlySources)
            {
                if (!item.Alive || item.Pos.Dimension != entityPlayer.Pos.Dimension)
                {
                    continue;
                }
                GoblinAuraShape shape = GoblinRotAuraState.ReadVisual(item);
                if (!shape.Active)
                {
                    continue;
                }
                hashSet.Add(item.EntityId);
                Vec3d xYZ = item.Pos.XYZ;
                double num3 = Math.Clamp(item.CollisionBox?.Y2 ?? 0.9f, 0.3, 3.0);
                if (!clouds.TryGetValue(item.EntityId, out Cloud value) || value.Body.SquareDistanceTo(xYZ) > 64f)
                {
                    value = new Cloud
                    {
                        Body = xYZ
                    };
                    clouds[item.EntityId] = value;
                }
                value.Body = xYZ;
                Vec3d vec3d2 = AimAtTarget(value, item, xYZ, num3, config, out var gather);
                double num4 = Math.Min(1.0, num);
                value.Lean.Add((vec3d2.X - value.Lean.X) * num4, (vec3d2.Y - value.Lean.Y) * num4, (vec3d2.Z - value.Lean.Z) * num4);
                double num5 = Safe(config.GoblinScavengerLeanBlocks, 0.6, 0.0, 2.0);
                bool flag = config.EnableGoblinNest && GoblinRotAuraState.ReadNest(item);
                double num6 = (flag ? GoblinNestRules.FlyHeight(config.GoblinNestFlyHeight) : 0.45);
                Vec3d target = xYZ.AddCopy(value.Lean.X * num5, num3 * num6 + value.Lean.Y * num5, value.Lean.Z * num5);
                int num7 = GoblinFlyGeometry.AuraCount(shape, config);
                double stepSeconds = Safe(config.GoblinFlyStepDownSeconds, 0.5, 0.05, 10.0);
                value.SinceStep += num;
                int num8 = ((value.Shown < 0) ? num7 : GoblinSunRules.StepCount(value.Shown, num7, value.SinceStep, stepSeconds));
                if (num8 != value.Shown)
                {
                    value.SinceStep = 0.0;
                }
                value.Shown = num8;
                int num9 = num8;
                if (gather)
                {
                    value.GatherPoint = value.Target;
                }
                int target2 = (gather ? GoblinScavengerRules.ExtraCount(GoblinFlyGeometry.FindBase(shape, config), Safe(config.GoblinScavengerGatherFraction, 0.3, 0.0, 1.0)) : 0);
                value.ExtraSinceStep += num;
                int num10 = GoblinSunRules.StepCount(value.ExtraShown, target2, value.ExtraSinceStep, stepSeconds);
                if (num10 != value.ExtraShown)
                {
                    value.ExtraSinceStep = 0.0;
                }
                value.ExtraShown = num10;
                Vec3d vec3d3 = ((num10 > 0) ? value.GatherPoint : null);
                EnsureFlies(value, num9, extra: false, target, vec3d3, num3, shape, config, flag);
                if (vec3d3 != null)
                {
                    EnsureFlies(value, num10, extra: true, target, vec3d3, num3, shape, config, flag);
                }
                for (int num11 = value.Flies.Count - 1; num11 >= 0; num11--)
                {
                    Fly fly = value.Flies[num11];
                    bool flag2 = fly.Slot >= (fly.Extra ? num10 : num9);
                    fly.Alpha = Math.Clamp(fly.Alpha + (float)(num / 0.5) * (float)((!flag2) ? 1 : (-1)), 0f, 1f);
                    if (flag2 && fly.Alpha <= 0f)
                    {
                        value.Flies.RemoveAt(num11);
                        continue;
                    }
                    bool flag3 = fly.Age < 0.0;
                    fly.Age += num;
                    if (fly.Age < 0.0)
                    {
                        continue;
                    }
                    if (flag3 || fly.Age >= fly.Lifetime)
                    {
                        if (flag2)
                        {
                            value.Flies.RemoveAt(num11);
                            continue;
                        }
                        SpawnFly(fly, target, vec3d3, num3, shape, config, flag);
                    }
                    double num12 = (fly.Extra ? Safe(config.GoblinRotFliesSize, 0.035, 0.01, 0.25) : Safe(config.GoblinHazeSize, 0.035, 0.01, 0.25)) * fly.SizeScale;
                    Vec3d vec3d4 = fly.Spawn + fly.Velocity * fly.Age;
                    vec3d4.Y += (Math.Sin(fly.Age * 1.4 + fly.Phase) - Math.Sin(fly.Phase)) * 0.025;
                    Vec3d? obj = fly.PreviousPosition ?? vec3d4;
                    fly.PreviousPosition = vec3d4;
                    double num13 = Safe(config.GoblinRotFliesCameraClearance, 0.8, 0.5, 3.0) + num12;
                    if (GoblinFlyGeometry.CrossesCamera(obj - vec3d, vec3d4 - camera, num13))
                    {
                        continue;
                    }
                    Vec3d vec3d5 = vec3d4 - cameraPos;
                    double num14 = (double)cameraMatrixOriginf[0] * vec3d5.X + (double)cameraMatrixOriginf[4] * vec3d5.Y + (double)cameraMatrixOriginf[8] * vec3d5.Z + (double)cameraMatrixOriginf[12];
                    double num15 = (double)cameraMatrixOriginf[1] * vec3d5.X + (double)cameraMatrixOriginf[5] * vec3d5.Y + (double)cameraMatrixOriginf[9] * vec3d5.Z + (double)cameraMatrixOriginf[13];
                    double num16 = (double)cameraMatrixOriginf[2] * vec3d5.X + (double)cameraMatrixOriginf[6] * vec3d5.Y + (double)cameraMatrixOriginf[10] * vec3d5.Z + (double)cameraMatrixOriginf[14];
                    if (num16 < 0.0 && num16 > -2.5 && num14 * num14 + num15 * num15 < num16 * num16 * 0.16)
                    {
                        continue;
                    }
                    Vec3d vec3d6 = vec3d4 - xYZ;
                    Cuboidf collisionBox = item.CollisionBox;
                    if (collisionBox != null && vec3d6.X >= (double)collisionBox.X1 - num12 && vec3d6.X <= (double)collisionBox.X2 + num12 && vec3d6.Y >= (double)collisionBox.Y1 - num12 && vec3d6.Y <= (double)collisionBox.Y2 + num12 && vec3d6.Z >= (double)collisionBox.Z1 - num12 && vec3d6.Z <= (double)collisionBox.Z2 + num12)
                    {
                        continue;
                    }
                    BlockPos pos = new BlockPos((int)Math.Floor(vec3d4.X), (int)Math.Floor(vec3d4.Y), (int)Math.Floor(vec3d4.Z), item.Pos.Dimension);
                    Block block = capi.World.BlockAccessor.GetBlock(pos);
                    if (block.Id != 0)
                    {
                        Cuboidf[] collisionBoxes = block.GetCollisionBoxes(capi.World.BlockAccessor, pos);
                        if (collisionBoxes != null && collisionBoxes.Length != 0)
                        {
                            continue;
                        }
                    }
                    double num17 = vec3d4.DistanceTo(camera);
                    double num18 = Math.Min(0.5, fly.Lifetime * 0.3);
                    float num19 = GoblinFlyGeometry.SmoothFade(fly.Age / num18) * GoblinFlyGeometry.SmoothFade((fly.Lifetime - fly.Age) / num18);
                    float num20 = fly.Alpha * num19 * GoblinFlyGeometry.Opacity(shape, config) * (float)Math.Clamp((32.0 - num17) / 8.0, 0.0, 1.0) * (float)Math.Clamp((num17 - num13) / 0.35, 0.0, 1.0);
                    if (num20 <= 0.01f)
                    {
                        continue;
                    }
                    if (fly.Extra)
                    {
                        if (list.Count < num2)
                        {
                            list.Add(new GoblinSpriteFly(vec3d4, num12, num20));
                        }
                    }
                    else if (list2.Count < num2)
                    {
                        list2.Add(new GoblinHazeCube(vec3d4, num12, num20, item.Pos.Dimension));
                    }
                }
            }
            List<long> list3 = new List<long>();
            foreach (long key in clouds.Keys)
            {
                if (!hashSet.Contains(key))
                {
                    list3.Add(key);
                }
            }
            foreach (long item2 in list3)
            {
                clouds.Remove(item2);
            }
            hazeCubes.Draw(list2, cameraPos, camera);
            sprites.Draw(list, cameraPos, camera);
        }
        catch (Exception ex)
        {
            failed = true;
            clouds.Clear();
            capi.Logger.Error("[rfmechanics] Goblin fly renderer disabled: {0}", ex);
        }
    }

    private static double Safe(double value, double fallback, double min, double max) => GoblinAuraMath.FiniteClamp(value, fallback, min, max);

    private static Vec3d AimAtTarget(Cloud cloud, Entity goblin, Vec3d body, double height, RFMechanicsConfig cfg, out bool gather)
    {
        gather = false;
        Vec3d vec3d = GoblinRotAuraState.ReadLean(goblin);
        if (vec3d == null)
        {
            cloud.Target = null;
            cloud.LastOffset = null;
            return new Vec3d();
        }
        if (cloud.LastOffset == null || (double)cloud.LastOffset.SquareDistanceTo(vec3d) > 1E-06)
        {
            cloud.Target = body.AddCopy(vec3d.X, vec3d.Y, vec3d.Z);
            cloud.LastOffset = vec3d;
        }
        Vec3d vec3d2 = cloud.Target - body.AddCopy(0.0, height * 0.5, 0.0);
        double distance = vec3d2.Length();
        double num = GoblinScavengerRules.LeanStrength(distance, Safe(cfg.GoblinScavengerRange, 12.0, 1.0, 48.0), Safe(cfg.GoblinScavengerLeanMinStrength, 0.25, 0.0, 1.0));
        gather = cfg.EnableGoblinScavengerGather && GoblinScavengerRules.GatherActive(distance, Safe(cfg.GoblinScavengerGatherBlocks, 3.0, 0.0, 16.0));
        double[] array = GoblinScavengerRules.Direction(vec3d2.X, vec3d2.Y, vec3d2.Z);
        return new Vec3d(array[0] * num, array[1] * num, array[2] * num);
    }

    private void EnsureFlies(Cloud cloud, int count, bool extra, Vec3d target, Vec3d? gatherAt, double height, GoblinAuraShape shape, RFMechanicsConfig cfg, bool nest)
    {
        HashSet<int> hashSet = new HashSet<int>();
        foreach (Fly fly2 in cloud.Flies)
        {
            if (fly2.Extra == extra)
            {
                hashSet.Add(fly2.Slot);
            }
        }
        for (int i = 0; i < count; i++)
        {
            if (!hashSet.Contains(i))
            {
                Fly fly = new Fly
                {
                    Slot = i,
                    Extra = extra
                };
                SpawnFly(fly, target, gatherAt, height, shape, cfg, nest);
                fly.Age = (0.0 - random.NextDouble()) * fly.Lifetime;
                cloud.Flies.Add(fly);
            }
        }
    }

    private void SpawnFly(Fly fly, Vec3d target, Vec3d? gatherAt, double height, GoblinAuraShape shape, RFMechanicsConfig cfg, bool nest)
    {
        if (fly.Extra && gatherAt != null)
        {
            target = gatherAt;
        }
        double radius = shape.Radius;
        double num;
        if (fly.Extra)
        {
            num = ((fly.Slot % 4 == 0) ? (Math.Min(0.65, radius * 0.8) * (0.8 + random.NextDouble() * 0.2)) : (radius * ((fly.Slot % 4 == 1) ? (0.78 + random.NextDouble() * 0.17) : (0.2 + random.NextDouble() * 0.55))));
        }
        else
        {
            num = GoblinHazeRules.SpawnRadial(radius, random.NextDouble());
        }
        double num2 = random.NextDouble() * Math.PI * 2.0;
        double num3 = Math.Min((double)shape.VerticalHalfExtent * 0.65, height * 0.7 + shape.Radius * 0.025);
        if (nest)
        {
            num3 = Math.Min(num3, height * GoblinNestRules.FlyHeight(cfg.GoblinNestFlyHeight));
        }
        fly.Spawn = target.AddCopy(Math.Cos(num2) * num, (random.NextDouble() * 2.0 - 1.0) * num3, Math.Sin(num2) * num);
        double num4 = random.NextDouble() * Math.PI * 2.0;
        double num5 = (fly.Extra ? (Safe(cfg.GoblinRotFliesSpeed, 0.12, 0.0, 2.0) * GoblinNestRules.FlySpeedFactor(nest, cfg.GoblinNestFlySpeedFactor)) : (Safe(cfg.GoblinHazeDriftSpeed, 0.12, 0.0, 2.0) * GoblinNestRules.FlySpeedFactor(nest, cfg.GoblinNestFlySpeedFactor)));
        fly.Velocity = new Vec3d(Math.Cos(num4) * num5, (random.NextDouble() - 0.5) * num5 * 0.3, Math.Sin(num4) * num5);
        fly.Phase = random.NextDouble() * Math.PI * 2.0;
        fly.SizeScale = 0.85 + random.NextDouble() * 0.3;
        fly.Lifetime = Safe(cfg.GoblinRotFliesLifeSeconds, 2.0, 0.5, 5.0) * (0.75 + random.NextDouble() * 0.5);
        fly.Age = 0.0;
        fly.PreviousPosition = null;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        clouds.Clear();
        hazeCubes.Dispose();
    }
}
