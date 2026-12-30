using System;
using System.Collections.Generic;
using System.IO;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace rfmechanics;

public class DwarfTrailModSystem : ModSystem
{
    private const int TickMs = 250;

    private ICoreClientAPI? capi;

    private DwarfStoneSenseModSystem? stoneSense;

    private List<TrailPoint> trail = new List<TrailPoint>();

    private TrailPoint? lastOpenSky;

    private string? path;

    private bool loaded;

    private bool dirty;

    private bool warned;

    private long nextSaveMs;

    private long nextSpawnMs;

    public override bool ShouldLoad(EnumAppSide side)
    {
        return side == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.LeaveWorld += OnLeaveWorld;
        api.Event.RegisterGameTickListener(OnTick, 250);
    }

    public override void Dispose()
    {
        if (capi != null)
        {
            capi.Event.LeaveWorld -= OnLeaveWorld;
        }
        capi = null;
        stoneSense = null;
        base.Dispose();
    }

    private void OnLeaveWorld()
    {
        if (loaded && dirty)
        {
            TrySave();
        }
        trail = new List<TrailPoint>();
        lastOpenSky = null;
        path = null;
        loaded = false;
        dirty = false;
        nextSaveMs = 0L;
        nextSpawnMs = 0L;
    }

    private static double Clamped(double value, double fallback, double min, double max)
    {
        return Math.Clamp(double.IsFinite(value) ? value : fallback, min, max);
    }

    private void OnTick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (capi == null || config == null || !config.EnableDwarfTrail)
        {
            return;
        }
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        if (entityPlayer != null)
        {
            long elapsedMilliseconds = capi.World.ElapsedMilliseconds;
            if (!loaded)
            {
                Load(entityPlayer.Pos.X, entityPlayer.Pos.Y, entityPlayer.Pos.Z, elapsedMilliseconds, config);
            }
            if (dirty && elapsedMilliseconds >= nextSaveMs)
            {
                nextSaveMs = elapsedMilliseconds + SaveIntervalMs(config);
                TrySave();
            }
            PlayerRaceBehavior? behavior = entityPlayer.GetBehavior<PlayerRaceBehavior>();
            if (behavior != null && behavior.Race == PlayerRace.Dwarf)
            {
                Record(entityPlayer.Pos.X, entityPlayer.Pos.Y, entityPlayer.Pos.Z, config);
                Show(elapsedMilliseconds, entityPlayer.Pos.Dimension, config);
            }
        }
    }

    private void Load(double x, double y, double z, long now, RFMechanicsConfig cfg)
    {
        loaded = true;
        nextSaveMs = now + SaveIntervalMs(cfg);
        try
        {
            path = ResolvePath();
            trail = DwarfTrailStore.Load(path);
        }
        catch (Exception e)
        {
            WarnOnce(e);
            trail = new List<TrailPoint>();
            return;
        }
        double maxDistance = Clamped(cfg.DwarfTrailJoinDiscardDistance, 16.0, 1.0, 256.0);
        if (DwarfTrailRules.ShouldDiscardOnJoin(trail, x, y, z, maxDistance))
        {
            if (trail.Count > 0)
            {
                dirty = true;
            }
            trail = new List<TrailPoint>();
        }
    }

    private string ResolvePath()
    {
        string serverAddress = (capi.IsSinglePlayer ? "local" : RemoteAddress());
        return Path.Combine(capi.GetOrCreateDataPath("ModData/rfmechanics/trails"), DwarfTrailStore.FileName(serverAddress, capi.World.SavegameIdentifier, capi.World.Player.PlayerUID));
    }

    private string RemoteAddress()
    {
        ServerConnectData serverConnectData = (capi.World as ClientMain)?.Connectdata;
        if (serverConnectData != null)
        {
            return serverConnectData.Host + ":" + serverConnectData.Port;
        }
        return "remote";
    }

    private static long SaveIntervalMs(RFMechanicsConfig cfg)
    {
        return (long)(Clamped(cfg.DwarfTrailSaveSeconds, 60.0, 5.0, 600.0) * 1000.0);
    }

    private void TrySave()
    {
        if (path == null)
        {
            return;
        }
        try
        {
            DwarfTrailStore.Save(path, trail);
            dirty = false;
        }
        catch (Exception e)
        {
            WarnOnce(e);
        }
    }

    private void WarnOnce(Exception e)
    {
        if (!warned)
        {
            warned = true;
            capi?.Logger.Warning("[rfmechanics] Dwarf trail file could not be read or written: " + e.Message);
        }
    }

    private void Record(double x, double y, double z, RFMechanicsConfig cfg)
    {
        if (y >= (double)capi.World.BlockAccessor.GetRainMapHeightAt((int)Math.Floor(x), (int)Math.Floor(z)))
        {
            lastOpenSky = new TrailPoint(x, y, z);
            if (trail.Count != 0)
            {
                DwarfTrailRules.Clear(trail);
                dirty = true;
            }
            return;
        }
        if (trail.Count == 0)
        {
            trail.Add(lastOpenSky ?? new TrailPoint(x, y, z));
            dirty = true;
        }
        double spacing = Clamped(cfg.DwarfTrailSpacing, 4.0, 1.0, 32.0);
        if (DwarfTrailRules.ShouldRecord(trail, x, y, z, spacing))
        {
            double loopRadius = Clamped(cfg.DwarfTrailLoopRadius, 3.0, 0.5, 16.0);
            int num = DwarfTrailRules.LoopCutIndex(trail, x, y, z, loopRadius);
            if (num >= 0)
            {
                DwarfTrailRules.Cut(trail, num);
            }
            else
            {
                trail.Add(new TrailPoint(x, y, z));
            }
            dirty = true;
            int num2 = Math.Clamp(cfg.DwarfTrailMaxPoints, 8, 4096);
            if (trail.Count > num2)
            {
                DwarfTrailRules.Thin(trail);
            }
        }
    }

    private void Show(long now, int dim, RFMechanicsConfig cfg)
    {
        if (stoneSense == null)
        {
            stoneSense = capi.ModLoader.GetModSystem<DwarfStoneSenseModSystem>();
        }
        DwarfStoneSenseModSystem? dwarfStoneSenseModSystem = stoneSense;
        if (dwarfStoneSenseModSystem == null || !dwarfStoneSenseModSystem.Active || trail.Count == 0 || now < nextSpawnMs)
        {
            return;
        }
        double num = Clamped(cfg.DwarfStoneSenseRefreshSeconds, 2.0, 0.5, 10.0);
        nextSpawnMs = now + (long)(num * 1000.0);
        int showPoints = Math.Clamp(cfg.DwarfTrailShowPoints, 0, 32);
        double size = Clamped(cfg.DwarfTrailFogSize, 0.35, 0.05, 2.0);
        foreach (int item in DwarfTrailRules.ShowIndices(trail.Count, showPoints))
        {
            TrailPoint p = trail[item];
            DwarfStoneSenseModSystem.SpawnSoftFog(capi, FloorFogPos(p, dim), cfg.DwarfTrailFogColor, cfg.DwarfTrailFogCount, size, cfg.DwarfTrailFogGlow);
        }
    }

    private Vec3d FloorFogPos(TrailPoint p, int dim)
    {
        IBlockAccessor blockAccessor = capi.World.BlockAccessor;
        int x = (int)Math.Floor(p.X);
        int z = (int)Math.Floor(p.Z);
        int num = (int)Math.Floor(p.Y);
        for (int i = 1; i <= 3; i++)
        {
            if (blockAccessor.GetBlock(new BlockPos(x, num - i, z, dim)).SideSolid[BlockFacing.UP.Index])
            {
                return new Vec3d(p.X, (double)(num - i) + 1.03, p.Z);
            }
        }
        return new Vec3d(p.X, p.Y + 0.03, p.Z);
    }
}
