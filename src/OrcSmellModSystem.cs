using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace rfmechanics;

public sealed class OrcSmellModSystem : ModSystem
{
    private ICoreClientAPI? capi;
    private OrcSmellRenderer? renderer;
    private OrcHuntModSystem? hunt;
    private EntityPartitioning? partitions;
    private long tick;
    private double scanAt, whiffAt, whiffUntil;
    private bool wasActive, failed;
    private int revision;
    private long playerId;
    private int dimension;
    private Vec3d? previous;
    private readonly List<Entity> sources = new();

    private static readonly int[] BloodRgb = new int[3] { 110, 18, 22 };

    private const double BloodCountFactor = 0.5;

    private const double BloodAlphaFactor = 0.6;
    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;
    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api; renderer = new(api);
        hunt = api.ModLoader.GetModSystem<OrcHuntModSystem>();
        partitions = api.ModLoader.GetModSystem<EntityPartitioning>();
        tick = api.Event.RegisterGameTickListener(Tick, 50);
        api.Event.LeaveWorld += Clear;
    }
    private void Clear()
    {
        sources.Clear(); renderer?.Clear(); previous = null; playerId = 0;
        scanAt = whiffAt = whiffUntil = 0; wasActive = false;
        OrcSmellShared.SensoryActive = false;
    }
    private void Tick(float dt)
    {
        if (failed || capi == null || renderer == null || hunt == null)
        {
            return;
        }
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer self = capi.World.Player?.Entity;
        if (config != null && config.SmellEnabled && config.EnableOrcHunting)
        {
            EntityPlayer entityPlayer = self;
            if (entityPlayer != null && entityPlayer.Alive)
            {
                PlayerRaceBehavior? behavior = self.GetBehavior<PlayerRaceBehavior>();
                if (behavior != null && behavior.Race == PlayerRace.Orc)
                {
                    if (capi.IsGamePaused)
                    {
                        return;
                    }
                    try
                    {
                        double num = (double)capi.World.ElapsedMilliseconds / 1000.0;
                        if (playerId != self.EntityId || dimension != self.Pos.Dimension || (previous != null && self.Pos.SquareDistanceTo(previous) > 4.0) || (double)dt > 0.5)
                        {
                            Clear();
                        }
                        playerId = self.EntityId;
                        dimension = self.Pos.Dimension;
                        previous = self.Pos.XYZ;
                        if (!hunt.Stance)
                        {
                            sources.Clear();
                            scanAt = (whiffAt = (whiffUntil = 0.0));
                            wasActive = false;
                            OrcSmellShared.SensoryActive = false;
                            return;
                        }
                        if (!wasActive || revision != OrcSmellShared.StanceRevision)
                        {
                            scanAt = (whiffAt = (whiffUntil = 0.0));
                            revision = OrcSmellShared.StanceRevision;
                        }
                        wasActive = true;
                        OrcSmellShared.SensoryActive = true;
                        double num2 = OrcSmellShared.Quality;
                        double range = Math.Clamp(config.OrcPassiveRange, 4.0, 64.0) + (Math.Clamp(config.OrcDeepRange, 4.0, 64.0) - Math.Clamp(config.OrcPassiveRange, 4.0, 64.0)) * num2;
                        if (num >= whiffAt)
                        {
                            whiffAt = num + Math.Clamp(config.OrcWhiffIntervalSeconds, 1.0, 15.0) * (1.0 - 0.75 * num2) * (0.85 + capi.World.Rand.NextDouble() * 0.3);
                            whiffUntil = num + Math.Clamp(config.OrcWhiffDurationSeconds, 0.2, 2.0) + num2;
                        }
                        bool flag = num < whiffUntil || num2 >= 0.75;
                        if (num >= scanAt)
                        {
                            scanAt = num + 0.5;
                            sources.Clear();
                            int visits = 0;
                            double radius = Math.Min(64.0, Math.Max(range * 1.2, config.OrcBloodRange));
                            partitions.WalkEntities(self.Pos.X, self.Pos.Y, self.Pos.Z, radius, (Entity e) =>
                            {
                                if (++visits > 256)
                                {
                                    return false;
                                }
                                if (sources.Count < 64 && Eligible(e, self) && (hunt.IsBlood(e) || InRange(e, self, range)))
                                {
                                    sources.Add(e);
                                }
                                return true;
                            }, null, EnumEntitySearchType.Creatures);
                            foreach (long bloodId in hunt.BloodIds)
                            {
                                Entity entityById = capi.World.GetEntityById(bloodId);
                                if (entityById != null && sources.Count < 64 && !sources.Contains(entityById) && KillScented(entityById, self, hunt))
                                {
                                    sources.Add(entityById);
                                }
                            }
                            sources.Sort((Entity a, Entity b) =>
                            {
                                int num4 = hunt.IsBlood(b).CompareTo(hunt.IsBlood(a));
                                return (num4 == 0) ? a.Pos.SquareDistanceTo(self.Pos).CompareTo(b.Pos.SquareDistanceTo(self.Pos)) : num4;
                            });
                            int num3 = Math.Clamp(config.OrcSmellSourceLimit, 1, 16);
                            if (sources.Count > num3)
                            {
                                sources.RemoveRange(num3, sources.Count - num3);
                            }
                        }
                        Vec3d eye = self.Pos.XYZ.Add(self.LocalEyePos.X, self.LocalEyePos.Y, self.LocalEyePos.Z);
                        foreach (Entity source in sources)
                        {
                            bool flag2 = hunt.IsBlood(source) && (!config.OrcTargetSwimmingBreaksBlood || !source.Swimming);
                            if ((Eligible(source, self) || KillScented(source, self, hunt)) && (flag2 || (flag && InRange(source, self, range))))
                            {
                                ScentCategory category;
                                if (flag2)
                                {
                                    category = ScentCategory.Blood;
                                }
                                else
                                {
                                    category = ((source is EntityPlayer) ? ScentCategory.Player : OrcSmellClassifier.Classify(source, config));
                                }
                                Emit(config, eye, source, category, num2);
                            }
                        }
                        return;
                    }
                    catch (Exception ex)
                    {
                        failed = true;
                        Clear();
                        capi.Logger.Error("[rfmechanics] Orc hunting scent disabled: {0}", ex);
                        return;
                    }
                }
            }
        }
        Clear();
        hunt.ClearClient();
    }
    private static bool Eligible(Entity e, EntityPlayer self) => e != self && e.Alive
        && ReferenceEquals(self.World.GetEntityById(e.EntityId), e) && e.Pos.Dimension == self.Pos.Dimension
        && (e is EntityPlayer || OrcSmellClassifier.IsSmellableFauna(e));

    private static bool KillScented(Entity e, EntityPlayer self, OrcHuntModSystem hunt)
    {
        if (!e.Alive && OrcSharedCarcass.IsStamped(e) && self.World.GetEntityById(e.EntityId) == e && e.Pos.Dimension == self.Pos.Dimension)
        {
            return hunt.IsBlood(e);
        }
        return false;
    }
    private static bool InRange(Entity e, EntityPlayer self, double range)
    {
        double size = Math.Clamp(OrcSmellVisuals.BodyScale(e.CollisionBox.XSize, e.CollisionBox.YSize, 1), 0.7, 1.2);
        double radius = Math.Min(64, range * size);
        return e.Pos.SquareDistanceTo(self.Pos) <= radius * radius;
    }
    private void Emit(RFMechanicsConfig cfg, Vec3d eye, Entity e, ScentCategory category, double quality)
    {
        bool flag = category == ScentCategory.Blood;
        double num = e.Pos.X - eye.X;
        double num2 = e.Pos.Z - eye.Z;
        double num3 = Math.Sqrt(num * num + num2 * num2);
        double num4 = Math.Atan2(num2, num);
        double num5 = OrcSmellVisuals.BodyScale(e.CollisionBox.XSize, e.CollisionBox.YSize, cfg.SmellVisualSizeExponent);
        float num6 = OrcSmellVisuals.ParticleSize(num5, cfg);
        if (flag)
        {
            num6 = Math.Max(0.13f, num6);
        }
        double num7 = Math.Clamp((20.0 - num3) / 5.0, 0.0, 1.0);
        double num8 = (flag ? 8.0 : ((15.0 + 285.0 * num7) * (1.0 + 0.3 * (1.0 - quality))));
        int[] rgb = category switch
        {
            ScentCategory.Blood => BloodRgb, 
            ScentCategory.Player => new int[3] { 170, 174, 205 }, 
            ScentCategory.Predator => cfg.SmellColorPredator, 
            ScentCategory.Herbivore => cfg.SmellColorHerbivore, 
            ScentCategory.Omnivore => cfg.SmellColorOmnivore, 
            _ => cfg.SmellColorUnknown, 
        };
        int num9 = (flag ? Math.Clamp((int)Math.Round((2.0 + num5 * 4.0) * 0.5), 1, 4) : Math.Clamp((int)Math.Round(2.0 + num5 * (1.0 + quality)), 2, 8));
        Random rand = capi.World.Rand;
        for (int i = 0; i < num9; i++)
        {
            double num10 = num4 + (rand.NextDouble() - 0.5) * num8 * (Math.PI / 180.0);
            double num11 = (flag ? (2.2 + rand.NextDouble() * 3.5) : (2.5 + rand.NextDouble() * (4.0 + 4.0 * quality)));
            double num12 = (rand.NextDouble() - 0.5) * (flag ? 0.25 : 0.8);
            Vec3d position = new Vec3d(eye.X + Math.Cos(num10) * num11, eye.Y + num12, eye.Z + Math.Sin(num10) * num11);
            double num13 = (flag ? 3.0 : Math.Clamp(cfg.SmellDriftSpeed, 0.5, 4.0));
            EntityPlayer entity = capi.World.Player.Entity;
            num13 += (double)(entity.Controls.Sprint ? 2 : 0);
            renderer.Add(e.EntityId, sources.Count, position, num10, num13, flag ? 0.7 : (1.1 + 0.7 * quality), num6, (float)((0.48 + 0.07 * quality) * (flag ? 0.6 : 1.0)), rgb, category);
        }
    }
    public override void Dispose()
    {
        if (capi != null) { capi.Event.UnregisterGameTickListener(tick); capi.Event.LeaveWorld -= Clear; }
        Clear(); renderer?.Dispose(); base.Dispose();
    }
}
