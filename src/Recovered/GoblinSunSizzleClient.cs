using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class GoblinSunSizzleClient : ModSystem
{
    private const int TickMs = 100;

    private const float FadeSeconds = 0.4f;

    private readonly Dictionary<long, ILoadedSound> loops = new Dictionary<long, ILoadedSound>();

    private readonly List<ILoadedSound> fading = new List<ILoadedSound>();

    private readonly List<long> stale = new List<long>();

    private readonly HashSet<long> wanted = new HashSet<long>();

    private readonly Dictionary<long, double> spitIn = new Dictionary<long, double>();

    private readonly Random rng = new Random();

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
        if (entityPlayer == null || config == null || !config.EnableGoblinSunSizzle)
        {
            StopAll();
            return;
        }
        try
        {
            double num = GoblinAuraMath.FiniteClamp(config.GoblinSunSizzleRange, 6.0, 1.0, 32.0);
            float volume = (float)GoblinAuraMath.FiniteClamp(config.GoblinSunSizzleVolume, 0.05, 0.0, 1.0);
            float num2 = (float)GoblinAuraMath.FiniteClamp(config.GoblinSunSizzleBedVolume, 0.0, 0.0, 1.0);
            wanted.Clear();
            IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
            for (int i = 0; i < allOnlinePlayers.Length; i++)
            {
                EntityPlayer entity = allOnlinePlayers[i].Entity;
                if (entity == null || !entity.Alive || entity.Pos.Dimension != entityPlayer.Pos.Dimension || !entity.WatchedAttributes.GetBool("rfmechanics:sizzling"))
                {
                    continue;
                }
                Vec3d vec3d = entity.Pos.XYZ.Add(0.0, entity.LocalEyePos.Y * 0.5, 0.0);
                if ((double)vec3d.SquareDistanceTo(entityPlayer.Pos.XYZ) > num * num)
                {
                    continue;
                }
                wanted.Add(entity.EntityId);
                if (num2 > 0f)
                {
                    if (!loops.TryGetValue(entity.EntityId, out ILoadedSound value))
                    {
                        value = capi.World.LoadSound(new SoundParams
                        {
                            Location = new AssetLocation(config.GoblinSunSizzleSound),
                            Position = vec3d.ToVec3f(),
                            Volume = num2,
                            ShouldLoop = true,
                            DisposeOnFinish = false,
                            Range = (float)num
                        });
                        if (value == null)
                        {
                            continue;
                        }
                        value.Start();
                        loops[entity.EntityId] = value;
                    }
                    value.SetPosition(vec3d.ToVec3f());
                    value.SetVolume(num2);
                }
                double value2 = (spitIn.TryGetValue(entity.EntityId, out value2) ? (value2 - (double)dt) : NextDelay(config));
                if (value2 <= 0.0)
                {
                    PlaySpit(config, vec3d, (float)num, volume);
                    value2 = NextDelay(config);
                }
                spitIn[entity.EntityId] = value2;
            }
            stale.Clear();
            foreach (long key in loops.Keys)
            {
                if (num2 <= 0f || !wanted.Contains(key))
                {
                    stale.Add(key);
                }
            }
            foreach (long item in stale)
            {
                Stop(item, fade: true);
            }
            stale.Clear();
            foreach (long key2 in spitIn.Keys)
            {
                if (!wanted.Contains(key2))
                {
                    stale.Add(key2);
                }
            }
            foreach (long item2 in stale)
            {
                spitIn.Remove(item2);
            }
            DisposeStopped();
        }
        catch (Exception ex)
        {
            disabled = true;
            StopAll();
            capi.Logger.Warning("[rfmechanics] Goblin sun sizzle disabled: {0}", ex);
        }
    }

    private double NextDelay(RFMechanicsConfig cfg)
    {
        return GoblinSunRules.NextSpitDelay(cfg.GoblinSunSizzleSpitMinSeconds, cfg.GoblinSunSizzleSpitMaxSeconds, rng.NextDouble());
    }

    private void PlaySpit(RFMechanicsConfig cfg, Vec3d at, float range, float volume)
    {
        if (!(volume <= 0f) && !string.IsNullOrEmpty(cfg.GoblinSunSizzleSpitSound))
        {
            double num = GoblinSunRules.SpitPitch(cfg.GoblinSunSizzleSpitPitchMin, cfg.GoblinSunSizzleSpitPitchMax, rng.NextDouble());
            capi.World.LoadSound(new SoundParams
            {
                Location = new AssetLocation(cfg.GoblinSunSizzleSpitSound),
                Position = at.ToVec3f(),
                Volume = volume,
                Pitch = (float)num,
                ShouldLoop = false,
                DisposeOnFinish = true,
                Range = range
            })?.Start();
        }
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
        spitIn.Clear();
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
