using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public class GoblinSpitFliesModSystem : ModSystem
{
    private GoblinSpitFliesRenderer? renderer;

    private GoblinFlySprites? sprites;
    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;
    public override void StartClientSide(ICoreClientAPI api)
    {
        renderer = new GoblinSpitFliesRenderer(api, SpritesFor(api));
    }

    internal GoblinFlySprites SpritesFor(ICoreClientAPI api)
    {
        return sprites ?? (sprites = new GoblinFlySprites(api));
    }
    public override void Dispose()
    {
        renderer?.Dispose();
        sprites?.Dispose();
        base.Dispose();
    }
}

/// <summary>One persistent original winged sprite per charge, independent of aura recovery.</summary>
internal sealed class GoblinSpitFliesRenderer : IRenderer
{
    private enum SwarmKind
    {
        Charge,
        Fester,
        Coat,
        CoatLeft
    }

    public double RenderOrder => 0.40;
    public int RenderRange => 48;

    internal GoblinSpitFliesRenderer(ICoreClientAPI api, GoblinFlySprites sprites)
    {
        capi = api;
        this.sprites = sprites;
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "rfspitflies");
    }
    private readonly ICoreClientAPI capi;

    private readonly GoblinFlySprites sprites;
    private readonly Random random = new();
    private readonly Dictionary<(long Id, SwarmKind Kind), Swarm> swarms = new Dictionary<(long, SwarmKind), Swarm>();
    private Vec3d? previousCamera;
    private bool failed;

    private sealed class Fly
    {
        public Vec3d Position = new(), Velocity = new(), Target = new();
        public double Retarget, Clock, Phase, Speed;
    }

    private sealed class Swarm
    {
        public Vec3d LastHome = new();
        public int Dimension;

        public int Shown = -1;

        public double SinceStep;
        public readonly List<Fly> Flies = new();
    }

    private readonly record struct Source(Entity Entity, SwarmKind Kind, int Count, double Size, Vec3d Home, double Radius, double Vertical, bool HeldInView, double SpeedFactor = 1.0);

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
            Vec3d vec3d = GoblinFlyGeometry.Camera(cameraPos, cameraMatrixOriginf);
            Vec3d vec3d2 = previousCamera ?? vec3d;
            previousCamera = vec3d;
            double num = Math.Min(deltaTime, 0.1);
            double sizeMin = Safe(config.GoblinRotFlySizeMin, 0.06, 0.01, 0.25);
            double chargeSize = Safe(config.GoblinSpitFliesSize, 0.06, 0.01, 0.25);
            double stepSeconds = Safe(config.GoblinFlyStepDownSeconds, 0.5, 0.05, 10.0);
            HashSet<(long, SwarmKind)> hashSet = new HashSet<(long, SwarmKind)>();
            List<GoblinSpriteFly> list = new List<GoblinSpriteFly>();
            foreach (Source item in Sources(config, entityPlayer, cameraPos, cameraMatrixOriginf, sizeMin, chargeSize))
            {
                (long, SwarmKind) tuple = (item.Entity.EntityId, item.Kind);
                hashSet.Add(tuple);
                if (!swarms.TryGetValue(tuple, out Swarm value) || value.Dimension != item.Entity.Pos.Dimension || item.Home.SquareDistanceTo(value.LastHome) > 64f)
                {
                    value = new Swarm
                    {
                        Dimension = item.Entity.Pos.Dimension
                    };
                    swarms[tuple] = value;
                }
                value.LastHome = item.Home;
                value.SinceStep += num;
                int num2 = ((item.Kind != SwarmKind.Charge || value.Shown < 0) ? item.Count : GoblinSunRules.StepCount(value.Shown, item.Count, value.SinceStep, stepSeconds));
                if (num2 != value.Shown)
                {
                    value.SinceStep = 0.0;
                }
                value.Shown = num2;
                if (value.Flies.Count > num2)
                {
                    value.Flies.RemoveRange(num2, value.Flies.Count - num2);
                }
                while (value.Flies.Count < num2)
                {
                    Fly fly = new Fly
                    {
                        Phase = random.NextDouble() * Math.PI * 2.0
                    };
                    fly.Position = ChooseTarget(item);
                    value.Flies.Add(fly);
                }
                foreach (Fly fly2 in value.Flies)
                {
                    Vec3d position = fly2.Position;
                    Move(fly2, value, item, num, config);
                    double clearance = Safe(config.GoblinRotFliesCameraClearance, 0.8, 0.5, 3.0) + item.Size;
                    if ((item.HeldInView || !GoblinFlyGeometry.CrossesCamera(position - vec3d2, fly2.Position - vec3d, clearance)) && Passable(fly2.Position, item))
                    {
                        list.Add(new GoblinSpriteFly(fly2.Position, item.Size, 1f));
                    }
                }
            }
            List<(long, SwarmKind)> list2 = new List<(long, SwarmKind)>();
            foreach (var key in swarms.Keys)
            {
                if (!hashSet.Contains(key))
                {
                    list2.Add(key);
                }
            }
            foreach (var item2 in list2)
            {
                swarms.Remove(item2);
            }
            sprites.Draw(list, cameraPos, vec3d);
        }
        catch (Exception ex)
        {
            failed = true;
            capi.Logger.Error("[rfmechanics] Goblin sprite fly renderer disabled: {0}", ex);
        }
    }

    private List<Source> Sources(RFMechanicsConfig cfg, EntityPlayer self, Vec3d origin, float[] view, double sizeMin, double chargeSize)
    {
        List<Source> list = new List<Source>();
        double radius = Safe(cfg.GoblinSpitFliesRadius, 1.1, 0.4, 2.0);
        HashSet<long> hashSet = new HashSet<long>();
        foreach (EntityPlayer nearbyGoblin in GoblinRotFliesShared.GetNearbyGoblins(capi, cfg, chargesOnly: true))
        {
            int value = nearbyGoblin.WatchedAttributes.GetInt("rfmechanics:spitCharges");
            hashSet.Add(nearbyGoblin.EntityId);
            list.Add(Body(nearbyGoblin, SwarmKind.Charge, GoblinHazeRules.ChargeFlies(Math.Clamp(value, 0, 32)), chargeSize, radius, cfg));
        }
        if (cfg.EnableGoblinSpitFlies)
        {
            foreach (KeyValuePair<(long, SwarmKind), Swarm> swarm in swarms)
            {
                if (swarm.Key.Item2 == SwarmKind.Charge && swarm.Value.Flies.Count != 0 && !hashSet.Contains(swarm.Key.Item1))
                {
                    Entity entityById = capi.World.GetEntityById(swarm.Key.Item1);
                    if (entityById != null && entityById.Alive && entityById.Pos.Dimension == self.Pos.Dimension)
                    {
                        list.Add(Body(entityById, SwarmKind.Charge, 0, chargeSize, radius, cfg));
                    }
                }
            }
        }
        if (!cfg.EnableGoblinRotFlyCue)
        {
            return list;
        }
        if (cfg.EnableGoblinFester)
        {
            foreach (Entity item in GoblinRotFliesShared.GetFesterMarked(capi, cfg))
            {
                list.Add(FesterSource(item, self, sizeMin, cfg));
            }
        }
        if (cfg.EnableGoblinWeaponCoat)
        {
            foreach (EntityPlayer coatedPlayer in GoblinRotFliesShared.GetCoatedPlayers(capi, cfg))
            {
                bool firstPerson = coatedPlayer.EntityId == self.EntityId && capi.World.Player.CameraMode == EnumCameraMode.FirstPerson;
                for (int i = 0; i < 2; i++)
                {
                    bool flag = i == 1;
                    if (GoblinRotFliesShared.CoatedHand(coatedPlayer, flag, cfg))
                    {
                        Vec3d home = GoblinBladeLine.Point(capi, coatedPlayer, firstPerson, view, cfg, GoblinCoatDripRules.BladeT(cfg.GoblinCoatDripBladeStart, 0.5), flag);
                        list.Add(flag ? new Source(coatedPlayer, SwarmKind.CoatLeft, 3, sizeMin, home, 0.18, 0.1, HeldInView: true) : new Source(coatedPlayer, SwarmKind.Coat, 3, sizeMin, home, 0.18, 0.1, HeldInView: true));
                    }
                }
            }
        }
        return list;
    }

    private Source FesterSource(Entity target, EntityPlayer self, double sizeMin, RFMechanicsConfig cfg)
    {
        double num = GoblinFester.FliesRadius(target);
        if (!cfg.EnableGoblinFesterCue || !GoblinFesterRules.WithinRange(target.Pos.XYZ.SquareDistanceTo(self.Pos.XYZ), GoblinFesterRules.FlyRange(cfg.GoblinFesterFlyRange)))
        {
            return Body(target, SwarmKind.Fester, 5, sizeMin, num, cfg);
        }
        double bodyHeight = Math.Clamp(((double?)target.CollisionBox?.Y2) ?? 0.9, 0.3, 3.0);
        return Body(target, SwarmKind.Fester, GoblinFesterRules.FlyCount(cfg.GoblinFesterFlyCount), GoblinFesterRules.FlySize(cfg.GoblinFesterFlySize), GoblinFesterRules.SwarmRadius(num, cfg.GoblinFesterSwarmScale), cfg) with
        {
            Vertical = GoblinFesterRules.SwarmVertical(bodyHeight)
        };
    }

    private Source Body(Entity entity, SwarmKind kind, int count, double size, double radius, RFMechanicsConfig cfg)
    {
        double num = Math.Clamp(((double?)entity.CollisionBox?.Y2) ?? 0.9, 0.3, 3.0);
        double num2 = 0.6;
        double speedFactor = 1.0;
        double num3 = Math.Min(num * 0.4, Safe(cfg.GoblinSpitFliesVerticalExtent, 0.45, 0.1, 1.0));
        if (kind == SwarmKind.Charge && cfg.EnableGoblinNest && GoblinRotAuraState.ReadNest(entity))
        {
            num2 = GoblinNestRules.FlyHeight(cfg.GoblinNestFlyHeight);
            num3 = Math.Min(num3, num * num2);
            speedFactor = GoblinNestRules.FlySpeedFactor(nesting: true, cfg.GoblinNestFlySpeedFactor);
        }
        Vec3d home = entity.Pos.XYZ.AddCopy(0.0, num * num2, 0.0);
        return new Source(entity, kind, count, size, home, radius, num3, HeldInView: false, speedFactor);
    }

    private void Move(Fly fly, Swarm swarm, Source source, double dt, RFMechanicsConfig cfg)
    {
        fly.Clock += dt;
        fly.Retarget -= dt;
        double radius = source.Radius;
        double num = fly.Position.DistanceTo(source.Home);
        if (fly.Retarget <= 0.0 || (double)fly.Position.SquareDistanceTo(fly.Target) < Math.Min(0.025, 0.025 * radius) || num > radius * 1.5)
        {
            fly.Target = ChooseTarget(source);
            double num2 = Math.Clamp(radius / 1.1, 0.35, 1.0);
            fly.Speed = Safe(cfg.GoblinSpitFliesSpeed, 2.2, 0.1, 5.0) * num2 * source.SpeedFactor * (0.65 + random.NextDouble() * 0.7);
            fly.Retarget = Safe(cfg.GoblinSpitFliesRetargetSeconds, 0.6, 0.1, 5.0) * (0.75 + random.NextDouble() * 0.5);
        }
        Vec3d vec3d = fly.Target - fly.Position;
        double num3 = vec3d.Length();
        if (num3 > 0.001)
        {
            vec3d *= 1.0 / num3;
        }
        double num4 = Math.Sin(fly.Clock * 2.0 + fly.Phase) * 0.22;
        vec3d += new Vec3d((0.0 - vec3d.Z) * num4, Math.Sin(fly.Clock * 1.6 + fly.Phase) * 0.12, vec3d.X * num4);
        double num5 = Math.Min(0.22, radius * 0.5);
        foreach (Fly fly2 in swarm.Flies)
        {
            if (fly != fly2)
            {
                Vec3d vec3d2 = fly.Position - fly2.Position;
                double num6 = vec3d2.Length();
                if (num6 > 0.001 && num6 < num5)
                {
                    vec3d += vec3d2 * ((num5 - num6) / (num5 * num6));
                }
            }
        }
        num3 = vec3d.Length();
        if (num3 > 0.001)
        {
            vec3d *= 1.0 / num3;
        }
        double num7 = Math.Min(6.0, fly.Speed + Math.Max(0.0, num - radius * 1.5) * 2.0);
        fly.Velocity += (vec3d * num7 - fly.Velocity) * (1.0 - Math.Exp((0.0 - dt) * 7.0));
        int num8 = Math.Max(1, (int)Math.Ceiling(fly.Velocity.Length() * dt / 0.04));
        for (int i = 0; i < num8; i++)
        {
            Vec3d vec3d3 = fly.Position + fly.Velocity * (dt / (double)num8);
            if (Passable(vec3d3, source))
            {
                fly.Position = vec3d3;
                continue;
            }
            fly.Velocity *= -0.5;
            fly.Retarget = 0.0;
            break;
        }
    }

    private Vec3d ChooseTarget(Source source)
    {
        Vec3d vec3d = source.Home;
        for (int i = 0; i < 16; i++)
        {
            double num = random.NextDouble() * Math.PI * 2.0;
            double num2 = source.Radius * (0.6 + random.NextDouble() * 0.4);
            vec3d = source.Home.AddCopy(Math.Cos(num) * num2, (random.NextDouble() * 2.0 - 1.0) * source.Vertical, Math.Sin(num) * num2);
            if (Passable(vec3d, source))
            {
                return vec3d;
            }
        }
        return vec3d;
    }

    private bool Passable(Vec3d point, Source source)
    {
        Entity entity = source.Entity;
        if (source.Kind != SwarmKind.Coat && source.Kind != SwarmKind.CoatLeft)
        {
            Vec3d vec3d = point - entity.Pos.XYZ;
            Cuboidf collisionBox = entity.CollisionBox;
            double size = source.Size;
            if (collisionBox != null && vec3d.X >= (double)collisionBox.X1 - size && vec3d.X <= (double)collisionBox.X2 + size && vec3d.Y >= (double)collisionBox.Y1 - size && vec3d.Y <= (double)collisionBox.Y2 + size && vec3d.Z >= (double)collisionBox.Z1 - size && vec3d.Z <= (double)collisionBox.Z2 + size)
            {
                return false;
            }
        }
        BlockPos pos = new BlockPos((int)Math.Floor(point.X), (int)Math.Floor(point.Y), (int)Math.Floor(point.Z), entity.Pos.Dimension);
        Block block = capi.World.BlockAccessor.GetBlock(pos);
        if (block.Id != 0)
        {
            int? num = block.GetCollisionBoxes(capi.World.BlockAccessor, pos)?.Length;
            return !num.HasValue || num.GetValueOrDefault() <= 0;
        }
        return true;
    }

    private static double Safe(double value, double fallback, double min, double max) => GoblinAuraMath.FiniteClamp(value, fallback, min, max);

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        swarms.Clear();
    }
}
