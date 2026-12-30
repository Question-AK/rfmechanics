using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class GoblinNightBuzzClient : ModSystem
{
    private const int TickMs = 100;

    private const float FadeSeconds = 0.4f;

    private readonly Dictionary<long, ILoadedSound> loops = new Dictionary<long, ILoadedSound>();

    private readonly List<ILoadedSound> fading = new List<ILoadedSound>();

    private readonly List<long> stale = new List<long>();

    private readonly HashSet<long> wanted = new HashSet<long>();

    private long[] targets = Array.Empty<long>();

    private ICoreClientAPI? capi;

    private bool disabled;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Client;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel("rfmechanics:goblin-night-buzz-v1").SetMessageHandler((GoblinNightBuzzTargets m) =>
        {
            targets = m.EntityIds ?? Array.Empty<long>();
        });
        api.Event.RegisterGameTickListener(Tick, 100);
        api.Event.LeaveWorld += OnLeave;
    }

    private void OnLeave()
    {
        targets = Array.Empty<long>();
        StopAll();
    }

    private void Tick(float dt)
    {
        if (capi == null || disabled)
        {
            return;
        }
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (entityPlayer == null || config == null || targets.Length == 0 || string.IsNullOrEmpty(config.GoblinFesterBuzzSound) || !entityPlayer.Alive || !GoblinNightBuzzRules.Gate(config.EnableGoblinNightBuzz, GoblinNightBuzz.IsNightDark(entityPlayer, config), GoblinRotAuraState.Read(entityPlayer, config).Level > 0.0, GoblinScoutingPatch.HasEmittingHeldLight(entityPlayer)))
        {
            StopAll();
            return;
        }
        try
        {
            double range = GoblinNightBuzzRules.Range(config.GoblinNightBuzzRange);
            wanted.Clear();
            long[] array = targets;
            foreach (long entityId in array)
            {
                Entity entityById = capi.World.GetEntityById(entityId);
                if (entityById != null && entityById.Alive && entityById.Pos.Dimension == entityPlayer.Pos.Dimension)
                {
                    Follow(entityById, entityPlayer, config, range);
                }
            }
            stale.Clear();
            foreach (long key in loops.Keys)
            {
                if (!wanted.Contains(key))
                {
                    stale.Add(key);
                }
            }
            foreach (long item in stale)
            {
                Stop(item, fade: true);
            }
            DisposeStopped();
        }
        catch (Exception ex)
        {
            disabled = true;
            StopAll();
            capi.Logger.Warning("[rfmechanics] Goblin night buzz disabled: {0}", ex);
        }
    }

    private void Follow(Entity target, EntityPlayer self, RFMechanicsConfig cfg, double range)
    {
        double num = ((double?)target.CollisionBox?.Y2) ?? 0.5;
        Vec3d vec3d = target.Pos.XYZ.Add(0.0, num * 0.6, 0.0);
        if ((double)vec3d.SquareDistanceTo(self.Pos.XYZ) > range * range)
        {
            return;
        }
        float num2 = (float)GoblinFesterRules.BuzzVolume(cfg.GoblinFesterBuzzVolume);
        if (num2 <= 0f)
        {
            return;
        }
        wanted.Add(target.EntityId);
        if (!loops.TryGetValue(target.EntityId, out ILoadedSound value))
        {
            value = capi.World.LoadSound(new SoundParams
            {
                Location = new AssetLocation(cfg.GoblinFesterBuzzSound),
                Position = vec3d.ToVec3f(),
                Volume = num2,
                Pitch = (float)GoblinFesterRules.BuzzPitch(cfg.GoblinFesterBuzzPitch),
                ShouldLoop = true,
                DisposeOnFinish = false,
                Range = (float)range,
                ReferenceDistance = (float)GoblinNightBuzzRules.ReferenceDistance(cfg.GoblinNightBuzzReferenceDistance)
            });
            if (value == null)
            {
                return;
            }
            value.Start();
            loops[target.EntityId] = value;
        }
        value.SetPosition(vec3d.ToVec3f());
    }

    private void Stop(long id, bool fade)
    {
        if (loops.Remove(id, out ILoadedSound value))
        {
            if (fade)
            {
                value.FadeOutAndStop(0.4f);
                fading.Add(value);
            }
            else
            {
                value.Stop();
                value.Dispose();
            }
        }
    }

    private void DisposeStopped()
    {
        for (int num = fading.Count - 1; num >= 0; num--)
        {
            if (fading[num].HasStopped)
            {
                fading[num].Dispose();
                fading.RemoveAt(num);
            }
        }
    }

    private void StopAll()
    {
        stale.Clear();
        stale.AddRange(loops.Keys);
        foreach (long item in stale)
        {
            Stop(item, fade: false);
        }
        foreach (ILoadedSound item2 in fading)
        {
            item2.Stop();
            item2.Dispose();
        }
        fading.Clear();
    }

    public override void Dispose()
    {
        StopAll();
        base.Dispose();
    }
}
