using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public class GoblinCoatDripClient : ModSystem
{
    private sealed class Holder
    {
        public EntityPlayer Player;

        public bool Left;

        public double Wait;

        public int BurstLeft;

        public double BurstWait;

        public double BurstT;
    }

    private const int TickMs = 20;

    private const double ScanSeconds = 0.25;

    private const double MaxStepSeconds = 0.25;

    private const float Range = 24f;

    private readonly Dictionary<(long Id, bool Left), Holder> holders = new Dictionary<(long, bool), Holder>();

    private ICoreClientAPI? capi;

    private long tick;

    private bool disabled;

    private double sinceScan = 0.25;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        tick = api.Event.RegisterGameTickListener(Tick, 20);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        EntityPlayer entityPlayer = capi?.World.Player?.Entity;
        if (capi == null || disabled || capi.IsGamePaused || config == null || !config.EnableGoblinWeaponCoat || !config.EnableGoblinCoatDrip || entityPlayer == null)
        {
            holders.Clear();
            return;
        }
        try
        {
            double num = Math.Min(dt, 0.25);
            sinceScan += num;
            if (sinceScan >= 0.25)
            {
                sinceScan = 0.0;
                Scan(entityPlayer, config);
            }
            int color = DripColor(config);
            bool flag = capi.World.Player.CameraMode == EnumCameraMode.FirstPerson;
            foreach (var item in new List<(long, bool)>(holders.Keys))
            {
                Holder holder = holders[item];
                if (!GoblinRotFliesShared.CoatedHand(holder.Player, holder.Left, config))
                {
                    holders.Remove(item);
                }
                else
                {
                    Advance(holder, num, config, color, flag && item.Item1 == entityPlayer.EntityId);
                }
            }
        }
        catch (Exception ex)
        {
            disabled = true;
            capi.Logger.Warning("[rfmechanics] Goblin coat drip disabled: {0}", ex);
        }
    }

    private void Scan(EntityPlayer self, RFMechanicsConfig cfg)
    {
        HashSet<(long, bool)> hashSet = new HashSet<(long, bool)>();
        Consider(self, hashSet, cfg);
        Entity[] entitiesAround = capi.World.GetEntitiesAround(self.Pos.XYZ, 24f, 24f, (Entity e) => e is EntityPlayer && e.Alive);
        foreach (Entity entity in entitiesAround)
        {
            if (entity.EntityId != self.EntityId && entity.Pos.Dimension == self.Pos.Dimension)
            {
                Consider((EntityPlayer)entity, hashSet, cfg);
            }
        }
        foreach (var item in new List<(long, bool)>(holders.Keys))
        {
            if (!hashSet.Contains(item))
            {
                holders.Remove(item);
            }
        }
    }

    private void Consider(EntityPlayer player, HashSet<(long Id, bool Left)> seen, RFMechanicsConfig cfg)
    {
        for (int i = 0; i < 2; i++)
        {
            bool flag = i == 1;
            if (GoblinRotFliesShared.CoatedHand(player, flag, cfg))
            {
                (long, bool) tuple = (player.EntityId, flag);
                seen.Add(tuple);
                if (holders.TryGetValue(tuple, out Holder value))
                {
                    value.Player = player;
                    continue;
                }
                Holder holder = new Holder
                {
                    Player = player,
                    Left = flag
                };
                holder.Wait = GoblinCoatDripRules.NextInterval(cfg.GoblinCoatDripRate, capi.World.Rand.NextDouble());
                holders[tuple] = holder;
            }
        }
    }

    private static int DripColor(RFMechanicsConfig cfg)
    {
        int[] goblinCoatDripColorRgb = cfg.GoblinCoatDripColorRgb;
        int[] array = ((goblinCoatDripColorRgb != null && goblinCoatDripColorRgb.Length >= 3) ? cfg.GoblinCoatDripColorRgb : new int[3] { 120, 150, 40 });
        int fallback = -436207616 | (Math.Clamp(array[0], 0, 255) << 16) | (Math.Clamp(array[1], 0, 255) << 8) | Math.Clamp(array[2], 0, 255);
        int argb = GoblinCoatRules.ParseArgb(cfg.GoblinCoatDripColor, fallback);
        return ColorUtil.ToRgba(GoblinCoatDripRules.Alpha(GoblinCoatRules.Channel(argb, 24)), GoblinCoatRules.Channel(argb, 16), GoblinCoatRules.Channel(argb, 8), GoblinCoatRules.Channel(argb, 0));
    }

    private void Advance(Holder holder, double step, RFMechanicsConfig cfg, int color, bool ownFirstPerson)
    {
        Random rand = capi.World.Rand;
        if (holder.BurstLeft > 0)
        {
            holder.BurstWait -= step;
            if (holder.BurstWait <= 0.0)
            {
                Spawn(holder, cfg, color, ownFirstPerson, holder.BurstT);
                holder.BurstLeft--;
                holder.BurstWait += GoblinCoatDripRules.BurstGap(cfg.GoblinCoatDripBurstGapSeconds);
            }
        }
        holder.Wait -= step;
        if (!(holder.Wait > 0.0))
        {
            double num = GoblinCoatDripRules.BladeT(cfg.GoblinCoatDripBladeStart, rand.NextDouble());
            if (ownFirstPerson)
            {
                num = FirstPersonT(cfg, rand);
            }
            Spawn(holder, cfg, color, ownFirstPerson, num);
            int num2 = GoblinCoatDripRules.DropsInGroup(cfg.GoblinCoatDripBurstChance, rand.NextDouble(), rand.NextDouble());
            if (num2 > 1 && holder.BurstLeft == 0)
            {
                holder.BurstLeft = num2 - 1;
                holder.BurstT = num;
                holder.BurstWait = GoblinCoatDripRules.BurstGap(cfg.GoblinCoatDripBurstGapSeconds);
            }
            holder.Wait += GoblinCoatDripRules.NextInterval(cfg.GoblinCoatDripRate, rand.NextDouble());
        }
    }

    private static double FirstPersonT(RFMechanicsConfig cfg, Random rand)
    {
        return GoblinCoatDripRules.BladeT(GoblinCoatDripRules.FirstPersonStart(cfg.GoblinCoatDripBladeStart, cfg.GoblinCoatDripFpTipOnly), rand.NextDouble());
    }

    private void Spawn(Holder holder, RFMechanicsConfig cfg, int color, bool ownFirstPerson, double t)
    {
        ICoreClientAPI coreClientAPI = capi;
        Vec3d minPos = GoblinBladeLine.Point(coreClientAPI, holder.Player, ownFirstPerson, coreClientAPI.Render.CameraMatrixOriginf, cfg, t, holder.Left);
        float num = GoblinCoatDripRules.ParticleSize(cfg.GoblinCoatDripSizeBlocks);
        coreClientAPI.World.SpawnParticles(new SimpleParticleProperties
        {
            ParticleModel = EnumParticleModel.Cube,
            Color = color,
            MinQuantity = 1f,
            AddQuantity = 0f,
            MinPos = minPos,
            AddPos = new Vec3d(0.0, 0.0, 0.0),
            MinVelocity = new Vec3f(0f, 0f, 0f),
            AddVelocity = new Vec3f(0f, 0f, 0f),
            MinSize = num,
            MaxSize = num,
            SizeEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, GoblinCoatDripRules.SizeEvolveFactor(num)),
            LifeLength = GoblinCoatDripRules.PoolLifeLength(cfg.GoblinCoatDripLifeSeconds),
            addLifeLength = 0f,
            GravityEffect = 1f,
            WindAffected = false,
            WithTerrainCollision = true,
            ShouldDieInLiquid = true
        });
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.UnregisterGameTickListener(tick);
        }
        base.Dispose();
    }
}
