using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class GoblinFesterCueClient : ModSystem
{
    private const int TickMs = 100;

    private const float FadeSeconds = 0.4f;

    private readonly Dictionary<long, ILoadedSound> loops = new Dictionary<long, ILoadedSound>();

    private readonly List<ILoadedSound> fading = new List<ILoadedSound>();

    private readonly List<long> stale = new List<long>();

    private readonly HashSet<long> wanted = new HashSet<long>();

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
        api.Event.LeaveWorld += StopAll;
    }

    private void Tick(float dt)
    {
        if (capi == null || disabled)
        {
            return;
        }
        EntityPlayer entityPlayer = capi.World.Player?.Entity;
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        float num = ((config == null) ? 0f : ((float)GoblinFesterRules.BuzzVolume(config.GoblinFesterBuzzVolume)));
        if (entityPlayer == null || config == null || !config.EnableGoblinFester || !config.EnableGoblinFesterCue || num <= 0f || string.IsNullOrEmpty(config.GoblinFesterBuzzSound))
        {
            StopAll();
            return;
        }
        try
        {
            float num2 = (float)GoblinFesterRules.BuzzRange(config.GoblinFesterBuzzRange);
            wanted.Clear();
            Entity[] entitiesAround = capi.World.GetEntitiesAround(entityPlayer.Pos.XYZ, num2, num2, (Entity e) => e.Alive && GoblinFester.IsMarked(e));
            foreach (Entity target in entitiesAround)
            {
                Follow(target, entityPlayer, config, num2, num);
            }
            if (entityPlayer.Alive && GoblinFester.IsMarked(entityPlayer))
            {
                Follow(entityPlayer, entityPlayer, config, num2, num);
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
            capi.Logger.Warning("[rfmechanics] Goblin fester buzz disabled: {0}", ex);
        }
    }

    private void Follow(Entity target, EntityPlayer self, RFMechanicsConfig cfg, float range, float volume)
    {
        if (target.Pos.Dimension != self.Pos.Dimension)
        {
            return;
        }
        double num = ((double?)target.CollisionBox?.Y2) ?? 0.9;
        Vec3d vec3d = target.Pos.XYZ.Add(0.0, num * 0.6, 0.0);
        if (vec3d.SquareDistanceTo(self.Pos.XYZ) > range * range)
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
                Volume = volume,
                Pitch = (float)GoblinFesterRules.BuzzPitch(cfg.GoblinFesterBuzzPitch),
                ShouldLoop = true,
                DisposeOnFinish = false,
                Range = range,
                ReferenceDistance = (float)GoblinFesterRules.BuzzReferenceDistance(cfg.GoblinFesterBuzzReferenceDistance)
            });
            if (value == null)
            {
                return;
            }
            value.Start();
            loops[target.EntityId] = value;
        }
        value.SetPosition(vec3d.ToVec3f());
        value.SetVolume(volume);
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
