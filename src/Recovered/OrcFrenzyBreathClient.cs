using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace rfmechanics;

public sealed class OrcFrenzyBreathClient : ModSystem
{
    private const int TickMs = 100;

    private const float FadeSeconds = 0.4f;

    private const string Fallback = "game:sounds/creature/bear/growl1";

    private readonly Dictionary<long, ILoadedSound> loops = new Dictionary<long, ILoadedSound>();

    private readonly List<ILoadedSound> fading = new List<ILoadedSound>();

    private readonly List<long> stale = new List<long>();

    private readonly HashSet<long> wanted = new HashSet<long>();

    private readonly HashSet<long> frenzied = new HashSet<long>();

    private readonly HashSet<long> missing = new HashSet<long>();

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
        if (entityPlayer == null || config == null || !config.EnableOrcBloodFrenzy || string.IsNullOrWhiteSpace(config.OrcFrenzyBreathSound))
        {
            StopAll();
            return;
        }
        try
        {
            double num = GoblinAuraMath.FiniteClamp(config.OrcFrenzyBreathRange, 12.0, 1.0, 32.0);
            float num2 = (float)GoblinAuraMath.FiniteClamp(config.OrcFrenzyBreathVolume, 0.25, 0.0, 1.0);
            float pitch = (float)GoblinAuraMath.FiniteClamp(config.OrcFrenzyBreathPitch, 0.75, 0.5, 2.0);
            wanted.Clear();
            frenzied.Clear();
            IPlayer[] allOnlinePlayers = capi.World.AllOnlinePlayers;
            for (int i = 0; i < allOnlinePlayers.Length; i++)
            {
                EntityPlayer entity = allOnlinePlayers[i].Entity;
                if (entity == null || !entity.Alive || entity.Pos.Dimension != entityPlayer.Pos.Dimension || (entity.WatchedAttributes.GetInt("rf-orc-state") & 2) == 0)
                {
                    continue;
                }
                frenzied.Add(entity.EntityId);
                Vec3d vec3d = entity.Pos.XYZ.Add(0.0, entity.LocalEyePos.Y, 0.0);
                if (num2 <= 0f || (double)vec3d.SquareDistanceTo(entityPlayer.Pos.XYZ) > num * num || missing.Contains(entity.EntityId))
                {
                    continue;
                }
                wanted.Add(entity.EntityId);
                if (!loops.TryGetValue(entity.EntityId, out ILoadedSound value))
                {
                    value = capi.World.LoadSound(new SoundParams
                    {
                        Location = new AssetLocation(OrcSoundPlayback.Resolve(capi, config.OrcFrenzyBreathSound, "game:sounds/creature/bear/growl1")),
                        Position = vec3d.ToVec3f(),
                        Volume = num2,
                        Pitch = pitch,
                        ShouldLoop = true,
                        DisposeOnFinish = false,
                        Range = (float)num
                    });
                    if (value == null)
                    {
                        missing.Add(entity.EntityId);
                        capi.Logger.Warning("[rfmechanics] Orc frenzy breath sound not found: {0}", config.OrcFrenzyBreathSound);
                        continue;
                    }
                    value.Start();
                    loops[entity.EntityId] = value;
                }
                value.SetPosition(vec3d.ToVec3f());
                value.SetVolume(num2);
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
            missing.RemoveWhere((long id) => !frenzied.Contains(id));
            DisposeStopped();
        }
        catch (Exception ex)
        {
            disabled = true;
            StopAll();
            capi.Logger.Warning("[rfmechanics] Orc frenzy breath disabled: {0}", ex);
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
        missing.Clear();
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
