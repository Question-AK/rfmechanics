using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace rfmechanics;

public sealed class HalflingCuesModSystem : ModSystem
{
    private sealed class Cue
    {
        internal EntityPlayer Entity;

        internal Action FootStep;

        internal bool WasHungry;

        internal long NextGrowlMs;

        internal int LastHour = -1;
    }

    private const int TickMs = 500;

    private readonly Dictionary<string, Cue> cues = new Dictionary<string, Cue>();

    private ICoreServerAPI? sapi;

    private long tickId;

    public override bool ShouldLoad(EnumAppSide forSide)
    {
        return forSide == EnumAppSide.Server;
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.PlayerDisconnect += Remove;
        tickId = api.Event.RegisterGameTickListener(Tick, 500);
    }

    private void Tick(float dt)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi == null || config == null)
        {
            return;
        }
        long elapsedMilliseconds = sapi.World.ElapsedMilliseconds;
        int fullHourOfDay = sapi.World.Calendar.FullHourOfDay;
        IPlayer[] allOnlinePlayers = sapi.World.AllOnlinePlayers;
        foreach (IPlayer player in allOnlinePlayers)
        {
            EntityPlayer entity = player.Entity;
            if (entity == null)
            {
                continue;
            }
            Cue cue = Track(player.PlayerUID, entity);
            bool flag = cue.LastHour >= 0 && fullHourOfDay != cue.LastHour;
            cue.LastHour = fullHourOfDay;
            string text = entity.WatchedAttributes.GetString("rfmechanics:halflingstate");
            bool flag2 = text == "hungry";
            if (!config.EnableHalflingGrowl || text == null || !entity.Alive)
            {
                cue.WasHungry = false;
                continue;
            }
            bool flag3 = false;
            if (flag2 && (!cue.WasHungry || elapsedMilliseconds >= cue.NextGrowlMs))
            {
                flag3 = true;
                cue.NextGrowlMs = elapsedMilliseconds + NextGapMs(config);
            }
            if (flag && text != "wellfed" && Array.IndexOf(config.HalflingMealHours, fullHourOfDay) >= 0)
            {
                flag3 = true;
            }
            cue.WasHungry = flag2;
            if (flag3)
            {
                sapi.World.PlaySoundFor(new AssetLocation(config.HalflingGrowlSound), entity.Player, randomizePitch: false, (float)config.HalflingGrowlRange, (float)config.HalflingGrowlVolume);
                sapi.World.PlaySoundAt(new AssetLocation(config.HalflingGrowlOthersSound), entity, entity.Player, (float)config.HalflingGrowlOthersPitch, (float)config.HalflingGrowlRange, (float)config.HalflingGrowlOthersVolume);
            }
        }
    }

    private long NextGapMs(RFMechanicsConfig cfg)
    {
        double num = Math.Max(1.0, cfg.HalflingGrowlMinSeconds);
        double num2 = Math.Max(num, cfg.HalflingGrowlMaxSeconds);
        return (long)(1000.0 * (num + sapi.World.Rand.NextDouble() * (num2 - num)));
    }

    private Cue Track(string uid, EntityPlayer entity)
    {
        if (cues.TryGetValue(uid, out Cue value))
        {
            if (value.Entity == entity)
            {
                return value;
            }
            value.Entity.OnFootStep -= value.FootStep;
        }
        value = new Cue
        {
            Entity = entity,
            FootStep = () =>
            {
                OnFootStep(entity);
            }
        };
        entity.OnFootStep += value.FootStep;
        cues[uid] = value;
        return value;
    }

    private void OnFootStep(EntityPlayer entity)
    {
        RFMechanicsConfig config = RFMechanicsModSystem.Config;
        if (sapi != null && config != null && config.EnableHalflingLoudFeet && !(entity.WatchedAttributes.GetString("rfmechanics:halflingstate") != "hungry"))
        {
            float volume = (entity.Controls.Sneak ? 0.5f : 1f);
            sapi.World.PlaySoundAt(new AssetLocation(config.HalflingLoudFeetSound), entity, entity.Player, randomizePitch: true, (float)config.HalflingLoudFeetRange, volume);
        }
    }

    private void Remove(IServerPlayer player)
    {
        if (cues.Remove(player.PlayerUID, out Cue value))
        {
            value.Entity.OnFootStep -= value.FootStep;
        }
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.UnregisterGameTickListener(tickId);
            sapi.Event.PlayerDisconnect -= Remove;
        }
        foreach (Cue value in cues.Values)
        {
            value.Entity.OnFootStep -= value.FootStep;
        }
        cues.Clear();
        base.Dispose();
    }
}
